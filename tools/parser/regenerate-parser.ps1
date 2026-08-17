[CmdletBinding()]
param(
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$parserDirectory = Join-Path $repositoryRoot 'src/NVelocity/Runtime/Parser'
$manifestPath = Join-Path $PSScriptRoot 'generated-files.sha256'

$velocityCommit = 'a55d67f88d60de44dcec99b537e85f19af799c4e'
$grammarUri = "https://raw.githubusercontent.com/apache/velocity-engine/$velocityCommit/src/java/org/apache/velocity/runtime/parser/Parser.jjt"
$grammarHash = 'a76f14c0bf3bac95ef3a3fc2433527fed0a18b4a61ea7fe895a97adc44d2f718'
$javaCcUri = 'https://repo.maven.apache.org/maven2/javacc/javacc/3.2/javacc-3.2.jar'
$javaCcHash = '3db9dbc2e5a1a70b5b3a45810c9b105b4af6feb554a14340f62588652012898e'

$temporaryRoot = Join-Path ([IO.Path]::GetTempPath()) ('nvelocity-parser-' + [Guid]::NewGuid().ToString('N'))
$workingDirectory = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { $temporaryRoot }
New-Item -ItemType Directory -Path $workingDirectory -Force | Out-Null

function Get-NormalizedHash([string] $Path)
{
    $text = [IO.File]::ReadAllText($Path).Replace("`r`n", "`n")
    $canonicalText = (($text -split "`n") | ForEach-Object { $_.TrimEnd() }) -join "`n"
    $bytes = [Text.Encoding]::UTF8.GetBytes($canonicalText)
    $sha = [Security.Cryptography.SHA256]::Create()
    try
    {
        return ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant()
    }
    finally
    {
        $sha.Dispose()
    }
}

function Assert-Hash([string] $Path, [string] $ExpectedHash, [string] $Description)
{
    $actualHash = Get-NormalizedHash $Path
    if ($actualHash -ne $ExpectedHash)
    {
        throw "$Description hash mismatch. Expected $ExpectedHash but found $actualHash."
    }
}

try
{
    $grammarPath = Join-Path $workingDirectory 'Parser.jjt'
    $javaCcPath = Join-Path $workingDirectory 'javacc-3.2.jar'
    Invoke-WebRequest -Uri $grammarUri -OutFile $grammarPath
    Invoke-WebRequest -Uri $javaCcUri -OutFile $javaCcPath

    Assert-Hash $grammarPath $grammarHash 'Apache Velocity VEL_1_4 Parser.jjt'
    $actualJavaCcHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $javaCcPath).Hash.ToLowerInvariant()
    if ($actualJavaCcHash -ne $javaCcHash)
    {
        throw "JavaCC 3.2 hash mismatch. Expected $javaCcHash but found $actualJavaCcHash."
    }

    Push-Location $workingDirectory
    try
    {
        & java -cp $javaCcPath jjtree Parser.jjt
        if ($LASTEXITCODE -ne 0) { throw "JJTree failed with exit code $LASTEXITCODE." }
        & java -cp $javaCcPath javacc Parser.jj
        if ($LASTEXITCODE -ne 0) { throw "JavaCC failed with exit code $LASTEXITCODE." }
    }
    finally
    {
        Pop-Location
    }

    foreach ($line in Get-Content -LiteralPath $manifestPath)
    {
        if ($line -notmatch '^([0-9a-f]{64})\s+(.+)$')
        {
            throw "Invalid generated-file manifest entry: $line"
        }
        $expectedHash = $Matches[1]
        $fileName = $Matches[2]
        Assert-Hash (Join-Path $workingDirectory $fileName) $expectedHash $fileName
    }

    $grammarText = [IO.File]::ReadAllText($grammarPath)
    $parserText = [IO.File]::ReadAllText((Join-Path $parserDirectory 'Parser.cs'))
    $constantsText = [IO.File]::ReadAllText((Join-Path $parserDirectory 'ParserConstants.cs'))
    $generatedConstantsText = [IO.File]::ReadAllText((Join-Path $workingDirectory 'ParserConstants.java'))

    $grammarProductions = [regex]::Matches(
        $grammarText,
        '(?m)^(?:SimpleNode|void|Object|boolean|String)\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique
    $csharpProductions = [regex]::Matches(
        $parserText,
        '(?m)^\s*public\s+(?:void|SimpleNode|Object|bool|String)\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique
    $missingProductions = @($grammarProductions | Where-Object { $_ -notin $csharpProductions })
    if ($missingProductions.Count -ne 0)
    {
        throw "C# parser is missing grammar productions: $($missingProductions -join ', ')"
    }

    $grammarTokens = [regex]::Matches($grammarText, '<\s*([A-Z][A-Z0-9_]*)\s*:') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique
    $csharpTokens = [regex]::Matches($constantsText, 'public const int\s+([A-Z][A-Z0-9_]*)\s*=') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique
    $missingTokens = @($grammarTokens | Where-Object { $_ -notin $csharpTokens })
    if ($missingTokens.Count -ne 0)
    {
        throw "C# parser constants are missing grammar tokens: $($missingTokens -join ', ')"
    }

    $generatedTokenValues = @{}
    foreach ($match in [regex]::Matches($generatedConstantsText, '(?m)^\s*int\s+([A-Z][A-Z0-9_]*)\s*=\s*([0-9]+);'))
    {
        $generatedTokenValues[$match.Groups[1].Value] = [Int32] $match.Groups[2].Value
    }
    $csharpTokenValues = @{}
    foreach ($match in [regex]::Matches($constantsText, 'public const int\s+([A-Z][A-Z0-9_]*)\s*=\s*([0-9]+);'))
    {
        $csharpTokenValues[$match.Groups[1].Value] = [Int32] $match.Groups[2].Value
    }
    $mismatchedTokenValues = @(
        $grammarTokens | Where-Object {
            $generatedTokenValues.ContainsKey($_) -and $generatedTokenValues[$_] -ne $csharpTokenValues[$_]
        }
    )
    if ($mismatchedTokenValues.Count -ne 0)
    {
        throw "C# token values differ from the generated parser: $($mismatchedTokenValues -join ', ')"
    }

    Write-Host "Parser provenance and C# production/token inventory verified against Apache Velocity VEL_1_4 commit $velocityCommit and JavaCC 3.2."
    Write-Warning "This command does not establish production-body or lexer semantic parity with the historical C# port."
    Write-Host "Generated reference artifacts: $workingDirectory"
}
finally
{
    if (-not $OutputDirectory -and (Test-Path -LiteralPath $temporaryRoot))
    {
        $tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
        $resolvedTemporaryRoot = [IO.Path]::GetFullPath($temporaryRoot)
        if (-not $resolvedTemporaryRoot.StartsWith($tempBase, [StringComparison]::OrdinalIgnoreCase) -or
            [IO.Path]::GetFileName($resolvedTemporaryRoot) -notmatch '^nvelocity-parser-[0-9a-f]{32}$')
        {
            throw "Refusing to remove unexpected temporary path: $resolvedTemporaryRoot"
        }
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force
    }
}

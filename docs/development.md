# Development and compatibility gates

## Supported build and test matrix

The NVelocity library remains targeted at `netstandard2.0`. The test host is
run on supported .NET releases:

| Operating system | SDK | Test target |
| --- | --- | --- |
| Windows | .NET 8 | `net8.0` |
| Linux | .NET 8 | `net8.0` |
| Windows | .NET 10 | `net10.0` |
| Linux | .NET 10 | `net10.0` |

GitHub Actions defines this matrix in `.github/workflows/ci.yml`. The initial
local baseline on 2026-08-16 was 101 discovered tests: 95 passed and 6 skipped
on both `net8.0` and `net10.0`. After adding selective-donor compatibility
boundaries on 2026-08-19, the suite has 121 discovered tests: 115 passed and 6
skipped. After adding the generic downstream regression corpus on 2026-08-26,
the suite has 130 discovered tests: 124 passed and 6 skipped on both target
frameworks. The skips are pre-existing explicitly ignored test cases; a
skipped test is not treated as coverage for new work.

The legacy AppVeyor configuration remains as an additional Windows build and
uses its supported `Visual Studio 2022` worker image.

Run the default test host:

```powershell
dotnet test NVelocity.sln -c Release
```

Run the .NET 10 host explicitly:

```powershell
dotnet test NVelocity.sln -c Release -p:TargetFrameworkOverride=net10.0
```

## Exact-output fixtures

`LegacyRenderFixtureTestCase` compares rendered strings without newline or
whitespace normalization. It covers existing NVelocity repository templates,
an inline whitespace-sensitive fixture, and an Apache-2.0-licensed conditional
fragment from Castle MonoRail 2's ActiveRecord scaffold `confirm.vm`.

The older `TemplateTestCase` fixture runner remains useful, but it normalizes
line endings. It must not be the only evidence for a whitespace-sensitive
change.

`LegacyForeachCompatibilityTestCase` locks exact Castle extended-section
output, the empty-loop `#nodata` path, standalone `IEnumerator` support, and
the legacy unresolved `$foreach.hasNext` result. `LegacyMethodInvocationTestCase`
records how missing references bind to primitive, non-nullable value-type, and
nullable parameters. `ParserAcceptanceTestCase` records current word-operator,
braced-directive, and unparsed-block boundaries so later opt-in modes can be
tested against the unchanged default profile.

`DownstreamTemplateCompatibilityTestCase` uses the sanitized generic corpus
described in [downstream-regression-testing.md](downstream-regression-testing.md).
It asserts independent expected output, deep mixed POCO/dictionary traversal,
deterministic JSON text, control-flow getter counts, unresolved references,
fixture hashes, and string/reader/stream parity. New compatibility tests follow
the repository's AAAA convention: Arrange, initial Assert, Act, and final
Assert.

## Public API baseline

`eng/PublicApiBaseline.txt` records every exported NVelocity type, its base
class and direct interface contracts, and its declared public constructors,
fields, constant values, properties, events, and methods. Verify it with:

```powershell
dotnet run --project tools/PublicApiSnapshot/PublicApiSnapshot.csproj -c Release -- --verify eng/PublicApiBaseline.txt
```

If a public API change is intentional and approved, regenerate the file and
review its diff explicitly:

```powershell
dotnet run --project tools/PublicApiSnapshot/PublicApiSnapshot.csproj -c Release -- --update eng/PublicApiBaseline.txt
```

An API baseline update is not proof that a breaking change is acceptable. It
only makes the change visible for review.

## Parser gate

Run the pinned grammar and generated-reference verification described in
`docs/parser-generation.md`:

```powershell
pwsh ./tools/parser/regenerate-parser.ps1
```

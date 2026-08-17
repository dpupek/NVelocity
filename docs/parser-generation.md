# Parser provenance and reference regeneration

The NVelocity parser is a C# port of the parser generated for Apache Velocity
1.4. The checked-in `Parser.cs` identifies `Parser.jj` revision `1.70.4.1`,
which is the generated parser paired with `Parser.jjt` revision `1.75.4.1` in
Apache Velocity's `VEL_1_4` tag.

The authoritative grammar input is pinned to Apache commit
`a55d67f88d60de44dcec99b537e85f19af799c4e`. Its line-ending- and
trailing-whitespace-normalized SHA-256 is
`a76f14c0bf3bac95ef3a3fc2433527fed0a18b4a61ea7fe895a97adc44d2f718`.
The generator is JavaCC/JJTree 3.2, pinned by download URL and SHA-256 in the
regeneration script.

## Verify or regenerate

From the repository root:

```powershell
pwsh ./tools/parser/regenerate-parser.ps1
```

The command downloads the pinned inputs, verifies their hashes, regenerates
the Java reference parser in a temporary directory, compares every core output
against `tools/parser/generated-files.sha256`, and verifies that every grammar
production and named token is represented by the checked-in C# parser.

This is a provenance and inventory check, not a C# parser generator or a
semantic-parity check. It cannot detect a change to an existing production's
body, precedence, lookahead, or token regular expression when the production
and token names remain unchanged.

To retain the reference output for inspection:

```powershell
pwsh ./tools/parser/regenerate-parser.ps1 -OutputDirectory ./artifacts/parser-reference
```

## Files that move together

A grammar change must regenerate and review these reference artifacts:

- `Parser.jj`
- `Parser.java`
- `ParserTokenManager.java`
- `ParserConstants.java`
- `ParserTreeConstants.java`
- `ParserVisitor.java`
- `JJTParserState.java`

The corresponding NVelocity C# review set is:

- `Runtime/Parser/Parser.cs`
- `Runtime/Parser/ParserTokenManager.cs`
- `Runtime/Parser/ParserConstants.cs`
- `Runtime/Parser/ParserTreeConstants.cs`
- `Runtime/Parser/ParserState.cs`
- parser visitor interfaces and implementations
- affected AST node classes

JavaCC 3.2 generates Java reference code. The existing C# parser contains
historical conversion and NVelocity-specific runtime adaptations, so generated
Java is not copied over the C# files. The current inventory checks fail when a
grammar production or named token has not been carried into C#, but they do not
make the pinned grammar the C# syntax source of truth.

Milestone 1 remains incomplete until the workflow either generates the C#
parser and lexer reproducibly or compares their production bodies and lexer
behavior against generated source. Until then, broad grammar changes must not
rely on this command as proof of semantic parity. Any deliberate grammar
change must update the generated hashes, the C# review set, and parser
acceptance tests in the same change.

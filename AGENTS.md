# NVelocity 2.0.0 contributor guidance

## Product goal

Evolve this engine with selected VTL language improvements inspired by Apache
Velocity 2.x, while preserving compatibility with existing NVelocity templates
and keeping the public API substantially unchanged. This is not a wholesale
port of Apache Velocity.

## Compatibility contract

- Legacy NVelocity parsing, rendering, whitespace, truthiness, error handling,
  macro behavior, and public API behavior are the default contract.
- Do not silently change an existing template's output or evaluation side
  effects. A deliberate Velocity-2-style semantic change needs an explicit,
  default-off compatibility setting and regression coverage for both modes.
- Treat `#if` / `#elseif` behavior, short-circuiting, null handling, method
  invocation counts, and exception/log behavior as observable compatibility
  surface.
- Prefer additive syntax and internal optimizations that preserve behavior.
  Keep Castle/NVelocity extensions unless a separately approved migration path
  exists.

## Implementation boundaries

- Preserve the `netstandard2.0` library target unless a change is explicitly
  approved. Avoid public API breaks; add public types or members only when an
  opt-in feature needs them.
- `Runtime/Parser/Parser.cs`, `ParserTokenManager.cs`, constants, and AST node
  files are generated-parser-era code. Before broad parser edits, establish a
  reproducible grammar/generation workflow; do not hand-edit generated output
  as the long-term source of truth.
- Make performance work evidence-driven. Benchmark representative parse and
  render scenarios, then retain only improvements that preserve the legacy
  result and evaluation behavior.
- Do not add dynamic template execution or broader reflection access merely to
  match Velocity 2.x; those changes have security and compatibility impact.

## Testing and review

- Add focused unit tests for every parser or evaluator change and fixture tests
  for exact rendered output, including whitespace where relevant.
- Structure new compatibility tests as AAAA: Arrange the independent inputs,
  Assert meaningful preconditions, Act through the public behavior under test,
  then Assert exact results and observable side effects. Do not use a
  tautological precondition merely to fill the first Assert phase.
- Keep expected output independent from the engine invocation. Store longer
  baselines in reviewed fixture files or use explicit literals; never generate
  the expected value with the code path being tested.
- Use generic, sanitized names for downstream-consumer fixtures. Preserve
  relevant syntax, object-graph shapes, whitespace, line endings, and fixture
  hashes without carrying application or customer identifiers into this repo.
- For conditional changes, cover true/false/null values, `&&`/`||` short
  circuiting, nesting, `#elseif`, side-effecting references, and legacy
  template fixtures.
- Run the supported test suite and inspect `git diff --check` before handing
  off changes. Keep unrelated work out of commits.

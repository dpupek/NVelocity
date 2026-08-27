# NVelocity 2.0.0 roadmap

## Scope and release rule

This roadmap selectively adopts useful VTL features from Apache Velocity 2.x.
NVelocity remains its own engine: it is **not** a direct port. Existing
NVelocity templates, their output, and the established public API remain the
default compatibility contract.

Do not mark a language or performance item complete until its acceptance
criteria and the required regression coverage are complete.

## Selective donor intake

External NVelocity implementations are design and test references, not merge
bases. Port individual ideas only after checking them against the legacy output
fixtures and public-API baseline.

- [x] Inventory the Castle fork network and separate code-bearing forks from
      documentation-only or application-specific forks.
- [x] Use
      [IronVelocity](https://github.com/afscrome/IronVelocity) as a grammar,
      architecture, and test oracle for additive syntax and Castle extended
      `#foreach` sections, not as a replacement parser or runtime.
- [x] Treat
      [Telligent/NVelocity](https://github.com/Telligent/NVelocity) as a
      selective performance donor; do not import its public-API removals,
      dynamic-object subsystem, exception changes, or changed loop semantics.
- [x] Add exact legacy tests for Castle extended `#foreach` sections and for
      standalone `IEnumerator` inputs before evaluating donor loop changes.
- [x] Characterize missing-reference calls to non-nullable and nullable value
      type parameters before considering
      [Telligent's changed dispatch rules](https://github.com/Telligent/NVelocity/commit/455f600d14181563d7725e54fcaef3a3fc690775).
- [ ] Design a default-off reflected-member restriction informed by
      [carlmon/NVelocity](https://github.com/carlmon/NVelocity/commit/07a91b522a333eb4dbd89adffd3880c69eb35388),
      preserving existing reflection access in the default profile.
- [ ] Keep source attribution when adapting externally licensed tests or code,
      and document the donor commit beside any non-trivial port.

## Milestone 0 — Establish a trustworthy baseline

- [x] Make the test project runnable on a supported .NET test host without
      changing the library's `netstandard2.0` target.
- [x] Record the initial test-suite result and supported SDK/runtime matrix in
      the contributor documentation or CI configuration.
- [x] Add CI jobs for the supported build/test matrix.
- [x] Create a legacy-render fixture suite with byte-for-byte expected output,
      including whitespace-sensitive templates.
- [x] Include existing repository templates and representative downstream
      templates where they can be shared safely.
- [x] Add a sanitized, generically named downstream corpus with immutable
      hashes, independent exact-output fixtures, deep mixed-object traversal,
      control-flow side-effect checks, and evaluation-overload parity.
- [x] Independently verify the sanitized corpus baselines against the
      published NVelocity 1.2.0 package before calling them an
      external-version oracle.
- [x] Add a public-API compatibility check or baseline and document its update
      procedure.

**Exit criteria:** CI has a reproducible green baseline, and a proposed change
can demonstrate whether it changes legacy parsing, output, exceptions, logs,
or public API.

## Milestone 1 — Make parser changes maintainable

- [x] Identify the compatible JavaCC/JJTree grammar source for the checked-in
      parser, lexer, tokens, and AST constants.
- [x] Check in or otherwise version the grammar source and generator version.
- [ ] Generate the checked-in C# parser and lexer reproducibly, or add
      production-body and lexer semantic-parity checks against generated code.
- [ ] Verify regeneration or semantic comparison detects unintended C# parser
      and lexer drift rather than only production names and token numbers.
- [x] Document which generated files must be regenerated together.
- [x] Add parser acceptance tests for valid syntax, invalid syntax, token
      boundaries, directive escaping, and diagnostics.

**Exit criteria:** `Parser.cs` and `ParserTokenManager.cs` are no longer
hand-maintained as the sole source of truth. The pinned Java reference and
inventory check document provenance but do not yet satisfy this criterion.

## Milestone 2 — Preserve and characterize legacy conditionals

- [x] Add focused tests for `#if`, `#elseif`, `#else`, and nested conditionals.
- [x] Cover null, Boolean true/false, strings, numeric values, arrays, and
      collection-like objects under legacy behavior.
- [x] Cover `!`, `&&`, `||`, equality, and relational comparisons.
- [x] Assert short-circuit behavior with references whose property/method
      access records invocation counts or throws when evaluated.
- [x] Assert exact behavior for error logging and exceptions in failed
      condition expressions.
- [x] Define the legacy truthiness rules in the documentation.

**Exit criteria:** the default behavior is described and locked by regression
tests before any Velocity-2-style truthiness is introduced.

## Milestone 3 — Opt-in Velocity-2-style conditional truthiness

- [ ] Design a configuration key for enhanced conditional emptiness checks
      (for example, `directive.if.empty_check`).
- [ ] Keep that key disabled by default to preserve NVelocity behavior.
- [ ] Centralize conditional coercion behind an internal service; avoid
      duplicating rules among AST nodes.
- [ ] Implement Boolean, null, empty array, empty string, empty collection,
      `length()`, `size()`, and numeric-zero handling as explicitly supported.
- [ ] Define and test the order of checks and error behavior for custom
      objects.
- [ ] Route `#if` and `#elseif` through the new coercion path.
- [ ] Confirm `&&`, `||`, and `!` retain their legacy short-circuit and
      side-effect behavior in both modes.
- [ ] Add paired legacy-default and opt-in output fixtures.
- [ ] Document the setting, supported types, and migration guidance.

**Exit criteria:** enhanced truthiness is useful, explicit, tested, and cannot
silently change an existing application's default output.

## Milestone 4 — Small additive syntax and loop improvements

- [ ] Specify the supported Velocity-2-inspired syntax subset before coding.
- [ ] Evaluate
      [word-form operators](https://github.com/castleproject/NVelocity/issues/7):
      `eq`, `ne`, `gt`, `ge`, `lt`, `le`, and `not`.
- [ ] Evaluate
      [braced conditional directives](https://github.com/castleproject/NVelocity/issues/15)
      such as `#{else}` where they do not alter parsing of valid legacy
      templates.
- [ ] Evaluate bracket indexing and `#[[...]]#` unparsed blocks using Apache
      Velocity as the behavioral oracle and IronVelocity as a secondary parser
      and test reference; retain the reported
      [unparsed-content case](https://github.com/castleproject/NVelocity/issues/20).
- [ ] Evaluate
      [`$foreach.hasNext`](https://github.com/castleproject/NVelocity/issues/17)
      or equivalent loop metadata while retaining `$velocityCount`, standalone
      `IEnumerator` support, and Castle extended loop sections.
- [ ] For each approved syntax item, add parser, renderer, negative, and
      legacy-ambiguity tests.
- [ ] Update the parser grammar and regenerate the parser artifacts.
- [ ] Document every supported syntax addition and every intentionally omitted
      Velocity 2 feature.

**Exit criteria:** each syntax addition is additive, documented, and has no
legacy fixture regressions.

## Milestone 5 — Measured performance improvements

- [ ] Add a repeatable benchmark harness for parse-only and render workloads.
- [ ] Benchmark simple templates, nested/branch-heavy conditionals, cached
      templates, loops, property access, method calls, and mixed workloads.
- [ ] Capture allocations, elapsed time, and throughput; retain baseline
      results with the benchmark source.
- [ ] Profile before changing parser, AST, caching, reflection, or resource
      loading code.
- [ ] Benchmark an
      [allocation-free internal method-cache key](https://github.com/Telligent/NVelocity/commit/38ced3b40a0fddcf92fdd429c3c8027712b0c9fb)
      against the existing concatenated-string key; preserve ordinal
      case-insensitive lookup and null-argument distinctions.
- [ ] Benchmark
      [preprocessing Castle `#foreach` section boundaries](https://github.com/Telligent/NVelocity/commit/bd67f016850bfa7bdf60cb1244fe0470c012771b)
      during directive initialization; preserve exact output, public types,
      `IDictionary`, `IEnumerable`, and standalone `IEnumerator` behavior.
- [ ] Prioritize improvements that do not alter template evaluation count,
      method dispatch, exceptions, logs, or public API.
- [ ] For every accepted optimization, add a behavioral regression test and
      record the measured result.
- [ ] Test concurrent rendering and cache behavior where an optimization
      changes shared state.

**Exit criteria:** performance claims are repeatable and every retained
optimization preserves the compatibility baseline.

## Milestone 6 — Release readiness

- [ ] Run the complete test suite, parser-generation verification, API
      compatibility check, and benchmark smoke test in CI.
- [ ] Review the legacy fixture diff; no unapproved differences remain.
- [ ] Review configuration defaults and upgrade notes for compatibility risks.
- [ ] Update `Changes.txt`, VTL support documentation, and migration notes.
- [ ] Apply the intent of
      [Castle PR #22](https://github.com/castleproject/NVelocity/pull/22) by
      replacing deprecated `PackageLicenseUrl` metadata with the canonical,
      case-sensitive `Apache-2.0` NuGet license expression.
- [ ] Verify package metadata, signing, and the `netstandard2.0` package
      output.
- [ ] Perform a final public-API and package-consumption smoke test.

**Exit criteria:** the release is compatible by default, its opt-in behavior
is documented, and its performance claims are supported by benchmarks.

## Deferred unless separately approved

- [ ] Directly port the Apache Velocity engine or replace NVelocity wholesale.
- [ ] Enable incompatible Velocity 2 semantics by default.
- [ ] Add dynamic evaluation or broaden template reflection access solely for
      feature parity.
- [ ] Remove existing NVelocity/Castle extensions without a migration path.

# Downstream regression testing

## Purpose

The downstream regression corpus models production-shaped templates without
retaining application or customer identifiers. It complements small parser and
evaluator unit tests by combining deep property traversal, dictionary lookup,
collection metadata, conditionals, loops, time-value wrappers, and exact
whitespace in representative render operations.

The sanitized fixture shapes were derived from a user-provided downstream
compatibility package captured on 2026-08-25 from an application using
NVelocity 1.2.0. They are test inputs and behavioral references, not a donor
implementation or an application integration suite.

## Test convention

New compatibility tests use AAAA structure:

1. **Arrange** independent inputs, contexts, and expected fixtures.
2. **Assert** meaningful preconditions that prove the scenario was assembled
   correctly without invoking observable template getters.
3. **Act** through `VelocityEngine` using the public overload under test.
4. **Assert** the exact output, success or exception behavior, and observable
   side effects.

Expected output must be an explicit string or a reviewed `.expected` file. A
test must not calculate its expected output with NVelocity or normalize away
whitespace, line endings, unresolved references, or diagnostic behavior.

## Corpus layout

The generic corpus lives under
`src/NVelocity.Tests/templates/downstream/generic/`:

- `deep-reference.vtl` mixes nested POCO properties, `Hashtable` lookup,
  collection metadata, and a seven-segment reference chain.
- `deep-reference.expected` freezes its populated UTF-8 output.
- `time-values.vtl` models a JSON payload populated through nested time-value
  wrapper properties without using the system clock or current culture.
- `time-values.expected` freezes the exact JSON text.
- `control-flow.vtl` combines nested properties, `.Count`, `#if`, and
  `#foreach` so output and getter invocation counts can be asserted together.
- `manifest.json` records every immutable fixture's SHA-256 hash and purpose.

The `.gitattributes` rules pin this corpus to LF so byte comparisons mean the
same thing on Windows and Linux.

## Progress

- [x] Replace application-specific names with generic sanitized fixtures.
- [x] Add independent exact-output baselines for populated deep references and
      deterministic time values.
- [x] Cover mixed POCO and dictionary traversal, collection metadata, and a
      seven-segment reference path.
- [x] Cover enabled, disabled, empty, single-item, and multi-item control-flow
      outcomes with getter invocation counts.
- [x] Cover exact unresolved output for missing roots, members, null
      intermediates, and dictionary keys.
- [x] Compare string, `TextReader`, and legacy `Stream` evaluation behavior.
- [x] Compare parse failures, diagnostics, partial output, and absence of
      evaluation side effects across all three input forms.
- [x] Verify the committed fixture corpus against its SHA-256 manifest.
- [x] Independently recapture the sanitized fixtures' expected output with the
      published NVelocity 1.2.0 package before treating the corpus as an
      external-version oracle. On 2026-08-26, a temporary console harness
      referencing exactly `NVelocity` 1.2.0 reproduced both `.expected` files,
      all three control-flow results, and the unresolved-reference literal
      output exactly.
- [ ] Run this corpus under each future compatibility profile that promises to
      preserve legacy templates.

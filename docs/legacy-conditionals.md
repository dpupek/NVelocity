# Legacy conditional semantics

These rules describe NVelocity's default behavior and are compatibility
requirements for NVelocity 2.0.0. Velocity-2-style semantics may only be added
through an explicit opt-in mode.

## Truthiness

When a reference is used directly as a condition:

- a missing or null reference is false;
- Boolean `false` is false and Boolean `true` is true;
- every other non-null value is true.

Consequently, empty strings, numeric zero, empty arrays, empty lists, and empty
maps are all true in legacy mode. This intentionally differs from Apache
Velocity 2.x's default empty-value checks.

## Branching and operators

- `#if`, repeated `#elseif`, optional `#else`, and nested conditionals are
  supported.
- `!`, `&&`, and `||` operate on the legacy truthiness rules.
- `&&` does not evaluate its right operand when the left operand is false.
- `||` does not evaluate its right operand when the left operand is true.
- `==`, `!=`, `<`, `>`, `<=`, and `>=` retain the existing `ObjectComparer`
  conversions and fallback behavior.

Evaluation order and invocation count are observable. A property or method
with side effects must not be evaluated in a branch skipped by short-circuiting
or by an earlier successful `#if`/`#elseif` branch.

## Failures and diagnostics

- A null operand in a relational comparison makes that comparison false.
- The current `RuntimeInstance` logging implementation suppresses messages,
  including evaluator error messages. Enabling those messages would be an
  observable behavioral change and requires separate review.
- An exception thrown by a method invoked in a condition is wrapped in
  `MethodInvocationException`; the method name and original exception are
  retained.
- Invalid or incomplete conditional syntax is surfaced by `VelocityEngine` as
  `ParseErrorException` with parser location details when available.

Focused coverage for these rules lives in `LegacyConditionalTestCase` and
`ParserAcceptanceTestCase`.

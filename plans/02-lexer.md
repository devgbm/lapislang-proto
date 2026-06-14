# Phase 2 — Lexer

## Goal

Implement a complete, well-tested tokenizer for the lexical grammar defined
in spec §2, producing a token stream consumable by the Phase 3 parser.

## Deliverables

1. **`Token` model** (`Lapis.Syntax`):
   - `TokenKind` enum covering: all keywords (§2.4), identifiers, literals
     (`Int`, `Dec`, `Str` — including interpolation segments, see below),
     `Bool` literals (`true`/`false` as keywords that the parser treats as
     literals), all operators/punctuation (§6.1, plus `.`, `,`, `;`, `:`,
     `::`? — no, Lapis uses `.` for both member access and instantiation —
     `(`, `)`, `{`, `}`, `[`, `]`, `<`, `>`, `=>`, `?`, `&`, range `..`/`..=`).
   - `Token { TokenKind Kind; string Text; object? Value; SourceSpan Span; }`

2. **Tokenizer** (`Lexer` class):
   - Handles whitespace and both comment forms (`//`, `/* */`, nested block
     comments per §2.2).
   - Numeric literals: decimal, `0x`, `0b`, `0o` prefixes, `_` digit
     separators, `Dec` literals with optional exponent (`1.5e10`).
   - String literals with escape sequences (`\n \t \r \\ \" \$ \u{XXXX}`).
   - **String interpolation**: `"text ${expr} more"` — the lexer emits a
     structured sequence of tokens for interpolated strings rather than a
     single opaque string token, e.g. `StringStart`, `StringText`,
     `InterpStart`, ...tokens for `expr`..., `InterpEnd`, `StringText`,
     `StringEnd`. Document the exact token sequence in this plan's
     implementation notes (this is the trickiest part of the lexer — `${...}`
     can contain arbitrary nested expressions, including nested strings).
   - Disambiguation of `<` / `>` as comparison operators vs. generic
     delimiters is **deferred to the parser** (the lexer always emits plain
     `<` / `>` / `<=` / `>=` / `<<`? (not in grammar) tokens; the parser uses
     context to interpret `<...>` as generics — standard approach, same
     problem C++/TS solve in the parser).
   - Range operators `..` and `..=` vs. a `Dec` literal like `1.` — resolve
     by lexer rule: a `.` immediately followed by another `.` is always a
     range operator; a numeral is never lexed with a trailing bare `.` (i.e.
     `1.` is `Int 1` followed by `.`, not a `Dec` — `Dec` literals require a
     digit after the `.`: `1.0`). Document this rule clearly.

3. **Error recovery**: invalid characters / unterminated strings/comments
   produce a `Diagnostic` (via `DiagnosticBag` from Phase 1) and an `Error`
   token, allowing the lexer to continue (important so the parser/CLI can
   report multiple lexer errors per run).

4. **Tests** (`Lapis.Tests/Syntax/LexerTests.cs`):
   - One test per token category from §2 (keywords, identifiers, all literal
     forms, all operators).
   - Round-trip tests: tokenize the worked example from spec §16 and assert
     the exact token sequence (golden test).
   - Error-recovery tests: unterminated string, invalid escape, invalid
     numeric literal.
   - Interpolation tests covering nested expressions and nested strings
     inside `${...}`.

## Implementation notes (as built)

- **String interpolation token sequence.** Every string literal — whether or
  not it contains interpolation — lexes to the flat sequence
  `StringStart, { StringText | (InterpStart, ...tokens..., InterpEnd) }, StringEnd`.
  A plain `"hello"` is `StringStart, StringText("hello"), StringEnd`. An
  interpolated `"a${b}c"` is `StringStart, StringText("a"), InterpStart,
  Identifier(b), InterpEnd, StringText("c"), StringEnd`. `StringText` segments
  may be empty (e.g. `"${x}"` has an empty leading and trailing `StringText`).
  Tokens between `InterpStart`/`InterpEnd` are ordinary tokens for the
  embedded expression — including nested strings, which recursively follow
  the same shape, and nested `{ }` blocks (e.g. `match` arms), which the
  lexer tracks via a per-interpolation brace-depth counter so only the
  matching depth-0 `}` ends the interpolation.
- **Range vs. decimal point.** `.` immediately followed by another `.` is
  always the range operator (`..`/`..=`), never part of a number. A numeral
  only gains a fractional part if `.` is immediately followed by a digit, so
  `1.` lexes as `IntLiteral(1)` then `Dot`, while `1.0` lexes as a single
  `DecLiteral`.

## Design notes

- Implement as a hand-written, allocation-light scanner (no regex for the
  hot path) — a `switch` on the current character with lookahead via an
  index into the source string. Regex is fine for tests/golden comparisons.
- Keep the lexer **pure**: `IEnumerable<Token>` or `Token[]` output, no
  side effects beyond appending to the `DiagnosticBag`.
- `true`/`false`: lex as dedicated `TokenKind.True` / `TokenKind.False` (or a
  single `BoolLiteral` kind with a bool `Value`) — the parser treats them as
  literal expressions.

## Acceptance criteria

- All tests pass.
- Lexing every `.ls` file added so far under `/tests/conformance` (start
  this directory in this phase with 2-3 small files exercising literals,
  comments, and interpolation) produces zero diagnostics and a token stream
  that round-trips (concatenating `Token.Text` plus whitespace reproduces
  the source, modulo normalization) — useful groundwork for `lapis fmt`
  later.

# Lapis.Syntax

Lexer, parser, and AST definitions for Lapis source files.

- **Phase 2** ([plans/02-lexer.md](../../plans/02-lexer.md)): tokenizer for the
  full lexical grammar (spec §2), including string interpolation.
- **Phase 3** ([plans/03-parser-ast.md](../../plans/03-parser-ast.md)):
  recursive-descent parser producing a typed AST for the full grammar
  (spec §13), plus an `--dump-ast` debug tool.

Depends on `Lapis.Diagnostics` for error reporting.

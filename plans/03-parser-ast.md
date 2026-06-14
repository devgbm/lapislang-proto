# Phase 3 — Parser & AST

## Goal

Build a recursive-descent parser that turns the Phase 2 token stream into a
typed AST covering the entire grammar in spec §13, with good error recovery
and source-span tracking on every node.

## Deliverables

1. **AST node types** (`Lapis.Syntax/Ast/`):
   - `CompilationUnit { ImportDecl[] Imports; TopLevelDecl[] Decls; }`
   - `ImportDecl` (named + namespace forms, §9).
   - Declarations: `DefDecl`, `VarDecl`, `FuncDecl` (top-level), each with
     optional `Pub` flag, optional `GenericParams`.
   - `GenericParam { string Name; TypeExpr? ConstKind; }` (ConstKind set =>
     const-generic, per §4.4).
   - Type expressions: `PrimitiveTypeExpr`, `NamedTypeExpr` (with optional
     generic/const args), `FuncTypeExpr`, `ArrayTypeExpr`, `RefTypeExpr`.
   - Type/enum literals: `TypeLitExpr { FieldDecl[] Fields; GenericParams }`,
     `EnumLitExpr { VariantDecl[] Variants; GenericParams }`.
   - `FuncLitExpr { GenericParams; Param[] Params; TypeExpr? ReturnType; Block Body; }`
   - Statements: `IfStmt`, `LoopStmt`, `ForStmt`, `MatchStmt` (+ `MatchArm`,
     `Pattern` hierarchy: `WildcardPattern`, `LiteralPattern`,
     `VariantPattern`, `BindingPattern`), `ReturnStmt`, `BreakStmt`,
     `ContinueStmt`, `AssignStmt`, `ExprStmt`, `DefDecl`/`VarDecl` (as local
     statements too).
   - Expressions: literals (`IntLit`, `DecLit`, `StrLit` — with an
     `InterpolatedStrExpr` variant holding alternating text/expr parts,
     `BoolLit`), `IdentExpr`, `BinaryExpr`, `UnaryExpr`, `CallExpr`,
     `MemberExpr` (`.` access), `IndexExpr` (`[]`), `InstantiateExpr`
     (`.Type { ... }` / `.{ ... }`), `VariantConstructExpr` (`.Variant(...)`
     / `Enum.Variant(...)`), `RangeExpr`, `TryExpr` (postfix `?`).
   - Every node carries a `SourceSpan`.

2. **Parser** (`Lapis.Syntax/Parser.cs`):
   - Precedence-climbing (Pratt) parser for expressions implementing the
     table in spec §6.1.
   - Generic-argument disambiguation: when parsing `identifier <`, attempt
     to parse a generic-argument list (`type_or_const_arg` per the grammar);
     on failure, backtrack and treat `<` as the less-than operator. Use a
     bounded-lookahead/backtracking approach (save/restore lexer position) —
     document the heuristic precisely (this is the same class of problem as
     TypeScript's `<T>` vs comparison ambiguity).
   - `.` disambiguation: `.Identifier { ... }` / `.{ ... }` (instantiation),
     `.Identifier(...)` / `.Identifier` (variant construct) vs. ordinary
     postfix `.member` access on an expression — resolved structurally:
     a **leading** `.` at the start of a primary expression is always
     instantiation/variant-construct; `.` following an existing expression
     is member access.
   - Error recovery: on a parse error, record a `Diagnostic`, then
     synchronize to the next statement boundary (`;` or `}` at the current
     nesting level) and continue parsing — so `lapis check` can report
     multiple errors per file.

3. **Pretty-printer / AST dumper** (debug tool): a `--dump-ast` hidden CLI
   flag (wired into Phase 1's CLI) that prints the AST as indented
   S-expressions or JSON — invaluable for debugging this and later phases.

4. **Tests** (`Lapis.Tests/Syntax/ParserTests.cs`):
   - One test per grammar production: `def`/`var`/`func` decls, generic
     params (including const generics — `Vector<Dec, 3>`, `WithName<"id">`),
     `type`/`enum` literals, all statement forms (`if/else`, `loop`/`break`/
     `continue`, `for..in`, `match` with all pattern forms and guards),
     instantiation (`.Person{...}`, `.{...}`), variant construction
     (`.Some(x)`, `Option.None`), `?` operator, ranges (`0..10`, `0..=10`).
   - Full-program test: parse spec §16's worked example end-to-end, assert
     no diagnostics and a structurally-correct AST.
   - Error-recovery tests: a file with 2-3 syntax errors in different
     declarations produces 2-3 diagnostics (not 1, not a crash).

## Design notes

- Keep AST nodes as immutable C# records where practical — simplifies later
  phases that build typed/decorated copies (e.g. attaching resolved types).
- Resist adding semantic checks here (e.g. "purity", "exhaustiveness") —
  Phase 3 is syntax only. The only "semantic-ish" parse-time decision is
  generic-vs-comparison disambiguation, which is unavoidable at this stage.

## Acceptance criteria

- All tests pass.
- Every `.ls` file under `/tests/conformance` (grow this set in this phase
  to cover each grammar construct at least once) parses with zero
  diagnostics.
- `lapis check` (still semantically a no-op after this phase, but now backed
  by real parsing) reports parse errors with correct file/line/column for
  intentionally-broken test fixtures.

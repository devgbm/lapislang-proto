# Lapis.Semantics

Symbol resolution, the type checker, and the compile-time evaluation (CTFE)
engine.

- **Phase 4** ([plans/04-semantic-analysis-types.md](../../plans/04-semantic-analysis-types.md)):
  symbol tables, scopes, and the type checker for primitives, `type`/`enum`
  declarations, functions, methods, and control flow (spec §3-§8).
- **Phase 5** ([plans/05-const-folding-ctfe.md](../../plans/05-const-folding-ctfe.md)):
  purity checking, `def` folding, and call-site constant folding (spec §3,
  §11).

Also currently hosts `LapisCompiler`, the pipeline facade called by
`Lapis.Cli` — see [`LapisCompiler.cs`](LapisCompiler.cs).

Depends on `Lapis.Syntax` and `Lapis.Diagnostics`.

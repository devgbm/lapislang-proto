# Lapis.CodeGen

LLVM IR generation and the JIT/AOT execution pipelines.

- **Phase 7** ([plans/07-llvm-codegen-core.md](../../plans/07-llvm-codegen-core.md)):
  primitives, arithmetic, control flow, functions, and `lapis run` via the
  LLVM ORC JIT.
- **Phase 8** ([plans/08-types-enums-match-codegen.md](../../plans/08-types-enums-match-codegen.md)):
  `type`/`enum` layouts, methods, `match`, `Result`/`Option`, `?`.
- **Phase 9** ([plans/09-memory-model-arena.md](../../plans/09-memory-model-arena.md)):
  arena allocator runtime and heap layouts for `Str`/`List`/`Map`.
- **Phase 12** ([plans/12-cli-jit-aot-diagnostics.md](../../plans/12-cli-jit-aot-diagnostics.md)):
  `lapis build` (AOT compilation + linking) and `--emit-llvm`.

Depends on `Lapis.Generics`, `Lapis.Semantics`, `Lapis.Syntax`, and
`Lapis.Diagnostics`. Will add an LLVM .NET binding package (e.g.
`Ubiquity.NET.Llvm`) starting in Phase 7.

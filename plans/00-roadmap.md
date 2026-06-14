# Lapis Implementation Roadmap

This roadmap breaks the implementation of the Lapis toolchain (spec:
`/spec/LANGSPEC.md`) into sequential phases. Each phase has its own plan
document (`01-...` through `12-...`) with goals, deliverables, design notes,
and acceptance criteria. Phases are designed to be completed roughly in
order — later phases assume earlier ones are done — but each produces a
runnable, testable artifact (no "big bang" integration at the end).

## Tech stack

- **Language**: C# (.NET 8+).
- **LLVM bindings**: `LLVMSharp` / `Ubiquity.NET.Llvm` for IR construction,
  the ORC JIT for `lapis run`, and the LLVM static compiler pipeline for
  `lapis build`.
- **CLI**: `System.CommandLine` for argument parsing.
- **Testing**: xUnit for the toolchain itself; a growing corpus of `.ls`
  example/conformance programs under `/tests/conformance`.

## Solution layout (established in Phase 1)

```
/src
  Lapis.Cli/            # `lapis` executable entry point
  Lapis.Syntax/          # lexer, parser, AST (Phases 2-3)
  Lapis.Semantics/        # symbol resolution, type checker, CTFE engine (Phases 4-5)
  Lapis.Generics/         # monomorphization (Phase 6)
  Lapis.CodeGen/          # LLVM IR generation (Phases 7-9)
  Lapis.Modules/          # module graph / multi-file builds (Phase 10)
  Lapis.StdLib/           # std .ls sources + intrinsics (Phase 11)
/tests
  Lapis.Tests/             # unit tests per phase
  conformance/             # *.ls programs with expected output
/spec
  LANGSPEC.md
/plans
  00-roadmap.md ... 12-*.md
```

## Phase sequence

| # | Plan | Goal |
|---|------|------|
| 1 | [01-project-scaffolding-cli.md](01-project-scaffolding-cli.md) | Solution skeleton, `lapis` CLI shell, diagnostics infrastructure |
| 2 | [02-lexer.md](02-lexer.md) | Tokenizer for full lexical grammar (§2) |
| 3 | [03-parser-ast.md](03-parser-ast.md) | Recursive-descent parser producing a typed AST for the full grammar (§13) |
| 4 | [04-semantic-analysis-types.md](04-semantic-analysis-types.md) | Symbol tables, scopes, type checker for primitives/types/enums/functions |
| 5 | [05-const-folding-ctfe.md](05-const-folding-ctfe.md) | `def` evaluation, purity checking, CTFE interpreter, call-site folding |
| 6 | [06-generics-monomorphization.md](06-generics-monomorphization.md) | Generic & const-generic types/functions, monomorphization |
| 7 | [07-llvm-codegen-core.md](07-llvm-codegen-core.md) | LLVM IR for primitives, arithmetic, control flow (`if`/`loop`/`for`), functions; `lapis run` via JIT |
| 8 | [08-types-enums-match-codegen.md](08-types-enums-match-codegen.md) | Codegen for `type`/`enum` layouts, methods, `match`, `Result`/`Option`, `?` operator |
| 9 | [09-memory-model-arena.md](09-memory-model-arena.md) | Arena allocator runtime, `Str`/`List`/`Map` heap layout, return-value copy semantics |
| 10 | [10-modules-multifile.md](10-modules-multifile.md) | Module resolution, `import`/`pub`, multi-file compilation & linking |
| 11 | [11-stdlib.md](11-stdlib.md) | `std` library: `Option`, `Result`, `List`, `Map`, `Str` methods, I/O intrinsics |
| 12 | [12-cli-jit-aot-diagnostics.md](12-cli-jit-aot-diagnostics.md) | `lapis build` (AOT), polished diagnostics, `--emit-llvm`, `lapis fmt`/`check`/`test` |

## Cross-cutting principles

- **Every phase ships tests.** Unit tests for the phase's component, plus
  new `.ls` files under `/tests/conformance` exercising the newly-supported
  syntax/semantics (even if codegen isn't ready yet — early phases can run
  conformance files through `lapis check` only).
- **Diagnostics first.** From Phase 1 onward, errors carry file/line/column
  and a human-readable message; later phases extend the diagnostic types
  rather than introducing new error-reporting mechanisms.
- **No phase blocks on LLVM until Phase 7.** Phases 1-6 operate purely on
  the AST/typed-AST and can be fully tested without LLVM installed, keeping
  early iteration fast.
- **Spec is the source of truth.** If implementation reveals a spec
  ambiguity or gap, update `/spec/LANGSPEC.md` in the same change and note
  the decision in the relevant plan's "Open questions resolved" section.

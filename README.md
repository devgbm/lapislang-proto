# Lapis ("Typewise")

Lapis is a statically-typed, TypeScript-flavored language with first-class
functions/types/enums, generics (including const generics), powerful
compile-time constant folding via `def`, and a value-semantics + arena-based
memory model. The reference toolchain is the `lapis` CLI, built in C# on
LLVM.

- **Language spec**: [`spec/LANGSPEC.md`](spec/LANGSPEC.md)
- **Implementation roadmap**: [`plans/00-roadmap.md`](plans/00-roadmap.md)

## Status

**Phase 1 complete** (project scaffolding & CLI skeleton). See `/plans` for
the sequence of implementation phases (01 through 12). The lexer (Phase 2)
is next.

## Building & running

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```sh
dotnet build              # build the whole solution
dotnet test               # run unit tests
dotnet run --project src/Lapis.Cli -- --help
```

## Solution layout

```
/src
  Lapis.Cli/         # `lapis` CLI executable
  Lapis.Diagnostics/  # SourceFile, Diagnostic, DiagnosticBag, rendering
  Lapis.Syntax/        # lexer, parser, AST (Phases 2-3)
  Lapis.Semantics/      # binder, type checker, CTFE engine (Phases 4-5)
  Lapis.Generics/        # monomorphization (Phase 6)
  Lapis.CodeGen/          # LLVM codegen, JIT/AOT (Phases 7-9, 12)
  Lapis.Modules/          # module graph / multi-file builds (Phase 10)
  Lapis.StdLib/           # std library sources + intrinsics (Phase 11)
/tests
  Lapis.Tests/             # unit tests
  conformance/             # *.ls example/conformance programs
```

The `lapis` CLI currently supports `run`, `build`, `check`, `fmt`, `test`,
and `emit-llvm` as command stubs — each loads its input file(s) and reports
"not yet implemented" until the corresponding phase lands.

## Quick example

```lapis
def Person = type { name: Str; age: Int };

def greet = func(Person p) Str {
    return "Hello, ${p.name}!";
};

func main() Int {
    var p = .Person { name: "Ada", age: 30 };
    println(greet(p));
    return 0;
}
```

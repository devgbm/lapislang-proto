# Phase 7 — LLVM Codegen Core & `lapis run` (JIT)

## Goal

Generate LLVM IR for the core of the language — primitives, arithmetic,
operators, `if`/`loop`/`for`/`break`/`continue`/`return`, function
declarations/calls (monomorphized, non-generic by this point per Phase 6) —
and wire up `lapis run` to JIT-execute the result via LLVM's ORC JIT.
`type`/`enum`/`match`/methods are deferred to Phase 8; heap types
(`Str`/`List`/`Map`) to Phase 9.

## Deliverables

1. **LLVM bindings setup** (`Lapis.CodeGen/`):
   - Add `LLVMSharp`/`Ubiquity.NET.Llvm` package reference. Document the
     required native LLVM library version and how contributors install it
     (e.g. `apt install llvm-18-dev` on Linux, version pinned to match the
     chosen binding package).
   - `LlvmContext` wrapper: owns the LLVM `Context`, `Module`, `Builder`.

2. **Type lowering** (`Lapis.CodeGen/TypeLowering.cs`):
   - `Int` → `i64` (document this as the v0.1 concrete width choice for
     spec's "arbitrary range `Int`"; revisit if/when fixed-width types are
     added per spec §15 — note the discrepancy with CTFE's `BigInteger` and
     add an overflow diagnostic `LAP0401 IntegerOverflow` when a folded
     constant doesn't fit in `i64`).
   - `Dec` → `double`.
   - `Bool` → `i1` (stored as `i8`/byte in aggregates for alignment —
     standard practice).
   - `Void` → LLVM `void`.
   - `func(...)`  types → LLVM function types / function pointers.
   - `[T; N]` → LLVM array type `[N x T]`.
   - `type`/`enum`/`Str`/`List`/`Map` → deferred to Phase 8/9 (placeholder
     opaque struct types so Phase 7 can at least *parse and typecheck*
     programs that mention them, even if it can't generate code for
     constructing/using them yet — Phase 7's example programs avoid these).

3. **Expression/statement codegen** (`Lapis.CodeGen/CodeGenerator.cs`):
   - Literals → LLVM constants.
   - Binary/unary operators → corresponding `i64`/`double`/`i1` LLVM
     instructions (`add`, `fadd`, `icmp`, `fcmp`, `and`, `or`, `xor` for
     `!`/`&&`/`||` with short-circuit evaluation via basic-block branching,
     not bitwise — implement `&&`/`||` with proper short-circuit control
     flow).
   - `var`/`def` locals → `alloca` + `load`/`store` (mem2reg-friendly;
     rely on LLVM's `-O` passes for SSA promotion rather than hand-rolling
     SSA, simplifying codegen significantly).
   - Assignment / compound assignment → `store` (compound: `load`, op,
     `store`).
   - `if`/`else` → basic blocks + conditional branch + merge block.
   - `loop`/`break`/`continue` → basic blocks with a loop-header/body/exit
     structure; maintain a codegen-time stack of `(continueTarget,
     breakTarget)` for nested loops.
   - `for x in a..b { }` / `for x in a..=b { }` → desugar to a counted
     `loop` at codegen time (per spec §7.4, this is sugar).
   - Function declarations → LLVM function definitions with mangled names
     (per Phase 6's mangling scheme for monomorphized generics; non-generic
     functions use their plain qualified name, e.g. module-path-prefixed —
     coordinate the final naming scheme with Phase 10's module system, but
     for this phase single-file programs can use the bare function name).
   - Function calls → LLVM `call` instructions.
   - `return` → `ret` (with `Void` → `ret void`).
   - **Folded constants from Phase 5**: `ConstValue`-backed AST nodes
     (results of `def`/call-site folding) codegen directly to LLVM constant
     values — no runtime computation, verifying the constant-folding promise
     end-to-end.

4. **Entry point & JIT** (`Lapis.CodeGen/JitRunner.cs`):
   - Locate `func main() Int { ... }` (or `Void` — treat as exit code 0).
   - Build an LLVM `ExecutionEngine`/ORC JIT, materialize the module,
     execute `main`, capture its return value as the process exit code.
   - Wire `lapis run <file>` (Phase 1 stub) to: lex → parse → bind/typecheck
     (Phase 4) → CTFE fold (Phase 5) → monomorphize (Phase 6, no-op for
     non-generic programs) → codegen (this phase) → JIT execute.

5. **`--emit-llvm`**: dump the generated `Module`'s textual IR
   (`Module.ToString()` / `PrintModuleToString`) to stdout or a `.ll` file.

6. **Tests** (`Lapis.Tests/CodeGen/`):
   - Golden IR tests for small snippets (arithmetic, `if`, `loop`).
   - **End-to-end execution tests**: compile+JIT-run small `.ls` programs
     (under `/tests/conformance`) and assert on `main`'s return value /
     stdout (stdout requires at least a minimal `println` intrinsic — if
     Phase 11's stdlib isn't ready, add a temporary compiler-intrinsic
     `println(Int)` / `print_i64` for integration testing in this phase,
     to be superseded by the real `std` in Phase 11).
   - Programs: factorial via `loop`, fibonacci via recursion, `for i in
     0..10` summation, short-circuit `&&`/`||` semantics test.

## Design notes

- This phase intentionally avoids `type`/`enum`/heap types so it can land a
  working `lapis run` quickly and validate the whole pipeline
  (lex→parse→check→fold→codegen→JIT) end-to-end on arithmetic-only programs.
  Phases 8/9 extend the *same* `CodeGenerator` rather than replacing it.
- Keep a clear seam between "lowering a typed-AST function body" and "module
  setup" so Phase 8 can add type/enum lowering and Phase 9 can add the arena
  runtime without restructuring this phase's code.

## Acceptance criteria

- `lapis run tests/conformance/fib.ls` prints the correct fibonacci number /
  returns the correct exit code.
- `lapis --emit-llvm tests/conformance/fib.ls` prints valid LLVM IR
  (verified with `llvm-as`/`opt -verify` in a test or CI step).
- All golden + execution tests pass.

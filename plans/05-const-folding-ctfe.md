# Phase 5 — Constant Folding & CTFE Engine

## Goal

Implement the compile-time constant evaluator described in spec §3 and §11:
`def` initializer evaluation, purity checking for `def`-bound `func`s, and
call-site folding when all arguments are constants.

## Deliverables

1. **Purity checker** (`Lapis.Semantics/Ctfe/PurityChecker.cs`):
   - Walks the body of a `def`-bound `FuncLitExpr`.
   - Allowed: references to its own params/locals, references to other
     `def`-bound symbols (recursively required to be pure/constant
     themselves — cycle detection required, cyclic `def`s are an error:
     `LAP0201 CyclicDefinition`), arithmetic/control-flow/`type`/`enum`
     construction, calls to other pure `def func`s.
   - Disallowed: references to `var`-bound symbols from an enclosing scope
     (closures over mutable state), calls to non-`def` (effectful)
     functions, calls to I/O intrinsics (`println`, `print`, future
     allocation/FFI intrinsics) — error `LAP0202 ImpureDefFunction` with a
     message pointing at the offending reference.
   - Result is memoized per function symbol (purity is a property of the
     declaration, computed once).

2. **CTFE interpreter** (`Lapis.Semantics/Ctfe/ConstEvaluator.cs`):
   - A tree-walking evaluator over the **typed** AST (post Phase 4) operating
     on a `ConstValue` value model: `ConstInt(BigInteger)`, `ConstDec(double)`,
     `ConstStr(string)`, `ConstBool(bool)`, `ConstStruct(TypeSymbol, Dictionary<string,ConstValue>)`,
     `ConstEnumVariant(EnumSymbol, VariantSymbol, ConstValue[] Payload)`,
     `ConstFunc(FuncSymbol)` (for passing pure functions as values),
     `ConstArray(ConstValue[])`.
   - Supports: all binary/unary operators on `ConstInt`/`ConstDec`/`ConstBool`/
     `ConstStr` (per §6.2, no implicit Int/Dec mixing — same rule applies at
     CTFE time); `if`/`else`; `loop`/`break`/`continue`; `for..in` over
     constant ranges; `match` with full pattern matching against
     `ConstEnumVariant`/literals; field access on `ConstStruct`; calls to
     other pure `def func`s (recursive evaluation with a fresh local
     environment per call).
   - **Step budget**: a global counter incremented on every evaluated
     statement/expression node; exceeding `lapis.toml`'s configured budget
     (default 1,000,000, per spec §11) raises `LAP0203
     ConstEvalStepLimitExceeded` with the call-stack of `def`s being folded
     for context.
   - `BigInteger` for `Int` to honor "arbitrary range" per spec §2.5 during
     CTFE (even though the LLVM backend in Phase 7 will pick a concrete
     width — flag overflow against the chosen width as a later diagnostic in
     Phase 7/8, noted here as a forward reference).

3. **`def` resolution pass** (`Lapis.Semantics/Ctfe/DefFolder.cs`):
   - For every `def` declaration (in dependency order — topologically sort
     `def`s by reference graph, erroring on cycles per `LAP0201`):
     - If the initializer is a `type`/`enum`/`func` literal: record the
       declaration symbol's value as that literal (types/enums/functions are
       "constants" by identity, not further folded).
     - Otherwise: run `ConstEvaluator` on the initializer; store the
       resulting `ConstValue` on the `DefSymbol`. If evaluation fails for a
       reason other than the step budget (e.g. it references something
       non-constant), raise `LAP0204 DefNotConstant`.

4. **Call-site folding** (`Lapis.Semantics/Ctfe/CallSiteFolder.cs`):
   - A pass over the typed AST: for every `CallExpr` where the callee
     resolves to a pure `def func` (per the purity checker) and every
     argument expression is itself a constant expression (either a literal,
     or resolves to a folded `ConstValue` via `DefFolder`/recursively via
     this same pass), evaluate the call with `ConstEvaluator` and replace the
     `CallExpr` node with a literal/`ConstValue`-backed AST node carrying the
     result.
   - Order of operations: this pass must run after `DefFolder` (so `def`
     constants referenced as arguments are available) but its results may in
     turn feed later `DefFolder` evaluations for `def`s whose initializer is
     itself such a call — i.e. `DefFolder` and `CallSiteFolder` are mutually
     recursive / should be unified into a single fixed-point pass over the
     `def` dependency graph. Document the final algorithm precisely (likely:
     a single worklist algorithm evaluating `def`s in topological order,
     where evaluating a `def`'s initializer via `ConstEvaluator` naturally
     performs call-site folding as part of evaluating `CallExpr` nodes within
     it — meaning `CallSiteFolder` for *non-def* call sites, e.g. inside
     `main`, is the only separately-needed pass).

5. **Const-generic argument evaluation**: const-generic arguments (spec
   §4.4) are const-expressions; reuse `ConstEvaluator` to evaluate them to
   `ConstValue`s during type checking (Phase 4's `NamedType` resolution can
   call into this even before Phase 6's monomorphization — Phase 6 will key
   monomorphized instantiations by these evaluated `ConstValue`s).

6. **Tests** (`Lapis.Tests/Semantics/Ctfe/`):
   - `def a = 1 + 2 * 3;` folds to `ConstInt(7)`.
   - `def square = func(Int x) Int { return x*x; }; def Nine = square(3);`
     folds `Nine` to `9`.
   - Recursive pure function (e.g. factorial) folds correctly for small `n`
     and hits `LAP0203` for a deliberately huge `n` with a tiny configured
     budget (test sets a small budget via test-only config).
   - Purity violations: `def f = func() Int { println("x"); return 1; };` →
     `LAP0202`. `def f = func() Int { return outerVar; };` (where `outerVar`
     is a `var`) → `LAP0202`.
   - Cyclic `def`s (`def a = b; def b = a;`) → `LAP0201`.
   - `type`/`enum`/`func` constants are *not* evaluated to `ConstValue` (they
     remain as declarations) but ARE usable as const-generic-bearing names.
   - Const-generic evaluation: `Vector<Dec, 1+2>` evaluates `N=3`.

## Acceptance criteria

- All tests pass.
- `lapis check` reports folded `def` values when run with a `--dump-consts`
  debug flag (useful for verifying folding end-to-end before codegen
  exists).
- The spec §3.1/§3.4 examples (`MaxUsers`, `TwentyFive`, `Nine`) all fold to
  the documented values, verified by test.

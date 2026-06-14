# Phase 6 — Generics & Monomorphization

## Goal

Implement generic and const-generic `type`/`enum`/`func` declarations (spec
§4.4), including instantiation resolution and monomorphization into concrete
declarations ready for codegen.

## Deliverables

1. **Generic declaration model** (`Lapis.Generics/`):
   - Extend `TypeSymbol`/`EnumSymbol`/`FuncSymbol` with `GenericParam[]`
     (from Phase 3's AST), each tagged as a **type parameter** or
     **const parameter** (with its `LapisType` kind, e.g. `Int`/`Str`).
   - Generic declarations are *not* directly codegen-able — they are
     templates. Only **instantiations** (concrete substitutions for every
     generic param) are monomorphized.

2. **Instantiation key**: `GenericArgs = (LapisType | ConstValue)[]`
   (using Phase 5's `ConstValue` for const args). Two instantiations with
   structurally-equal `GenericArgs` map to the same monomorphized
   declaration (deduplication via a dictionary keyed by
   `(DeclSymbol, GenericArgs)` with structural equality/hashing on
   `ConstValue` and `LapisType`).

3. **Resolution** (`Lapis.Generics/GenericResolver.cs`):
   - During type checking (Phase 4 hookup), whenever a `NamedTypeExpr` or
     `CallExpr`/instantiation references a generic `TypeSymbol`/`EnumSymbol`/
     `FuncSymbol` with explicit `<...>` arguments:
     - Type arguments are resolved via Phase 4's type resolution.
     - Const arguments are evaluated via Phase 5's `ConstEvaluator` and must
       produce a `ConstValue` of the kind declared by the corresponding
       `GenericParam`'s const-kind (e.g. `N: Int` requires `ConstInt`).
     - Arity/kind mismatches: `LAP0301 GenericArityMismatch`,
       `LAP0302 GenericKindMismatch` (type arg where const expected or
       vice versa).
   - **Generic function type inference** (no explicit `<...>` at call site):
     for `def identity = func<T>(T x) T {...}; identity(5)`, infer `T = Int`
     from the argument type. Implement simple unification: walk parameter
     types against argument types, solving for generic type params; const
     generic params used only in param types can similarly be inferred from
     array-typed arguments (`[T; N]`) by matching the argument's concrete
     array size. Unsolvable/ambiguous inference → `LAP0303
     CannotInferGenericArgs` (require explicit `<...>`).

4. **Monomorphization** (`Lapis.Generics/Monomorphizer.cs`):
   - For each distinct `(DeclSymbol, GenericArgs)` instantiation reached from
     `main` (or any `pub` export, for library compilation), produce a
     monomorphized clone of the declaration's AST/typed-AST with all generic
     params substituted:
     - Type params → the resolved `LapisType` everywhere they appear in field
       types, param types, return types, nested generic args.
     - Const params → the resolved `ConstValue` everywhere they appear in
       array sizes (`[T; N]`), and as literal values if referenced inside the
       body (e.g. `N` used in an expression — substitute with the literal
       constant; this also feeds Phase 5's CTFE for any `def`s inside generic
       types... though `def`s are not generic-scoped in v0.1 per spec, only
       `type`/`enum`/`func` are — confirm during implementation that nested
       `def`s inside a generic `type`'s body are out of scope for v0.1, or
       explicitly disallow with a clear diagnostic if the parser/checker
       would otherwise accept them).
   - Reachability: a worklist starting from `main` and all `pub` symbols
     (Phase 10 will refine "reachable from entry/exports" once multi-file is
     in place; for this phase, single-compilation-unit reachability from
     `main` is sufficient).
   - Naming: monomorphized symbols get mangled names for codegen, e.g.
     `Vector<Dec,3>` → `Vector$Dec$3`, `identity<Int>` → `identity$Int`.
     Define the exact mangling scheme here (must be stable, collision-free,
     and round-trippable for debugging — used by Phase 7+ codegen and
     `--emit-llvm` output).

5. **Tests** (`Lapis.Tests/Generics/`):
   - `Box<T> = type<T>{value:T}` instantiated as `Box<Int>` and `Box<Str>`
     produce two distinct monomorphized types with correctly-substituted
     field types.
   - `Vector<T, N: Int> = type<T,N:Int>{data:[T;N]}` → `Vector<Dec,3>` has
     `data: [Dec; 3]`.
   - `WithName<Label: Str>` → `WithName<"id">` resolves `Label = ConstStr("id")`.
   - Generic function inference: `identity(5)` infers `T=Int` without
     explicit args; `identity<Str>("x")` explicit args also work.
   - Deduplication: two call sites instantiating `Box<Int>` produce the same
     monomorphized symbol (reference-equal).
   - Error cases: wrong arity, type arg where const expected, uninferable
     generic args.

## Open questions to resolve during this phase

- Confirm whether generic `type`/`enum` declarations may contain methods
  (`def Box.unwrap = func<T>(self) T {...}` where `Box` is `type<T>`) — yes,
  per spec this should work (methods are just `def`s namespaced under the
  type name; the type's generic params are in scope for its methods). Ensure
  monomorphization clones methods together with the type and substitutes
  consistently.
- Recursive generic types (e.g. a generic linked-list `Node<T> = type<T>{value:T; next: Box<Node<T>>}`)
  — ensure the monomorphization worklist handles self-referential
  instantiations without infinite recursion (it naturally terminates because
  `(DeclSymbol, GenericArgs)` dedup catches the repeat instantiation; just
  verify the worklist algorithm enqueues-before-clones rather than
  clones-then-recurses-eagerly).

## Acceptance criteria

- All tests pass.
- The spec §4.4 examples (`Vector<Dec,3>`, `WithName<"identifier">`)
  monomorphize correctly, verified by test.
- `lapis check --dump-ast` (extended) can show monomorphized declarations
  for a small program using `Box<Int>`/`Box<Str>`.

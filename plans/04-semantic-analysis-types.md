# Phase 4 — Semantic Analysis & Type System

## Goal

Build symbol tables, scope resolution, and a type checker covering
primitives, `type`/`enum` declarations, functions, methods, and all
statement/expression forms from spec §3-§8 (excluding generics/const-generics,
which are deferred to Phase 6, and excluding CTFE/purity, deferred to Phase 5).
Generic *declarations* are recognized and stored but not yet instantiated.

## Deliverables

1. **Type representation** (`Lapis.Semantics/Types/`):
   - `LapisType` hierarchy: `IntType`, `DecType`, `StrType`, `BoolType`,
     `VoidType`, `FuncType(Params, Return)`, `ArrayType(Element, SizeConst)`,
     `RefType(Inner)`, `NamedType` (resolves to a `TypeDecl`/`EnumDecl`
     symbol, possibly with pending generic args — stored but unresolved
     until Phase 6), `UnresolvedType` (placeholder during checking),
     `ErrorType` (sentinel after a diagnostic).
   - Structural equality for value types; nominal identity for `type`/`enum`
     declarations (by declaration symbol, not by structure).

2. **Symbol tables & scopes** (`Lapis.Semantics/Binding/`):
   - `Scope { Scope? Parent; Dictionary<string, Symbol> }`
   - `Symbol` kinds: `DefSymbol`, `VarSymbol`, `FuncSymbol`, `TypeSymbol`,
     `EnumSymbol`, `ParamSymbol`, `FieldSymbol`, `VariantSymbol`,
     `MethodSymbol` (associated via `TypeName.memberName` declarations —
     resolved into the owning `TypeSymbol`'s member table).
   - Two-pass binding: pass 1 registers all top-level
     `def`/`var`/`func`/`type`/`enum` names (so forward references between
     top-level declarations within a module work); pass 2 resolves bodies,
     types, and expressions.

3. **Type checker** (`Lapis.Semantics/TypeChecker.cs`):
   - Declarations: checks `var` initializer type matches/coerces to declared
     type (no implicit numeric coercion per §6.2 — `Int`/`Dec` mixing is an
     error without explicit `toInt`/`toDec`, which are stdlib functions
     stubbed as built-in intrinsics for now since Phase 11 hasn't run yet).
   - `type`/`enum` literal declarations: field/variant type-checking,
     duplicate-name detection.
   - Instantiation expressions (`.Type{...}` / `.{...}`): all fields present,
     no extra fields, field types match; context-type inference for the
     `.{...}` short form (infer target type from enclosing `var` annotation,
     function parameter type, or return type — implement a small
     "expected type" propagation pass through expression checking).
   - Variant construction (`.Variant(...)` / `Enum.Variant(...)`): arity and
     payload type checks; context-type inference analogous to instantiation.
   - Methods: `TypeName.memberName` declarations bind into the type's member
     table; `self`/`&self` receiver typing; static vs. instance call
     resolution (`Type.staticMember(...)` vs `value.instanceMember(...)`).
   - Statements: `if` condition must be `Bool`; `loop`/`for..in`
     break/continue validity (error if outside a loop); `for..in` over
     `Range` (built-in for `0..10` / `0..=10` — full `Iterable<T>` interface
     deferred to Phase 11, but ranges work now as a special-cased iterable).
   - `match`: pattern type-checking against the subject's type; **exhaustiveness
     checking** for enum subjects (cover all variants or have a wildcard/
     binding catch-all); literal-pattern exhaustiveness for `Bool` (both
     `true`/`false` required, or `_`).
   - `return`: type matches the enclosing function's declared return type
     (`Void` functions: bare `return;` only).
   - `?` operator (spec §8.1): requires `Result<T,E>`/`Option<T>` stdlib
     enums to exist — Phase 4 can special-case these two enum *shapes* as
     compiler-known even before Phase 11 defines them in `.ls` source (e.g.
     a small bootstrap `std/core.ls` introduced in this phase containing just
     `Option`/`Result` defs, imported implicitly into every module). Checks
     that the enclosing function's return type is a compatible
     `Result`/`Option` and that `E` types match.
   - Operators: arithmetic/comparison/logical operand and result types per
     §6.2; no implicit `Int`<->`Dec` coercion (error with a clear message
     suggesting `toInt`/`toDec`).

4. **Diagnostics**: a comprehensive set of typed error codes (e.g. `LAP0101
   TypeMismatch`, `LAP0102 UnknownIdentifier`, `LAP0103 NonExhaustiveMatch`,
   `LAP0104 DuplicateField`, `LAP0105 ImmutableAssignment` (assigning to a
   `def`-bound value's field), `LAP0106 BreakOutsideLoop`, etc.) — start a
   `/spec/DIAGNOSTICS.md` reference doc listing each code, message template,
   and an example.

5. **Tests** (`Lapis.Tests/Semantics/TypeCheckerTests.cs`):
   - Positive tests: each construct from spec §3-§8 (sans generics) type-checks
     cleanly.
   - Negative tests: one per diagnostic code in `DIAGNOSTICS.md`, asserting
     the exact code is produced.
   - `match` exhaustiveness: missing-variant, wildcard-present,
     binding-catch-all, `Bool` both-arms, `Bool` missing-arm.

## Open questions to resolve during this phase

- Exact shape of the bootstrap `std/core.ls` (just `Option`/`Result`, or also
  `List`/`Map` stubs as opaque `NamedType`s so Phase 4-6 can type-check code
  that mentions them without full codegen)? Recommendation: bootstrap file
  contains `Option`/`Result` only; `List`/`Map`/`Str` methods are introduced
  as **compiler-known intrinsic signatures** (a small built-in symbol table
  entry) until Phase 11 gives them real `.ls` definitions — record the final
  decision here once made.

## Acceptance criteria

- All tests pass, including full diagnostic-code coverage.
- The spec §16 worked example type-checks with zero diagnostics (`lapis
  check examples/geometry+main` — multi-file resolution can be hard-coded as
  "load both files into one compilation" for now; real module resolution is
  Phase 10).
- `lapis check` now performs real type checking and prints diagnostics with
  codes.

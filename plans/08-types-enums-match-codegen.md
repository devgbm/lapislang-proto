# Phase 8 — Types, Enums, Methods, `match`, `Result`/`Option`, `?`

## Goal

Extend codegen (from Phase 7) to handle `type` (struct) layouts, `enum`
(tagged union) layouts, instantiation/construction expressions, field
access/mutation, methods (instance & static), `match` with full pattern
matching and exhaustiveness-verified codegen, and the `?` propagation
operator over `Result`/`Option`.

## Deliverables

1. **Struct (`type`) lowering** (`Lapis.CodeGen/TypeLowering.cs` extended):
   - Each monomorphized `type` declaration → an LLVM named struct type with
     fields in declaration order (no reordering in v0.1 — simplicity over
     packing optimization).
   - Instantiation (`.Person{...}`): build the struct value field-by-field
     (via a sequence of `insertvalue` for SSA-style construction, or
     `alloca` + `getelementptr`/`store` for larger structs — pick based on
     size heuristic, document the cutoff).
   - Field access (`p.name`): `extractvalue` / `getelementptr`+`load`.
   - Field mutation (`p.age = 31` where `p: var`): `getelementptr`+`store`
     into `p`'s `alloca`.

2. **Enum (`enum`) lowering**:
   - Tagged union layout: `{ tag: i32, payload: <union-of-variant-payloads> }`.
     Since LLVM has no native union type, represent the payload as a byte
     array sized to the largest variant's payload (`[N x i8]`) plus
     `bitcast`/pointer-punning to read/write the active variant's fields, OR
     (simpler, recommended for v0.1) represent payload as a struct containing
     **all** variants' fields simultaneously (wastes space but trivial and
     correct) — pick one and document the rationale; recommend starting with
     the "struct of all variants" approach for correctness, with a follow-up
     optimization note for the byte-array union approach.
   - Variant construction (`.Some(x)` / `.None`): set the `tag` field to the
     variant's ordinal and populate the corresponding payload field(s).
   - `match` codegen: switch on the `tag` field (LLVM `switch` instruction)
     to per-arm basic blocks; within each arm, bind pattern variables by
     reading the corresponding payload field(s); literal patterns (`0`,
     `"x"`, `true`) compile to equality checks (chained `icmp`/`br` within
     the arm's block, or nested `switch`/`icmp` as appropriate); guards
     (`if <cond>`) compile to an additional conditional branch within the
     arm before falling through to the arm body vs. the next candidate arm;
     `_`/binding wildcard → `default` case of the `switch`.
   - Exhaustiveness was already verified in Phase 4 — codegen can assume
     every reachable case is handled (the `default`/wildcard block is
     present iff the checker required one).

3. **Methods**:
   - Instance methods (`def MyType.foo = func(self, ...) ... {...}`) lower
     to LLVM functions named e.g. `MyType.foo` (coordinate with Phase 6/10
     mangling) taking the struct (or a pointer, for `&self`) as an explicit
     first parameter.
   - Static methods/constants (`MyType.create`, `MyType.zero`) lower to
     plain functions / global constants.
   - Call resolution from Phase 4 already determined static-vs-instance and
     the target `FuncSymbol`; codegen just emits the call with `self`
     prepended for instance calls.
   - `&self` methods: pass a pointer to the caller's `alloca`'d struct
     (enables in-place mutation per spec §5/§12.4).

4. **`Option`/`Result` & `?` operator**:
   - With the bootstrap `std/core.ls` `Option`/`Result` enum definitions
     (introduced in Phase 4) now monomorphizable (Phase 6) and lowerable
     (this phase's enum support), implement `?` codegen: evaluate the inner
     expression, `switch` on its tag — `Ok`/`Some` arm extracts the payload
     and continues; `Err`/`None` arm constructs the enclosing function's
     `Err(e)`/`None` value and emits an early `ret`.

5. **Tests** (`Lapis.Tests/CodeGen/`):
   - Struct construction/field access/mutation execution tests.
   - Enum construction + `match` over all pattern forms (unit variant,
     payload variant with bindings, literal patterns, guards, wildcard),
     execution-tested with assertions on output.
   - Methods: instance method mutating via `&self`, static
     constructor/factory, associated constant access.
   - `Result`/`Option` + `?`: a small `parseAndDouble`-style function (spec
     §8.1 example, using a tiny hand-rolled digit parser since `parseInt`
     isn't real until Phase 11 — or stub `parseInt` as a compiler intrinsic
     here too) tested for both `Ok`/`Err` paths.
   - The full spec §16 worked example (`geometry.ls` + `main.ls`) compiles
     and runs end-to-end via `lapis run`, producing `distance = 5.0` — this
     is the milestone "first complete program" test, gated behind Phase 10's
     multi-file support OR temporarily concatenated into one file if Phase 10
     hasn't landed yet (note dependency explicitly; consider reordering if
     this blocks progress — see Phase 10 notes).

## Open questions to resolve during this phase

- Final enum payload layout choice ("struct of all variants" vs. byte-array
  union) — record the decision and the follow-up optimization ticket.
- `sqrt` used in spec §16's example is a stdlib/intrinsic math function —
  add a minimal set of math intrinsics (`sqrt`, maybe `abs`, `min`, `max`)
  as compiler-known `Dec -> Dec` functions mapping to LLVM intrinsics
  (`llvm.sqrt.f64`) in this phase or defer the worked-example test until
  Phase 11; recommend adding `sqrt` now since it's a single LLVM intrinsic
  call and unblocks the milestone test.

## Acceptance criteria

- All tests pass.
- `match` exhaustiveness + codegen agree: every enum example from the spec
  compiles and the correct arm executes for each variant.
- Struct field mutation via `var` and via `&self` methods both work and are
  execution-tested.

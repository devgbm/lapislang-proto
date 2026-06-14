# Phase 11 — Standard Library

## Goal

Replace the ad-hoc compiler intrinsics introduced in earlier phases
(`println`, `sqrt`, `parseInt`, bootstrap `Option`/`Result`) with a real
`std` library — a mix of `.ls` source files and a minimal set of documented
compiler intrinsics for true primitives (I/O syscalls, math). Implement
`List<T>`, `Map<K,V>`, `Str` methods, and the `Iterable`/`Range` support
needed for `for..in` over collections (spec §10).

## Deliverables

1. **`std` module layout** (`Lapis.StdLib/std/`):
   - `std/core.ls`: `Option<T>`, `Result<T,E>` (promoted from the Phase 4
     bootstrap file to the real, permanent definitions), plus `assert`.
   - `std/list.ls`: `List<T>` type + methods (`.push`, `.pop`, `.get`,
     `.len`, `.map`, `.filter`, iteration support).
   - `std/map.ls`: `Map<K,V>` + methods (`.get`, `.set`, `.has`, `.remove`,
     `.len`).
   - `std/str.ls`: `Str` methods (`.len`, `.slice`, `.split`, `.trim`,
     `.toUpper`, `.toLower`, `.concat`) — implemented as `def Str.<method> =
     func(self, ...) ... {...}` per spec §5's method syntax, i.e. `Str` is
     treated as a built-in type that can still have methods attached via the
     same `TypeName.member` mechanism (confirm Phase 4's binder allows
     `def Str.foo = ...` for primitive `TypeName`s — likely needs a small
     extension since Phase 4 assumed `TypeName` resolves to a user `type`/
     `enum` declaration; primitives need method tables too).
   - `std/convert.ls`: `toStr<T>(T) Str`, `toInt(Dec) Int`, `toDec(Int) Dec`,
     `parseInt(Str) Result<Int,Str>`, `parseDec(Str) Result<Dec,Str>`.
   - `std/io.ls`: `println(Str) Void`, `print(Str) Void` — thin wrappers over
     compiler intrinsics (these two are the only true intrinsics for I/O;
     everything else in `std` is real Lapis source).
   - `std/math.ls`: `sqrt`, `abs`, `min`, `max`, `floor`, `ceil` — wrappers
     over LLVM math intrinsics where available.

2. **Compiler intrinsics** (`Lapis.CodeGen/Intrinsics.cs`):
   - A small, closed table of `(qualified name) -> (LLVM codegen)` for the
     handful of operations that cannot be expressed in Lapis itself:
     `__intrinsic_print(ptr, len)` (writes to stdout via libc `write` or
     `printf`), `__intrinsic_sqrt_f64`, etc. `std/io.ls` and `std/math.ls`
     call these via a reserved naming convention (e.g. names starting with
     `__intrinsic_` are recognized by codegen and never require an `.ls`
     body). Document the full intrinsic list — keep it minimal.

3. **`Iterable<T>`/`Range` for `for..in`** (spec §7.4):
   - v0.1 doesn't have user-defined interfaces (per spec §15 future work),
     so `for x in <expr> { }` codegen special-cases exactly two shapes:
     `Range` (the `0..10`/`0..=10` expression type, already handled in Phase
     7) and `List<T>` (iterate `0..len`, index via `.get`). `Map<K,V>`
     iteration (if needed) similarly special-cased to yield key-value pairs.
     Document this as a deliberate v0.1 simplification, with "real
     interfaces" as the Phase 15/future-work item that would generalize it.

4. **Implicit prelude**: every module implicitly has `Option`, `Result`,
   `println`, `print`, `assert`, `toStr`, `toInt`, `toDec` in scope without
   `import` (extends Phase 10's "one magic import" to this fixed, documented
   prelude set — list it explicitly in spec §10 and here).

5. **Tests** (`Lapis.Tests/StdLib/` + conformance):
   - Every `std` function/method has at least one execution test.
   - `List<T>` test: build a list via `.push` in a loop, `.map`/`.filter`,
     iterate with `for..in`, verify results.
   - `Map<K,V>` test: set/get/has/remove, including growth past initial
     capacity.
   - `Str` methods test: split/trim/case conversion/concat/interpolation
     round-trips.
   - `parseInt`/`parseDec` success and error (`Result.Err`) paths, including
     `?`-operator usage in a small program.
   - Update the spec §16 worked example's `sqrt` call to use the real
     `std/math.ls` `sqrt` (remove the Phase 8 ad-hoc intrinsic shortcut) and
     re-verify it still produces `distance = 5.0`.

## Open questions to resolve during this phase

- Methods on primitive types (`Str.len` etc.) — confirm the binder/method-
  resolution extension from Phase 4 needed for this; if it turns out to be
  more invasive than expected, the fallback is to make `Str` methods free
  functions (`strLen(s)`, `strSplit(s, sep)`) in `std`, with `.method()`
  syntax sugar added later. Record whichever path is taken.
- `List<T>`/`Map<K,V>` are generic types defined in `.ls` using `[T; N]`-style
  arrays internally for backing storage with *runtime-determined* size —
  but spec §4.4's `[T; N]` requires `N` to be a compile-time const generic.
  `List`/`Map` need a **raw pointer + length/capacity** representation that
  isn't expressible as `[T; N]`. Resolution: introduce a small set of
  additional compiler-recognized primitive operations for raw heap
  pointers/arena allocation (`__intrinsic_alloc(Arena*, size) -> ptr`,
  pointer arithmetic) used *only* inside `std/list.ls`/`std/map.ls`'s
  implementations — user code never sees raw pointers (no `unsafe` exposed
  in v0.1 per spec §15). Document this as "privileged stdlib" — `std` is
  allowed to use a few intrinsics ordinary user code cannot.

## Acceptance criteria

- All tests pass.
- No remaining ad-hoc intrinsics from Phases 4-8 (`bootstrap Option/Result`,
  ad-hoc `println`/`sqrt`/`parseInt`) — everything routes through real
  `std/*.ls` + the documented minimal intrinsic table.
- spec §16 worked example still passes with the real `std`.

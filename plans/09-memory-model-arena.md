# Phase 9 — Memory Model: Arena Runtime, `Str`/`List`/`Map` Heap Layout

## Goal

Implement the value-semantics + scoped-arena memory model from spec §12: a
small runtime support library (compiled to LLVM IR or a tiny C/Rust static
lib linked in) providing arena allocation, and heap layouts/codegen for
`Str`, `List<T>`, `Map<K,V>` with copy-on-return semantics.

## Deliverables

1. **Arena runtime** (`Lapis.CodeGen/Runtime/` — implemented either as
   hand-written LLVM IR emitted by the compiler itself, or as a small
   precompiled runtime object linked into every program; recommend the
   latter for simplicity — a tiny C file `runtime/arena.c` compiled to a
   static lib and linked by `lapis build`/JIT-loaded for `lapis run`):
   - `Arena` struct: a growable bump allocator (linked list of chunks, e.g.
     64KB each, bump pointer within the current chunk, allocate a new chunk
     on overflow).
   - `arena_create()`, `arena_alloc(Arena*, size_t)`, `arena_destroy(Arena*)`.
   - Every generated function that allocates heap data (`Str` concatenation,
     `List.push`, etc.) takes an implicit `Arena*` parameter (its "current
     arena") — codegen threads this through automatically (the function's
     own arena, created on entry, destroyed on exit, per spec §12.2).

2. **Heap value layouts**:
   - `Str` → `{ ptr: i8*, len: i64 }` (length-prefixed, not null-terminated,
     but `\0`-terminate anyway for easy C interop / printing).
   - `List<T>` → `{ ptr: T*, len: i64, cap: i64 }`.
   - `Map<K,V>` → an open-addressing hash table struct (define the exact
     layout — `{ buckets: Entry<K,V>*, len: i64, cap: i64 }` with a simple
     hash function for `Int`/`Str`/`Bool` keys).

3. **Codegen for heap operations**:
   - `Str` literals: allocate in the **current function's arena** at first
     use (or intern as global constants for literals with no interpolation —
     optimization: pure string literals with no `${}` can be emitted as
     LLVM global constant data and referenced directly, avoiding arena
     allocation entirely; document this optimization).
   - `Str` interpolation/concatenation: arena-allocate a new buffer sized to
     the sum of parts, copy.
   - `List<T>.push`: arena-allocate/grow the backing array (bump-realloc:
     allocate new larger block, copy — arenas don't support `free`+`realloc`
     in place, so growth always copies; document the amortized-growth factor,
     e.g. 2x).
   - `Map` operations: allocate table storage from the arena; growth follows
     the same copy-on-grow pattern as `List`.

4. **Copy-on-return** (spec §12.2's core rule):
   - At each `return <expr>;` where `<expr>`'s type contains heap data
     (`Str`/`List`/`Map`/aggregates thereof), codegen emits a **deep copy**
     of that data into the **caller's arena** before returning. Implementation
     approach: the calling convention passes the caller's `Arena*` as a
     hidden parameter to every function; `return` codegen calls a
     `deep_copy_into(Arena* dest, T value) -> T` runtime helper (generated
     per concrete type by the compiler, or a generic byte-copy + pointer-fixup
     helper if layouts are POD-like enough — decide and document).
   - At function entry, create a fresh arena for locals; at every `return`
     (after the deep-copy-out step above), destroy the local arena.
   - `main`'s arena is created at program start and destroyed at exit (or
     simply leaked — process exit reclaims it; document this as
     intentional).

5. **Tests** (`Lapis.Tests/CodeGen/MemoryTests.cs` + conformance programs):
   - `Str` concatenation/interpolation correctness, including returning a
     concatenated string from a helper function (exercises copy-on-return).
   - `List<T>.push` growth correctness (push enough elements to force at
     least 2 reallocations; verify final contents).
   - A function that builds and returns a `List<Str>` — verify the returned
     list's contents are intact after the function's local arena would have
     been destroyed (i.e., the copy-on-return actually happened — test by
     allocating "noise" in the local arena after building the result, before
     returning, to try to detect use-after-free if copy-out were missing/
     buggy... in practice, just rely on correctness of contents + run under
     valgrind/ASan in CI for the runtime C code as a stronger check).
   - `Map<K,V>` get/set/has/remove correctness, including growth.

## Design notes / open questions

- **Runtime language**: a small C (or Rust, or Zig) static library is
  simplest for the arena allocator and is a one-time investment; the C#
  compiler shells out to a system C compiler (or ships a precompiled
  `.a`/`.o` per target triple) to build it, then the LLVM linker step links
  it into JIT/AOT outputs. Document the chosen language and build process
  (this affects `lapis build`'s toolchain requirements — Phase 12 needs a
  working linker regardless for AOT).
- **ASan/Valgrind in CI**: since this phase introduces real heap/runtime
  code, add a CI job that runs the conformance suite under ASan (for the C
  runtime) to catch arena bugs early — call this out as a CI task even if
  full CI setup is out of scope for the plan itself.
- Confirm hidden-`Arena*`-parameter calling convention doesn't conflict with
  Phase 7/8's existing function signatures — likely needs a small refactor
  of Phase 7's `call`/function-declaration codegen to always prepend the
  arena parameter (even for arena-free functions, for calling-convention
  uniformity) — flag this as a possible small retrofit to Phase 7 code.

## Acceptance criteria

- All tests pass, including the ASan conformance run.
- A conformance program that builds a `List<Str>` of names and prints them
  via `for..in` + `println` works end-to-end.
- `lapis build` (even if still otherwise a Phase 12 deliverable) can at least
  produce a linked binary for a Phase 9 test program that includes the
  runtime static library — coordinate a minimal linking smoke-test with
  Phase 12.

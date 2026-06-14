# Phase 12 — `lapis build` (AOT), Diagnostics Polish, `fmt`/`test`

## Goal

Complete the `lapis` CLI per spec §14: ahead-of-time compilation to native
executables, finalize `--emit-llvm`, polish diagnostics output, and implement
`lapis fmt` and a basic `lapis test`.

## Deliverables

1. **`lapis build <file.ls> [-o <out>]`** (`Lapis.CodeGen/AotCompiler.cs`):
   - Reuse the full pipeline from Phase 10/11 (module graph → ... → single
     LLVM module).
   - Run LLVM's codegen passes to produce an object file (`.o`) for the host
     target triple (cross-compilation via `--target <triple>` is a stretch
     goal, not required for v0.1).
   - Link the object file with the Phase 9 arena runtime static library and
     libc using the system linker (`cc`/`clang`/`link.exe` — detect
     available linker; document supported platforms, recommend starting with
     Linux x86_64 as the primary target).
   - Output an executable at `-o <out>` (default: input filename without
     `.ls`, e.g. `script.ls` → `script`).

2. **`--emit-llvm` finalize**: support both unoptimized and `-O1`/`-O2`
   (via LLVM's `PassManager`/new pass manager) output, selectable with
   `--opt-level`. Default `lapis run` to `-O0` for fast JIT startup;
   `lapis build` defaults to `-O2`.

3. **Diagnostics polish**:
   - Multi-diagnostic summary line (`3 errors, 1 warning`).
   - `--color` / `--no-color` / auto-detect TTY.
   - JSON output mode (`--diagnostics-format=json`) for editor/IDE
     integration (future LSP work) — emit an array of
     `{file,line,col,length,severity,code,message}`.
   - Finalize `/spec/DIAGNOSTICS.md` — ensure every `LAPxxxx` code introduced
     across Phases 1-11 is documented with an example.

4. **`lapis check`**: already mostly functional from Phase 4 onward; ensure
   it runs the *complete* front-end (through monomorphization) without
   codegen, so generic-instantiation errors and CTFE errors are reported by
   `check` too, not just `run`/`build`.

5. **`lapis fmt <file|dir>`**:
   - A formatter using the Phase 2/3 lexer/parser's source spans plus the
     style conventions from spec §2.3 (naming is advisory/not auto-renamed;
     focus `fmt` on whitespace, indentation, brace placement, blank-line
     normalization — i.e. a standard "opinionated reprint" formatter, not a
     linter).
   - `--check` mode (exit non-zero if reformatting would change the file —
     useful for CI).
   - Idempotency test: formatting already-formatted output produces no
     changes.

6. **`lapis test <dir>`** (basic):
   - Discover `*_test.ls` files.
   - Convention: each `pub func <name>_test() Void { ... }` (or a fixed
     naming convention — decide and document) using `assert` from `std` is
     run; a failing `assert` (intrinsic panic) is caught at the process
     level (non-zero exit from the JIT execution of that test function) and
     reported as a test failure with file/function name.
   - Summary output: `N passed, M failed`.
   - This is intentionally minimal — a richer test framework (setup/teardown,
     test discovery attributes, parallel execution) is future work.

7. **Documentation**:
   - Root `README.md`: install/build instructions, quick-start (`lapis run
     hello.ls`), links to `/spec/LANGSPEC.md` and `/plans`.
   - `/spec/DIAGNOSTICS.md` finalized (from item 3).

## Tests

- `lapis build` on the spec §16 worked example produces a native executable
  that, when run directly (not via `lapis`), prints `distance = 5.0` and
  exits 0.
- `--emit-llvm --opt-level=2` produces valid, optimized IR (verified with
  `opt -verify`).
- `fmt --check` idempotency across the full `/tests/conformance` corpus.
- `lapis test tests/conformance/std_test.ls` (a new test file using
  `assert`) reports pass/fail correctly for both a passing and a
  deliberately-failing assertion (two separate test runs/fixtures).

## Acceptance criteria — overall v0.1 milestone

This phase closes out v0.1. At the end of Phase 12:

- All spec §14 CLI commands work as documented (modulo explicitly-deferred
  future work in spec §15).
- The full `/tests/conformance` corpus passes under `check`, `run`, and
  `build`.
- `/spec/LANGSPEC.md` has no open "TBD"s left from earlier phases — any
  design decisions made along the way have been folded back into the spec
  document.
- Tag/release `v0.1.0`.

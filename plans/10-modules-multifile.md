# Phase 10 — Modules & Multi-File Builds

## Goal

Implement the module system from spec §9: file-based modules, `import`/`pub`
visibility, module resolution, and a multi-file compilation pipeline
(dependency graph → ordered binding/checking/CTFE/monomorphization/codegen
→ single linked output).

## Deliverables

1. **Module graph** (`Lapis.Modules/`):
   - `ModuleId` = canonicalized absolute file path.
   - `ModuleGraph`: given an entry file, parse it (Phase 3), extract
     `ImportDecl`s, resolve relative paths (`./`, `../`) to `ModuleId`s,
     recursively parse imported modules, building a DAG.
   - **Cycle detection**: a circular import chain is `LAP0501
     CircularImport`, reported with the full cycle path (per spec §9).

2. **Cross-module symbol resolution**:
   - Each module's top-level `def`/`var`/`type`/`enum`/`func` declarations
     are bound into a **module-scoped symbol table** (Phase 4's binder,
     parameterized per module).
   - `pub` declarations are added to the module's **export table**.
   - `import { A, B } from "./x.ls"` brings `A`/`B` from `x.ls`'s export
     table into the importing module's scope as aliases. `import * as ns
     from "./x.ls"` creates a namespace symbol `ns` whose members resolve
     via `x.ls`'s export table (`ns.A`).
   - Importing a non-`pub` name → `LAP0502 ImportOfPrivateSymbol`.
   - Importing a name not exported/found → `LAP0503 UnresolvedImport`.

3. **Ordered compilation pipeline**:
   - Topologically sort the module DAG (leaves first — modules with no
     unresolved imports).
   - Run binding (Phase 4) module-by-module in topological order so that
     when module B imports from module A, A's export table is fully
     populated first.
   - Run CTFE folding (Phase 5) per-module but allow `def` dependency chains
     to cross module boundaries (the `def` dependency graph from Phase 5 is
     now **global**, not per-module — adjust Phase 5's topological sort to
     operate over the full cross-module `def` graph).
   - Monomorphization (Phase 6) worklist seeds from `main` (in the entry
     module) **and** all transitively-reachable `pub` exports if compiling a
     library (not a v0.1 priority, but don't hard-code "entry module only" in
     a way that blocks it).
   - Codegen (Phases 7-9) emits all modules' monomorphized declarations into
     a **single LLVM module** (simplest for v0.1 — true separate compilation
     units with linking is future work); name-mangle with a module-path
     prefix to avoid collisions (e.g. `geometry$Point.distanceTo`).

4. **CLI integration**:
   - `lapis run/build/check <entry.ls>` now builds the full module graph from
     `<entry.ls>` rather than treating it as a single file.
   - Diagnostics from any module in the graph are reported with that
     module's file path.

5. **Retrofit the bootstrap `std/core.ls`** (introduced ad-hoc in Phase 4)
   as a real module, implicitly imported (its `Option`/`Result` exports
   injected into every module's scope without an explicit `import`
   statement — document this as the one "magic" implicit import in v0.1,
   superseded by a cleaner prelude mechanism in Phase 11 if needed).

6. **Tests** (`Lapis.Tests/Modules/`):
   - Two-file program (`geometry.ls` + `main.ls` from spec §16) — this is
     the milestone test deferred from Phase 8; it should now pass via real
     module resolution.
   - `import * as ns` namespace import test.
   - Private-symbol-import error test (`LAP0502`).
   - Circular-import error test (`LAP0501`) with a clear cycle-path message.
   - Cross-module `def` constant-folding: `def` in module A referencing a
     `def` in module B (via import) folds correctly end-to-end.

## Design notes

- Keep the "single LLVM module" simplification explicit and documented —
  it's the right call for v0.1 (simpler linking, whole-program
  optimization is easy) but should be flagged as a scalability limit for
  very large programs (future: per-module object files + a real linker
  step).
- Consider whether this phase should come *before* Phase 8 given that
  Phase 8's milestone test depends on multi-file support. Two options:
  (a) reorder so Modules is Phase 8 and Types/Enums/Match becomes Phase 9
  (renumbering Memory Model to 10), or (b) keep this order but have Phase
  8's milestone test use a single concatenated file as an interim
  workaround, with the *real* two-file version added as a Phase 10
  regression test (as currently written). **Recommendation: keep current
  numbering (option b)** — concatenation is a 5-minute interim measure and
  avoids destabilizing the Phase 7→8 dependency chain on "modules" which
  has its own substantial scope. Revisit if Phase 8 implementation reveals
  this is more painful than expected.

## Acceptance criteria

- All tests pass.
- The spec §16 two-file worked example compiles and runs via `lapis run
  main.ls` with `geometry.ls` resolved as an import, producing
  `distance = 5.0`.
- Circular and private-import errors produce clear, correctly-coded
  diagnostics.

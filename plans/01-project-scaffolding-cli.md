# Phase 1 — Project Scaffolding & CLI Skeleton

## Goal

Stand up the C# solution structure, a `lapis` CLI executable with stub
subcommands, and the shared diagnostics infrastructure that every later
phase will build on.

## Deliverables

1. **Solution & projects** (`/src/Lapis.sln` or single solution at repo
   root):
   - `Lapis.Cli` (executable) — uses `System.CommandLine`.
   - `Lapis.Syntax`, `Lapis.Semantics`, `Lapis.Generics`, `Lapis.CodeGen`,
     `Lapis.Modules`, `Lapis.StdLib` — empty class libraries with placeholder
     `README.md` per project describing its future role (per Phase 0 layout).
   - `Lapis.Tests` (xUnit test project referencing all of the above).

2. **CLI commands (stubs)**:
   - `lapis run <file.ls>` — reads the file, prints "not yet implemented".
   - `lapis build <file.ls> [-o <out>]`
   - `lapis check <file.ls>`
   - `lapis fmt <file|dir>`
   - `lapis test <dir>`
   - `lapis --emit-llvm <file.ls>`
   - `lapis --version` / `--help` — fully working (real version string from
     assembly metadata).

   All non-stub-complete commands should print a clear "not implemented in
   this build" message and exit with a non-zero code, rather than crashing.

3. **Diagnostics model** (`Lapis.Syntax` or a new `Lapis.Diagnostics`
   project):
   - `SourceSpan { string File; int Line; int Column; int Length }`
   - `Diagnostic { Severity (Error/Warning/Info); SourceSpan; string Message; string Code }`
   - `DiagnosticBag` — collects diagnostics, supports "has errors" check.
   - A console-rendering function that prints diagnostics in a
     `file:line:col: error: message` style (rustc/tsc-ish), with a
     source-line excerpt and a `^` caret pointing at the column.

4. **Source file abstraction**: `SourceFile { string Path; string Text; }`
   with line/column lookup utilities (used by the lexer and diagnostics).

5. **Project file detection**: if a `lapis.toml` exists in a parent
   directory of the input file, load it (basic TOML parsing — a small
   hand-rolled parser or a minimal dependency is fine) for the CTFE step
   budget setting (default 1,000,000) referenced in spec §11. Not otherwise
   used until later phases.

## Design notes

- Keep `Lapis.Cli` thin: it parses args, locates source files, and delegates
  to a `LapisCompiler` facade class (to live in `Lapis.Semantics` or a new
  `Lapis.Driver` project) that later phases will flesh out. This avoids
  rewiring the CLI in every subsequent phase.
- Exit codes: `0` success, `1` compilation error (diagnostics emitted), `2`
  CLI usage error.

## Acceptance criteria

- `dotnet build` succeeds from a clean checkout.
- `dotnet run --project src/Lapis.Cli -- --version` prints a version.
- `dotnet run --project src/Lapis.Cli -- check tests/conformance/hello.ls`
  (file can be a trivial placeholder, e.g. `func main() Int { return 0; }`)
  runs without crashing and prints "not yet implemented" (or, if Phase 1
  also stubs a no-op success path, exits 0 — either is acceptable as long as
  it's documented).
- `Lapis.Tests` runs (even if it only contains a single smoke test) via
  `dotnet test`.
- A `.gitignore` appropriate for .NET (`bin/`, `obj/`) is added, and the
  repo is initialized with `git init` + an initial commit (only if the user
  confirms — this repo currently has no `.git`).

## Open questions to resolve during this phase

- Confirm `System.CommandLine` version (stable vs. preview) — pin a working
  version in `Directory.Packages.props` / central package management.
- Decide minimum .NET version (.NET 8 LTS recommended) and record it in a
  root `README.md`.

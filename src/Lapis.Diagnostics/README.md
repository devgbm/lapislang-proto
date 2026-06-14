# Lapis.Diagnostics

Shared diagnostics infrastructure used by every other project:
`SourceSpan`, `SourceFile` (source text + line/column lookups), `Diagnostic`,
`DiagnosticBag`, and `DiagnosticRenderer` (compiler-style console output).

Introduced in **Phase 1** ([plans/01-project-scaffolding-cli.md](../../plans/01-project-scaffolding-cli.md)).
Has no dependencies on other Lapis projects.

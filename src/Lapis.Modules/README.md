# Lapis.Modules

Module graph construction and multi-file compilation ordering.

- **Phase 10** ([plans/10-modules-multifile.md](../../plans/10-modules-multifile.md)):
  resolves `import`/`pub` (spec §9), builds the module dependency graph,
  detects circular imports, and orders binding/CTFE/codegen across files.

Depends on `Lapis.Semantics`, `Lapis.Syntax`, and `Lapis.Diagnostics`.

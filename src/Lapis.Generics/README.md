# Lapis.Generics

Generic and const-generic resolution and monomorphization.

- **Phase 6** ([plans/06-generics-monomorphization.md](../../plans/06-generics-monomorphization.md)):
  resolves `<...>` type/const-generic arguments (spec §4.4), infers generic
  function type arguments, and produces monomorphized, codegen-ready
  declarations.

Depends on `Lapis.Semantics`, `Lapis.Syntax`, and `Lapis.Diagnostics`.

# Lapis.StdLib

The `std` library: `.ls` source files for `Option`, `Result`, `List`, `Map`,
`Str` methods, conversions, and I/O/math wrappers, plus the small set of
compiler intrinsics they're built on.

- **Phase 11** ([plans/11-stdlib.md](../../plans/11-stdlib.md)): implements
  `std/core.ls`, `std/list.ls`, `std/map.ls`, `std/str.ls`,
  `std/convert.ls`, `std/io.ls`, `std/math.ls`, the implicit prelude, and the
  intrinsic table (spec §10).

A minimal `Option`/`Result` bootstrap is introduced ad-hoc in Phase 4 and
promoted to the real implementation here.

Depends on `Lapis.Syntax` (to embed/parse `.ls` sources as resources).

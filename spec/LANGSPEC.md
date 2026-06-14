# The Lapis Language Specification (v0.1 — "Typewise")

Lapis is a statically-typed, TypeScript-flavored systems language with first-class
functions, types, and enums, powerful compile-time constant folding (`def`), and
generics with const-generic parameters. Source files use the `.ls` extension.

The reference toolchain is the `lapis` CLI, implemented in C# on top of LLVM
(via LLVM bindings for .NET). `lapis run script.ls` JIT-compiles and executes a
script directly (the "interpreted" experience); `lapis build` performs ahead-of-time
compilation to a native binary via the LLVM backend.

This document is the normative reference for the language. It is intentionally
implementable in incremental phases — see `/plans` for the phased build-out.

---

## 1. Design Goals

1. **Familiar syntax** — TypeScript-like surface syntax (braces, semicolons,
   `func`, arrow-free block bodies, `type`/`enum` declarations).
2. **`def` is king** — `def` bindings are immutable and, whenever their value
   (or the result of calling a `def`-bound function with constant arguments)
   can be fully determined at compile time, the compiler **folds** them into
   literal constants. This includes constant types, functions, enums.
3. **First-class everything** — functions, types, and enums are values that
   can be bound with `def`, passed around, and used as generic arguments
   (including *constant values* as generic arguments, e.g. `Vector<3>`,
   `WithName<"id">`).
4. **No hidden control flow** — no exceptions, no implicit conversions, no
   garbage collector. Errors are values (`Result<T, E>`); memory is value
   semantics + scoped arenas.
5. **Small, orthogonal core** — `if`, `loop`, `match`, `for..in` are the only
   control-flow forms. Everything else (iteration helpers, collections,
   `Option`, `Result`) is standard library built on the core.

---

## 2. Lexical Structure

### 2.1 Source files

- Encoding: UTF-8.
- File extension: `.ls`.
- Each `.ls` file is a **module** (see §13).

### 2.2 Whitespace & Comments

```
// line comment, runs to end of line

/* block comment,
   may span multiple lines, may nest */
```

### 2.3 Identifiers

```
identifier = (letter | "_") , { letter | digit | "_" } ;
```

Convention (enforced by `lapis fmt`, not the compiler):
- Types, enums, and generic parameters: `PascalCase` (`Person`, `List`, `T`).
- Variables, functions, fields, methods: `camelCase` (`firstName`, `toString`).
- `def` constants that are simple values (not types/functions) may be either
  `camelCase` or `SCREAMING_SNAKE_CASE`.

### 2.4 Keywords

```
def    var    type    enum    func    self
if     else   loop    break   continue   for   in
match  return import  export  pub       move  copy
true   false
```

### 2.5 Primitive Types

| Type   | Description                                              |
|--------|-----------------------------------------------------------|
| `Int`  | Arbitrary-range signed integer (backed by 64-bit at minimum; literal range checked at compile time when assigned to sized aliases — see §3.5). |
| `Dec`  | Decimal / floating-point number (IEEE-754 double).        |
| `Str`  | UTF-8 string. Heap-allocated, arena-managed (§12).         |
| `Bool` | `true` or `false`.                                          |
| `Void` | The empty/unit type — the implicit return type of functions with no `return <expr>`. |

### 2.6 Literals

```
// Int
123
1_000_000
0xFF
0b1010
0o17

// Dec
1.5
1.5e10
0.001

// Str — double-quoted, supports interpolation
"hello, world"
"line1\nline2"
"value = ${a + b}"      // interpolation: any expression inside ${ }

// Bool
true
false
```

Escape sequences in `Str`: `\n \t \r \\ \" \$ \u{XXXX}`.

---

## 3. Declarations

### 3.1 `def` — compile-time constant binding

```
def <name>[<generics>] = <expr> ;
```

- `def` bindings are **immutable** and **must** be initialized with an
  expression the compiler can type-check at compile time.
- If the right-hand side is a **literal, a constant expression over other
  `def`s, a `type`, an `enum`, or a `func` literal whose body only references
  `def`-bound names (plus its own parameters/locals)**, the binding is a
  **compile-time constant** and is fully folded — every use of `<name>` is
  replaced by its value (or, for functions, the function becomes a candidate
  for **call-site folding**, see §3.4).
- If the right-hand side cannot be fully evaluated at compile time (e.g. it
  calls a non-`def` function, performs I/O, or depends on a `var`), this is
  a **compile error** — `def` values must always be foldable to a constant of
  their type. (Ordinary, possibly-effectful top-level functions use `func`
  declarations without `def` — see §3.3.)

```
def a = 1;                         // Int constant
def Pi = 3.14159;                  // Dec constant
def Greeting = "hello";            // Str constant
def MaxUsers = 10 * 1024;          // folded to 10240

def Person = type { name: Str; age: Int };          // type constant
def Option = enum<T> { None, Some(T) };              // enum constant

def square = func(Int x) Int { return x * x; };      // pure function constant
def TwentyFive = square(5);                           // folded to 25 at compile time
```

### 3.2 `var` — mutable variable

```
var <name>[: <Type>] = <expr> ;
```

- Every `var` **must be initialized**.
- `<Type>` is optional when it can be inferred from `<expr>`.
- The **type** of a `var` is fixed for its lifetime; only its *value* may
  change via assignment (`=`) or compound assignment (`+= -= *= /= %=`).

```
var count = 0;          // inferred Int
var name: Str = "ana";
count = count + 1;
count += 1;
```

### 3.3 `func` — function literals & declarations

A `func` is an expression producing a function value:

```
func (<params>) <ReturnType> { <body> }
func<<generics>> (<params>) <ReturnType> { <body> }
```

Top-level function declarations are sugar for binding a `func` literal with
`def` or a plain name:

```
def add = func(Int a, Int b) Int { return a + b; };   // def-bound: pure, foldable

func main() Int {                                      // entry point: NOT def-bound,
    println("hello");                                  // may perform I/O / side effects
    return 0;
}
```

- A bare top-level `func <name>(...) <Ret> { ... }` declaration (no `def`,
  no `var`) declares an **effectful function**: it may call other effectful
  functions, perform I/O, allocate, etc. It is *not* a candidate for
  constant folding, but is still a first-class value (it can be assigned to
  a `var` of function type and passed around).
- A `def`-bound `func` is **pure**: its body may only reference
  - its own parameters and locals,
  - other `def`-bound constants (including other pure `def func`s),
  - and may **not** call effectful (non-`def`) functions or perform I/O.

  The compiler enforces this with a purity check (§ "Constant folding" in
  the implementation plans). A pure `def func` may still be called at
  runtime with non-constant arguments — it simply compiles to a normal
  function; folding only happens at call sites where **all** arguments are
  themselves compile-time constants.

### 3.4 Call-site constant folding

Given:

```
def square = func(Int x) Int { return x * x; };

def Nine = square(3);     // folded: Nine == 9 (Int constant)

var n = readInt();        // not constant
var m = square(n);        // NOT folded — compiles to a real call
```

Rules:
1. A call `f(a1, ..., an)` is folded **iff** `f` resolves to a `def`-bound
   pure `func` (or a generic instantiation thereof) **and** every `ai` is
   itself a compile-time constant.
2. Folding is performed by the compiler's constant-evaluation interpreter
   (a tree-walking evaluator over the typed AST), which supports the full
   pure subset of the language: arithmetic, `Str`/`Dec`/`Int`/`Bool` ops,
   `if`/`match`/`loop` (with a bounded iteration budget — see plans),
   `type`/`enum` construction, field access, and recursive `def func` calls.
3. If folding would not terminate within an implementation-defined budget,
   it is a compile error ("constant evaluation exceeded step limit") rather
   than a silent fallback — this keeps compile times predictable.

### 3.5 Type aliases & sized integers

`def` can alias any type, including primitives, to give them names:

```
def UserId = Int;
def Score = Dec;
```

(Future revisions may add fixed-width integer types, e.g. `Int8`, `Int32`,
`UInt64`; v0.1 defines a single arbitrary-range `Int` and leaves width
selection to the backend/optimizer.)

---

## 4. Types

### 4.1 `type` — product types (structs)

```
def Person = type {
    name: Str;
    age: Int;
};
```

- Fields are declared `name: Type;` separated by `;` or newlines.
- All fields must be initialized at construction time (no default values in
  v0.1; see "Future Work").
- Types are **value types**: assignment and pass-by-value copy the value
  (see §12 Memory Model).

#### Instantiation

A type is instantiated with `.<TypeName> { field: value, ... }`:

```
def gabriel = .Person { name: "gabriel", age: 30 };
```

The leading `.` lets the compiler resolve the type from **context** when
possible (e.g. as a function argument or return value whose declared type is
`Person`, you may write just `.{ name: ..., age: ... }`). When used as a
top-level expression with no contextual type, the type name is required:
`.Person { ... }`.

#### Field access & mutation

```
var p = .Person { name: "gabriel", age: 30 };
p.age = 31;                 // OK — p is `var`
println(p.name);
```

Mutating a field of a value bound with `def` is a compile error (the value
is immutable).

### 4.2 `enum` — sum types

```
def Option = enum<T> {
    None,
    Some(T),
};

def Result = enum<T, E> {
    Ok(T),
    Err(E),
};
```

- Each variant is either a **unit variant** (`None`) or carries an ordered
  tuple of payload types (`Some(T)`, `Pair(Int, Str)`).
- Variants are constructed with `.<VariantName>` / `.<VariantName>(args...)`,
  with the enum resolved from context (function return type, `var` type
  annotation, `match` subject, etc.), or qualified as
  `EnumName.VariantName(...)` when context is insufficient.

```
def half = func(Int x) Option<Int> {
    if x % 2 == 0 {
        return .Some(x / 2);
    }
    return .None;
};
```

### 4.3 Function types

```
func(Int, Int) Int          // a function type: (Int, Int) -> Int
func(Str) Void               // (Str) -> Void
```

Function values (whether `def`-bound or stored in `var`s) have function
types and can be passed as arguments, returned, and stored in fields.

```
def apply = func(func(Int) Int f, Int x) Int { return f(x); };
```

### 4.4 Generics

Generic parameters are introduced with `<...>` after the name being defined:

```
def Box = type<T> { value: T };
def identity = func<T>(T x) T { return x; };
```

#### Const generics

A generic parameter may be a **value** of a primitive type rather than a
type, declared with `<Name: Type>`:

```
def Vector = type<T, N: Int> {
    // N is a compile-time Int constant usable in this type's definition
    data: [T; N];
};

def WithName = type<Label: Str> {
    value: Int;
};
```

Usage supplies either a type or a literal constant as the argument,
positionally matched to the declared parameter kinds:

```
def V3 = Vector<Dec, 3>;          // T = Dec, N = 3
def Id = WithName<"identifier">;  // Label = "identifier"
```

- Const-generic arguments must themselves be compile-time constants
  (literals or folded `def`s).
- Each distinct instantiation (`Vector<Dec, 3>`, `Vector<Int, 4>`, ...)
  monomorphizes to a distinct concrete type at compile time (see plans —
  generics phase).

### 4.5 Arrays, Lists, Maps (core stdlib types)

```
[T; N]        // fixed-size array of N elements of type T (N: Int const generic)
List<T>       // growable, heap-allocated, arena-managed list
Map<K, V>     // hash map
```

Array literal: `[1, 2, 3]` has type `[Int; 3]`. `List<T>` literals use
`List<T>.of(1, 2, 3)` or are built incrementally via `.push(...)`.

---

## 5. Methods

Methods are `def`-bound functions namespaced under a type, declared with
`<TypeName>.<memberName>`:

```
def MyType = type { value: Int };

// Instance method — first parameter is `self`
def MyType.double = func(self) MyType {
    return .MyType { value: self.value * 2 };
};

// Static method — no `self` parameter
def MyType.create = func(Int v) MyType {
    return .MyType { value: v };
};

// Associated constant
def MyType.zero = .MyType { value: 0 };
```

Usage:

```
var a = MyType.create(5);   // static call
var b = a.double();         // instance call — `a` is passed as `self`
var z = MyType.zero;        // constant access
```

`self` is passed **by value** (a copy) unless the method's declared receiver
is `&self` (a borrowed reference — see §12.4). v0.1 supports both:

```
def MyType.increment = func(&self, Int by) Void {
    self.value = self.value + by;   // mutates the caller's value in place
};
```

---

## 6. Operators & Expressions

### 6.1 Precedence (highest to lowest)

| Level | Operators                          | Associativity |
|-------|-------------------------------------|---------------|
| 1     | `()` call, `.` member, `[]` index   | left          |
| 2     | unary `!` `-` (negation)            | right         |
| 3     | `*` `/` `%`                         | left          |
| 4     | `+` `-`                             | left          |
| 5     | `<` `<=` `>` `>=`                   | left          |
| 6     | `==` `!=`                           | left          |
| 7     | `&&`                                | left          |
| 8     | `\|\|`                              | left          |
| 9     | `=` `+=` `-=` `*=` `/=` `%=` (assignment, lowest, right-assoc) | right |

### 6.2 Arithmetic & comparison

Standard semantics over `Int` and `Dec`. Mixed `Int`/`Dec` arithmetic
requires an explicit conversion (`toDec(x)`, `toInt(x)`) — no implicit
numeric coercion.

### 6.3 Range expressions

```
0..10     // exclusive range: 0,1,...,9 — used with `for..in`
0..=10    // inclusive range: 0,1,...,10
```

---

## 7. Statements & Control Flow

### 7.1 Blocks

`{ ... }` introduces a new lexical scope. The last expression in a block is
**not** implicitly returned (unlike Rust) — `return` is always explicit.
This keeps grammar simple and matches the TS-like surface.

### 7.2 `if` / `else`

```
if <cond> {
    ...
} else if <cond2> {
    ...
} else {
    ...
}
```

`<cond>` must be `Bool`. `if` is a **statement** in v0.1 (not an expression);
use `match` for value-producing conditionals if needed (Future Work may add
`if`-expressions).

### 7.3 `loop` / `break` / `continue`

```
loop {
    if a == 1 { break; }
    if c > 2 {
        ...
    } else {
        break;
    }
}
```

- `loop { ... }` repeats its body forever until a `break`.
- `break;` exits the nearest enclosing `loop`/`for`.
- `continue;` skips to the next iteration of the nearest enclosing
  `loop`/`for`.
- `break <expr>;` is **not** supported in v0.1 (loops do not produce values).

### 7.4 `for .. in`

Sugar over `loop` + an iterator protocol (stdlib `Iterable<T>` /
`Iterator<T>` interface, see plans for the trait/interface mechanism):

```
for i in 0..10 {
    println(i);
}

for item in myList {
    println(item.name);
}
```

### 7.5 `match`

```
match <subject> {
    <Pattern1> => { ... }
    <Pattern2> => { ... }
    _ => { ... }
}
```

- `<subject>` is typically an `enum` value.
- Patterns:
  - `.VariantName` — matches a unit variant.
  - `.VariantName(binding1, binding2, ...)` — matches a payload variant and
    binds its fields to new local names.
  - Literal patterns: `0`, `"text"`, `true` — match `Int`/`Str`/`Bool`
    values structurally.
  - `_` — wildcard, matches anything.
  - Guards: `<Pattern> if <cond> => { ... }`.
- **Exhaustiveness**: the compiler requires every variant of the subject's
  enum type to be covered (directly or via `_`/binding patterns), or it is a
  compile error. For non-enum subjects (`Int`, `Str`, `Bool`), a `_` arm is
  required unless all possible values are covered (only feasible for `Bool`).

```
def describe = func(Option<Int> o) Str {
    match o {
        .Some(x) if x > 0 => { return "positive"; }
        .Some(0) => { return "zero"; }
        .Some(x) => { return "negative"; }
        .None => { return "nothing"; }
    }
};
```

### 7.6 `return`

```
return;          // valid only when ReturnType is Void
return <expr>;
```

---

## 8. Error Handling

No exceptions. Errors are represented with the stdlib `Result<T, E>` enum
(§4.2):

```
def Result = enum<T, E> { Ok(T), Err(E) };
```

### 8.1 The `?` propagation operator

Inside a function whose return type is `Result<T, E>` (or `Option<T>`),
postfix `?` on an expression of type `Result<U, E>` (or `Option<U>`):

- if the value is `.Ok(v)` / `.Some(v)`, evaluates to `v`;
- if the value is `.Err(e)` / `.None`, **immediately returns**
  `.Err(e)` / `.None` from the enclosing function.

```
def parseAndDouble = func(Str s) Result<Int, Str> {
    var n = parseInt(s)?;     // returns Result<Int,Str>'s Err early on failure
    return .Ok(n * 2);
};
```

`?` requires the enclosing function's error/`None` type to match (or be
convertible to) the propagated one; mismatches are compile errors.

---

## 9. Modules & Imports

- Each `.ls` file is a module. The module's path is its file path relative
  to the project root.
- By default, every top-level `def`/`type`/`enum`/`func` is **private** to
  its file. Prefix with `pub` to export it:

```
pub def Person = type { name: Str; age: Int };
pub def greet = func(Person p) Str { return "Hello, ${p.name}"; };

def internalHelper = func() Int { return 42; };   // not exported
```

- Importing brings exported names into scope:

```
import { Person, greet } from "./person.ls";
import * as person from "./person.ls";   // namespace import: person.Person, person.greet

var p = .Person { name: "ana", age: 22 };
println(greet(p));
```

- Import paths are relative file paths (`./`, `../`) ending in `.ls`, or
  package-style paths resolved via the project's `lapis.toml` (see §14)
  for external dependencies (future work — v0.1 focuses on relative paths).
- Circular imports are a compile error in v0.1.

---

## 10. Standard Library (v0.1 surface)

Provided as Lapis source (`.ls`) + a small set of compiler intrinsics for I/O
and memory primitives, organized under a `std` namespace implicitly
available to every module:

| Item | Description |
|------|-------------|
| `Option<T>` = `enum<T> { None, Some(T) }` | optionality |
| `Result<T, E>` = `enum<T, E> { Ok(T), Err(E) }` | fallible results |
| `List<T>` | growable array, methods: `.push`, `.pop`, `.get`, `.len`, `.map`, `.filter`, iteration |
| `Map<K, V>` | hash map: `.get`, `.set`, `.has`, `.remove`, `.len` |
| `Str` methods | `.len`, `.slice`, `.split`, `.trim`, `.toUpper`, `.toLower`, `.concat` |
| `println(Str)` / `print(Str)` | stdout intrinsics (effectful — not usable in `def func`) |
| `toStr(T) Str` | formatting for primitives (and derived for `type`/`enum` in debug builds) |
| `toInt(Dec) Int`, `toDec(Int) Dec` | explicit numeric conversion |
| `parseInt(Str) Result<Int, Str>`, `parseDec(Str) Result<Dec, Str>` | parsing |
| `assert(Bool, Str)` | runtime assertion, panics with message on failure |

---

## 11. Compile-Time Evaluation (CTFE) Engine

The compiler contains a **constant evaluator** used for:

- Folding `def` initializers (§3.1).
- Folding call-sites of pure `def func`s with constant arguments (§3.4).
- Evaluating const-generic arguments (§4.4).
- Evaluating array sizes (`[T; N]`) and `match` exhaustiveness over
  enums with const-generic-determined shapes.

Supported in CTFE: all primitive arithmetic/comparison/logical operators,
`Str` concatenation/interpolation/methods listed in §10 that don't require
I/O, `if`/`match`/`loop`/`for..in` over finite ranges, `type`/`enum`
construction & field/variant access, recursive pure `def func` calls, up to
an implementation-defined step budget (default: 1,000,000 evaluation steps —
configurable via `lapis.toml`).

Not supported in CTFE (compile error if reached): `println`/`print`, any
I/O, `var`-bound function calls, calls to non-`def` (effectful) functions,
unbounded recursion exceeding the step budget.

---

## 12. Memory Model

Lapis uses **value semantics with scoped arena allocation** — no tracing
garbage collector, no manual `free`.

### 12.1 Value types

`Int`, `Dec`, `Bool`, `Void`, and every `type`/`enum`/`[T; N]` composed
purely of value types are **value types**: stack-allocated, copied on
assignment, function-argument passing, and return.

```
def Point = type { x: Int; y: Int };

var a = .Point { x: 1, y: 2 };
var b = a;          // b is a full copy of a
b.x = 99;           // does not affect a
```

### 12.2 Heap types & arenas

`Str`, `List<T>`, `Map<K, V>`, and any user type containing them, store their
variable-length payload on the heap, allocated from the **current function's
arena**.

- Every function call frame owns an arena.
- Heap allocations made while evaluating a function's body are allocated
  from that function's arena.
- When the function returns, its arena is freed — **except** for data
  reachable from the return value, which is **deep-copied into the caller's
  arena** at the return boundary (v0.1's simple, predictable rule).
- The top-level `main` function's arena lives for the whole program and is
  freed at process exit.

This gives deterministic, GC-free memory behavior at the cost of a copy on
return for heap-backed return values — acceptable for v0.1's target program
sizes. Future revisions may add escape analysis / move semantics (see §15)
to eliminate redundant copies (`move` and `copy` are reserved keywords for
this purpose).

### 12.3 `move` / `copy` (reserved, not yet active in v0.1)

Reserved for a future revision that allows opting specific bindings into
move semantics (transfer arena ownership without copying) versus explicit
deep copy. v0.1's compiler accepts these keywords in no positions (parse
error if used) — they are reserved to avoid breaking future programs.

### 12.4 References (`&self`, `&T`)

A `&T` is a **borrowed reference** to a value owned by some other binding's
arena/stack slot. References:

- may be used as method receivers (`&self`) to allow in-place mutation
  (§5);
- may not be stored in `type`/`enum` fields, returned from functions, or
  outlive the binding they reference (enforced by a simple lexical-scope
  check in v0.1 — not full borrow-checking).

---

## 13. Grammar (EBNF, informative)

```ebnf
program        = { import_decl } , { top_level_decl } ;

import_decl    = "import" , ( "{" , ident_list , "}" | "*" , "as" , identifier )
                  , "from" , string_lit , ";" ;

top_level_decl = [ "pub" ] , ( def_decl | var_decl | func_decl ) ;

def_decl       = "def" , identifier , [ generic_params ] , "=" , expr , ";" ;
var_decl       = "var" , identifier , [ ":" , type_expr ] , "=" , expr , ";" ;
func_decl      = "func" , identifier , [ generic_params ] , param_list , [ type_expr ] , block ;

generic_params = "<" , generic_param , { "," , generic_param } , ">" ;
generic_param  = identifier , [ ":" , type_expr ] ;     (* `: Type` => const generic *)

type_expr      = primitive_type
                | identifier , [ "<" , type_or_const_arg , { "," , type_or_const_arg } , ">" ]
                | "func" , param_type_list , [ type_expr ]
                | "[" , type_expr , ";" , const_expr , "]"
                | "&" , type_expr ;

type_or_const_arg = type_expr | const_expr ;

primitive_type = "Int" | "Dec" | "Str" | "Bool" | "Void" ;

type_lit       = "type" , [ generic_params ] , "{" , { field_decl } , "}" ;
field_decl     = identifier , ":" , type_expr , ( ";" | newline ) ;

enum_lit       = "enum" , [ generic_params ] , "{" , variant_decl , { "," , variant_decl } , [ "," ] , "}" ;
variant_decl   = identifier , [ "(" , type_expr , { "," , type_expr } , ")" ] ;

func_lit       = "func" , [ generic_params ] , param_list , [ type_expr ] , block ;
param_list     = "(" , [ param , { "," , param } ] , ")" ;
param          = ( "self" | "&self" ) | ( [ "&" ] , type_expr , identifier ) ;
param_type_list= "(" , [ type_expr , { "," , type_expr } ] , ")" ;

block          = "{" , { statement } , "}" ;

statement      = def_decl | var_decl
                | if_stmt | loop_stmt | for_stmt | match_stmt
                | return_stmt | break_stmt | continue_stmt
                | assign_stmt | expr_stmt ;

if_stmt        = "if" , expr , block , [ "else" , ( if_stmt | block ) ] ;
loop_stmt      = "loop" , block ;
for_stmt       = "for" , identifier , "in" , expr , block ;
match_stmt     = "match" , expr , "{" , { match_arm } , "}" ;
match_arm      = pattern , [ "if" , expr ] , "=>" , block ;
pattern        = "_" | literal | "." , identifier , [ "(" , pattern_list , ")" ] | identifier ;

return_stmt    = "return" , [ expr ] , ";" ;
break_stmt     = "break" , ";" ;
continue_stmt  = "continue" , ";" ;
assign_stmt    = expr , assign_op , expr , ";" ;
assign_op      = "=" | "+=" | "-=" | "*=" | "/=" | "%=" ;
expr_stmt      = expr , ";" ;

expr           = ... (* standard precedence-climbing expression grammar, §6 *)
               | type_lit | enum_lit | func_lit
               | "." , [ identifier ] , "{" , field_init_list , "}"   (* instantiation *)
               | "." , identifier , [ "(" , arg_list , ")" ]          (* variant construct *)
               | expr , "?" ;                                          (* error propagation *)

const_expr     = expr ;   (* must be CTFE-evaluable, checked post-parse *)
```

---

## 14. CLI: `lapis`

```
lapis run <file.ls> [args...]      Compile to LLVM IR in-memory, JIT-execute immediately.
lapis build <file.ls> [-o <out>]   Ahead-of-time compile to a native executable via LLVM.
lapis check <file.ls>              Type-check + CTFE only, no codegen. Reports diagnostics.
lapis fmt <file.ls|dir>            Reformat source per the style conventions (§2.3).
lapis test <dir>                   Discover and run `*_test.ls` files (test functions, future work).
lapis --emit-llvm <file.ls>        Dump generated LLVM IR (debug/inspection).
lapis --version / --help
```

Project configuration (optional): `lapis.toml` at a project root configures
CTFE step budget, output paths, and (future) external module resolution.

---

## 15. Future Work (explicitly out of scope for v0.1)

- `move` / `copy` semantics and escape analysis (avoid return-value copies).
- Interfaces / traits for `for..in` iteration and generic constraints
  beyond const-generics.
- `if` as an expression; block-tail expression values.
- Default field values, named/optional function arguments.
- Fixed-width integers (`Int8`..`Int64`, `UInt*`).
- Operator overloading via methods (`Add`, `Eq`, etc.).
- External package management via `lapis.toml`.
- `unsafe`/FFI blocks for calling into C via LLVM.

---

## 16. Worked Example

```lapis
// geometry.ls
pub def Point = type { x: Dec; y: Dec };

pub def Point.origin = .Point { x: 0.0, y: 0.0 };

pub def Point.distanceTo = func(self, Point other) Dec {
    def dx = self.x - other.x;
    def dy = self.y - other.y;
    return sqrt(dx * dx + dy * dy);
};

// main.ls
import { Point } from "./geometry.ls";

def Origin = Point.origin;          // folded constant

func main() Int {
    var p = .Point { x: 3.0, y: 4.0 };
    println("distance = ${p.distanceTo(Origin)}");  // -> 5.0
    return 0;
}
```

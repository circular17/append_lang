# Append: syntax of the virtual machine

This describes what the virtual machine in `dotnetvm/` runs today. What is planned is listed at the end.

## Program

A program is a sequence of instructions, one per line. Comments are `// ...` and `/* ... */`.

## Types and values

| Type | Literals | |
|---|---|---|
| `int` | `42`, `-3` | 64 bits, wraps around on overflow |
| `float` | `1.5`, `4.0`, `1e3` | 64 bits |
| `bool` | `yes`, `no` | |
| `string` | `"hello"` | see [Strings](#strings) |
| `void` | `()` | absence of value |

There is no implicit conversion. `2 float`, `2.9 int` (which truncates) and `2 string` convert explicitly.

## Strings

```
"n = {n}, double = {n * 2}"      // values in braces are converted to text
"a" ++ "b"                       // joins strings
s ++= "c"
"say ""hi"" {{x}}"               // double a quote or a brace to have it as is
```

Any expression giving an `int`, `float`, `bool` or `string` can be in braces, including one with strings. `++` only takes strings.

## Variables

```
var a: int         // default value: 0, 0.0, no or ""
var b: int = 5
var c = 5          // the type is inferred
a := 1
a += 2             // also -= *= /= %= ++=
```

`=` defines a variable or compares, `:=` changes a variable. A variable is visible from its definition to the end of its block. An inner block can define another variable with the same name.

## Functions

A function is defined the way it is called: the first parameter comes before the name.

```
func a: int 'inc' => a + 1
func a: int 'clamp' low: int; high: int {
  a < low ? return low
  a > high ? return high
  a                            // the last value is returned
}
func () 'answer' => 42

5 inc
15 clamp 0; 10
() answer
```

- The return type can be written after the parameters: `func a: int 'inc' -> int => a + 1`. It is **required if the function is called before the end of its definition**, in particular if it is recursive.
- With a declared return type, a function can be called anywhere in its block. Otherwise, only after its definition.
- Several functions can have the same name with different parameter types.
- The operators `* / % + - ++ < <= = != >= >` can be defined for other types: `func a: int '+' b: float => a float + b`.
- A nested function has access to the variables of the enclosing functions.
- A function calling itself as its last action does not use more memory.

### Arguments

An argument can be a call, so calls group **to the right**. The pipe `\` applies a function to everything before it, and can start a line:

```
2 add 3 squared      // 2 add (3 squared)
2 add 3 \ squared    // (2 add 3) squared
```

Other expressions need brackets, including negative numbers: `n f (a + 1)`, `n f (-1)`. `n f - 1` is a subtraction.

## Priorities

From the strongest to the weakest:

1. literals, variables, brackets
2. `-a !a`
3. function calls: `a f b; c`, `a !f b`
4. `* / %`
5. `+ -`
6. `++`
7. `< <= = != >= >`
8. `&`
9. `or xor`
10. `not a`
11. pipe: `a \ f b`
12. `condition ? a else b`
13. `:= += -= *= /= %= ++= &=`

So `6 factorial * 2` is `(6 factorial) * 2`. Operators of the same level group to the left.

## Logic and comparisons

`&`, `or`, `xor`, `!` and `not` take `bool` values. `&` and `or` evaluate the right side only if it is needed, so `n != 0 & 10 / n > 1` is safe.

There are two negations. The short one, `!`, sticks to what comes next: a value or a function. The long one, `not`, applies to everything after it:

```
!a & b               // (!a) & b
5 !even              // !(5 even)
100 !divides year    // !(100 divides year)
not a & b            // not (a & b)
```

`not` cannot be on the right of another operator: write `a & !(b or c)`.

`=` and `!=` compare two values of the same type: `int`, `float`, `bool` or `string`. The others `< <= >= >` compare numbers and strings. Strings are compared by character code, so capitals come before small letters.

## Control flow

```
a > 5 ? "big" print                  // without else, there is no value
var b = a > 5 ? 1 else 2             // both values must have the same type

i < 10 loop {
  i += 1
  i = 3 ? next                       // goes to the next iteration
  i = 7 ? break                      // exits the loop
}
loop { ... }                         // until break or return
```

Each branch is an instruction or a block `{ ... }`. The `else` can be on the next line.

## Output

`value print` writes an `int`, `float`, `bool` or `string` and ends the line.

## Errors

Syntax, name and type errors are reported with line and column before running anything. While running, a division by zero or too many nested calls stop the program.

## Not available yet

- exponentiation `^`
- tags and pattern matching: `| #ok @x -> ...`
- lists, records, lambdas, generic functions
- traits, effects, `async`, enumerators

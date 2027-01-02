# Append: syntax of the virtual machine

This describes what the virtual machine in `dotnetvm/` runs today. What is planned is listed at the end.

## Program

A program is a sequence of instructions, one per line. Comments are `// ...` and `/* ... */`.

### Names

A name is made of letters, digits and `_`, and does not start with a digit. These words are keywords, so they cannot be names:

`export` `use` `type` `func` `var` `let` `loop` `else` `return` `break` `next` `require` `catch` `except` `with` `yes` `no` `inf` `undef` `not` `or` `xor` `div` `mod`

To use one of them as a name, write it between backticks. They are not needed after a dot, as there can only be the name of a field:

```
let page = {. title = "Home", `next` = 2 }
page.next print
```

They are not needed either after `#` for a tag, or after `@` where a value takes a name. This value is then read with backticks: ``[1, 2] map @next => `next` + 1``.

## Types and values

| Type | Literals | |
|---|---|---|
| `int` | `42`, `-3` | 64 bits |
| `float` | `1.5`, `4.0`, `1e3` | 64 bits |
| `decimal` | `23.40` where a `decimal` is expected | exact, up to 28 digits, see [Decimal numbers](#decimal-numbers) |
| `percent` | `20%`, `12.5%` | exact like a `decimal`, see [Percentages](#percentages) |
| `angle` | `90°`, `22.5°` | in degrees, exact like a `decimal`, see [Angles](#angles) |
| `bool` | `yes`, `no` | |
| `string` | `"hello"` | see [Strings](#strings) |
| `codepoint` | `"a"` | one [code point](#code-points) of a string |
| `bytes` | `"89 50 4E" bytes` | see [Bytes](#bytes) |
| `void` | `()` | absence of value |

An integer written in the program can be a `float` where an `int` is not suitable: `2.5 * 2`, `[1, 2.5]`, `var price: float = 5`. It must be exactly the same number, otherwise it is an error.

An integer written in the program that is too large for an `int`, like `9223372036854775807`, is a [`decimal`](#decimal-numbers), up to `79228162514264337593543950335`. It can also be a `float` where a `decimal` is not suitable, if it is exactly the same number.

In a calculation or a comparison, an `int` takes the type of the other number. With a variable `n` of type `int`, `2.5 * n` is a `float`. This applies to `+ - * / div mod ^ < <= = != >= >` and to `min` and `max`. An `int` beyond 9007199254740992 can then lose its last digits.

There is no other implicit conversion. To give `n` where a `float` is expected, for a variable or a function, write `n float`. Similarly, `2 float`, `2.9 int` (which truncates) and `2 string` convert explicitly.

### Decimal numbers

A `float` is not exact with decimals: `0.1 + 0.2` is `0.30000000000000004`. For prices, use `decimal`:

```
let price: decimal = 23.40
let quantity = 3
price * quantity                  // 70.2
price * quantity \ decimals 2     // "70.20"
0.1 decimal + 0.2                 // 0.3
"23.40" parseDecimal              // #ok 23.4
```

- A number written in the program is a `decimal` where one is expected, and where an `int` or a `float` is not suitable. Otherwise, write `23.40 decimal`. In particular, `1.20 * 3` alone is a calculation with a `float`, even to store it in a `decimal`: write `1.20 decimal * 3`.
- A calculation accepts a `decimal` with an `int`, and it stays exact. A `float` must be converted: `price * rate decimal`.
- Zeros at the end are not written, as they do not tell the precision: `price` is written `23.4`, which is equal to `23.40`.
- `x decimals 2` gives a string with this number of decimals, also for a `float`. To have a number, see [Rounding](#rounding).
- A division that has no end is rounded to 28 digits.

### Divisions

| | |
|---|---|
| `7 / 2` | `3.5`: dividing two integers gives a `float` |
| `7 div 2` | `3`: how many times it is entirely in it |
| `7 mod 2` | `1`: what remains |

`div` and `mod` are reserved words, with the same priority as `*` and `/`. They truncate towards zero: `-7 div 2` is `-3` and `-7 mod 2` is `-1`. A `float` contains exactly the integers up to 9007199254740992, so use `div` for larger ones. Both also apply to `float` and `decimal`: `7.5 div 2` is the `int` `3` and `7.5 mod 2` is `1.5`. They go together, including with negative numbers: `a` is `(a div b) * b + a mod b`. It is exact with `int` and `decimal`, while a `float` can be rounded.

A division of two integers written in the program is a way to write a number, so it can also be a `decimal`:

```
var d: decimal = 1 / 2      // 0.5
d := d * (3 / 4)            // 0.375
d := d * (2 * 4 / 3)        // error: this is a calculation, which gives a float
```

### Rounding

```
2.5 round                 // 3, an int
2.1 round #up             // 3
2.345 round 2             // 2.35, a float like 2.345
2.345 round 2; #down      // 2.34
```

Without a number of decimals, the result is the nearest `int`. With it, the type does not change. A half is rounded away from zero, as well as with `decimals`. A tag of type `roundingMode` tells to do otherwise:

| | | `2.1` | `2.5` | `3.5` | `-2.5` |
|---|---|---|---|---|---|
| | nearest, a half going away from zero | `2` | `3` | `4` | `-3` |
| `#up` | towards `inf` | `3` | `3` | `4` | `-2` |
| `#down` | towards `-inf` | `2` | `2` | `3` | `-3` |
| `#halfUp` | nearest, a half going towards `inf` | `2` | `3` | `4` | `-2` |
| `#halfDown` | nearest, a half going towards `-inf` | `2` | `2` | `3` | `-3` |
| `#halfEven` | nearest, a half going to the even digit, as some banks do | `2` | `2` | `4` | `-2` |

- This applies to a `float`, a `decimal`, a `percent` and an `angle`. The last two keep their unit: `12.5% round` is `13%`.
- `x int` does not round but truncates, so towards zero: `2.9 int` is `2` and `-2.9 int` is `-2`.
- If the number is too large for an `int`, the result is `inf`: `1e100 round`.
- Many `float` are not exactly what is written, so `1.005 round 2` is `1.0`, as its value is slightly less than 1.005. A `decimal` is exact: `1.005 decimal \ round 2` is `1.01`.

### Powers

```
2 ^ 10            // 1024
2 ^ -1            // 0.5
2.0 ^ 0.5         // 1.4142135623730951, the square root
-3 ^ 2            // -9, as in mathematics: write (-3) ^ 2 for 9
2 ^ 3 ^ 2         // 512, as it is 2 ^ (3 ^ 2)
3^2 add 4^2       // (3^2) add (4^2)
```

A power of two `int` is an `int`, and `inf` if it is too large. With a negative number written as the exponent, it is a `float`, as with a division. If the exponent is a variable that turns out to be negative, the result is `undef` when it is not an integer: write `2.0 ^ n` in this case. The exponent of a `decimal` is an `int`.

After a function, brackets are needed: `(1.5 decimal) ^ 3`.

### Percentages

```
let price: decimal = 50
price * 20%               // 10
price * 120%              // 60, so increased by 20%
price * (100% - 20%)      // 40
60 / 120%                 // 50, the price before the increase
var margin = 10%
margin += 20%             // 30%
(1 / 4) percent           // 25%
```

- The result follows the other number: a `decimal` with a `decimal` or an `int`, as it is exact, and a `float` only with a `float`.
- Percentages can be added and compared. `50% * 20%` is `10%`, `30% / 4` is `7.5%`, and `20% / 40%` is the `decimal` `0.5`.
- `price + 20%` is an error, as it could be understood as an increase of the price. Write `price * 120%`.
- `20% decimal` and `20% float` are `0.2`. The other way round, `0.2 percent` is `20%`. For an `int` variable containing the number before the sign, write `(n / 100) percent`.
- `x round 1` gives a [rounded](#rounding) `percent` and `x decimals 1` a string, for example `"33.3%"`.
- `%` only follows a number written in the program. The remainder of a division is written with `mod`.

### Angles

```
90° sin                   // 1.0
45° + 30°                 // 75°
2.5 * 90°                 // 225°
370° mod 360°             // 10°, as an angle can be more than a turn
90° / 360°                // 0.25, a decimal
0.5 asin                  // 30°
(1, 1) direction          // 45°
```

| Function | |
|---|---|
| `a sin`, `a cos`, `a tan` | of an `angle`, or of a `float` in radians |
| `x asin`, `x acos`, `x atan` | the `angle`, or `undef` if there is none, like for `2.0 asin` |
| `(x, y) direction` | the `angle` from the direction of `x` to the one of the point, more than `-180°` and up to `180°`. There is none for `(0, 0)`, so it is `undef`. |
| `x angle` | the `angle` for a `float` in radians |
| `a radians` | the `float` in radians for an `angle` |

- `°` only follows a number written in the program. If a variable contains a number of degrees, multiply it: `n * 1°`. The other way round, `a / 1°` is the number of degrees.
- An integer is refused where radians are possible, as it is easy to forget the sign: `90 sin` is an error. Write `90°` or `90.0`.
- With `°`, the usual angles have the most exact result: `90° cos` is `0.0`, and `45° sin` is the same as `45° cos`. The functions that give an angle keep 15 digits. For `asin` and `acos`, if several angles have the same sine or cosine as a `float`, it is the one with the fewest decimals. So `a sin \ asin` gives back the angle `a` when it has only a few decimals.
- `x round 1` gives a [rounded](#rounding) `angle` and `x decimals 1` a string, for example `"33.3°"`.

### Other calculations

| Function | |
|---|---|
| `x sqrt` | square root of an `int` or a `float`, which is a `float`. It is `undef` for a negative number. |
| `x abs` | the number without its sign |
| `a min b`, `a max b` | the least and the greatest of two numbers. For a list, see [calculations](#calculations-on-a-list). |
| `x clamp low; high` | `x` limited to the inclusive interval from `low` to `high`. An empty interval or an `undef` argument gives `undef`. |

`abs`, `min`, `max` and `clamp` apply to all the types of numbers, including `percent` and `angle`.

### Random values

| Function | |
|---|---|
| `() random` | `float` from 0 to 1, which is excluded |
| `r random` | one of the integers of a range |
| `xs random` | one of the elements of a list |
| `xs shuffle` | list with the same elements in another order |

```
(1..=6) random \ print                  // a die. It can also be written 1..=6 \ random
["Ada", "Alan", "Grace"] random \ print
() random * 800                         // float from 0 to 800
```

The result changes with each call, and each value has the same probability. An empty list, an empty range or a range without end raises an exception. The numbers come from the class `Random` of .NET, so they are not suitable for passwords or other secrets.

### Special numbers

The types `int`, `float`, `decimal`, `percent` and `angle` contain `inf`, `-inf` and `undef`, so a calculation never stops the program nor gives a wrong number:

| | |
|---|---|
| `inf`, `-inf` | the result is too large, or a division by zero: `5 / 0`, `-5 / 0` |
| `undef` | there is no result: `0 / 0`, `inf - inf`, `5 mod 0` |

```
n = 0 ? "no value" else "{total / n}"    // before the calculation

total / n                                // or after
| undef -> "no value"
| inf, -inf -> "too large"
| @average -> "{average}"

total / n \ finite                       // #ok 5.0, or #none if it is not a usual number
```

- They are kept by the following calculations: `inf + 1` is `inf`, and `undef + 1` is `undef`. However, `5 / inf` is `0.0`.
- `undef = undef` is true, but it is neither less nor greater than another number. `sort` puts it at the end.
- Their type comes from what is around: `5 + inf`, `1.5 < inf`, `var maximum: float = -inf`, `let p: percent = undef`, `let a: angle = inf`. Otherwise, write `inf float`.
- A usual number is needed for an index of a list and the start of a range. The end can be infinite: `1..=inf`.
- Like `yes` and `no`, `inf` and `undef` are reserved. With a leading `#`, `#inf` and `#undef` are ordinary tags.

## Strings

```
"n = {n}, double = {n * 2}"      // values in braces are converted to text
"a" ++ "b"                       // joins strings
s ++= "c"
"say ""hi"" {{x}}"               // double a quote or a brace to have it as is
<< say "hi" {x} >>               // or write the text as it is
```

Any expression giving an `int`, `float`, `bool` or `string` can be in braces, including one with strings. `++` only takes strings.

Nothing has a meaning between `<<` and `>>`, neither quotes nor braces. This is practical for HTML or JSON:

```
let page = <<
  <html>
    <p class="big">Hello {you}</p>
  </html>
>>
let ada: person = << {"name": "Ada", "age": 36} >> parseJson \ require
```

- The spaces and the new lines at the beginning and at the end are ignored: `<< <p>Hi</p> >>` is `"<p>Hi</p>"`.
- The text can have several lines. The indentation that they have in common is removed, without counting what follows `<<` on the same line. In the text, the lines are separated by `#10`, whatever the program file uses. A text that comes from elsewhere is not changed, so use `lines` to separate its lines.
- If several `>` follow each other, the last two are the end: `<<<b>Hi</b>>>` is `"<b>Hi</b>"`. Otherwise the text cannot contain `>>`.
- To insert a value, join the texts: `<< <p class="big"> >> ++ name ++ << </p> >>`.

| Function | |
|---|---|
| `s count` | number of Unicode code points |
| `"ab" repeat 3` | `"ababab"` |
| `s left 10`, `s right 10` | adds spaces to reach this width, with the text on the left or on the right: `"{name left 10}{price string \ right 8}"` |
| `s has "ab"` | whether it contains this string or `codepoint` |
| `s take 3`, `s takeLast 3` | the first or last code points |
| `s skip 3`, `s skipLast 3` | the other ones |
| `s[1]`, `s[#end 0]` | a single Unicode code point, with the same [index rules as lists](#indexes-and-slices) |
| `s[1 ..< #end 0]`, `s slice r` | a substring selected by bounds or a range |
| `s first`, `s last`, `s at 5`, `s at #end 1` | `codepoint?`, as there may be none |
| `s codes` | `[codepoint]` |
| `s chars` | `[string]`, what is seen as characters |
| `["a", "b"] join ", "` | `"a, b"`. The list can also be a `[codepoint]` and the separator a `codepoint`. Without a separator, `["a", "b"] join` is `"ab"`. |
| `"a;;b" split ";"` | `["a", "", "b"]`, the empty strings being kept |
| `text lines` | `[string]`, whether the lines are separated by `#10`, `#13#10` or `#13`. Empty lines are kept. A final separator ends the last line, and an empty text gives an empty list. |
| `s startsWith "ab"`, `s endsWith "ab"` | whether it begins or ends with this string or `codepoint` |
| `s trim` | without the spaces around |
| `s isEmpty` | whether it is `""` |
| `"12" parseInt` | `int?`: `#ok 12`, or `#none` if it is not a number |
| `"1.5" parseFloat` | `float?`: `#ok 1.5` |
| `"1.5" parseDecimal` | `decimal?`: `#ok 1.5` |

These functions accept spaces around the number. The decimal separator is a point, whatever the language of the system. An integer is also accepted by `parseFloat` and `parseDecimal`.

A culture can be given to read or write a number as in a country:

```
"1 234,50" parseFloat "fr-FR"         // #ok 1234.5
23.4 string "fr-FR"                   // "23,4"
text parseFloat app.culture          // the culture of the system, for example "fr-FR"
```

The separators of thousands are then accepted, if they are at the right place. They are not written by `string`.

The length of `a ++ b` is the sum of the lengths of `a` and `b`. An accent can be a separate code point, and some emojis are made of several ones. `left` and `right` count what is seen as one character. For the other functions, use `chars`: `s chars \ take 3 \ join`.

### Code points

A string is a sequence of Unicode code points. A `codepoint` is written like a string that contains only one:

```
var c: codepoint = "a"
c >= "a" & c <= "z"
"été" codes \ map ordinal              // [233, 116, 233]

func c: codepoint 'digit' -> int?
  => c >= "0" & c <= "9" ? c ordinal - "0" ordinal else #none
```

- `"a"` is a `string`, unless a `codepoint` is needed. If a function exists for both, it is a `codepoint`. A variable of type `string` is never converted: use `s first`.
- A `#` followed by decimal digits alone gives a `codepoint` directly. For example, `#13` is CR, `#10` is LF and `#65` is the letter A. The compiler checks that the value is a Unicode scalar (0 to 55295 or 57344 to 1114111). Names such as `#ok` and `#3d` remain tags.
- `c ordinal` is its number, and `233 codepoint` gives a `codepoint?`, as some numbers do not correspond to a code point. This conversion always gives an optional value, even for a constant.
- `s ++ c` and `c ++ s` give a string. `c string` converts it.
- There is no default value, so a variable needs an initial value.

## Bytes

The type `bytes` is for the content of an image or of any file that is not a text. Each byte is an `int` from 0 to 255.

```
let signature = "89 50 4E 47 0D 0A 1A 0A" bytes
let data = "cat.png" readBytes \ require
data[0..<8] = signature ? "This is a PNG image" print
data[0]                            // 137
```

Bytes are written and shown with two hexadecimal digits for each one. Spaces or new lines are required between them, so that `"cafe" bytes` is an error rather than two bytes. They can also be between `<<` and `>>`. When the text is written in the program, it is checked before running it.

| Function | |
|---|---|
| `"00 FF" bytes`, `[0, 255] bytes` | an exception if it does not correspond to bytes |
| `data string` | `"00 FF"` |
| `data list` | `[int]` |
| `data flow` | `int-flow`, to go through the bytes [one after the other](#flows) without making a list |
| `f bytes` | the other way round, for a flow that has an end |
| `data count`, `data isEmpty` | |
| `data[1]`, `data[#end 0]` | an `int`, with the same [index rules as lists](#indexes-and-slices) |
| `data[1 ..< 3]`, `data slice r` | `bytes`. The part is not copied. |
| `data first`, `data last`, `data at 5` | `int?`, as there may be none |
| `data take 3`, `data skip 3`, `data takeLast 3`, `data skipLast 3` | `bytes` |
| `a ++ b` | `bytes` |
| `[a, b, c] join` | `bytes`. A separator is possible: `[a, b] join ("00" bytes)`. |

For example, this changes the bytes one by one: `data flow \ map @b => 255 - b \ bytes`.

The bytes of a variable can be changed, one by one or several at once:

```
var image = "cat.bmp" readBytes \ require
image[0] := 66
image[2..<6] := 1000 bytes 32; #unsigned; #little
image writeBytes "cat.bmp" \ require
```

A number that is not between 0 and 255 is an exception. A slice [keeps its size](#indexes-and-slices), so that what follows does not move in the file.

### Bytes of a text

The encoding is always written:

```
"été" encode #utf8               // "C3 A9 74 C3 A9" bytes
data decode #utf8                // string?, as the bytes may not be a text
```

It is `#utf8`, `#ascii` or `#latin1`. `#ascii` only has unaccented letters, digits and usual signs, as at the beginning of many binary files. A character that does not exist in the encoding is an exception.

### Bytes of an integer

Tell the size in bits, whether there can be negative numbers, and which byte comes first:

```
data[16..<20] int 32; #unsigned; #big        // #big: the highest byte is first
data[18..<20] int 16; #signed; #little       // #little: the lowest byte is first
1000 bytes 16; #signed; #little              // "E8 03" bytes
```

- The size is a multiple of 8, up to 64. To read, there must be exactly this number of bits.
- To read a larger integer, write `decimal` instead of `int`: `data[0..<8] decimal 64; #unsigned; #big`. The size can then be up to 96. In the other direction, `bytes` accepts an `int` or a `decimal`, also up to 96.
- It is an exception if the number does not fit, or if it is not an integer. Three numbers of 64 bits are not read as `int`, because they would be `undef`, `-inf` and `inf`: use `decimal`.

For another type, define a function:

```
type point = {. x: int, y: int }
func p: point 'bytes' -> bytes
  => (p.x bytes 16; #signed; #little) ++ (p.y bytes 16; #signed; #little)
```

## Variables and constants

```
var a: int         // default value: 0, 0.0, no, "" or no bytes
var b: int = 5
var c = 5          // the type is inferred
a := 1
a += 2             // also -= *= /= ++=

a \= double        // a := a \ double

let pi = 3.14      // cannot change
let list = [1, 2]  // neither can its elements

let x = 2, y = x * 3
```

`=` defines a variable or compares, `:=` changes a variable. `\=` applies functions to the variable and stores the result, as `+=` does with an addition: `list \= where @x => x > 0 \ sort '<'`. A variable is visible from its definition to the end of its block. An inner block can define another variable with the same name.

Several variables can be defined with one `let` or `var`, separated by commas. Each one has its own value or type, and can use the previous ones. There can be an end of line after a comma. To name the values that a value contains, as in `let (@a, @b) = point`, use a separate `let`.

Only what is defined with `var` can be modified. This is not the case of `let`, of the parameters of functions, and of the values named with `@x` in a loop, a pattern or a lambda. As values are copied, it is always possible to have a variable with the same value:

```
func l: [int] 'withZero' {
  var copy = l
  copy[0] := 0
  copy
}
```

## Functions

A function is defined the way it is called: the first parameter comes before the name.

```
func a: int 'inc' => a + 1
func n: int 'between' low: int; high: int {
  n < low ? return no
  n <= high                     // the last value is returned
}
func () 'answer' => 42

5 inc
15 between 0; 10
() answer
```

- The return type can be written after the parameters: `func a: int 'inc' -> int => a + 1`. It is **required if the function is called before the end of its definition**, in particular if it is recursive.
- With a declared return type, a function can be called anywhere in its block. Otherwise, only after its definition.
- Several functions can have the same name with different parameter types.
- The operators `^ * / div mod + - ++ < <= = != >= >` can be defined for other types: `func (@x: int, @y: int) '+' (@dx: int, @dy: int) => (x + dx, y + dy)`.
- A nested function has access to the variables of the enclosing functions.
- A function calling itself as its last action does not use more memory.

### Standard library

Programs and interactive sessions automatically see the functions in [stdlib](stdlib/). The .NET VM embeds the Append sources at build time. The library is checked in its own scope before the program, so a program's overloads do not change calls inside the library.

For example, [list.ap](stdlib/list.ap) declares a primitive and uses it in an ordinary generic function.

```
any T func xs: [T] 'at' index: int -> T? native
any T func xs: [T] 'first' -> T? => xs at 0
```

Only a top-level function in the standard library can use `native` in place of its body. It must declare its return type. The backend must supply an implementation matching the signature, even if the program never calls it. Elsewhere `native` remains available as a name.

A backend may optimize a standard library function that has an Append body. The body defines its behavior and is always type-checked. The optimization applies only to that library definition, including when passed as a function value. A program's own function with the same signature keeps its own body.

The .NET VM enables these optimizations by default. Put `--reference` first on the command line to run the Append bodies instead, including in the console and with `--test`. Required `native` primitives are available in either mode.

The library includes [list](stdlib/list.ap), [string](stdlib/string.ap), [range](stdlib/range.ap), [flow](stdlib/flow.ap), [dictionary](stdlib/dictionary.ap), [number](stdlib/number.ap), [bytes](stdlib/bytes.ap), [random](stdlib/random.ap) and [file](stdlib/file.ap) functions. It also defines the types that are used with [drawings](stdlib/drawing.ap) and [games](stdlib/game.ap). For example, `readLines` uses `readText` and `lines`, and `writeLines` uses `writeText`. The VM still registers other built-ins directly.

### Arguments

Put brackets around a call used as an argument. To apply a function to the whole result instead, use the pipe `\`. It can start a line.

```
2 add (3 squared)    // 11
2 add 3 \ squared    // 25
2 add 3 squared      // error
xs take (ys count)
2 add (3 add 4)
2 add 3 \ add 4
```

A call without parameters ends after the name, so it needs no brackets. Both `names join () getSeparator` and `() answer print` are valid. A further call inside an argument needs brackets as usual: `names join (() getSeparator trim)`.

In `names map trim`, the function `trim` is the argument. To chain calls, write `5 inc \ inc`.

Other expressions need brackets, including negative numbers: `n f (a + 1)`, `n f (-1)`. `n f - 1` is a subtraction. `n f -1` is an error, as it would be easily confused with one of them.

## Priorities

From the strongest to the weakest:

1. literals, variables, brackets, `a[i]`
2. `a ^ b`
3. `-a !a`
4. function calls: `a f b; c`, `a !f b`, and tags: `#tag a`
5. `* / div mod`
6. `+ -`
7. `..= ..<`
8. `++`
9. `< <= = != >= >`
10. `&`
11. `or xor`
12. `not a`
13. pipe: `a \ f b`, including `a \ catch`
14. `condition ? a else b`, and a pipe after it
15. `a | pattern -> b`
16. `a except b`, and a pipe after it
17. `:= += -= *= /= ^= ++= &= \=`

So `6 factorial * 2` is `(6 factorial) * 2`. Operators of the same level group to the left, except `^`.

A pipe after `condition ? a else b` applies to the result, whichever branch it comes from. Without `else`, there is no such result, so the pipe is a part of the branch:

```
x > 3 ? "big" else "small" \ print       // writes one or the other
x > 3 ? "big" \ print                    // writes only if x > 3
```

To have a pipe in a branch before `else`, brackets or braces are needed: `x > 3 ? { a \ print } else { b \ print }`. They are not needed for `return a \ f` and `n := a \ f`, as these instructions have no value: the pipe applies to `a`.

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

`=` and `!=` compare values of the same type, including [functions](#function-equality). The others `< <= >= >` compare numbers and strings. Strings are compared by character code, so capitals come before small letters.

Discarding the result of `=`, `!=`, `<`, `<=`, `>` or `>=` is a compile error, even if an operand calls a function with side effects. A comparison can be a condition, an argument or a returned value. The final expression of a program also gives its result.

```
var x = 1
x = 5          // compile error here because another instruction follows
x := 5         // changes x
x = 5          // gives yes as the result of the program
```

## Functions as values

A lambda is a function without name. `@x` tells the name of the value it receives:

```
var f: (int => int) = @x => x + 1
var g = @a: int; @b: int => a * b      // the types are needed if they cannot be deduced
var h = () => 42

5 f                                    // called like any other function
5 g 3
() h
```

Where a function is needed, write the name of an existing one. With `!`, the result is the opposite. An operator is written between single quotes:

```
[1, 2, 3] map square
names where !isEmpty
names sort '<'
[1, 2, 3] reduce 0; '+'
```

The quotes are also needed when nothing tells that it is a function, as in `let f = 'square'`, or if there is a variable with the same name. In this case, the name without quotes is the variable.

The type of a function is written like a lambda: `int => bool`, `int; int => int`, `() => int`, `string => void`.

It is in brackets, unless it is already between delimiters, like in a list `[int => bool]` or in a tuple:

```
func l: [int] 'countIf' test: (int => bool) -> int {
  var n = 0
  l loop @x { x test ? n += 1 }
  n
}
[1, 5, 8] countIf @x => x > 4
```

- **The body of a lambda stops before `\`, `|`, `except` and `loop`**, so `a map @x => x * 2 \ print` prints the whole list. To have a pipe or cases inside the lambda, put brackets or braces: `a map @x => (x | 0 -> "zero" | _ -> "other")`.
- In the same way, `a sort @x; @y => { x > y } loop @x { ... }` goes through the sorted list. The braces only make it easier to read. To have a loop inside the lambda, braces are needed: `@l => { l loop print }`.
- A function used as a value keeps the variables that it uses outside of it, **as they were when it was created**. Changing them afterwards has no effect on it.
- It cannot modify the variables outside of it. An existing function that does so can only be called.
- `return` and `require` leave the lambda, not the function around it.

### Function equality

Two function values are equal if they refer to the same definition and the values they captured are equal. Comparing them never calls them. Each lambda expression is a separate definition, even when two expressions have identical text.

```
func n: int 'adder' => @x: int => x + n
let f = 2 adder
let g = f
f = g                          // yes
f = 2 adder                    // yes, same lambda and same n
f = 3 adder                    // no, different n
(@x: int => x) = (@x: int => x) // no, two definitions
```

A named function follows the same rule, including when it is nested. Only variables used by the function, directly or through functions it calls, count as captures. The same overload or generic specialization denotes the same definition. A type annotation can select the wanted overload.

```
func x: int 'double' => x * 2
func x: int 'twice' => x * 2
'double' = 'double'            // yes
'double' = 'twice'             // no
let labels = [2 adder -> "two"]
labels[f]                      // #ok "two"
```

## Tuples

A tuple contains several values in a certain order, possibly of different types. The type is written like the value:

```
var p = (2, 3)                         // (int, int)
var item: (string, int) = ("a", 5)
var v: int^3 = (1, 2, 3)               // the same as (int, int, int)

func a: int 'divide' b: int => (a div b, a mod b)
17 divide 5 | (@quotient, @rest) -> "{quotient}, rest {rest}" print
```

The values are obtained with [patterns](#pattern-matching). They cannot be changed separately. `=`, `!=`, `string` and `print` are available. There is no default value, so a variable needs an initial value.

## Records

A record contains values with a name. In a type, `:` tells the type of each field. In a value, `=` tells its value:

```
type person = {. name: string, age: int }

var ada = {. name = "Ada", age = 36 }
ada.age += 1
"{ada.name} is {ada.age}" print

let config = {.
  title = "Demo"
  size = (800, 600)
}
```

- Fields are separated by a comma or an end of line. Their order does not matter.
- If the value is a variable with the same name as the field, it can be written once: `{. name, age = 36 }` is `{. name = name, age = 36 }`. This is only for a name alone: write `{. name = p.name }`.
- All the fields of the type must be given, and no other one, except the fields with a [default value](#default-values).
- A field can be changed if the variable is defined with `var`. As with lists, this never changes another variable.
- The dot goes through a tag, if this is the only possibility. With a choice, use cases to know what the value contains.
- Fields and indexes can be combined: `team[0].name := "Ada"`, `line.start.x += 1`.
- A variable needs an initial value.
- A keyword cannot be the name of a field, unless it is written between backticks: ``{. `next` = 2 }``. It is then read with `node.next`. See [Names](#names).

### Copying with changes

`with` gives a copy of a record, with other values in some fields:

```
let older = ada with .age = 37
let other = ada with {. name = "Alan", age = 41 }

func p: person 'birthday' -> person => p with .age += 1
```

- The original does not change. To store the copy in the same variable, write `ada \= with .age = 37`, or directly `ada.age := 37`.
- For one field, write a dot before its name. It can be inside another field: `line with .start.x = 3.0`. The value stops before `\`, as the body of a lambda.
- For several fields, use braces as in a record. Only the fields to change are written, and `ada with {. name, age += 1 }` takes the variable `name`.
- `+=` calculates from the value of the field in the original, as well as `-=`, `*=`, `/=`, `^=`, `++=` and `&=`: `game with {. x += 5.0, score += 1 }`. There is no `:=`, because no field is modified: `=` gives its value in the copy, as when writing a record.
- The copy has the same type, so the fields must exist and keep their type. A calculated field follows the other ones and cannot be given.

### Names and values of the fields

`dictionary` gives a [dictionary](#dictionaries) with the names of the fields and their values, without the calculated fields:

```
{. name = "Ada", age = 36 } dictionary       // ["name" -> "Ada", "age" -> 36]
```

Its values are of the type that is expected, for example the one of the variable. Otherwise, this is a choice between the types of the fields, here `[string -> string | int]`.

### Default values

In the definition of a type, `=` gives a value to the fields that can be left out:

```
type options = {.
  size: (int, int)
  title: string = "Append"
  limit: int? = #none
}

let o: options = {. size = (800, 400) }
o.title print      // Append
```

- The default value is used where the record is written, if its type is known there: a variable with a type, a parameter, a result, or what a list contains. `let a = {. size = (800, 400) }` alone is a record with only one field, and it cannot become `options` afterwards.
- It is calculated each time it is needed. It can call functions, but it does not depend on the variables of the program or on the other fields. For the latter, use a [calculated field](#calculated-fields).
- If all the fields have a default value, the record can be empty: `let o: options = {. }`.
- Default values are written directly in `type name = {. ... }`. The type can be generic: `type T-box = {. value: T, others: [T] = [] }`.
- As with [calculated fields](#calculated-fields), such a type is different from the other ones, even if they have the same data. A variable containing a record with all the fields can be given where `options` is needed.

### Calculated fields

A type can have fields that are calculated from the other ones. As in a function, `->` tells the type of the result and `=>` the calculation:

```
type rect = {. width: float, height: float, area -> float => width * height }

var r: rect = {. width = 2.0, height = 3.0 }
r.area print      // 6.0
r.width := 5.0
r.area print      // 15.0
```

- The calculation is done each time the field is read, so it always follows the other fields.
- It uses the names of the fields like variables: the ones that have a value, and the calculated ones that are written before it. It can call functions, but it does not see the variables of the program.
- For a longer calculation, use braces: `area -> float => { ... }`.
- It cannot be modified, it is not given in a value, and it cannot be in a pattern.
- `print` and `string` only give the fields that have a value, as they are the data of the record: `{. width = 5.0, height = 3.0 }`.
- Calculated fields are written directly in `type name = {. ... }`. The type can be generic: `type T-pair = {. a: T, b: T, both -> [T] => [a, b] }`.

A type with calculated fields is different from the other ones, even if they have the same data:

```
type size = {. width: float, height: float, diagonal -> float => (width ^ 2.0 + height ^ 2.0) ^ 0.5 }

let a = {. width = 3.0, height = 4.0 }   // just data: there is no a.area
let b: rect = a                          // the same data as a rect
let c: size = b                          // error: a rect is not a size
```

- A record without calculated fields is accepted where a `rect` is needed, for example as a parameter. A `rect` is also accepted where only the data is needed.
- The function for exactly the type of the value is preferred. So `a \ print` writes the data, even if `rect` has its own function `string`.
- If functions with the same name exist for `rect` and for `size`, the type of `a` must be declared to choose one.
- In a choice like `rect | size`, each value keeps its type.

A field tells what the thing is, and is read with a dot: `r.area`. A function tells what to do with it, and is written after a space: `list count`. The compiler gives the right form when they are mixed up. A function with the name of a field of the same record gives a warning, as they would be easily confused.

### Types containing themselves

A record can contain other records of the same type:

```
type folder = {. name: string, folders: [folder] }

func f: folder 'total' -> int => 1 + (f.folders map total \ sum)

let music: folder = {. name = "music", folders = [{. name = "jazz", folders = [] }] }
music total \ print      // 2
```

- It is written with its name. Several types can also contain each other.
- There must be a way to end: a list, a dictionary, an optional value or a choice. `type a = {. b: a }` is an error, as it would need a value without end. Write `b: a?`.
- Such a type is different from the other ones, as with [calculated fields](#calculated-fields). A record with the same data can be given where a `folder` is needed.
- A choice or what is after a tag can also contain the type: `type tree = #empty | #node (tree, int, tree)`. But a list or a dictionary alone cannot, like `type a = [a]`: it needs a record or a tag.

### Functions and fields

`@.name` is a function that reads a field, and `@.name.name` a field inside a field. It does nothing more, so give a name to the value to calculate with it:

```
rects map @.area \ print
rects where @r => r.width > r.height \ print
```

A function contained in a field is called like the other ones:

```
let counter = {. step = 5, increase = @n: int => n + 5 }
10 counter.increase \ print      // 15
```

### Records and tags

The names of the fields already tell what a record is, so it does not need a tag. A tag is useful when there is something to distinguish:

```
type contact = #relative person | #star person

func c: contact 'describe' -> string
  | #relative {. name = @n } -> "{n}, from the family"
  | #star {. name = @n } -> "{n}, the star"

#star ada \ describe \ print
```

## Tags

A tag tells what a value is. It is followed by one value or by nothing. To have several ones, use a tuple:

```
#circle 2.5
#point (2, 3)
#empty
```

A tag does not have to be defined. It is written in the same way in a type:

```
var p = #point (2, 3)                  // its type is #point int^2
p := #point (4, 5)

func p: #point int^2 'x'
  | #point (@x, _) -> x
```

The value after a tag follows the same rules as an argument, so a call needs brackets: `#circle (5.0 double)`. Use a pipe to apply a function to the whole, even if there is no content: `#circle 5.0 \ area`, `#empty \ area`. Writing `#empty area` is an error if `area` is a function.

The content can be a function. Its name is enough when the type is known, for example with `return #ok f` in a function that returns `#ok (int => int)`. Otherwise, it is between quotes: `#ok 'f'`.

In a type, `#a int?` is a tag containing an `int?`, and `(#a int)?` is an optional tag.

## Types

`type` gives a name to a type, or to a choice between several ones:

```
type point2 = #point int^2
type point3 = #point int^3
type pair = (int, int)

type shape = #circle float
           | #rectangle (float, float)
           | #empty

type element = shape | point2 | #text string      // all the tags of shape, and more

type tree = #empty | #node (tree, int, tree)
```

A type is defined outside of functions and blocks, and is available in the whole program. It can [contain itself](#types-containing-themselves).

A choice is made of any types. When one of them is itself a choice, all its possibilities are included. A tag can only have one content, so `point2 | point3` is refused. The order does not matter: two choices with the same possibilities are the same type. A choice can also be written without giving it a name:

```
var v: int | string = 5
func p: point2 | #empty 'f' -> int | #none
  | #point _ -> 5
  | #empty -> #none
```

After the header of a function, the cases start on the next line, as `|` would continue the type. Brackets are needed before `?`, after a tag, in a pattern, and when there is also a function type: `(int | string) => int` is a function taking one or the other, `int | (string => int)` is an `int` or a function.

A name does not create another type: `point2` and `#point int^2` are the same. A value can be given to any type that accepts all its possibilities: `#empty` can be a `shape` as well as a `tree`, and a `shape` can be an `element`. The other way round, an `element` is not a `shape`, as it can be something else. As lists and tuples are copied, a `[shape]` can be given where a `[element]` is needed. In the same way, a function for an `element` can be used as a function for a `shape`.

```
var s: shape = #circle 2.5             // without the type, s would only accept #circle float
s := #empty
#rectangle (2.0, 3.0) \ area
```

- When a function exists for several types that accept the value, the most specific one is used: for `point2` rather than for `element`. If none is more specific than the others, it is an error: store the value in a variable with a type to choose.
- `=`, `!=`, `string` and `print` are available for all types with tags. Defining a function with the same name replaces them.
- There is no default value, so a variable needs an initial value.

The types in a choice do not need a tag:

```
type nested = int | string | [nested] | #null

func j: nested 'sum' -> int
  | @n: int -> n
  | @l: [nested] -> l map sum \ reduce 0; '+'
  | _ -> 0

var j: nested = [1, "a", [2, 3]]
j sum
```

The value must be recognized with a pattern before using it as an `int`, so `j + 1` is an error. `=` and `!=` can compare a choice with one of its possibilities: `j = 5`.

## Generics

A generic function works with several types. `any` gives a name to a type that can be anything. It is deduced from the values when calling the function:

```
any T func list: [T] 'second' -> T? => list at 1
any T, U func (@a: T, @b: U) 'swap' => (b, a)

[1, 2, 3] second          // #ok 2
(1, "a") swap             // ("a", 1)
```

When several parameters have the same free type `T`, an `int` argument can be promoted to the `float` or `decimal` of another argument. This applies to the arguments themselves. It does not convert the elements of a list or mix a `float` variable with a `decimal` variable.

```
any T func a: T 'pair' b: T => (a, b)
let n = 3
let x = 1.5
n pair x                   // (3.0, 1.5)
```

As a value of such a type can be anything, it can be given, stored, compared with `=` or written, but there is no `+` for example. With `like`, the function can do what is possible with the given type:

```
any T like int
func {. x = @ax: T, y = @ay: T } 'plus' {. x = @bx: T, y = @by: T }
  => {. x = ax + bx, y = ay + by }

{. x = 1.5, y = 2.0 } plus {. x = 3.0, y = 4.0 }
```

- The definition is checked with `int` here, even if the function is not used. It is then checked for each other type it is used with, so `float` is accepted because it has `+` as well. Otherwise the error is where the function is called.
- `any` applies only to the function that follows, on the same line or on the next one.
- The same name is the same type everywhere in the function.
- Each type after `any` must be in the parameters or in the declared result.

If the type is only in the result, it is the one that is expected where the function is called: the type of the variable, of the field or of the result of the function. `require`, `default` and `recover` can come in between. Otherwise, the type is not known and this is an error.

```
any T func path: string 'load' -> T | err => path readText \ require \ parseJson

let sizes: [int] = "sizes.json" load \ recover []      // T is [int]
```

- If there is also a function for the precise type, like `[int]`, it is preferred.

A generic type is defined the way it is used, with the types to choose before a dash:

```
type T-tree = #empty | #node (T-tree, T, T-tree)
type K-V-table = [(K, V)]

any T func _: T-tree 'size' -> int
  | #empty -> 0
  | #node (@left, _, @right) -> left size + 1 + right size

var t: int-tree = #empty
var ages: string-int-table = [("Ada", 36)]
```

Each type takes what it needs just before it: `int-tree-list` is a list of `int-tree`, and `string-int-tree-table` a table from `string` to `int-tree`. Brackets can make it clearer: `string-(int-tree)-table`.

## Pattern matching

After a value, each case has a pattern and what to do. The first one accepting the value is used:

```
n
| 0, 1 -> "small"
| < 0 -> "negative"
| _ -> "big"
```

A function can directly have cases, which apply to its first parameter:

```
func s: shape 'area' -> float
  | #circle @r -> 3.14 * r * r
  | #rectangle (@w, @h) -> w * h
  | #empty -> 0
```

| Pattern | Accepts |
|---|---|
| `_` | any value |
| `@name` | any value, available in the case as `name` |
| `5`, `"a"`, `yes`, `n + 1` | a value equal to it |
| `< 5` | also `<= > >= !=` |
| `@name: int`, `_: int` | any value of this type, which can also be a part of a choice |
| `{. name = @n, age > 18 }` | a record with these values, the other fields being ignored |
| `{. @name, @age }` | the same as `{. name = @name, age = @age }` |
| `(@x, 0)` | a tuple, if its values are accepted by the patterns |
| `[]`, `[@a, @b]` | a list with this number of elements |
| `[@first, ...@rest]` | a list with at least one element, `rest` being the list of the other ones |
| `[..., 0]`, `[@a, ..., @b]` | elements at the end, the other ones being ignored |
| `#circle @r`, `#empty` | the tag, if its content is accepted by the pattern |
| `#node (#node (_, @x, _), _, _)` | patterns can be nested |
| `0, 1` | one of the patterns, without captures |

- **All values must be handled**, otherwise it is an error that gives an example of a missing value. Only the [`#done` of an action](#choosing-a-fallback-or-leaving-the-function) can be omitted. For numbers and strings, this requires a case with `_` or `@name`.
- For a list, all the lengths must be handled, for example with `[]` and `[@first, ...@rest]`.
- A case that can never be reached is an error, so `| _` comes last.
- Each case is an instruction or a block `{ ... }`. Another match inside a case needs brackets or a block, otherwise the next `|` would be ambiguous.

### Patterns without cases

When a value always has the same form, a pattern can directly name what it contains. There is no `|`, as there is only one possibility.

A parameter is either a name or a pattern. In a pattern, `@` is before each name and the type is after it. `_: type` is a value that is not used:

```
func #point (@ax: int, @ay: int) 'plus' #point (@bx: int, @by: int)
  => #point (ax + bx, ay + by)

func #person (_: string, @age: int) 'age' => age
```

In a lambda, a loop or after `let`, the types are already known:

```
points map (@x, @y) => x * y
points loop (@x, @y) { "{x}, {y}" print }
let (@quotient, @rest) = 17 divide 5
```

- All the values must be accepted, so there cannot be comparisons, nor one tag among several ones.
- The fields of a record are all written in the header of a function: `func {. @x: int, y = _: int } 'left'`. Otherwise only the useful ones are: `let {. @name } = ada`.
- As `#circle @r => r` is a tag containing a lambda, write `(#circle @r) => r` to have the pattern `#circle @r`.

## Missing values and errors

`T?` is short for `#ok T | #none`. The predefined type `err` means `#err string`. Adding `| err` to a type keeps the normal values unchanged. Repeating `err` adds no new possibility.

| Type | Examples |
|---|---|
| `int?` | `#ok 5`, `#none` |
| `int \| err` | `5`, `#err "bad age"` |
| `int? \| err` | `#ok 5`, `#none`, `#err "bad age"` |
| `#done \| err` | `#done`, `#err "cannot save"` |

In a function returning an optional value, the declared type allows you to omit `#ok` around a successful return. Elsewhere, write it explicitly, as in `let x: int? = #ok 5`. Parentheses preserve nesting. For `(int?)?`, `#none` and `#ok #none` are distinct. Return `#done` explicitly when an action succeeds.

```
func a: int 'divide' b: int -> int?
  => b = 0 ? #none else a div b

func age: int 'ticketPrice' -> int | err {
  age < 0 ? return #err "negative age"
  age < 12 ? 5 else 10
}

age ticketPrice
| #err @message -> message print
| @price -> "{price}" print
```

A capture takes the type of the remaining possibilities. Above, `price` is an `int` because the first case handles every error. To handle the integer first, write `| @price: int -> ...`. Matching only one message, like `#err "bad age"`, leaves other errors possible.

### Choosing a fallback or leaving the function

```
10 divide n \ default 0
age ticketPrice \ recover 10
10 divide n \ require "n is zero"
age ticketPrice \ require
```

| Input | After `default x` | After `recover x` | After `require` |
|---|---|---|---|
| `T?` | `T` | — | `T` |
| `T \| err` | — | `T` | `T` |
| `T? \| err` | `T \| err` | `T?` | `T` |
| `#done \| err` | — | — | `void` |

- `default` evaluates its fallback only for `#none`. `recover` does so only for `#err`. They can be used in either order on `T? | err`. For example, `x default 5 \ recover 7` gives 5 for absence, 7 for an error and the original value on success.
- Neither built-in can be passed as a function value. For `map`, write `@x => x default 0`. In `@x; @y => x default y`, both arguments are evaluated before the lambda runs.
- `require` returns the missing value or error from the current function or lambda. Its declared return type must admit each possibility. A message after `require` converts absence to an error and is evaluated only for absence. An existing error keeps its message.
- In the main program, a failed `require` stops the program. A result that may be an error cannot be silently discarded.
- With `#done | err`, the case `#done` can be omitted if the cases do not give a value, as it has nothing to tell. The error must always be handled: `text writeText path | #err @message -> message print`.

### Blocks and exceptions

A block evaluates to its last instruction. Local names stay inside the braces. A pipe after the closing brace uses the whole block.

```
let xs = [4, 5]
{
  let index = 1
  xs[index] + 2
} \ print                              // 7

xs[9] \ catch \ recover 0              // 0
xs[9] except 0 \ print                 // prints 0
xs[0] except xs[9] \ print             // prints 4 without reading index 9
```

`\ catch` captures a runtime exception from the entire preceding computation as `#err message`. Its result type is the original type with `| err` added. A successful `void` action becomes `#done`. An error returned normally and a captured exception have the same representation.

```
{
  let index = 9
  xs[index] print
} \ catch
| #done -> "printed" print
| #err @message -> message print
```

`except` follows the protected expression directly. Its alternative runs only on a runtime exception. A returned `#err` or `#none` passes through unchanged. A trailing pipe applies to the whole result, as after `else`. Put a pipe inside parentheses or braces to use it only in the alternative.

```
func xs: [int] 'readAt' index: int -> int | err {
  let value = xs[index] except @message {
    return #err "Cannot read: {message}"
  }
  value
}

xs[9] print except { "No such item" print }
```

The alternative supplies a compatible value or transfers control. A message capture requires a block and is visible only inside it. The handler is outside the protected region. Earlier side effects remain. Neither construct intercepts `return`, `require` propagation, `break`, `next`, interruption, call depth limits or compile errors.

## Lists

A list contains values of the same type. The type is written `[int]`:

```
var a = [1, 2, 3]
var names: [string]              // empty by default
var b: [int] = []                // [] needs a type

a[0]                             // the first index is 0
a[0] := 10
a[1] += 5
a ++= [4, 5]                     // adds elements
a \= dropAt 0                   // removes the first one
a \= without 5                   // removes a value
[1, 2] ++ [3]                    // [1, 2, 3]
var grid = [[1, 2], [3, 4]]
grid[1][0] := 9
```

- **A list behaves like a number**: after `var b = a`, changing `b` does not change `a`. In the same way, a function cannot change the list of the caller. The content is only copied when it is needed. In particular, adding elements at the beginning or at the end, and taking the rest of a list with `[@first, ...@rest]`, are fast even if the list is long.
- An index outside the list raises a runtime exception. Use `a at 5` for an optional value or `a[5] except 0` for a fallback.
- The elements are separated by a comma or an end of line, like the fields of a record.

| Function | |
|---|---|
| `a count`, `a isEmpty` | number of elements, whether there is none. To know whether there is an element with a condition: `a where @x => x > 1 \ !isEmpty` |
| `a first`, `a last`, `a at 5`, `a at #end 1` | optional value: `#ok` or `#none` |
| `a slice 1; 3` | exactly three elements starting at index 1 |
| `a take 3`, `a takeLast 3` | the first or last elements, or all of them if there are fewer |
| `a skip 3`, `a skipLast 3` | the other ones |
| `a has 5` | whether this value is in the list |
| `a without 5` | same list without this value, wherever it is |
| `a dropAt 0` | same list without the element at this index, which must exist |
| `=`, `!=`, `string`, `print` | |
| `a map @x => x * 2`, `a map @.name` | list of the results |
| `a where @x => x > 1` | elements for which it is true |
| `a while @x => x > 1` | elements before the first one for which it is false |
| `a first '<'`, `a last '<'` | optional value: the element that `a sort '<'` would put first or last |
| `a indexed` | list of pairs with each element and its index: `["a"] indexed` gives `[("a", 0)]`. In a loop, write [`a loop @x; @i { ... }`](#control-flow) instead. |
| `a flatten` | elements of a list of lists, one list after the other: `[[1, 2], [3]] flatten` is `[1, 2, 3]`. Only one level is removed. |
| `a sort '<'` | sorted list, the function telling if the first value goes before the second. Equal elements stay in the same order. |
| `a reduce 0; '+'` | combines all the elements, starting with a value: `((0 + a) + b) + c` |

### Calculations on a list

These functions apply to a list of numbers, a range or a [flow](#flows):

| Function | | Empty list |
|---|---|---|
| `a sum` | sum of the elements | `0` |
| `a average` | average, which is a `float` for a list of `int` | `undef` |
| `a min`, `a max` | the least and the greatest | `undef` |

```
let prices = [2.5, 4, 1]
prices sum \ print                    // 7.5
prices max \ finite \ default 0       // if the list can be empty
1..=10 \ sum                          // 55
```

The result has the same type as the elements, except the average of a list of `int`. If an element is `undef`, so is the result. See [special numbers](#special-numbers).

For something else than numbers, or to have the whole element, `first` and `last` accept the same function as `sort`. The value is optional, as for `a first`:

```
["b", "a"] first '<'                              // #ok "a"
people last (@a; @b => a.age < b.age)             // the oldest person
people where (@p => p.age > 18) \ first           // to have a condition instead
people \ flow \ where @p => p.age > 18 \ first   // the same, stopping as soon as it is found
```

### Indexes and slices

An `int` counts from the beginning. An `#end int` counts from the last element. Both start at zero and require finite, nonnegative offsets. Brackets raise an exception for an invalid index. The two overloads of `at` give `#none` instead.

```
let a = [10, 20, 30, 40]
let p = #end 1
a[p]                  // 30
a at p                // #ok 30
a at #end 4           // #none
a[1 ..= #end 1]       // [20, 30]
a[1 ..< #end 1]       // [20]
a[#end 1 ..< 4]       // [30, 40]
"hello"[1]            // "e" (codepoint)
"hello"[1 ..< #end 0] // "ell" (string)
```

Write the two bounds directly inside the brackets. The collection, start and end are evaluated once, in that order. Both bounds must identify elements for `..=`. With `..<`, the end is excluded and an absolute bound can equal the length. Thus `a[4..<4]` above is empty. Reversed or out-of-bounds slices raise an exception. String positions count Unicode code points in either direction.

For a stored `range`, use `a slice r` or `s slice r` with the same bounds checks. A range still has integer bounds. A dictionary always interprets the bracket contents as its key, even when the key is a range.

An element of a list can be changed with either kind of index, as in `values[#end 0] := 5`. A slice can be changed as well:

```
var b = [10, 20, 30, 40]
b[1..<3] := [0, 0]             // [10, 0, 0, 40]
b[0..<2] \= map @x => x + 1    // [11, 1, 0, 40]
b[1..<3] := [5]                // runtime exception, as the size must be the same
```

To change the size, join the parts: `b[0..<1] ++ [5] ++ b[3..<4]`. Strings cannot be modified by index.

For `a slice start; count`, the start and count must be finite and nonnegative. The entire slice must fit in the list. An empty slice at the end is valid. An invalid slice raises a runtime exception.

```
let xs = [10, 20, 30]
xs slice 1; 2            // [20, 30]
xs slice 3; 0            // []
xs slice 1; 3            // runtime exception
```

`take`, `skip`, `takeLast` and `skipLast` first limit the requested number to the available range. Negative numbers including `-inf` act as zero, and `inf` selects the full count. `undef` raises a runtime exception.

`has` and `without` use the same equality as `=` and `!=`, including for [lists of functions](#function-equality).

## Dictionaries

A dictionary contains values that are found with a key. The type is written `[string -> int]`:

```
var ages = ["Ada" -> 36, "Alan" -> 41]
var counts: [string -> int]      // empty by default
counts := []                     // [] needs a type

ages["Ada"]                      // #ok 36
ages["Tim"]                      // #none
ages["Tim"] := 12                // adds the key or changes its value
ages ++= ["Bob" -> 20]           // adds several ones, replacing the same keys
ages \= without "Bob"

ages loop @name -> @age { "{name}: {age}" print }
```

`@name -> @age` is only for a loop on a dictionary. A function receives each pair as a tuple: `ages where (_, @age) => age > 18`. The same goes for a list of pairs, for example after `sort`.

Contrary to the index of a list, a key is often missing, so the value is optional. To change it according to its current value, `default` tells what to start with when it is missing:

```
words loop @w { counts[w] default 0 += 1 }     // counts the words
groups[key] default [] ++= [x]
```

If it is not normal that it is missing, `require` leaves the function without changing anything:

```
stock[item] require "unknown item" -= 1
```

- Like a list, it behaves like a number: after `var b = a`, changing `b` does not change `a`.
- The keys stay in the order in which they have been added. This order does not matter for `=`.
- A key can be of any type that can be compared, for example a tuple, but not a function.
- What is inside a value cannot be directly changed, as in `d["a"][0] := 1`. Take the value first, and then store the new one.

| Function | |
|---|---|
| `a count`, `a isEmpty` | number of keys, whether there is none |
| `a has "Ada"` | whether there is this key |
| `a keys`, `a values` | lists |
| `a without "Ada"` | same dictionary without this key |
| `=`, `!=`, `string`, `print` | |
| `a where (_, @age) => age > 18` | dictionary with the pairs for which it is true |
| `map`, `sort`, `reduce` | apply to the pairs, like on a list of tuples |

## Ranges

`1..=10` goes from 1 to 10 included, `0..<10` from 0 to 9. The type is `range`. If the end is before the start, it is empty. `r count` is the number of values, `r isEmpty` tells if there is none, `r at 2` gives an optional value and `r list` makes a list of them. `map`, `where`, `sort` and `indexed` can be used directly and give a list, and `reduce`, `sum`, `average`, `min` and `max` calculate a result.

A range has a lower priority than calculations, so `0..<n + 1` is `0..<(n + 1)` but `(1..=3) list` needs brackets, or `1..=3 \ list`.

## Flows

A flow gives values one after the other, and calculates each one only when it is needed. It can have no end. `flow` makes one from a range, a list or [bytes](#bytes), and `list` puts its values in a list:

```
1..=inf \ flow \ map @x => x * x \ take 3 \ list      // [1, 4, 9]

func n: int 'multiples' -> int-flow
  => 1..=inf \ flow \ map @i => i * n

7 multiples loop @x {
  x > 30 ? break
  x print
}
```

With a function, `flow` starts from any value, and the function gives the next one from the previous one:

```
1 flow @x => x * 2 \ while @x => x < 100 \ list      // [1, 2, 4, 8, 16, 32, 64]
(0, 1) flow (@a, @b) => (b, a + b) \ map (@a, _) => a \ take 8 \ list
                                      // [0, 1, 1, 2, 3, 5, 8, 13]
```

The type is written `int-flow`, like any [generic type](#generics).

| Function | |
|---|---|
| `f map g`, `f where g`, `f take 3`, `f skip 3` | another flow. Nothing is calculated yet. |
| `f indexed` | flow of pairs, with each value and its index |
| `f flatten` | flow with the values of a flow of lists, or of a flow of flows, one after the other |
| `f while @x => x < 100` | another flow, that stops at the first value for which it is false, whereas `where` continues |
| `f first` | optional value, calculating only what is needed to find it |
| `f isEmpty` | whether there is no value, in the same way |
| `f list`, `f count`, `f reduce 0; '+'` | go through all the values, so they never finish if the flow has no end |
| `f sum`, `f average`, `f min`, `f max` | [calculations](#calculations-on-a-list), going through all the values once |
| `f loop ...` | goes through the values, until `break` or `return` |

- **A flow describes how to obtain the values, and does not keep them.** It starts again each time it is used, so it is possible to count the values and then go through them. They are calculated twice, and a function using `print` or `random` is called twice. To calculate them only once, make a list.
- Without `flow`, `map`, `where`, `sort` and `reduce` calculate all the values immediately, so they refuse a range without end. `while` gives a list as well, but stops by itself: `1..=inf \ while @x => x * x < 50`.
- `while` is not a reserved word, and does not repeat instructions: write `x < 10 loop { ... }`.
- To sort a flow or to read a value by its index, make a list first.
- Flows are written in Append, in [flow.ap](stdlib/flow.ap).

## Control flow

```
a > 5 ? "big" print                  // without else, there is no value
var b = a > 5 ? 1 else 2             // both values must have the same type

i < 10 loop {
  i += 1
  i = 3 ? next                       // goes to the next iteration
  i = 7 ? break                      // exits the loop
}
yes loop { ... }                     // until break or return

a loop @x { x print }                // for each value of a list
a loop @x; @i { "{i}: {x}" print }   // with its index, which starts at 0
1..=10 loop @i { i print }           // or of a range
1..=3 loop { "hip" print }           // three times
a where @x => x > 1 loop print     // a function called with each value

results loop                         // the cases apply to each value
| #err @message -> message print
| @x -> x print
```

`loop` is not a function, so there is no `\` before it. But it applies to the same value as a pipe at this place, and can also start a new line:

```
names
\ where @n => n != ""
\ sort '<'
loop print

c ? a else b loop print              // goes through one list or the other
c ? "none" print else { b loop print }   // goes through b
```

It is easier to read on a new line after a column of pipes. On one line, prefer to show where a lambda ends, as in `people sort @a; @b => { a age < b age } loop print`, or to give a name to the function, as in `people sort younger loop print`.

There is always a value before `loop`, so `yes loop { ... }` repeats forever.

The instructions of a loop are always between braces. An expression after `loop` is a function, which is called with each value: `a loop print`, `a loop @x => x print`, `a loop f`. What it returns is ignored. `a loop @x { ... }` is not a lambda but a part of the code around it, so it can modify its variables and use `break`, `next` and `return`. An existing function is called directly, so it can modify the variables outside of it as usual.

The index comes after the element, as it is optional. It also applies to ranges, dictionaries and flows, for example `ages loop @name -> @age; @i { ... }`. If only the index is needed, write `a loop _; @i { ... }`. A function after `loop` only receives the element.

`break` and `next` work the same way in all loops. The list is evaluated once, so changing it during the loop does not change what the loop goes through.

Each branch is an instruction or a block `{ ... }`. The `else` can be on the next line.

## Output

`value print` writes a value and ends the line.

It writes the text given by `value string`, like a value in the braces of a string. To choose the text of a type, define `string` once:

```
type rect = {. width: int, height: int, area -> int => width * height }

func r: rect 'string' -> string => "{r.width} x {r.height}"

let r: rect = {. width = 2, height = 3 }
r \ print                 // 2 x 3
"The size is {r}." print  // The size is 2 x 3.
```

- Inside a list or another value, the data is written instead: `[r] print` gives `[{. width = 2, height = 3 }]`. In the same way, `"a" print` gives `a` and `["a"] print` gives `["a"]`.
- Inside the function `string` itself, `{r}` is the data.
- A function has no text, so `f print` is an error.

To find a mistake, `value inspect` shows everything: the calculated fields, with their result, and the types of the functions. It gives the value back, so it can be added in the middle of a calculation:

```
r \ inspect                                              // {. width = 2, height = 3, area => 6 }
[1, 5, 8] \ where @x => x > 2 \ inspect \ count \ print  // [5, 8], then 2
```

`value details` gives this text without writing it. These two functions cannot be defined again, so they always show what the value really contains.

## Errors

Syntax, name and type errors are reported with line and column before running anything. An unhandled runtime exception, such as a list index outside its bounds, stops the program. For errors that the program handles, see [Missing values and errors](#missing-values-and-errors).

## The program itself

The record `app` tells what is known about the program that runs. It does not change while running.

| | |
|---|---|
| `app.name` | name of the file of the program, without `.ap`, or `"append"` if it is not in a file |
| `app.folder` | folder containing the program |
| `app.culture` | culture of the system, for example `"fr-FR"` |
| `app.lineEnding` | system line separator as a string (CRLF on Windows, LF on Linux and macOS) |
| `app.arguments` | what is written after the name of the program when it is run, as a `[string]` |

It is not a reserved word: a variable named `app` hides it.

```
let path = app.arguments first \ default "expenses.txt"

app.arguments
| [@from, @to] -> "from {from} to {to}" print
| _ -> "Write two names after the program." print
```

## Modules

A program can use what is defined in other files, called modules. A module begins with the names that it exports:

```
// tools/counter.ap
export getCount, increment, limit

var count = 0
let limit = 3

func () 'getCount' => count

func () 'increment' -> int {
  count += 1
  return count
}
```

Another file then writes `use` with the path of the module:

```
use "tools/counter"

() increment \ print
limit print
```

### Exporting

- `export area, house, '+'` exports everything that has one of these names: a type, a constant and all the functions, whatever their parameters. Only operators are between quotes. The names can continue on the next line after a comma.
- `export ()` tells that the file is a module, without anything to use. A file without `export` cannot be used by other ones.
- What is not exported only exists in the module. Another file can use the same name for something else.
- A `var` cannot be exported, as it would not be clear where it changes. A function can give its value, like `getCount` here. A `let` can be exported.

### Using

- The path starts from the folder of the file containing `use`. It is always written with `/` and without `.ap`. It can go to the parent folder: `use "../common"`.
- `export` is at the beginning of the file, followed by the `use`, and then by everything else.
- A file only sees the modules that it uses itself, and not the ones that they use.
- The instructions of a module run only once, even if several files use it. They run before the ones of the files that use it.
- Two files cannot use each other, directly or through other ones. What they share can be in a third one.

If a type, a constant or a function with the same parameters is defined in two modules that are used, or in a module and in the file itself, it is an error.

### Giving a name to a module

`use name = "path"` gives a name to the module. It is then written with `::` before everything that comes from it, including operators:

```
use c = "tools/counter"
use v = "vector"

() c::increment \ print
let start: v::vec = {. x = 1, y = 2 }
let end = start v::+ {. x = 3, y = 4 }
[start, end] map v::length \ print
```

There is no space around `::`. An operator keeps its usual priority. This makes it possible to use two modules having the same names.

In the [console](#console), `use` can be written at any time, and the path starts from the current folder.

## Asking the user

```
let name = "What is your name? " ask \ default "you"
"Hello {name}" print
```

`question ask` writes the question, waits for a line and gives it as a `string?`. The question stays on the same line as the answer. The result is `#none` when there is nothing more to read, for example at the end of a file given as the input of the program. If the user only presses Enter, it is an empty string. For a number, use `parseInt` on the answer.

## Files

```
let lines = "expenses.txt" readLines \ require
lines where !isEmpty \ writeLines "copy.txt" \ require

"notes.txt" readText
| @text: string -> "{text count} characters" print
| #err @message -> message print             // There is no file 'notes.txt'.
```

| Function | Result | |
|---|---|---|
| `path readLines` | `[string] \| err` | the lines, without the ends of line |
| `path readText` | `string \| err` | the whole content |
| `lines writeLines path` | `#done \| err` | writes each line. The file is replaced if it already exists. |
| `text writeText path` | `#done \| err` | the same with a string |
| `path readBytes` | `bytes \| err` | the whole content, for a file that is not a text |
| `data writeBytes path` | `#done \| err` | the same with [bytes](#bytes) |

`readLines` separates the lines like [`lines`](#strings): it accepts LF, CRLF and CR, even in the same file.

`writeLines` adds `app.lineEnding` after every line, including the last one. An empty list creates an empty file. To control the separators yourself, use `writeText`.

A problem with a file is an error that must be handled, as there can be one even if the program is right. The text files are in UTF-8. For another encoding, use `readBytes` and [`decode`](#bytes).

A path starts from the current folder, which is where the program is run from. For a file that goes with the program, `app.folder` is the folder containing the program, wherever it is run from: `[app.folder, "expenses.txt"] combinePath \ readLines`. `combinePath` puts the separator of the system between the parts. If a part is a full path, the ones before it are ignored.

If the path comes from someone else, for example from a visitor of a [web site](#web-server), it must not reach the other files of the computer. `pathInside` gives the path only if it is in the folder:

```
["images", "cat.png"] pathInside folder      // #ok "..."
["..", "secret.txt"] pathInside folder       // #none
```

- It also gives `#none` for a full path, a part containing `/`, or a link to another folder.
- The file may not exist, so it can be used to write it. If the folder does not exist, this is an exception.

## JSON

`parseJson` reads a value from a text, according to the type that is expected. `formatJson` does the opposite.

```
type person = {. name: string, age: int, email: string = "", nick: string? = #none }

func path: string 'readPeople' -> [person] | err
  => path readText \ require \ parseJson

let people: [person] = "people.json" readPeople \ recover []
people formatJson \ writeText "copy.json" \ require
```

| JSON | Types |
|---|---|
| number | `int`, `float`, `decimal`, `percent`, `angle` |
| `true`, `false` | `bool` |
| text | `string`, `codepoint` |
| `[1, 2]` | list, or tuple with the same number of values |
| `{"a": 1}` | record, or dictionary with `string` keys |
| `null` | `#none` for an optional type |

- **Reading gives an error if the text does not correspond to the type**, telling where: `[1].age: A value of type int is needed but there is "x".` For an `int`, `5.0` is accepted but not `5.5`.
- Fields that are not in the type are ignored. A missing field has its [default value](#default-values). Without default value, it is an error, even if it is optional: write `nick: string? = #none` to accept both `null` and a missing field.
- `null` is only accepted for an optional type, whatever the default value. It is an error for a number, for example.
- When writing, all the fields are written, and `#none` gives `null`. So reading gives the same value again. Calculated fields are not written.
- A percentage or an angle is the number before the sign: `20%` is `20` and `90°` is `90`.
- There can be at most 64 levels of lists and objects, which is the limit of .NET.
- JSON has no infinity, and no undefined number, so writing `inf` or `undef` raises an exception. Use an optional type if there can be no value.
- Tags, ranges, functions and drawings have no equivalent in JSON. This is an error before the program runs. Convert them to another type first.

When the content is not known in advance, use the type `json`. Its numbers are of type `float`:

```
// type json = #null | bool | float | string | [json] | [string -> json]

func s: shape 'toJson' -> json
  | #circle @r -> ["type" -> "circle", "radius" -> r]
  | #square @side -> ["type" -> "square", "side" -> side]

let data: json = text parseJson \ require
data
| @fields: [string -> json] -> fields["name"] print
| _ -> "There are no fields." print
```

If the content has a known form but any depth, a [type containing itself](#types-containing-themselves) is enough: `[folder]` for a tree of folders.

The type `json` can also be the type of a field. Another choice of types is possible, like `int | string`, if they are different in JSON.

## Web server

A server is a function that receives a `request` and gives a `response`. `serve` starts it on a port:

```
func r: request 'answer' -> response
  | #get {. path = [] } -> #html "<h1>Welcome</h1>"
  | #get {. path = ["hello", @name] } -> #text "Hello {name}!"
  | #get {. path = ["people", @id] } ->
      (id parseInt | #ok @n -> n showPerson | #none -> #badRequest "A number is needed.")
  | _ -> #notFound

'answer' serve 8080 \ require       // http://localhost:8080/
```

The tag of a `request` is its method. What follows is a record:

| `request` | |
|---|---|
| `#get readRequest`, `#delete readRequest` | asks for something or removes it, with `path` and `query` |
| `#post sendRequest`, `#put sendRequest`, `#patch sendRequest` | sends something, with `path`, `query`, `body` and `form` |

| Field | Type | |
|---|---|---|
| `path` | `[string]` | the parts of the path, already decoded: `/people/5` is `["people", "5"]` and `/` is `[]` |
| `query` | `[string -> string]` | what is after `?`: `?page=2` is `["page" -> "2"]`. Empty by default. |
| `body` | `string` | the content that is sent, in UTF-8. Empty by default. |
| `form` | `[string -> string]` | the fields of a form that is sent with `method="post"`. Empty by default. Files cannot be sent. |

- For `HEAD`, the function receives `#get`. For the other methods, the server answers by itself that they are not available.
- `r path` gives the path of a request whatever its method. This is useful to accept all of them: `r path = ["status"] ? #text "ok" else ...`.

| `response` | |
|---|---|
| `#text string`, `#html string`, `#json string` | the content, for example `#json (people formatJson)` |
| `#content (string, bytes)` | another content, for example an image: `#content ("image/png", data)` |
| `#redirect string` | goes to another address |
| `#badRequest string` | the request is not correct (400) |
| `#notFound` | there is nothing at this address (404) |
| `#error (int, string)` | another error, with a number from 400 to 599 |

- [people.ap](dotnetvm/sample/web/people.ap) is a complete example.
- Thanks to the default values, the function can be tried without a server: `#get {. path = ["hello", "Zoe"] } \ answer`.
- The function is called for one request at a time, so there is no conflict between them. A long calculation makes the other ones wait.
- An exception does not stop the server. The answer is an error 500 without details, and the message is written in the console.
- `serve` waits for requests until the program is interrupted with Ctrl+C. It gives an error if the port is already used.
- The server only accepts requests from the same computer, at the address `localhost`.
- What is in a request can come from anyone. In particular, use [`pathInside`](#files) before reading a file, and [`fillHtml`](#html) to put a text in a page. A path with `..` is refused.

To send an image, read it as [bytes](#bytes). Here it is read only once, before starting the server:

```
let cat = [app.folder, "cat.png"] combinePath \ readBytes \ require

func r: request 'answer' -> response
  | #get {. path = [] } -> #html << <h1>My cat</h1> <img src="/cat.png"> >>
  | #get {. path = ["cat.png"] } -> #content ("image/png", cat)
  | _ -> #notFound
```

The type is for example `image/png`, `text/css` or `application/pdf`. `"cat.png" contentType` gives it from the name of the file, for the usual files of a web site. Otherwise, this is `application/octet-stream`, and the browser downloads the file. [images.ap](dotnetvm/sample/web/images.ap) makes the images itself.

To send all the files of a folder, `serveFileFrom` finds the file and its type:

```
let site = [app.folder, "site"] combinePath

func r: request 'answer' -> response
  | #get {. path = ["files", ...@path] } -> path serveFileFrom site
  | _ -> #notFound
```

- `/files/images/cat.png` is then the file `images/cat.png` of the folder `site`. If it does not exist, the response is `#notFound`.
- What is outside of the folder is not found, as with [`pathInside`](#files). The names that begin with a dot, like `.env`, are not found either, as they often contain secrets. All the other files can be read by anyone.
- For a folder, this is its file `index.html`. In such a page, write the addresses from the beginning, like `/files/style.css`.
- The file is read each time, so a change is visible after refreshing the page.
- [files.ap](dotnetvm/sample/web/files.ap) is a small web site.

As any function given as a value, `answer` cannot modify the variables of the program. To keep something between the requests, `serve` can start with a state. The function then receives it before the request, and gives the response and the new state:

```
func visits: int 'answer' r: request -> (response, int) => r
  | #get {. path = [] } -> (#text "Visit {visits + 1}", visits + 1)
  | _ -> (#notFound, visits)

0 serve 'answer'; 8080 \ require
```

- The state can be of any type, for example a record. It is lost when the program stops, so write a file to keep it.
- If an exception happens, the state stays as it was before the request.
- [messages.ap](dotnetvm/sample/web/messages.ap) keeps the messages of the visitors.

### HTML

If a visitor writes `<script>` in a message, the browser must show it and not run it. `fillHtml` replaces the names in braces of some HTML, and takes care of this:

```
let page = << <h1>Messages</h1> <ul>{messages}</ul> >>
let line = << <li>{text}</li> >>

func text: string 'showLine' -> #html string => line fillHtml {. text }

func messages: [string] 'show' -> #html string
  => page fillHtml {. messages = messages map showLine }
```

- A `string` is shown as it is, whatever it contains: `<` becomes `&lt;`. An `int`, a `float` or a `decimal` can be given directly.
- A `#html string` is inserted without change, as it is already HTML. In a list, they are put one after the other.
- The result is a `#html string`, so it can be inserted in another page or given as a response.
- Only a name in braces is replaced, so `{ color: red }` stays as it is.
- Each name needs a field, and each field needs a name. If the HTML is written in the call or in a `let`, this is checked before running. Otherwise, a difference raises an exception.
- Write the HTML between `<<` and `>>`: between quotes, `{text}` would be replaced before `fillHtml`, without protection.
- If the names are not known in advance, give a dictionary: `page fillHtml ["text" -> text]`. They are then checked when running.
- `text escapeHtml` gives the `#html string` that shows a text, without any other HTML.
- What is inserted is not read again, so a visitor can write `{text}`.
- It can be used between tags and in an attribute between quotes. It does not protect inside `<script>` or `<style>`, nor an address in a link, which could begin with `javascript:`.

## Console

Without a program, `Append.exe` opens a console. Each instruction is run at once, and its value is written, with all its details.

```
> let list = [3, 1, 2]
> list sort '<'
[1, 2, 3]
> \ map @x => x * 10
[10, 20, 30]
> previous count
3
> + 4
7
```

- `previous` is the last value. An instruction that begins with `\`, `|`, `+`, `*`, `/` or `^` applies to it. `- 4` is a negative number, so write `previous - 4`.
- A variable or a function can be defined again. The functions that already use the previous one keep it. A type cannot be defined again.
- If an instruction is not finished, for example after `{` or `+`, the next lines are a part of it. When a line begins with a case `|`, an empty line ends the cases.
- If an instruction fails, what it defines is not kept.
- `:reset` forgets everything, `:help` gives some help and `:quit` leaves. Ctrl+C stops what is running.

## Drawings

A drawing is a value. It describes what to draw, and `show` opens a window with it:

```
let drawing = [
  (0, 300) rectangle (800, 100) \ color #green
  (700, 80) circle 40 \ color #yellow
  (20, 20) text "Hello"
]
drawing show (800, 400)
drawing svg (800, 400) \ writeText "drawing.svg" \ require
```

| Function | |
|---|---|
| `(x, y) circle radius` | the position is the center |
| `(x, y) rectangle (width, height)` | the position is the top left corner |
| `(x, y) line (x, y)` | from a point to another one |
| `(x, y) text "Hello"` | the position is the top left corner |
| `a color #red` | black by default |
| `a move (x, y)` | the same drawing somewhere else |
| `a show`, `a show (width, height)` | opens a window and waits until it is closed, with the button or the Escape key |
| `f animate`, `f animate (width, height)` | opens a window where the drawing changes with time |
| `start play {. draw, step }`, `start play {. draw, step }; options` | the same with the keyboard and the mouse, see [Games](#games) |
| `a svg`, `a svg (width, height)` | vector image as a `string`, that a browser can show |

- `(0, 0)` is the top left corner, and `y` goes down. The numbers are of type `float`. Integers written in the program are suitable, but a variable `n` of type `int` is converted with `n float`. The size is `(800, 600)` by default.
- These functions are declared in [drawing.ap](stdlib/drawing.ap).
- The type of these values is `drawing`. All the functions from `color` also apply to a `[drawing]`, where the last ones are drawn over the first ones.
- The colors are `#black`, `#white`, `#gray`, `#red`, `#orange`, `#yellow`, `#green`, `#blue`, `#purple`, `#pink`, `#brown`, and `#rgb (red, green, blue)` with numbers from 0 to 255. Their type is `drawingColor`.
- A function of the program with the same name replaces these ones for its own types.
- Instead of a size, `show` and `animate` accept some [options](#options-of-the-window), of type `windowOptions`: `drawing show {. title = "Hello", fullscreen = yes }`.

`animate` applies to a function that gives the drawing, or the list of drawings, from the number of seconds since the beginning, which is a `float`. It is called for each image, about 60 times per second, until the window is closed:

```
@time => [
  (time * 50, 100) circle 40 \ color #red
  (20, 20) text "{time decimals 1} s"
] \ animate (800, 400)
```

The function can have the size of the canvas as a second parameter, which is useful when it changes with the [window](#options-of-the-window):

```
@time; (@width, @height) => (width / 2, height / 2) circle (50 + 10 * time sin)
  \ animate {. canvas = #dpi 96 }
```

There is only one window at a time: `show`, `animate` and `play` cannot be used in a function given to `animate` or `play`.

### Games

`play` keeps a state, that changes with time and with what the user does. It takes the initial state, a record with two functions, and optionally the [options](#options-of-the-window) of the window:

```
func x: float 'drawState' => (x, 200) circle 20

func x: float 'stepState' i: input -> float {
  i.held has #left ? return x - 300 * i.seconds
  i.held has #right ? return x + 300 * i.seconds
  x
}

let end = 400.0 play {. draw = drawState, step = stepState }; {. title = "Move the circle", canvas = #fit (800, 400) }
```

- The state can be of any type, for example a record. A function given as a value cannot modify the variables outside of it, so everything that changes is in the state.
- For each image, `step` gives the new state from the previous one, then `draw` gives the drawing of it, or a list of them.
- When the window is closed, the result is the last state.
- The type of the record is `T-playFunctions`, where `T` is the type of the state, for example `int-playFunctions`. It is only needed to keep the record in a variable.
- The functions can also be lambdas:

```
400.0 play {.
  draw = @x => (x, 200) circle 20
  step = @x; @i => i.held has #right ? x + 300 * i.seconds else x
}; {. canvas = #fit (800, 400) }
```

The second parameter of `step` is of type `input`, which is a record:

| Field | Type | |
|---|---|---|
| `seconds` | `float` | time since the previous image, 0 for the first one |
| `held` | `[inputKey]` | keys that are down, to move something |
| `pressed` | `[inputKey]` | keys that went down since the previous image, to do something once |
| `mouse` | `(float, float)` | position in the canvas |
| `clicked` | `bool` | whether the left button went down since the previous image |
| `canvas` | `(float, float)` | size of what is visible, in units of the canvas |

The type `inputKey` has the tags `#left`, `#right`, `#up`, `#down`, `#space`, `#enter`, `#backspace`, `#tab`, `#shift`, `#control`, `#alt`, `#letter "a"` and `#digit 5`. The letter is the one written on the keyboard, always in lower case. The other keys are ignored.

### Options of the window

The options that `show`, `animate` and `play` accept are a record of type `windowOptions`. All its fields have a default value:

| Field | Default value | |
|---|---|---|
| `title` | `app.name` | title of the window |
| `canvas` | `#fit (800, 600)` | coordinates that are available to draw |
| `windowSize` | `80%` | size of the window |
| `fullscreen` | `no` | whether it starts in full screen |

- `#fit (width, height)` gives a canvas of a fixed size, that is enlarged to be as big as possible in the window. The proportions do not change, so there can be black bands around it. A simple game does not need to know the size of the window.
- `#dpi number` gives the number of units per inch, so the canvas shows more when the window is bigger. With `#dpi 96`, a unit is a pixel on a screen that does not enlarge what it shows. With `animate`, the function can have the size of the canvas as a second parameter. With `play`, `step` finds it in `i.canvas`, and can keep it in the state for `draw`.
- `windowSize` is a percentage of the part of the screen that is available, or a size in units of 1/96 inch like `(400, 300)`. With a percentage and `#fit`, the window has the proportions of the canvas.
- The user can change the size of the window. F11 or Alt+Enter changes to full screen and back.
- Escape goes back from full screen to the window, then closes it.

```
clock animate {. title = "Clock", canvas = #fit (400, 400) }
```

With only a size, as in `clock animate (400, 400)`, it is the one of a `#fit` canvas.

## Warnings

A warning tells about something that is probably a mistake. It is written before running the program, which runs anyway.

- An instruction without effect, when its value is not used:

```
x + 1          // warning, if other instructions follow
{ 'show' }     // warning in a loop: the function is not called
```

A returned value is used, so it causes no warning. A call to a function defined in the program may have an effect. The compiler checks [unused comparisons](#logic-and-comparisons) separately and rejects them before execution.

- A function with the name of a field, when it applies to a record that has this field: `a name` and `a.name` would be easily confused.

## Not available yet

- traits, effects, `async`

See [development ideas](IDEAS.md) for open questions about the language, standard library and backends.

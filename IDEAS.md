# Append development ideas

These questions are open. See [SPEC.md](SPEC.md) for current behavior and [planned features](SPEC.md#not-available-yet).

## Avoid allocating tags known at compile time

In `xs at #end 1`, the selected overload expects `#end int`. The .NET VM still creates a [TagValue](dotnetvm/Append/Types/TagValue.cs). Could it pass the integer directly when the parameter type uniquely identifies the tag?

Measure allocations in a loop. Check where the full tag must be available again, for example when the function returns the tagged value as part of a union. Consider separately whether similar savings are possible for `T?`, errors and pattern matching.

## Speed up repeated string operations

Counting Unicode code points requires scanning a .NET string. Could the VM remember the count after the first request? When the count equals the UTF-16 length, every code point occupies one code unit and indexing can use the offset directly.

Compare the time and memory cost of a cache with the current representation, including programs that never call `count`. For repeated random access, also compare converting once to a list of code points with `text codes`.

## Extend indexing and slicing

Two possible additions for lists are still under discussion.

- `xs dropAt #end 0` would remove the last element. Should it follow the same strict bounds checks as `dropAt` with an integer?
- `xs[1 ..= 3] := [60, 70, 80]` would replace a slice. Must the replacement have the same length? Allowing a different length would also allow insertion and deletion.

Today, a single list element can be updated with `#end`. Slices are read-only.

## Move more of the standard library into Append

Review the functions still registered directly by the [.NET VM](dotnetvm/Append/Types/NativeTypes.cs). Which can be expressed clearly in [Append](stdlib/) using existing primitives? Which need a new primitive?

For each candidate, keep the Append body as the reference when possible. Run the same tests with and without `--reference` and measure the benefit of any optional native implementation.

## Prepare for other backends

What is the smallest set of operations a backend must provide to run the portable library? Start with the required `native` declarations and identify any additional dependencies on the .NET VM.

Decide how programs could call external libraries, including .NET APIs, and how to separate platform-specific functions from portable ones. A second backend can wait while these questions are explored.

## Flows

- Read a big file line by line.
- Keep the values that are already calculated, for example with `primes remember`, instead of calculating them again. In Haskell every list does this, but the memory can fill up without a visible reason.
- Give the values from a loop with `yield`.

## Web server

`answer serve port` handles one request at a time. It could be extended:

- Accept requests from other computers, and use headers and cookies.
- Receive the files that are sent with a form.
- Refuse a form that comes from another web site.
- A function above `serve` that knows the paths with their methods, and so can answer by itself that a method is not possible (405).
- Several threads. What would happen to the state?

## JSON

- Writing on several lines, to be read by people.
- A usual form for tags such as `#circle 5`. There are several conventions, for example `["circle", 5]` or `{"type": "circle", "radius": 5}`. Today the program chooses with a function.
- A choice of tags without content, such as `#vegan | #omnivore`, as a text. Another text would be refused when reading, as the type tells what is possible.

## Texts

- Comparing without taking account of capitals or accents, and sorting in the order of a dictionary: today, `"Z" < "a"` and `"z" < "é"`. .NET has this with `CompareOptions` and cultures. It should apply to `=`, `has`, `startsWith`, `endsWith`, `split` and `sort`.
- Regular expressions, in particular to find whole words: `"pélardon" has "lardon"` is true.

## Archives and XML

Reading the files of a ZIP archive, and XML, which would also be enough for XLSX spreadsheets. The program `prepare.py` of the sample about ingredients could then be written in Append.

## 3D

Raylib can already draw in 3D. Shapes such as `(0, 0, 0) sphere 1` could be seen from a point to give a `drawing`:

```
solids seen {. from = (5, 5, 5), to = (0, 0, 0) }
```

`show`, `animate` and `play` would then work without change, and text could be drawn over the scene. `svg` could not support it.

## Drawings and games

- size of text, thickness of lines, `rotate`
- images, for example `(0, 0) image "cat.png"`
- sounds, and ending a game from the program
- a seed, to obtain the same random numbers again
- windows with buttons and fields, for example with Avalonia

## Types and functions

- sets, enumerations and exact fractions
- a type for lists that are not empty, so that `first` or an average always has a result
- `firstWhere`, to find the first element for which a condition is true. Today, `xs \ flow \ where ... \ first` does it.
- parameters that a function can modify (`mut`)
- something to do when leaving a block (`defer`)

- finding the type that a function returns when it is called before its definition. Today it must be declared with `->`. The function could be checked when it is first needed. The type would then only be necessary when functions call each other.

## Pure functions

A pure function only gives a value: it does not write, read a file or change a variable outside of it. The compiler could find by itself which functions and modules are pure. It would also be useful to write it, as a promise that is verified, for example for what a module exports. The word is to be chosen, as `with` is already used for records.

## Modules

- Files that use each other. It would be simple if they only contain types and functions, as there is no order to run them. But then, adding a variable to one of them could prevent another file from working. For now, what is shared can be in a third file.
- Another symbol than `::` between the name of a module and what comes from it.
- A file describing a project, with its dependencies.

## Tools

- defining a type again in the console
- encodings other than UTF-8, ASCII and Latin-1, such as UTF-16 and Windows-1252
- operations on bits, with a notation for hexadecimal numbers
- bytes of a `float`
- writing programs in another language than English
- running in a browser

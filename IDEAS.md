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

## Lazy sequences

`1..=inf \ map @x => x * x \ take 3` never ends, because `map` builds a whole list before `take`. A sequence would calculate its elements only when they are needed. It would also allow reading a big file line by line.

- How should its type be called or written?
- The conversion could be explicit, so that a reader knows when a function with an effect is called.
- What should happen when a sequence is used twice? The elements could be calculated again or remembered.
- An infinite range given to `map`, `sort` or `reduce` could already be refused, with a message.

## Default values and changes in records

A field could have a default value, to be left out when creating the record. This would allow adding options to `play`, such as the title of the window, without changing existing programs. Another notation could copy a record with one field changed.

## Web server

Like `play`, a server could keep a state. A function would receive the state and a request, and give a response and the new state.

```
startData serve {. port = 8080, answer = answerRequest }
```

- Pattern matching on the path as a list already works, for example `| ["hello", @name] -> ...`.
- Handling one request at a time is simple. Is it enough?
- It needs reading and writing JSON, ideally directly into a record.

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
- `loop` giving the index with the element
- parameters that a function can modify (`mut`)
- something to do when leaving a block (`defer`)
- effects, to know what a function can do besides giving a value

## Tools

- defining a type again in the console
- encodings of files other than UTF-8
- writing programs in another language than English
- running in a browser

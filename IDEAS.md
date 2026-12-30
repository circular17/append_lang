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

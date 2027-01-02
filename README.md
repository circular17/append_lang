# Append language

Append is a programming language crafted on the core philosophy of appending actions directly to data, promoting a harmonious blend of functional and fluent design principles.

[Documentation](https://github.com/circular17/append_lang/wiki) available as wiki.

## Status

Append runs on a virtual machine in .NET, in `dotnetvm/`. The [standard library](stdlib/) is written in Append and embedded in the VM at build time. The syntax is described in [SPEC.md](SPEC.md), with examples in `dotnetvm/sample/`.

The first prototype, a transpiler to JavaScript with a different syntax, is archived in [legacy/](legacy/README.md).

```
cd dotnetvm/Append
dotnet run -- ../sample/factorial.ap     # runs a program
dotnet run -- ../sample/expense_book.ap my_expenses.txt     # with an argument
dotnet run                               # opens the console, to try instructions one by one
dotnet run -- ../sample/modules/order.ap      # a program in several files
dotnet run -- ../sample/window/village.ap     # draws in a window
dotnet run -- ../sample/window/ball.ap        # the same with an animation
dotnet run -- ../sample/window/clock.ap       # a clock, with angles
dotnet run -- ../sample/window/sea.ap         # fills the window, whatever its size
dotnet run -- ../sample/window/apple.ap       # a game, with the keyboard and the mouse
dotnet run -- ../sample/web/people.ap        # a web server
dotnet run -- ../sample/ingredients/ingredients.ap  # a complete web application, with data about foods
dotnet run -- --test                     # runs the tests with .NET optimizations
dotnet run -- --reference --test         # runs the same tests with the Append implementations
```

Put `--reference` before a program name or use it alone for the interactive console. Required `native` primitives remain available in both modes.

## Characteristics and goals of Append

**Simplicity and Brevity**: Distilled to its essence, Append strips away redundant symbols, offering a succinct syntax tailored for frequently-used constructs.

**Unified Paradigms**: Seamlessly merging the functional and object-oriented programming paradigms, Append introduces innovative elements to maximize convenience and utility.

**Intuitive Keywords and Operators**: Carefully chosen for their clarity and expressiveness, Append's keywords and operators aim for immediate familiarity and minimal learning curve, allowing developers to focus on crafting, not syntax.

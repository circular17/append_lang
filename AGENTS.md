# Working on Append

The language runs on the .NET virtual machine in `dotnetvm/`. [SPEC.md](SPEC.md) describes what works today. `legacy/` is archived: do not change it.

## Workflow

- Work on a branch made from an up-to-date `main`, and open a pull request. Never push to `main`.
- The owner decides on the syntax and merges the pull requests. Ask before making a choice about the language that was not discussed.
- The [wiki](https://github.com/circular17/append_lang/wiki) describes `main`: update it only after the pull request is merged.

## Changing the language

Update together, in the same pull request:

- the tests in `dotnetvm/Append/Test/TestSource.cs`, including error messages;
- `SPEC.md` and the programs in `dotnetvm/sample/`;
- the colors in `highlight/vscode/`, with a new version in `package.json` and `CHANGELOG.md`.

The language is not published, so old notations can be removed without a specific message.

## Principles

- Symbols to calculate, words to structure, and few reserved words.
- Actions come after the value, and whitespace has no meaning except new lines between instructions.
- A program can be parsed without knowing its functions.
- Refuse a misleading notation, with an error that tells what to write.
- No special syntax for a single case.
- Rely on what .NET provides, unless there is an important reason not to.

## Checking

From `dotnetvm/Append`, in both configurations:

```
dotnet run -c Debug -- --test
dotnet run -c Release -- --test
```

Also run the samples that are concerned. C# files are in UTF-8 with BOM and CRLF.

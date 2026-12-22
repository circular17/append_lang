# JavaScript transpiler (archived)

First prototype of Append, from 2024. It is no longer developed: the language now runs on the virtual machine in `../dotnetvm`, with the syntax described in [SPEC.md](../SPEC.md).

It is kept for its ideas: `sample/sample.ap` shows features that are not in the virtual machine yet (tags, pattern matching, traits, effects, enumerators...) and `operators.txt` lists the symbols that were planned. Their syntax is the former one.

To run it, open this folder on its own, as paths are relative to it. It needs Node.js and [Peggy](https://peggyjs.org).

```
./build-grammar.sh
node app.mjs
```

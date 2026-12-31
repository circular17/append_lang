namespace Append.Test
{
    /// <summary>
    /// Runs programs made of several files
    /// </summary>
    internal class TestModules(bool optimize)
    {
        private static readonly string _folder = Path.GetFullPath("/test");
        private readonly List<string> _failures = [];
        private int _count;

        private const string Counter = """
            export getCount, increment, limit

            var count = 0
            let limit = 3

            func () 'getCount' => count

            func () 'increment' -> int {
              count += 1
              return count
            }
            """;

        private const string Shape = """
            export house, area, first, '+', tree, total, twice

            type house = {. width: float, height: float, size -> float => width * height }
            type secret = {. x: int }
            type T-tree = #leaf | #node (T-tree, T, T-tree)

            let first: house = {. width = 60, height = 2 }

            func h: house 'area' -> float => h.width * h.height
            func a: house '+' b: house -> house => {. width = a.width + b.width, height = a.height }
            func x: int 'hidden' => x

            any T func t: T-tree 'total' -> int
            | #leaf -> 0
            | #node (@a, _, @b) -> (a total) + 1 + (b total)

            any T func x: T 'twice' -> (T, T) => (x, x)
            """;

        public void DoTest()
        {
            TestNames();
            TestAliases();
            TestInstructions();
            TestPaths();
            TestExports();
            TestConflicts();
            TestErrorsInModules();
            TestConsole();
            if (_failures.Count > 0)
                throw new Exception($"{_failures.Count} of {_count} module tests failed:" + Environment.NewLine
                    + string.Join(Environment.NewLine, _failures));
            Console.WriteLine($"TestModules ok ({_count} programs)");
        }

        private void TestNames()
        {
            Prints("use \"counter\"\n() increment \\ print\n() increment \\ print\n() getCount \\ print\nlimit print", "1\n2\n2\n3", ("counter", Counter));
            Prints("use \"shape\"\nfirst area \\ print\nfirst + first \\ print\nfirst.size print", "120.0\n{. width = 120.0, height = 2.0 }\n120.0", ("shape", Shape));
            Prints("use \"shape\"\nlet h: house = {. width = 1, height = 2 }\n[h, first] map area \\ print\n\"{h area}\" print", "[2.0, 120.0]\n2.0", ("shape", Shape));
            Prints("use \"shape\"\nlet t: int-tree = #node (#leaf, 5, #leaf)\nt total \\ print\n5 twice \\ print", "1\n(5, 5)", ("shape", Shape));
            Prints("use \"shape\"\nfirst inspect", "{. width = 60.0, height = 2.0, size => 120.0 }", ("shape", Shape));
            // the names that are not exported can be used for something else
            Prints("use \"shape\"\ntype secret = {. text: string }\nfunc x: int 'hidden' => x + 1\nlet s: secret = {. text = \"a\" }\ns print\n1 hidden \\ print", "{. text = \"a\" }\n2", ("shape", Shape));
            // like for a function of the same file, the functions with other parameters are added
            Prints("use \"shape\"\nfunc x: int 'area' => x\nfirst area \\ print\n5 area \\ print", "120.0\n5", ("shape", Shape));
            Prints("use \"text\"\nlet p: point = {. x = 1 }\np print\n\"{p}\" print", "<1>\n<1>", 
                ("text", "export point, string\ntype point = {. x: int }\nfunc p: point 'string' => \"<{p.x}>\""));
            Prints("use \"pair\"\na + b \\ print", "3", ("pair", "export a, b\nlet (@a, @b) = (1, 2)"));
            // records containing themselves
            Prints("use t = \"tree\"\ntype folder = {. x: t::folder, l: [folder] }\nlet a: t::folder = {. name = \"a\", folders = [{. name = \"b\", folders = [] }] }\n"
                + "let b: folder = {. x = a, l = [] }\nb.x t::total \\ print", "2", 
                ("tree", "export folder, total\ntype folder = {. name: string, folders: [folder] }\nfunc f: folder 'total' -> int => 1 + (f.folders map total \\ sum)"));

            // a function and a type can have the same name
            Prints("use \"m\"\nlet h: house = 5 house\nh print", "{. x = 5 }", ("m", "export house\ntype house = {. x: int }\nfunc x: int 'house' -> house => {. x = x }"));
            // a module does not give access to what it uses
            Prints("use \"b\"\n1 double \\ print", "4", ("a", "export twice\nfunc x: int 'twice' => x * 2"), ("b", "export double\nuse \"a\"\nfunc x: int 'double' => x twice \\ twice"));
            Fails("use \"b\"\n1 twice \\ print", "line 2, column 3: There is no function 'twice' for (int).",
                ("a", "export twice\nfunc x: int 'twice' => x * 2"), ("b", "export double\nuse \"a\"\nfunc x: int 'double' => x twice \\ twice"));
        }

        private void TestAliases()
        {
            Prints("use c = \"counter\"\n() c::increment \\ print\nc::limit + 1 \\ print\n() c::getCount \\ print", "1\n4\n1", ("counter", Counter));
            Prints("use s = \"shape\"\ns::first s::area \\ print\ns::first s::+ s::first \\ print\ns::first.size print", "120.0\n{. width = 120.0, height = 2.0 }\n120.0", ("shape", Shape));
            Prints("use s = \"shape\"\ntype house = {. n: int }\nlet a: house = {. n = 1 }\nlet b: s::house = {. width = 1, height = 2 }\na print\nb print\n[b] map s::area \\ print", 
                "{. n = 1 }\n{. width = 1.0, height = 2.0 }\n[2.0]", ("shape", Shape));
            Prints("use s = \"shape\"\nlet t: int-s::tree = #node (#leaf, 5, #leaf)\nt s::total \\ print\n5 s::twice \\ print\n\"{s::first s::area}\" print", "1\n(5, 5)\n120.0", ("shape", Shape));
            Prints("use s = \"shape\"\nfunc h: s::house 'wide' -> bool => h.width > 5\ns::first wide \\ print\n[s::first] reduce s::first; 's::+' \\ print", 
                "yes\n{. width = 120.0, height = 2.0 }", ("shape", Shape));
            Prints("use m = \"m\"\n7 m::mod 4 \\ print\n2 m::^ 3 \\ print\n1 m::- 2 m::* 3 \\ print\n-2 m::^ 2 \\ print", "7 4\n5\n1 6\n-4", ("m", """
                export 'mod', '^', '-', '*'
                func a: int 'mod' b: int => "{a} {b}"
                func a: int '^' b: int => a + b
                func a: int '-' b: int => "{a} {b}"
                func a: int '*' b: int => 6
                """));
            // two modules with the same names
            Prints("use a = \"a\"\nuse b = \"b\"\nlet x: a::t = {. n = 1 }\nlet y: b::t = {. s = \"b\" }\nx print\ny print\n1 a::f \\ print\n1 b::f \\ print", "{. n = 1 }\n{. s = \"b\" }\n2\n3", 
                ("a", "export t, f\ntype t = {. n: int }\nfunc x: int 'f' => x + 1"), ("b", "export t, f\ntype t = {. s: string }\nfunc x: int 'f' => x + 2"));
            Prints("use `next` = \"m\"\n`next`::loop print", "1", ("m", "export `loop`\nlet `loop` = 1"));

            Fails("use \"counter\"\nc::limit print", "line 2, column 1: There is no module named 'c' here. Write for example 'use c = \"path\"' at the beginning.", ("counter", Counter));
            Fails("use \"counter\"\ncounter::limit print", "line 2, column 1: The module \"counter\" is used without a name: write 'limit' alone, or 'use counter = \"counter\"' at the beginning.", ("counter", Counter));
            Fails("use c = \"counter\"\n() c::count \\ print", "line 2, column 4: 'count' is not exported by \"counter\".", ("counter", Counter));
            Fails("use s = \"shape\"\ns::first s::* s::first", "line 2, column 10: '*' is not exported by \"shape\".", ("shape", Shape));
            Fails("use s = \"shape\"\nlet a: s::secret = {. x = 1 }", "line 2, column 8: 'secret' is not exported by \"shape\".", ("shape", Shape));
            Fails("use s = \"shape\"\nlet a: s::area = 1", "line 2, column 1: Unknown type 's::area'.", ("shape", Shape));
            Fails("use c = \"counter\"\nlimit print", "line 2, column 1: There is no variable 'limit' here.", ("counter", Counter));
            Fails("use c = \"counter\"\nlet c::limit = 1", "line 2, column 5: 'c::limit' is what is defined in a module. Here, write a name without '::'.", ("counter", Counter));
            Fails("use c = \"counter\"\nc::limit := 1", "line 2, column 1: 'limit' cannot be modified, as it is defined with 'let'.", ("counter", Counter));
            Fails("use c = \"counter\"\nc:: limit", "line 2, column 1: Expecting the name of what is in the module just after 'c::', for example 'c::draw'.", ("counter", Counter));
            Fails("use c = \"counter\"\nuse c = \"shape\"", "line 2, column 1: There are several modules named 'c'.", ("counter", Counter), ("shape", Shape));
            Fails("use next = \"counter\"", "line 1, column 5: 'next' is a keyword. To use it as a name, write `next`.", ("counter", Counter));
            Fails("use s = \"shape\"\nlet a: s::house = 5", "line 2, column 19: The variable 'a' is of type s::house but the value is of type int.", ("shape", Shape));
            Fails("use s = \"shape\"\nlet a: [s::house] = 5", "line 2, column 21: The variable 'a' is of type [s::house] but the value is of type int.", ("shape", Shape));
            Fails("use s = \"shape\"\nlet a: int-s::tree = 5", "line 2, column 22: The variable 'a' is of type int-s::tree but the value is of type int.", ("shape", Shape));
        }

        private void TestInstructions()
        {
            // the instructions of a module run once, before the ones of the files that use it
            Prints("use \"b\"\nuse \"a\"\n\"main\" print", "a\nb\nmain", ("a", "export ()\n\"a\" print"), ("b", "export ()\nuse \"a\"\n\"b\" print"));
            Prints("use c = \"counter\"\nuse \"other\"\n() c::increment \\ print", "12", 
                ("counter", Counter), ("other", "export ()\nuse \"counter\"\nvar total = 0\n1..=11 loop { total += () increment }"));
            Prints("use \"a\"", "", ("a", "export ()\nlet x = 5"));
            Fails("use \"a\"", "a.ap: line 2, column 1: 'return' is outside of a function.", ("a", "export ()\nreturn 5"));
            Warns("use \"a\"", "a.ap: line 2, column 1: This has no effect, as its value is not used.", ("a", "export ()\n5"));
        }

        private void TestPaths()
        {
            Prints("use \"graphics/shape\"\nx print", "7", ("graphics/shape", "export x\nuse \"color\"\nuse \"../common\"\nlet x = c + d"),
                ("graphics/color", "export c\nlet c = 3"), ("common", "export d\nlet d = 4"));
            Prints("use \"my-shape\"\nlet a: t = {. n = 1 }\na print", "{. n = 1 }", ("my-shape", "export t\ntype t = {. n: int }"));
            Prints("use \"a/shape\"\nuse \"b/shape\"\nlet x: t = {. n = 1 }\nlet y: u = {. m = 1 }\n(x, y) print", "({. n = 1 }, {. m = 1 })", 
                ("a/shape", "export t\ntype t = {. n: int }\ntype v = int"), ("b/shape", "export u\ntype u = {. m: int }\ntype v = string"));

            Fails("use \"nothing\"", $"line 1, column 5: There is no file '{Path.Combine(_folder, "nothing.ap")}'.");
            Fails("use \"shape.ap\"", "line 1, column 5: The path is written without '.ap': \"shape\".", ("shape", Shape));
            Fails("use \"a\\shape\"", "line 1, column 5: Folders are separated by '/': \"a/shape\".", ("shape", Shape));
            Fails("use \"/shape\"", "line 1, column 5: Expecting the path of a file from the folder of this one, for example \"graphics/shape\".", ("shape", Shape));
            Fails("use \"{1}\"", "line 1, column 5: The path of a module cannot contain a value, as it is needed before running the program.");
            Fails("use shape", "line 1, column 10: Expecting the path of a module, for example 'use \"graphics/shape\"' or 'use shape = \"graphics/shape\"'.", ("shape", Shape));
            Fails("use \"shape\" = s", "line 1, column 13: The name of the module is written before the path: 'use name = \"shape\"'.", ("shape", Shape));
            Fails("1 print\nuse \"shape\"", "line 2, column 1: 'use' is written at the beginning of the file, before everything else except 'export'.", ("shape", Shape));
            Fails("use \"a\"", "b.ap: line 2, column 5: The files need each other: a.ap -> b.ap -> a.ap. Put what they share in another file, that both can use.", 
                ("a", "export ()\nuse \"b\""), ("b", "export ()\nuse \"a\""));
            Fails("use \"a\"", "a.ap: line 2, column 5: The files need each other: main.ap -> a.ap -> main.ap. Put what they share in another file, that both can use.", 
                ("a", "export ()\nuse \"main\""));
        }

        private void TestExports()
        {
            Prints("export x\nlet x = 5\nx print", "5");
            Prints("use \"a\"\nx + y \\ print", "3", ("a", "export x,\n  y\nlet x = 1, y = 2"));
            Fails("use \"a\"", "line 1, column 5: \"a\" is not a module, as it does not begin with what it exports. Write for example 'export house, draw' at its beginning, "
                + "or 'export ()' if there is nothing to use.", ("a", "let x = 5"));
            Fails("export x", "line 1, column 8: 'x' is exported but it is not defined in this file.");
            Fails("export count\nvar count = 0", "line 1, column 8: The variable 'count' can change, so only this file can use it. To give its value to the other ones, "
                + "export a function, for example: func () 'getCount' => count");
            Fails("export 'area'\nfunc x: int 'area' => x", "line 1, column 8: Write 'area' without quotes, as it exports everything that has this name.");
            Fails("export +", "line 1, column 8: Write an operator between quotes: '+'.");
            Fails("export x, x\nlet x = 1", "line 1, column 11: 'x' is exported several times.");
            Fails("export", "line 1, column 7: Expecting a name to export, or '()' if there is none.");
            Fails("let x = 1\nexport x", "line 2, column 1: 'export' is written only once, at the very beginning of the file.");
            Fails("use \"a\"\nexport x\nlet x = 1", "line 2, column 1: 'export' is written only once, at the very beginning of the file.", ("a", "export ()"));
        }

        private void TestConflicts()
        {
            const string F = "export f\nfunc x: int 'f' => x";
            const string T = "export t\ntype t = {. x: int }";
            const string X = "export x\nlet x = 1";
            Fails("use \"a\"\nuse \"b\"", "line 2, column 5: The function 'f' for (int) is defined in \"a\" and in \"b\". To distinguish them, give a name to the module: 'use b = \"b\"'.", ("a", F), ("b", F));
            Fails("use \"a\"\nuse \"b\"", "line 2, column 5: The type 't' is defined in \"a\" and in \"b\". To distinguish them, give a name to the module: 'use b = \"b\"'.", ("a", T), ("b", T));
            Fails("use \"a\"\nuse \"b\"", "line 2, column 5: 'x' is defined in \"a\" and in \"b\". To distinguish them, give a name to the module: 'use b = \"b\"'.", ("a", X), ("b", X));
            Fails("use \"a\"\nfunc x: int 'f' => x", "line 2, column 1: The function 'f' for (int) is already defined in a module that is used here. "
                + "Choose another name, or give a name to the module: 'use name = \"path\"', and then write 'name::f'.", ("a", F));
            Fails("use \"a\"\ntype t = int", "line 1, column 5: The type 't' is defined in this file and in \"a\". To distinguish them, give a name to the module: 'use a = \"a\"'.", ("a", T));
            Fails("use \"a\"\nlet x = 1", "line 2, column 1: 'x' is already defined in a module that is used here. "
                + "Choose another name, or give a name to the module: 'use name = \"path\"', and then write 'name::x'.", ("a", X));
            Fails("use \"a\"\nany t func x: t 'g' => x", "line 2, column 5: 't' is already the name of a type. Choose another name for the one that can be anything.", ("a", T));
            Fails("use \"a\"", "a.ap: line 2, column 1: The type 'drawing' is already defined.", ("a", "export ()\ntype drawing = int"));
            // the same module is not a conflict, and a local variable can hide what comes from a module
            Prints("use \"a\"\nuse a = \"a\"\nuse \"a\"\nx + a::x \\ print\nfunc x: int 'g' => x\n5 g \\ print", "2\n5", ("a", X));
        }

        private void TestErrorsInModules()
        {
            const string Formatted = "export f, `next`, '+'\nuse s = \"shape\"\nuse \"counter\"\nfunc a: s::house 'f' -> [s::house] => [a, s::first]\nlet `next` = 1\nfunc a: [int] '+' b: [int] => a ++ b";
            var app = new VMApplication(optimize) { ReadFile = MakeReader([("shape", Shape), ("counter", Counter)]), ProgramFolder = _folder };
            app.RunSource(Formatted);
            Compare("formatting", Formatted, app.ProgramToString().ReplaceLineEndings("\n"));

            Fails("use \"m/a\"", "m/a.ap: line 3, column 3: There is no function 'f' for (int).", ("m/a", "export ()\n\n5 f"));
            Fails("use \"a\"", "a.ap: line 2, column 9: Expression expected.", ("a", "export ()\nlet x = )"));
            Fails("use \"a\"\n5 f \\ print", "a.ap: line 2, column 26: There is no element 5: the list goes from 0 to 1.", ("a", "export f\nfunc x: int 'f' => [1, 2][x]"));
            Fails("use \"a\"", "a.ap: line 3, column 12: The variable 'x' is of type t but the value is of type int.", ("a", "export ()\ntype t = {. x: int }\nlet x: t = 5"));
            Fails("use \"a\"\nlet x: string = y", "line 2, column 17: The variable 'x' is of type string but the value is of type a::t.", 
                ("a", "export y\ntype t = {. x: int }\nlet y: t = {. x = 1 }"));
            Fails("use \"a\"\nyes f", "line 2, column 5: 'f' cannot be used with T = bool: There is no function '*' for (bool, int). It exists for (int, int) or (float, float) or (decimal, decimal) or (percent, percent) or other types.", ("a", "export f\nany T like int func x: T 'f' => x * 2"));
        }

        private void TestConsole()
        {
            var output = RunConsole([("counter", Counter), ("a", "export x\nlet x = 1"), ("b", "export x\nlet x = 2"), ("bad", "export ()\n5 f")],
                "use \"counter\"", "() increment", "() increment", "use c = \"counter\"\n() c::getCount", "use \"a\"\nx", "use \"b\"", "x", "let x = 3", "x",
                "use \"bad\"", "use \"bad\"", "export x", "limit");
            Compare("console", "()\n1\n2\n2\n1\n()\n2\n()\n3\nbad.ap: line 2, column 3: There is no function 'f' for (int).\nbad.ap: line 2, column 3: There is no function 'f' for (int).\n"
                + "line 1, column 1: 'export' is for a file that others use. Everything is already visible here.\n3", output);
        }

        private string RunConsole((string Path, string Source)[] files, params string[] sources)
        {
            var session = new Session(optimize) { ReadFile = MakeReader(files), ProgramFolder = _folder };
            return string.Join("\n", sources.Select(source =>
            {
                try
                {
                    session.RunNext(source);
                    return session.Description ?? "()";
                }
                catch (AppendException e)
                {
                    return e.Describe(source);
                }
            }));
        }

        private static Func<string, string> MakeReader((string Path, string Source)[] files)
            => path => files.FirstOrDefault(f => Path.GetFullPath(Path.Combine(_folder, f.Path + ".ap")) == path).Source 
                ?? throw new FileNotFoundException(path);

        private void Prints(string source, string expected, params (string Path, string Source)[] files)
        {
            var (result, warnings) = Run(source, files);
            Compare(source, expected, result);
            if (warnings != "")
                _failures.Add($"- {source}{Environment.NewLine}  unexpected warning: {warnings}");
        }

        private void Fails(string source, string expected, params (string Path, string Source)[] files)
            => Compare(source, "ERROR " + expected, Run(source, files).Output);

        private void Warns(string source, string expected, params (string Path, string Source)[] files)
            => Compare(source, expected, Run(source, files).Warnings);

        private void Compare(string source, string expected, string actual)
        {
            _count++;
            if (expected != actual)
                _failures.Add($"- {source}{Environment.NewLine}  expected: {expected}{Environment.NewLine}  actual:   {actual}");
        }

        private (string Output, string Warnings) Run(string source, (string Path, string Source)[] files)
        {
            var console = Console.Out;
            var writer = new StringWriter { NewLine = "\n" };
            List<string> warnings = [];
            var app = new VMApplication(optimize) { ReadFile = MakeReader(files), ProgramFolder = _folder, ProgramName = "main", 
                OnWarning = warning => warnings.Add(warning.Describe(source)) };
            Console.SetOut(writer);
            string output;
            try
            {
                app.RunSource(source);
                output = writer.ToString().TrimEnd('\n');
            }
            catch (AppendException e)
            {
                output = "ERROR " + e.Describe(source);
            }
            catch (Exception e)
            {
                output = "CRASH " + e;
            }
            finally
            {
                Console.SetOut(console);
            }
            return (output, string.Join("\n", warnings));
        }
    }
}

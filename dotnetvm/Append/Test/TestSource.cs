using Append.Types;

namespace Append.Test
{
    /// <summary>
    /// Runs programs from their source code
    /// </summary>
    internal class TestSource(bool optimize)
    {
        private readonly List<string> _failures = [];
        /// <summary>
        /// Warnings about the last program
        /// </summary>
        private readonly List<string> _warnings = [];
        private int _count;

        public void DoTest()
        {
            TestExpressions();
            TestInstructions();
            TestLambdas();
            TestCapturedVariables();
            TestFunctionEquality();
            TestListOperations();
            TestLambdaErrors();
            TestLoopFunction();
            TestUnusedComparisons();
            TestWarnings();
            TestConstants();
            TestPipeAfterElse();
            TestStandardLibrary();
            TestLists();
            TestIndexing();
            TestListCopies();
            TestLoopOnValues();
            TestListErrors();
            TestOutcomes();
            TestProtection();
            TestOutcomeErrors();
            TestTags();
            TestTuples();
            TestTagsAsTypes();
            TestChoices();
            TestRecursiveRecords();
            TestTypesInChoices();
            TestRecords();
            TestSameNames();
            TestPatternsInBrackets();
            TestPatternsOutsideOfCases();
            TestNumericGenerics();
            TestCodepointLiterals();
            TestGenerics();
            TestSpecialNumbers();
            TestFallback();
            TestDictionaries();
            TestListPatterns();
            TestPipeAssignment();
            TestSeveralLines();
            TestMissingPipe();
            TestSlice();
            TestTakeAndSkip();
            TestListCalculations();
            TestExpectedResult();
            TestJson();
            TestServer();
            TestLoopIndex();
            TestLoopOnDictionary();
            TestCodepoints();
            TestParsing();
            TestCultures();
            TestCallsWithoutParameters();
            TestFunctionNames();
            TestFiles();
            TestIntAsFloat();
            TestDecimal();
            TestDivision();
            TestPower();
            TestPercent();
            TestUserInput();
            TestSession();
            TestDrawings();
            TestPlay();
            TestFlows();
            TestRandom();
            TestTagContent();
            TestAngle();
            TestMixedNumbers();
            TestProperties();
            TestDefaultFields();
            TestWith();
            TestSeveralDeclarations();
            TestOwnText();
            TestSharedLists();
            TestAmbiguousCalls();
            TestMatch();
            TestTagErrors();
            TestLogic();
            TestStrings();
            TestRawTexts();
            TestHtml();
            TestHtmlRecords();
            TestServeFiles();
            TestRecordToDictionary();
            TestLines();
            TestBytes();
            TestEncodings();
            TestBinaryIntegers();
            TestBinaryFiles();
            TestFunctions();
            TestNestedFunctions();
            TestFormatting();
            TestErrors();

            if (_failures.Count > 0)
                throw new Exception($"{_failures.Count} of {_count} source tests failed:" + Environment.NewLine
                    + string.Join(Environment.NewLine, _failures));
            Console.WriteLine($"TestSource ok ({_count} programs)");
        }

        private void TestExpressions()
        {
            Gives("1 + 2 * 3", "7");
            Gives("(1 + 2) * 3", "9");
            Gives("10 - 3 - 2", "5");
            Gives("5-3", "2");
            Gives("5 -3", "2");
            Gives("5 - -3", "8");
            Gives("-3 + 5", "2");
            Gives("-(2 + 3)", "-5");
            Gives("- -3", "3");
            Gives("var n = 5\nn-1", "4");
            Gives("var n = 5\n-n", "-5");
            Gives("1 +\n2", "3");
            Gives("(\n1 + 2\n)", "3");
            Gives("-9223372036854775806", "-9223372036854775806");
            Gives("1.5 + 2.5", "4.0");
            Gives(".5 * 2.0", "1.0");
            Gives("1e3", "1000.0");
            Gives("7 mod 4", "3");
            Gives("2 >= 2", "yes");
            Gives("2 > 2", "no");
            Gives("2 != 3", "yes");
            Gives("2 = 3", "no");
            Gives("yes", "yes");
            Gives("()", "()");
            Gives("\"say \"\"hi\"\" {{x}}\"", "\"say \"\"hi\"\" {{x}}\"");
            Gives("3.9 int", "3");
            Gives("-3.9 int", "-3");
            Gives("1e30 int", "inf");
            Gives("3 float / 2.0", "1.5");
            Gives("1 < 2 ? 10 else 20", "10");
            Gives("1 > 2 ? 10 else 2 > 1 ? 20 else 30", "20");
            Gives("1 < 2 ?\n10\nelse\n20", "10");
            Gives("1 > 2 ? {\n10\n} else {\n20\n}", "20");
            Gives("1 < 2 ?\n{ 10 }\nelse\n{ 20 }", "10");
        }

        private void TestInstructions()
        {
            Gives("", "()");
            Gives("\n\n1\n\n", "1");
            Warns("1\r\n2", "2", "line 1, column 1: This has no effect, as its value is not used.");
            Warns("1\r2", "2", "line 1, column 1: This has no effect, as its value is not used.");
            Gives("1 /* several\n lines */ + 2", "3");
            Gives("// first\n1 /* a */ + /* b */ 2 // end\n// last", "3");
            Gives("var a: int\na", "0");
            Gives("var s: string\ns", "\"\"");
            Gives("var a: int = 1\na += 2\na *= 5\na -= 1\na", "14");
            Gives("var a = 2.5\na := a + 1.0\na", "3.5");
            Gives("var a = 1\n1 > 2 ? a := 5 else a := 6\na", "6");
            Gives("var i = 0\ni < 3 loop { i += 1 }\ni", "3");
            Gives("var i = 0\ni < 3 loop\n{\n i += 1\n}\ni", "3");
            Gives("var i = 0\nyes loop {\n i += 1\n i > 3 ? break\n}\ni", "4");
            Gives("var i = 0\nvar s = 0\ni < 5 loop {\n i += 1\n i mod 2 = 0 ? next\n s += i\n}\ns", "9");
            Gives("var n = 0\nvar i = 0\ni < 3 loop {\n var j = 0\n yes loop {\n  j += 1\n  n += 1\n  j = 2 ? break\n }\n i += 1\n}\nn", "6");
            // each block has its own variables, set again each time
            Gives("var a = 1\nyes ? {\n var a = 2.5\n a := 3.5\n}\na", "1");
            Gives("var i = 0\nvar s = 0\ni < 3 loop {\n var k: int\n k += 1\n s += k\n i += 1\n}\ns", "3");
            Prints("\"hello\" print\n1 print\n4.0 print\nyes print", "hello\n1\n4.0\nyes\n");
        }

        private void TestLambdas()
        {
            Gives("var f: (int => int) = @x => x + 1\n5 f", "6");
            Gives("var f = @x: int => x + 1\n5 f", "6");
            Gives("var f = @a: int; @b: string => \"{a}{b}\"\n5 f \"x\"", "\"5x\"");
            Gives("var f = () => 7\n() f", "7");
            Gives("var f: (() => int) = () => 7\n() f", "7");
            Gives("var f = @x: int => {\n x > 3 ? return 0\n x\n}\n5 f + 2 f", "2");
            Gives("var f = @x: int => x > 3 ? \"a\" else \"b\"\n5 f ++ 2 f", "\"ab\"");
            Gives("var f = @x: int => (x | 0 -> \"zero\" | _ -> \"other\")\n0 f ++ 2 f", "\"zeroother\"");
            Prints("var f: (int => void) = @x => x print\n5 f", "5\n");
            Gives("var f = @x: int => x > 3\n5 !f", "no");
            Gives("func n: int 'f' g: (int => int) => n g + 1\n5 f @x => x * 2", "11");
            Gives("func n: int 'f' g: (int; int => int); m: int => n g m\n5 f @a; @b => a - b; 3", "2");
            Gives("func n: int 'adder' -> (int => int) => @x => x + n\nvar f = 10 adder\nvar g = 20 adder\n1 f + 1 g", "32");
            Gives("var f = @x: int => @y: int => x * y\nvar g = 3 f\n4 g", "12");
            Gives("func n: int 'f' g: (int => int?) => n g \\ default 0\n5 f @x => x > 3 ? #none else x", "0");
            Gives("func n: int 'f' -> int | err => n < 0 ? #err \"no\" else n\nvar g: (int => (int | err)) = @x => (x f \\ require) + 1\n\"{1 g} {(-1) g}\"", "\"2 #err \"\"no\"\"\"");
            Gives("type t = #a (int => int)\n#a (@x => x + 1) | #a @f -> 2 f", "3");
            Gives("var l: [(int => int)] = [@x => x + 1, 'double']\nfunc x: int 'double' -> int => x * 2\nvar s = 0\nl loop @f { s += 5 f }\ns", "16");
            // a lambda stops before a pipe or a case
            Gives("[1, 2] map @x => x + 1 \\ count", "2");
            Gives("[1, 2] map @x => x + 1 | [2, 3] -> \"yes\" | _ -> \"no\"", "\"yes\"");
            Gives("[1] map @x => x > 0 ? 5 else 6 \\ print\n1", "1");
            Gives("[1] map @x => ([x, x] \\ count)", "[2]");
            Gives("[[1, 2], [3]] map @l => { l \\ map @x => x * 2 \\ count }", "[2, 1]");
            // existing functions
            Gives("func x: int 'double' => x * 2\nvar f = 'double'\n5 f", "10");
            Gives("var f: (int; int => int) = '-'\n5 f 3", "2");
            Gives("var f: (int => int) = '-'\n5 f", "-5");
            Gives("func n: int 'f' g: (int => string) => n g\n5 f 'string'", "\"5\"");
            Gives("func n: int 'fact' -> int => n = 0 ? 1 else n * (n - 1) fact\n[3, 5] map 'fact'", "[6, 120]");
            Gives("func n: int 'sum' a: int -> int => n = 0 ? a else (n - 1) sum (a + n)\nvar f = 'sum'\n10000 f 0", "50005000");
            IsFormatted("var f: (int; int => int)? = #none\nvar g = @a: int; @b: int => a + b\n[1] map (@x => x + 1)\n[1] reduce 0; '+'\nvar h: (() => [int]) = () => []");
            IsFormatted("var f = @x: int => {\n  x\n}\nvar g = @x: int => (x > 1 ? 2 else 3)");
        }

        /// <summary>
        /// A function used as a value keeps the variables as they were
        /// </summary>
        private void TestCapturedVariables()
        {
            Gives("var limit = 4\nvar f = @x: int => x > limit\nlimit := 100\n5 f", "yes");
            Gives("var l = [1]\nvar f = () => l\nl[0] := 2\nl ++= [3]\n\"{() f} {l}\"", "\"[1] [2, 3]\"");
            Gives("var l: [(() => int)]\n1..=3 loop @i { l ++= [() => i * i] }\nvar s = \"\"\nl loop @f { s ++= \"{() f} \" }\ns", "\"1 4 9 \"");
            Gives("var l: [(() => int)]\nvar i = 0\ni < 3 loop {\n i += 1\n l ++= [() => i]\n}\nvar s = \"\"\nl loop @f { s ++= \"{() f}\" }\ns", "\"123\"");
            // through other functions, defined at different levels
            Gives("var a = 1\nfunc () 'g' => a\nvar f = () => () g\nvar h = 'g'\na := 2\n\"{() f}{() h}{() g}\"", "\"112\"");
            Gives("var a = 1\nfunc n: int 'f' -> (int => int) {\n var b = n * 10\n func x: int 'g' => x + a + b\n b += 1\n 'g'\n}\nvar h = 5 f\na := 100\n1000 h", "1052");
            Gives("func n: int 'f' -> (int => int) {\n func x: int 'g' -> int {\n  func y: int 'k' => y + n + x\n  1 k\n }\n @x => x g * 2\n}\nvar h = 5 f\nfunc m: int 'deep' h: (int => int) -> int => m = 0 ? 10 h else (m - 1) deep h\n3 deep h", "32");
            Gives("var a = 1\nvar f = @x: int => {\n var s = 0\n func y: int 'add' { s += y * a }\n x add\n x add\n s\n}\na := 50\n5 f", "10");
            Gives("func n: int 'odd' -> bool => n = 0 ? no else (n - 1) even\nfunc n: int 'even' -> bool => n = 0 ? yes else (n - 1) odd\n[1, 2] map 'even'", "[no, yes]");
            Gives("var f = @x: int => x\nvar g = @x: int => x f + 1\nf := @x => 0\n5 g", "6");
            // recursion through values
            Gives("func n: int 'f' g: (int => int) -> int => n = 0 ? 0 g else (n - 1) f @x => x g + 1\n1000 f @x => x", "1000");
        }

        private void TestListOperations()
        {
            Gives("[1, 2, 3] map @x => x * 2", "[2, 4, 6]");
            Gives("[1, 2] map @x => \"{x}\"", "[\"1\", \"2\"]");
            Gives("1..=3 \\ map @x => [x]", "[[1], [2], [3]]");
            Gives("[1, 2, 3] where @x => x != 2", "[1, 3]");
            Gives("0..<10 \\ where @x => x mod 3 = 0", "[0, 3, 6, 9]");
            Gives("[1, 2, 3] reduce 0; '+'", "6");
            Gives("[1, 2, 3] reduce \"\"; @s; @x => \"{s}{x}\"", "\"123\"");
            Gives("var a: [int]\na reduce 5; '+'", "5");
            Gives("[3, 1, 2] sort '<'", "[1, 2, 3]");
            Gives("[3, 1, 2] sort '>'", "[3, 2, 1]");
            Gives("[\"b\", \"a\", \"\"] sort '<'", "[\"\", \"a\", \"b\"]");
            Gives("var a: [int]\na sort '<' \\ map @x => x", "[]");
            Gives("[1] sort '<'", "[1]");
            Gives("[31, 12, 21, 11, 32] sort @a; @b => a mod 10 < b mod 10", "[31, 21, 11, 12, 32]"); // equal ones keep their order
            Gives("var a = [3, 1]\nvar b = a sort '<'\nb[0] := 9\n\"{a} {b}\"", "\"[3, 1] [9, 3]\"");
            Gives("var a = [[1], [2]]\nvar b = a where @x => yes\nb[0][0] := 9\nvar c = a map @x => x\nc[1][0] := 8\n\"{a} {b} {c}\"", "\"[[1], [2]] [[9], [2]] [[1], [8]]\"");
            Gives("0..<2000 \\ map @x => (x * 7919) mod 2003 \\ sort '<' \\ reduce (-1); @a; @x => x > a ? x else 99999", "2002");
            Gives("[[2, 1], [4, 3]] map @l => { l sort '<' }", "[[1, 2], [3, 4]]");
            Gives("[1, 2] map @x => { [10, 20] map @y => x * y }", "[[10, 20], [20, 40]]");
            // other functions with these names
            Gives("func n: int 'map' m: int => n + m\n5 map 6", "11");
            Gives("func l: [int] 'sort' => l count\n[5, 6] sort", "2");
            // without copying the list each time
            Gives("var a: [int]\n0..<5000 loop @i { a ++= [0..<2 \\ reduce i; '+'] }\na count", "5000");
            Gives("var a: [int]\n0..<5000 loop @i {\n a ++= [i]\n var f = () => i\n a[i] := () f\n}\na count", "5000");
        }

        /// <summary>
        /// An expression after "loop" is a function
        /// </summary>
        private void TestLoopFunction()
        {
            Prints("[1, 2] loop 'print'", "1\n2\n");
            Prints("[\"a\", \"b\"]\n\\ map @x => x ++ \"!\" loop 'print'\n5 print", "a!\nb!\n5\n");
            Prints("1..=2 loop 'print'", "1\n2\n");
            Prints("[1, 2] loop @x => (x * 2) print", "2\n4\n");
            Prints("[1, 2] loop @x: int => { x print }", "1\n2\n");
            Prints("var f = @x: int => x print\n[1, 2] loop f", "1\n2\n");
            Prints("func n: int 'shower' -> (int => void) {\n \"once\" print\n @x => (x + n) print\n}\n[1, 2] loop 10 shower", "once\n11\n12\n");
            Prints("var a: [int]\na loop 'print'\n5 print", "5\n");
            Prints("[[1, 2], [3]] loop @l { l loop 'print' }", "1\n2\n3\n");
            Prints("func l: [int] 'show' { l loop 'print' }\n[[1], [2]] loop 'show'", "1\n2\n");
            Prints("var print = 5\n[1] loop 'print'", "1\n");
            Prints("var show = @x: int => 7 print\nfunc x: int 'show' { x print }\n[1] loop 'show'\n[1] loop show", "1\n7\n");
            // called directly, so it can modify variables
            Gives("var s = 0\nfunc x: int 'add' { s += x }\n[1, 2, 3] loop 'add'\ns", "6");
            Gives("var n = 0\nfunc x: int 'nextOne' -> int {\n n += x\n n\n}\n[1, 2] loop 'nextOne'\nn", "3");
            // the function is chosen before the loop
            Prints("var f = @x: int => x print\nfunc x: int 'change' { f := @y => 0 print }\n[1, 2] loop f\n1 change\n[1] loop f", "1\n2\n0\n");
            IsFormatted("[1] loop 'print'\n[1] loop (@x => x print)\n[1] loop @x {\n  x print\n}");

            Fails("[1] loop 'foo'", "line 1, column 10: There is no function 'foo' for (int).");
            Fails("var s = 0\n[1] loop @x => { s += x }", "line 2, column 18: A lambda cannot modify 's', which is defined outside of it.");
            Fails("[1] loop 5", "line 1, column 10: 'loop' needs a function of type (int => ...) but the value is of type int. Instructions are written between braces.");
            Fails("func x: int 'f' -> int | err => x\n[1] loop 'f'", null);
            Fails("func x: int 'f' -> int | err => x\n[1] loop @x => x f", null);
            Fails("var i = 0\ni < 3 loop 'print'", "line 2, column 1: There is no value to use, as the loop repeats while a condition is true. Instructions are written between braces.");
            Fails("var i = 0\ni < 3 loop i += 1", null);
            Fails("loop 'print'", null);
            Fails("[1] loop @x x print", "line 1, column 13: The instructions of a loop are written between braces: 'loop { ... }'.");
            Fails("yes loop break", "line 1, column 10: The instructions of a loop are written between braces: 'loop { ... }'.");
            Fails("[1] loop 'print' \\ count", null);
        }

        /// <summary>
        /// A pipe after "a ? b else c" applies to the result, whichever branch it comes from
        /// </summary>
        private void TestPipeAfterElse()
        {
            const string f = "func x: int 'inc' => x + 1\n";
            Prints("yes ? \"a\" else \"b\" \\ print", "a\n");
            Prints("no ? \"a\" else \"b\" \\ print", "b\n");
            Prints("yes ? \"a\" else \"b\"\n\\ print\n5 print", "a\n5\n");
            Prints("yes ? \"a\"\nelse \"b\"\n\\ print", "a\n");
            Gives(f + "yes ? 1 else 5 \\ inc \\ inc", "3");
            Gives(f + "yes ? 1 else no ? 2 else 3 \\ inc", "2");
            Gives(f + "no ? 1 else yes ? 2 else 3 \\ inc", "3");
            Gives(f + "yes ? { 1 } else { 5 } \\ inc", "2");
            Gives(f + "yes ? 1 else (5 \\ inc)", "1");
            Gives(f + "yes ? (1 \\ inc) else 5 \\ inc", "3");
            Gives(f + "yes ? { 1 \\ inc } else { 5 \\ inc }", "2");
            Gives(f + "yes ? (1 \\ inc) else 5", "2");
            Gives(f + "var a = yes ? 1 else 5 \\ inc\na", "2");
            Gives(f + "var a = 0\na := yes ? 1 else 5 \\ inc\na", "2");
            Gives(f + "[yes ? 1 else 5 \\ inc, 7]", "[2, 7]");
            Gives(f + "[1, 9] map @x => x > 5 ? 0 else x \\ count", "2");
            Gives(f + "[1, 9] map @x => (x > 5 ? 0 else x \\ inc)", "[2, 1]");
            Gives(f + "1 | 1 -> yes ? 1 else 5 \\ inc | _ -> 0", "2");
            Prints("yes ? [1, 2] else [3] loop 'print'", "1\n2\n");
            Prints("no ? {\n [1, 2]\n} else {\n [3]\n}\nloop 'print'", "3\n");
            Prints("no ? [1] else no ? [2] else [3] loop 'print'", "3\n");
            Prints("no ? \"a\" print else { [3] loop 'print' }", "3\n");
            // without "else" there is no value, so the pipe is inside
            Prints("yes ? \"a\" \\ print\nno ? \"b\" \\ print", "a\n");
            Prints("no ? \"a\" print else yes ? \"b\" \\ print", "b\n");
            Prints("yes ? [1, 2] loop 'print'", "1\n2\n");
            // the same for assignments and returns
            Gives(f + "var a = 0\nyes ? a := 1 else a := 5 \\ inc\na", "1");
            Gives(f + "var a = 0\nno ? a := 1 \\ inc else a := 5 \\ inc\na", "6");
            Gives(f + "func n: int 'g' -> int {\n n > 3 ? return n else return n \\ inc\n}\n[1, 5] map 'g'", "[2, 5]");
            Gives("func n: int 'g' -> int | err => n > 3 ? n else #err \"small\"\nfunc n: int 'h' -> int | err {\n var a = n > 5 ? 9 g else n g \\ require\n a\n}\n\"{1 h \\ recover 7} {8 h \\ recover 7}\"", "\"7 9\"");

            const string message = "A pipe before 'else' needs brackets or braces around the branch.";
            Fails("yes ? \"a\" \\ print else \"b\" \\ print", "line 1, column 11: " + message);
            Fails(f + "yes ? 1 \\ inc else 5", "line 2, column 9: " + message);
            Fails("yes ? \"a\"\n\\ print\nelse 5 print", "line 2, column 1: " + message);
            Fails("yes ? no ? 1 \\ print else 2 print", "line 1, column 14: " + message);
            Fails(f + "[1] map @x => (yes ? x \\ inc else 5)", "line 2, column 24: " + message);
            Gives(f + "func n: int 'g' -> int {\n n > 3 ? return n \\ inc else return 0\n}\n5 g", "6");
            Gives(f + "var a = [0]\nyes ? a[0] := 1 \\ inc else a[0] := 5\na", "[2]");
            Fails(f + "no ? 1 else no ? 2 \\ inc else 3", "line 2, column 20: " + message);
            const string AfterElse = " To have the loop only after 'else', write braces around it: 'else { ... loop ... }'.";
            Fails("yes ? [1] loop 'print' else [2] loop 'print'", "line 1, column 1: The value is of type void or [int] depending on the condition." + AfterElse);
            Fails("no ? 1 print else no ? 2 print else [2] loop 'print'", "line 1, column 19: The value is of type void or [int] depending on the condition." + AfterElse);
            Fails("yes ? 1 print else 2 print loop 'print'", "line 1, column 1: 'loop' applies to a condition, a list, a range, a dictionary or a flow but the value is of type void." + AfterElse);
        }

        /// <summary>
        /// Only what is defined with "var" can be modified
        /// </summary>
        private void TestConstants()
        {
            Gives("let a = 5\na + 1", "6");
            Gives("let a: float = 5.0\na", "5.0");
            Gives("let a: [int] = []\na count", "0");
            Gives("let a = [1, 2]\nvar b = a\nb[0] := 9\nb ++= [3]\n\"{a} {b}\"", "\"[1, 2] [9, 2, 3]\"");
            Gives("var a = [1]\nlet b = a\na[0] := 9\n\"{a} {b}\"", "\"[9] [1]\"");
            Gives("let a = 1\nyes ? {\n var a = 2\n a += 1\n}\na", "1");
            Gives("var s = 0\n1..=3 loop @i {\n let double = i * 2\n s += double\n}\ns", "12");
            Gives("let limit = 3\nfunc x: int 'small' => x < limit\nlet f = @x: int => x + limit\n[1, 5] where 'small' \\ map f", "[4]");
            Gives("func n: int 'f' -> int {\n var n = n\n n += 1\n n\n}\n5 f", "6");
            Gives("[1, 2] map @x => {\n var y = x\n y += 1\n y\n}", "[2, 3]");
            IsFormatted("let a = 5\nlet b: int = 5\nvar c: int");

            const string constant = "'a' cannot be modified, as it is defined with 'let'.";
            Fails("let a = 1\na := 2", "line 2, column 1: " + constant);
            Fails("let a = 1\na += 2", "line 2, column 1: " + constant);
            Fails("let a = [1]\na[0] := 2", "line 2, column 6: " + constant);
            Fails("let a = [[1]]\na[0][0] += 2", "line 2, column 9: " + constant);
            Fails("let a = [1]\na ++= [2]", "line 2, column 1: " + constant);
            Fails("let a = 1\nfunc () 'f' { a := 2 }", "line 2, column 15: " + constant);
            Fails("let a = 1\nvar f = () => { a := 2 }", "line 2, column 17: " + constant);
            Fails("let a", null);
            Fails("let a: int", "line 1, column 11: A constant needs a value: 'let a = ...'.");
            Fails("let a = 1\nlet a = 2", null);
            Fails("var let = 1", null);
            Fails("func n: int 'f' { n += 1 }", "line 1, column 19: The parameter 'n' cannot be modified. Copy it to a variable if needed: 'var copy = n'.");
            Fails("func n: int 'f' m: [int] { m[0] := 1 }", "line 1, column 33: The parameter 'm' cannot be modified. Copy it to a variable if needed: 'var copy = m'.");
            Fails("var f = @x: int => { x := 1 }", "line 1, column 22: The parameter 'x' cannot be modified. Copy it to a variable if needed: 'var copy = x'.");
            Fails("[1] loop @x { x := 1 }", "line 1, column 15: '@x' cannot be modified. Copy it to a variable if needed: 'var copy = x'.");
            Fails("1 | @x -> { x := 1 }", "line 1, column 13: '@x' cannot be modified. Copy it to a variable if needed: 'var copy = x'.");
        }

        private void TestUnusedComparisons()
        {
            const string assignment = "The result of the comparison '=' is not used. Use ':=' to change a value.";
            Fails("var x = 1\nx = 5\nx", "line 2, column 3: " + assignment);
            Fails("var a = [1]\na[0] = 5\na", "line 2, column 6: " + assignment);
            Fails("var p = {. x = 1 }\np.x = 2\np.x", "line 2, column 5: " + assignment);
            foreach (var op in new[] { "=", "!=", "<", "<=", ">", ">=" })
                Fails($"1 {op} 2\n3", $"line 1, column 3: The result of the comparison '{op}' is not used.");

            Fails("func n: int 'show' { n print\n n }\n1 show > 0\n2",
                "line 3, column 8: The result of the comparison '>' is not used.");
            Fails("func n: int 'f' -> void { n < 0 }",
                "line 1, column 29: The result of the comparison '<' is not used.");
            Fails("[1] loop @x { x != 0 }",
                "line 1, column 17: The result of the comparison '!=' is not used.");
            Fails("yes ? 1 <= 2\n3", "line 1, column 9: The result of the comparison '<=' is not used.");
            Gives("var x = 1\nx = 1", "yes");
            Gives("func n: int 'positive' => n > 0\n1 positive", "yes");
            Gives("let ok = 2 >= 1\nok ? 5 else 0", "5");
        }

        private void TestWarnings()
        {
            const string noEffect = "This has no effect, as its value is not used.";
            Warns("var x = 1\nx + 1\nx", "1", "line 2, column 3: " + noEffect);
            Warns("func x: int 'show' { x print }\n[1, 2] loop { 'show' }", "()",
                "line 2, column 15: " + noEffect + " To call the function, write '() show' or 'value show'.");
            Warns("[1] loop @x { @y: int => y }", "()", "line 1, column 15: " + noEffect + " A lambda does nothing until it is called.");
            Warns("func n: int 'f' -> int {\n n\n \"{n}\"\n [n]\n n\n}\n5 f", "5",
                "line 2, column 2: " + noEffect, "line 3, column 2: " + noEffect, "line 4, column 2: " + noEffect);
            Warns("yes ? 5\n6", "6", "line 1, column 7: " + noEffect);
            Warns("yes ? 5 else 1 print\n6", "6", "line 1, column 7: " + noEffect);
            Warns("[1] loop | 1 -> 5 | _ -> ()", "()", "line 1, column 17: " + noEffect);
            Warns("[1] loop 'string'", "()", "line 1, column 10: " + noEffect);
            Warns("var f: (int => void) = @x => x + 1\n5 f", "()", "line 1, column 32: " + noEffect);
            // the rest is not known to be useless
            Gives("var n = 0\nfunc x: int 'add' -> int {\n n += x\n n\n}\n5 add\n5 add + 1\n[5 add]\n[5] map @x => x\nn", "15");
            Gives("var f = @x: int => { x print\n x }\n5 f\n6", "6");
            Gives("func n: int 'f' -> int | err => n < 0 ? #err \"negative\" else n\nfunc n: int 'g' -> int | err {\n n f \\ require\n 1\n}\n5 g \\ recover 0", "1");
            Gives("[1] loop | 1 -> () | _ -> ()", "()");
            Gives("func 'f' { }\n() f\n5", "5");
        }

        private void TestFunctionEquality()
        {
            const string named = "func x: int 'double' => x * 2\nfunc x: int 'twice' => x * 2\n";
            Gives(named + "('double' = 'double', 'double' != 'twice')", "(yes, yes)");
            Gives(named + "let fs = ['double', 'twice']\n(fs has 'double', fs without 'double' \\ count)", "(yes, 1)");
            Gives("let f = @x: int => x\nlet g = f\nlet h = @x: int => x\n(f = f, f = g, f = h, [f] = [@x => x])",
                "(yes, yes, no, no)");
            Prints("let f = @x: int => { x print }\n(f = f) print", "yes\n");
            Fails("let f = @x: int => x\nlet g = @x: string => x\nf = g", null);

            const string adder = "func n: int 'adder' => @x: int => x + n\n";
            Gives(adder + "(2 adder = 2 adder, 2 adder = 3 adder)", "(yes, no)");
            Gives(adder + "let fs = [2 adder, 3 adder, 2 adder]\n(fs has (2 adder), fs without (2 adder) \\ count)", "(yes, 1)");
            Gives(adder + "func f: (int => int) 'wrap' => @x: int => x f\n(2 adder \\ wrap) = (2 adder \\ wrap)", "yes");
            Gives(adder + "({. f = 2 adder } = {. f = 2 adder }, [2 adder] = [3 adder])", "(yes, no)");
            Gives(adder + "let d = [2 adder -> 5, 2 adder -> 9]\n(d count, d[2 adder], d[3 adder])", "(1, #ok 9, #none)");
            Gives(adder + "var d: [(int => int) -> string]\nd[2 adder] := \"two\"\nd[2 adder]", "#ok \"two\"");

            // Sparse frames, multiple scopes, indirect captures and later changes.
            Gives("func unused: int 'make' n: int => @x: int => x + n\nlet d = [1 make 2 -> 3]\nd[9 make 2]", "#ok 3");
            Gives("func n: int 'outer' => @m: int => @x: int => n + m + x\nlet a = 1 outer\nlet b = 2 outer\n"
                + "(2 a = 2 a, 2 a != 3 a, 2 a != 2 b)", "(yes, yes, yes)");
            Gives("func n: int 'nested' -> (int => int) {\n func x: int 'plus' => x + n\n func x: int 'usePlus' => x plus\n 'usePlus'\n}\n"
                + "(1 nested = 1 nested, 1 nested != 2 nested)", "(yes, yes)");
            Gives("var n = 1\nfunc x: int 'add' => x + n\nlet f = 'add'\nn := 2\nlet g = 'add'\n(f = g, 0 f, 0 g)", "(no, 1, 2)");
            Gives("func ns: [int] 'get' => @x: int => ns[x]\nvar a = [1, 2]\nlet f = a get\na[0] := 9\n"
                + "(f = [1, 2] get, f != a get)", "(yes, yes)");

            // Wrappers are created per reference, but denote the same operation.
            Gives("'trim' = 'trim'", "yes");
            Gives("let a: ([int] => int) = 'count'\nlet b: ([int] => int) = 'count'\n(a = b, 'count' = a)", "(yes, yes)");
            Gives("any T func t: T 'keep' => t\nlet f: (int => int) = 'keep'\n(f = 'keep', 'keep' = f)", "(yes, yes)");
            Gives("func x: int 'string' => \"item\"\nlet f: (int => void) = 'print'\nlet g: (int => void) = 'print'\nf = g", "yes");
        }

        private void TestLambdaErrors()
        {
            Fails("var f = @x => x", "line 1, column 9: The type of '@x' is not known here, write it: '@x: type'.");
            Fails("var f: (int => int)", "line 1, column 1: The variable 'f' needs an initial value, as there is no default value for (int => int).");
            Fails("var f: (int => int) = @x => \"a\"", "line 1, column 29: The lambda returns int but the value is of type string.");
            Fails("var f: (int => int) = @x: string => 5", null);
            Fails("var f: (int => int) = @x; @y => 5", null);
            Fails("var f: (void => int) = () => 5", null);
            Fails("var f = @x: int => x\n\"a\" f", "line 2, column 1: The parameter 1 of 'f' is of type int but the value is of type string.");
            Fails("var f = @x: int => x\n1 f 2", "line 2, column 3: The function 'f' is of type (int => int) but the number of parameters here is 2.");
            Fails("@x: int; @x: int => x", null);
            Fails("[1] map @x => { break }", null);
            // variables outside of the function
            Fails("var t = 0\n[1] map @x => { t += x\n x }", "line 2, column 17: A lambda cannot modify 't', which is defined outside of it.");
            Fails("var t = [0]\nvar f = @x: int => { t[0] := x }", "line 2, column 27: A lambda cannot modify 't', which is defined outside of it.");
            Fails("var t = 0\nfunc x: int 'add' { t += x }\n1 add\nvar f = 'add'", "line 4, column 9: The function 'add' cannot be used as a value, because it modifies 't', which is defined outside of it.");
            Fails("var t = 0\nfunc x: int 'add' { t += x }\nvar f = @x: int => { x add }", "line 3, column 9: A lambda cannot call 'add', because it modifies 't', which is defined outside of it.");
            Fails("var t = 0\nvar f = @x: int => { func () 'g' { t := x }\n () g }", null);
            // existing functions
            Fails("var f = 'foo'", "line 1, column 9: There is no function 'foo'.");
            Fails("var f = '+'", "line 1, column 9: There are several functions '+': store it in a variable with a type to choose.");
            Fails("var f: (int => bool) = 'string'", "line 1, column 24: There is no function 'string' of type (int => bool).");
            // operations on lists
            Fails("5 map @x => x", "line 1, column 3: 'map' applies to a list, a range or a dictionary but the value is of type int.");
            Fails("[1] sort", "line 1, column 5: There is no function 'sort' for ([int]). Write for example: a sort '<'.");
            Fails("[1] where @x => x + 1", "line 1, column 19: The lambda returns bool but the value is of type int.");
            Fails("[1] map 5", "line 1, column 9: 'map' needs a function of type (int => ...) but the value is of type int.");
            Fails("[1] map @a; @b => a", "line 1, column 9: 'map' needs a function of type (int => ...).");
            Fails("[1] map 'print'", "line 1, column 5: There is no value to put in the list, use 'loop' instead of 'map'.");
            Fails("[\"a\"] sort '+'", "line 1, column 12: There is no function '+' of type (string; string => bool).");
            Gives("[1, 0] map @x => 10 div x", "[10, inf]");
        }

        private void TestStandardLibrary()
        {
            // Check dispatch as well as results, so two runs of the same path cannot pass unnoticed.
            string[] calls = [
                "[1] at #end 0", "\"hi\" at #end 1",
                "[1] isEmpty", "[1] first", "[1] last", "[1] has 1", "[1] without 1", "[1] dropAt 0",
                "[1] take 1", "[1] skip 1", "[1] takeLast 1", "[1] skipLast 1",
                "\"a\" isEmpty", "\"a\" first", "\"a\" last", "\"a\" takeLast 1", "\"a\" skipLast 1",
                "(1..=2) isEmpty", "var d: [int -> int]\nd isEmpty",
                "1 abs", "1.0 abs", "1 min 2", "1 max 2", "1 clamp 0; 2",
                "\"file\" readLines", "[\"line\"] writeLines \"file\""
            ];
            foreach (var call in calls)
                Compare(call, optimize.ToString(), new TestApplication(optimize).IsOptimized(call).ToString());

            Gives("var a = [[1], [2]]\nvar b = a without [2]\nb[0][0] := 9\n(a, b)", "([[1], [2]], [[9]])");
            Gives("var a = [[1], [2]]\nvar b = a dropAt 0\nb[0][0] := 9\n(a, b)", "([[1], [2]], [[9]])");
            Gives("\"a\U0001F600\U0001F600\" skipLast 2", "\"a\"");

            const string custom = "func xs: [int] 'first' -> int? => #ok 99\n[1] first";
            Compare(custom, "False", new TestApplication(optimize).IsOptimized(custom).ToString());
            Gives(custom, "#ok 99");
            Gives("let f: ([int] => int?) = 'first'\nlet g: ([int] => int?) = 'first'\n(f = g, [5] f)", "(yes, #ok 5)");

            Gives("([1, 2] takeLast inf, [1] skipLast (-inf), [1] takeLast (-1))", "([1, 2], [1], [])");
            Gives("(\"abc\" takeLast inf, \"abc\" skipLast (-1))", "(\"abc\", \"abc\")");
            Fails("[1] skipLast undef", "line 1, column 5: The number of elements cannot be undef.");
            Fails("\"abc\" takeLast undef", "line 1, column 7: The number of elements cannot be undef.");
            Gives("var xs: [int]\n(xs isEmpty, xs first, xs last)", "(yes, #none, #none)");
            Gives("func xs: [int] 'count' => 99\n([1, 2] count, [1, 2] last)", "(99, #ok 2)");
            Gives("func xs: [int] 'at' i: int => 99\n([1] at 0, [1] first)", "(99, #ok 1)");
            Gives("let f: ([int] => int?) = 'first'\nlet g: ([int] => int) = 'count'\n([5] f, [5] g)", "(#ok 5, 1)");
            Gives("func n: int 'plus' native: int => n + native\n1 plus 2", "3");
            Gives("let native = 2\nnative", "2");
            Fails("func path: string 'readText' -> string | err native",
                "line 1, column 1: Only the standard library can declare a native function.");
            Fails("any T func xs: [T] 'count' -> int native",
                "line 1, column 7: Only the standard library can declare a native function.");

            // Even unused declarations must have a matching implementation.
            void Reject(string source, string expected)
            {
                try
                {
                    new TestApplication(optimize).CheckLibrary(source);
                    Compare(source, expected, "accepted");
                }
                catch (CompileException e)
                {
                    Compare(source, expected, e.Message);
                }
            }

            Reject("func x: int 'unknown' -> int native", "No native implementation for func x: int 'unknown' -> int native.");
            Reject("any T func xs: [T] 'count' -> bool native",
                "No native implementation for any T func xs: [T] 'count' -> bool native.");
            Reject("func x: int 'unknown' native", "Declare the return type of the native function 'unknown'.");
        }

        private void TestIndexing()
        {
            Gives("let p = #end 1\nlet a = [10, 20, 30]\n(a[p], a at p, a[#end 0], a at #end 3)", "(20, #ok 20, 30, #none)");
            Gives("var a: [int]\n(a at #end 0, a[0..<0])", "(#none, [])");
            Gives("([1] at #end (-1), [1] at #end undef, [1] at #end inf)", "(#none, #none, #none)");
            Gives("let f: ([int]; #end int => int?) = 'at'\n[5, 6] f #end 1", "#ok 5");
            Gives("var a = [[1], [2]]\nvar b = a[#end 1..=#end 0]\nb[#end 0][#end 0] += 5\n(a, b)",
                "([[1], [2]], [[1], [7]])");
            Gives("let a = [1, 2, 3, 4]\n(a[1 ..= #end 1], a[1 ..< #end 1], a[#end 1 ..< 4], a[4..<4])",
                "([2, 3], [2], [3, 4], [])");
            Gives("let r = 1..=2\n([1, 2, 3] slice r, \"abc\" slice r)", "([2, 3], \"bc\")");
            Gives("([1..=3 -> 4][1..=3], [#end 0 -> 9][#end 0])", "(#ok 4, #ok 9)");
            Gives("var n = 0\nfunc () 'tick' -> int { n += 1\n n }\nlet a = [0, 1, 2, 3][() tick ..= () tick]\n(a, n)", "([1, 2], 2)");

            const string text = "\"a\U0001F600b\"";
            Gives(text + "[1] = #128512", "yes");
            Gives(text + "[#end 1] = #128512", "yes");
            Gives(text + " at #end 1", "#ok \"\U0001F600\"");
            Gives(text + "[1 ..= #end 1]", "\"\U0001F600\"");
            Gives(text + "[#end 1 ..< #end 0]", "\"\U0001F600\"");
            Gives(text + " slice (1..<3)", "\"\U0001F600b\"");
            Gives(text + "[3..<3]", "\"\"");
            Gives("(\"\" at #end 0, \"x\" at #end (-1), " + text + " at #end 3)", "(#none, #none, #none)");
            Gives("\"hello\"[1] except #63", "\"e\"");
            Fails("\"abc\"[3]", "line 1, column 6: Index 3 is out of bounds for this string.");
            Fails("\"abc\"[1..= #end 3]", "line 1, column 6: Index #end 3 is out of bounds for this string.");
            Fails("[1,2][#end 3]", "line 1, column 6: Index #end 3 is out of bounds for a length of 2.");
            Fails("[1,2][1..=0]", "line 1, column 6: The end of the slice is before its start.");
            Fails("[1,2][0..=2]", "line 1, column 6: Index 2 is out of bounds for a length of 2.");
            Fails("[1,2] slice (1..<0)", "line 1, column 7: The end of the slice is before its start.");
            Fails("[1][#end 1.0]", "line 1, column 5: An index must be an int or #end int. This value is of type #end float.");
            Fails("let r = 0..<1\n[1,2][r]", "line 2, column 7: Use 'xs slice r' for a range or write the bounds directly, for example xs[1 ..< 3].");
            TestWriteSlices();
            Fails("var line = \"hi\"\nline[0] := #35", "line 2, column 9: A string cannot be modified by index.");
        }

        private void TestLists()
        {
            Gives("[1, 2, 3]", "[1, 2, 3]");
            Gives("[\n 1,\n 2\n]", "[1, 2]");
            Gives("[-1, 2 * 3]", "[-1, 6]");
            Gives("[\"a\", \"b \"\"\"]", "[\"a\", \"b \"\"\"]");
            Gives("var a: [int]\na", "[]");
            Gives("var a: [int] = []\na count", "0");
            Gives("var a = [10, 20, 30]\na[0] + a[2]", "40");
            Gives("[10, 20][1]", "20");
            Gives("var a = [10, 20, 30]\nvar i = 1\n-a[i + 1]", "-30");
            Gives("[1, 2] ++ [3]", "[1, 2, 3]");
            // the type does not depend on the other lists of the program
            Gives("var a = [1]\n[yes] \\ string", "\"[yes]\"");
            Gives("var a = [[1]]\n[[\"b\"]] count", "1");
            Gives("[1, 2] = [1, 2] & [1, 2] != [1, 3] & [1] != [1, 2]", "yes");
            Gives("[[1], [2, 3]] = [[1], [2, 3]]", "yes");
            Gives("var a = [[1], [2, 3]]\na[1][0]", "2");
            Gives("var a = [1]\na = []", "no");
            Gives("[1, 2] | [] -> 0 | [1, 2] -> 1 | _ -> 2", "1");
            Gives("[5, 6] count", "2");
            Gives("[5, 6] first", "#ok 5");
            Gives("[5, 6] last \\ default 0", "6");
            Gives("var a: [int]\na first", "#none");
            Gives("[5, 6] at 1", "#ok 6");
            Gives("[5, 6] at 2 \\ default 9", "9");
            Gives("[5, 6] at (-1)", "#none");
            Gives("\"{[1, 2]} {[\"a\"]}\"", "\"[1, 2] [\"\"a\"\"]\"");
            Prints("[1, 2] print\n[yes] \\ string \\ print", "[1, 2]\n[yes]\n");
            // changes
            Gives("var a = [1, 2]\na[0] := 5\na[1] += 3\na", "[5, 5]");
            Gives("var a = [[1, 2], [3]]\na[0][1] *= 10\na[1] ++= [4]\na", "[[1, 20], [3, 4]]");
            Gives("var a = [yes, no]\na[0] &= no\na", "[no, no]");
            Gives("var a = [1]\na ++= [2, 3]\na := a ++ a\na", "[1, 2, 3, 1, 2, 3]");
            Gives("var a = [1, 2]\na ++= a\na", "[1, 2, 1, 2]");
            // the index is evaluated once
            Prints("func () 'i' {\n \"i\" print\n 1\n}\nvar a = [1, 2]\na[() i] += 5\na print", "i\n[1, 7]\n");
            // with functions, optional values and tags
            Gives("func l: [int] 'f' i: int -> int => l[i] + l count\n[4, 5] f 1", "7");
            Gives("func n: int 'f' -> [int] => n = 0 ? [] else [n] ++ (n - 1) f\n3 f", "[3, 2, 1]");
            Gives("func n: int 'f' -> [int]? => n = 0 ? #none else [n]\n3 f", "#ok [3]");
            Gives("var a: [int?] = [#ok 1, #none]\na[1]", "#none");
            Gives("var a: [int?] = [#ok 1, #none]\na first", "#ok (#ok 1)");
            Gives("type t = #node (string, [t])\n#node (\"a\", [#node (\"b\", []), #node (\"c\", [])])", 
                "#node (\"a\", [#node (\"b\", []), #node (\"c\", [])])");
        }

        /// <summary>
        /// Changing a variable never changes another one
        /// </summary>
        private void TestListCopies()
        {
            Gives("var a = [1, 2]\nvar b = a\nb[0] := 9\nb ++= [3]\n\"{a} {b}\"", "\"[1, 2] [9, 2, 3]\"");
            Gives("var a = [1, 2]\nvar b = a\na[0] := 9\na ++= [3]\n\"{a} {b}\"", "\"[9, 2, 3] [1, 2]\"");
            Gives("var a = [1]\nvar b = [a, a]\na[0] := 2\nb[0][0] := 3\n\"{a} {b}\"", "\"[2] [[3], [1]]\"");
            Gives("var a = [[1], [2]]\nvar b = a\nb[0][0] := 9\n\"{a} {b}\"", "\"[[1], [2]] [[9], [2]]\"");
            Gives("var a = [[1], [2]]\nvar b = a[0]\na[0][0] := 9\nb ++= [5]\n\"{a} {b}\"", "\"[[9], [2]] [1, 5]\"");
            Gives("var a = [[1]]\nvar b = a ++ a\nb[0][0] := 9\n\"{a} {b}\"", "\"[[1]] [[9], [1]]\"");
            Gives("var a = [[1]]\nvar b = [[0]]\nb ++= a\nb[1][0] := 9\n\"{a} {b}\"", "\"[[1]] [[0], [9]]\"");
            Gives("func l: [int] 'f' {\n var c = l\n c[0] := 9\n c\n}\nvar a = [1]\nvar b = a f\n\"{a} {b}\"", "\"[1] [9]\"");
            Gives("var a = [1]\nfunc () 'f' {\n a[0] := 9\n a\n}\nvar b = () f\nb[0] := 5\n\"{a} {b}\"", "\"[9] [5]\"");
            // a list is evaluated before the change made by the index or the argument
            Gives("var a = [1, 2]\nfunc () 'f' {\n a[0] := 9\n 0\n}\na[() f]", "1");
            Gives("var a = [1, 2]\nfunc () 'f' {\n a[0] := 9\n 0\n}\na at (() f)", "#ok 1");
            Gives("var a = [1, 2]\nfunc () 'f' {\n a ++= [3]\n a\n}\na = (() f)", "no");
            // through tags, optional values and cases
            Gives("type t = #a [int]\nvar x = [1]\nvar y = #a x\nx[0] := 2\ny | #a @l -> {\n var c = l\n c[0] := 3\n}\n\"{x} {y}\"", "\"[2] #a [1]\"");
            Gives("var x: [int]? = #ok [1]\nvar y = x \\ default []\ny[0] := 2\n\"{x} {y}\"", "\"#ok [1] [2]\"");
            Gives("var x: [int]? = #none\nvar d = [1]\nvar y = x \\ default d\ny[0] := 2\n\"{d} {y}\"", "\"[1] [2]\"");
            Gives("var x: [int]? = #ok [1]\nvar y = x \\ require\ny[0] := 2\n\"{x} {y}\"", "\"#ok [1] [2]\"");
            Gives("var x = [[1]]\nvar y = x first \\ require\ny[0] := 2\n\"{x} {y}\"", "\"[[1]] [2]\"");
            Gives("func () 'f' => [1]\nvar a = () f\na[0] := 2\n() f", "[1]");
            // a loop goes through the list as it was at the beginning
            Gives("var a = [1, 2]\na loop @x { a ++= [x * 10] }\na", "[1, 2, 10, 20]");
            Gives("var a = [[1], [2]]\na loop @x {\n var c = x\n c[0] := 5\n}\na", "[[1], [2]]");
            Gives("var i = 0\nvar r: [[int]]\ni < 2 loop {\n var l: [int]\n l ++= [i]\n r ++= [l]\n i += 1\n}\nr", "[[0], [1]]");
        }

        private void TestLoopOnValues()
        {
            Prints("[1, 2] loop @x { x print }", "1\n2\n");
            Prints("[1, 2] loop @x { x print }", "1\n2\n");
            Prints("[1, 2]\n\\ where @x => x > 1 loop @x { x print }", "2\n");
            Prints("1..=2 loop @x { [x] map @y => y * 2 loop @y { y print } }", "2\n4\n");
            Prints("var i = 0\ni < 1 loop { i += 1 }\n5 print", "5\n");
            Prints("1..=3 loop @i { i print }", "1\n2\n3\n");
            Prints("0..<3 loop { \"a\" print }", "a\na\na\n");
            Prints("3..=1 loop @i { i print }", "");
            Prints("var n = 2\n-1..<n + 1 loop @i { i print }", "-1\n0\n1\n2\n");
            Prints("1..=9 loop @i {\n i = 2 ? next\n i = 5 ? break\n i print\n}", "1\n3\n4\n");
            Prints("1..=2 loop @i { 1..=2 loop @j { j = 2 ? next\n \"{i}{j}\" print } }", "11\n21\n");
            Prints("var a: [int | err] = [1, #err \"e\"]\na loop\n| @x: int -> x print\n| #err @m -> m print", "1\ne\n");
            Prints("[1, 5] loop | 1 -> \"one\" print | _ -> \"other\" print", "one\nother\n");
            Prints("var i = 7\n[1] loop @i { i print }\ni print", "1\n7\n");
            Gives("func l: [int] 'find' x: int -> int? {\n 0..<l count loop @i { l[i] = x ? return i }\n #none\n}\n\"{[5, 6] find 6} {[5, 6] find 7}\"", "\"#ok 1 #none\"");
            Gives("func n: int 'f' -> int {\n var s = 0\n 1..=n loop @i { s += i + (i - 1) f }\n s\n}\n4 f", "26");
            Gives("9223372036854775805..=9223372036854775806 \\ count", "2");
            Prints("9223372036854775805..=9223372036854775806 loop @i { i print }", "9223372036854775805\n9223372036854775806\n");
            // ranges are values
            Gives("var r = 1..=4\nr", "1..=4");
            Gives("0..<4 \\ count", "4");
            Gives("(1..=4) list", "[1, 2, 3, 4]");
            Gives("5..<5 \\ list", "[]");
            Gives("func r: range 'f' => r count\n0..=9 \\ f", "10");
            Gives("1..=2 = 1..=2", "yes");
            // without copying the list each time
            Gives("var a: [int]\n0..<20000 loop @i { a ++= [i] }\n0..<20000 loop @i { a[i] += a count }\na[19999]", "39999");
            IsFormatted("var a: [int?] = []\na loop\n| #ok @x -> x print\n| #none -> ()\n0..<a count + 1 loop @i {\n  i print\n}");
            IsFormatted("var a = [[1], [2]]\na[0][1 + 1] += a[1][0]\n([1] ++ [2])[0] print\n(1..=2) count");
        }

        private void TestListErrors()
        {
            Fails("[]", "line 1, column 1: The type of [] is not known here: store it in a variable with a type.");
            Fails("[1, \"a\"]", "line 1, column 5: The element of the list is of type int but the value is of type string.");
            Fails("var a: [int] = [\"a\"]", "line 1, column 17: The element of the list is of type int but the value is of type string.");
            Fails("var a: [int?] = [5]", "line 1, column 18: The element of the list is of type int? but the value is of type int. Write #ok before the value.");
            Fails("var a: [void]", "line 1, column 1: The type '[void]' does not exist, as there is no value.");
            Fails("var a: [foo]", "line 1, column 1: Unknown type 'foo'.");
            Fails("var a: []", null);
            Fails("[1, 2", null);
            Fails("[1, , 2]", null);
            Fails("[, ]", null);
            Fails("var a = [1]\na[]", "line 2, column 2: Expecting one index.");
            Fails("var a = [1]\na[0, 0]", "line 2, column 2: Expecting one index.");
            Fails("var a = [1]\na[\"a\"]", "line 2, column 3: An index must be an int or #end int. This value is of type string.");
            Fails("var a = 1\na[0]", "line 2, column 2: An index applies to a list, a string, bytes or a dictionary but the value is of type int.");
            Fails("var a = [1]\na[0][0] := 1", null);
            Fails("var a = [1]\na[0] := \"a\"", "line 2, column 9: The element of 'a' is of type int but the value is of type string.");
            Fails("[1][0] := 2", null);
            Fails("var a = [1, 2]\na[2]", "line 2, column 2: There is no element 2: the list goes from 0 to 1.");
            Fails("var a = [1, 2]\na[-1]", "line 2, column 2: There is no element -1: the list goes from 0 to 1.");
            Fails("var a: [int]\na[0] := 1", "line 2, column 6: There is no element 0: the list is empty.");
            Fails("var a = [1]\na[3] += 1", null);
            Fails("5 loop { }", "line 1, column 1: 'loop' applies to a condition, a list, a range, a dictionary or a flow but the value is of type int.");
            // after a lambda
            Prints("[2, 1] sort @a; @b => { a < b } loop @x { x print }", "1\n2\n");
            Prints("[2, 1] sort (@a; @b => a < b) loop @x { x print }", "1\n2\n");
            Prints("[2, 1] sort @a; @b => a < b loop @x { x print }", "1\n2\n");
            Prints("[1, 2] map @x => {\n  x * 2\n} loop print", "2\n4\n");
            Prints("[1, 2] map @x => x * 2 loop @y { y print }", "2\n4\n");
            Prints("[1, 2] map @x => x = 1 ? 5 else 6 loop print", "5\n6\n");
            Prints("[1, 2] map @x => x = 1 ? 5 else 6 loop\n| 5 -> \"five\" print\n| _ -> \"other\" print", "five\nother\n");
            Prints("[[1, 2], [3]] map @l => l map @x => x * 2 loop print", "[2, 4]\n[6]\n");
            // inside a lambda
            const string Braces = "To have a loop inside a lambda, write braces around it: '=> { ... loop ... }'.";
            Prints("let f = @l: [int] => { l loop print }\n[1, 2] f", "1\n2\n");
            Prints("let f = () => { yes loop { 1 print\nbreak } }\n() f", "1\n");
            Fails("let f = @l: [int] => l loop print", "line 1, column 24: " + Braces);
            Fails("let f = (@l: [int] => l loop print)", "line 1, column 25: " + Braces);
            Fails("@l: [int] => l loop print", "line 1, column 16: " + Braces);
            Fails("let f = () => yes loop { break }", "line 1, column 19: " + Braces);
            Fails("[1] loop @x => [x] loop print", "line 1, column 20: " + Braces);
            Fails("func l: [int] 'f' g: ([int] => [int]) -> int => 1\n[1] f @l => l loop print", 
                "line 2, column 5: 'loop' applies to a condition, a list, a range, a dictionary or a flow but the value is of type int. The lambda stops before 'loop'. " + Braces);
            // not a function
            const string NoPipe = "Write 'loop' without a pipe.";
            Fails("[1] \\ loop print", "line 1, column 7: " + NoPipe);
            Fails("[1]\n\\ map @x => x\n\\ loop print", "line 3, column 3: " + NoPipe);
            // on the next line
            Prints("[1, 2]\nloop print", "1\n2\n");
            Prints("[3, 1, 2]\n\\ where @x => x > 1\n\\ sort '<'\n\nloop @x {\n x print\n}", "2\n3\n");
            Prints("[1, 2] map @x => { x * 2 }\nloop print", "2\n4\n");
            Prints("var i = 0\ni < 2\nloop { i += 1 }\ni print", "2\n");
            Prints("1 | 1 -> [5, 6]\nloop print\n| _ -> ()", "5\n6\n");
            // without end
            const string Forever = " To repeat forever, write 'yes loop { ... }'.";
            const string NoValue = "'loop' applies to the value before it, for example a condition or a list." + Forever;
            const string VoidValue = "'loop' applies to a condition, a list, a range, a dictionary or a flow but the value is of type void." + Forever;
            Fails("loop { break }", "line 1, column 1: " + NoValue);
            Fails("let a = [1]\nloop print", "line 2, column 1: " + NoValue);
            Fails("[1] loop print\nloop { break }", "line 2, column 1: " + NoValue);
            Fails("1 print\nloop { break }", "line 1, column 3: " + VoidValue);
            Fails("var n = 5\nn > 3 ? {\n 1 print\n}\nloop { break }", "line 3, column 4: " + VoidValue);
            Prints("yes loop\n{\n 1 print\n break }", "1\n");
            IsFormatted("yes loop {\n  break\n}");
            // the value before can have an alternative
            Prints("[1, 2] except [3] loop print", "1\n2\n");
            Prints("[1, 2] map @x => x except [3] loop print", "1\n2\n");
            IsFormatted("no ? [1] else [2] loop 'print'");
            Fails("yes loop @x { }", "line 1, column 1: There is no value to use, as the loop repeats while a condition is true.");
            Fails("[1] loop @x { }\nx", "line 2, column 1: There is no variable 'x' here.");
            Fails("[1] loop | 1 -> ()", "line 1, column 10: Some values are not handled, add a case '| _ -> ...'.");
            Fails("1..5", null);
            Fails("1..=2.5", null);
            Fails("0..<9999999999 \\ list", "line 1, column 18: The range is too long to be a list.");
        }

        private const string _divide = "func a: int 'divide' b: int -> int? => b = 0 ? #none else a div b\n";
        private const string _price = "func age: int 'price' -> int | err {\n age < 0 ? return #err \"age {age}\"\n age < 12 ? 5 else 10\n}\n";

        private void TestProtection()
        {
            // A successful value keeps its representation, even through repeated catches.
            Gives("let x: int | err | err = 3\nx recover 0", "3");
            Gives("let x: int | err = #err \"bad\"\nx except 2", "#err \"bad\"");
            Gives("let x: int | err = #err \"bad\"\nx \\ catch \\ recover 2", "2");
            Gives("let x: int | err = 4\nx \\ catch | #err _ -> 0 | @n -> n + 1", "5");
            Gives("let v: int | string | bool = \"abc\"\nv | @n: int -> n | @b: bool -> 0 | @s -> s count", "3");
            Gives("let v: int | string = 7\nv | 0 -> 0 | @s: string -> s count | @n -> n + 1", "8");
            Gives("let v: int | err = #err \"b\"\nv | #err \"a\" -> 0 | @rest -> rest recover 1", "1");
            Gives("let v: int | err = 7\nv | @n: int -> n | #err _ -> 0", "7");
            Gives("func n: int 'save' -> #done | err => #done\n1 save \\ require\n5", "5");
            Fails("let x: #done | err = #done\nx recover #done", null);
            Fails("1 \\ catch\n2", "line 1, column 5: This can be an error, which is ignored: use 'require' or cases.");
            Fails("1 \\ except 2", "line 1, column 5: Write 'except' without a pipe.");
            Fails("1 except \"x\"", null);
            Fails("1 except @m 3", null);
            Fails("1 except @m { 2 }\nm", null);

            // Protect the complete expression, including a block, a call or an earlier stage.
            const string xs = "let xs = [4, 5]\n";
            Gives(xs + "xs[0] except xs[8]", "4");
            Gives(xs + "1 + xs[8] except 9", "9");
            Gives(xs + "xs[8] \\ catch \\ recover 12", "12");
            Gives(xs + "xs[0] \\ catch \\ recover xs[8]", "4");
            Gives(xs + "xs[9] \\ catch | #err @m -> m | @n -> n string", "\"There is no element 9: the list goes from 0 to 1.\"");
            Gives(xs + "xs[8] except @m { m count }", "There is no element 9: the list goes from 0 to 1.".Length.ToString());
            Gives(xs + "xs[8] except 5 \\ string", "\"5\"");
            Gives(xs + "xs[0] except 5 \\ string", "\"4\"");
            Gives(xs + "{ let n = 2\n n + 3 } \\ string", "\"5\"");
            Gives(xs + "{ let n = xs[8]\n 7 } \\ catch \\ recover 6", "6");
            Gives(xs + "{ let n = xs[0]\n n + 3 } \\ catch \\ recover 6", "7");
            Gives(xs + "var n = 0\n{ n += 1\n n += xs[8] } except { n += 2 }\nn", "3");
            Gives(xs + "(xs[8] except xs[9]) except 10", "10");
            Gives(xs + "func n: int 'read' => 3 + xs[n]\n10 + (8 read except 7) + (0 read)", "24");
            Gives(xs + "let f = @n: int => xs[n]\n10 + (8 f except 7) + (0 f)", "21");
            Gives(xs + "func n: int 'read' -> int | err { xs[n] except @m { return #err m } }\n9 read \\ recover 3", "3");
            Gives(xs + "func n: int 'read' -> int { { return xs[n] } except 4 }\n9 read", "4");
            Gives(xs + "func n: int 'read' -> int { { return xs[n] } except 8 }\n0 read", "4");
            Gives(xs + "var n = 0\n[8, 0, 7] loop @i { n += xs[i] except { next } }\nn", "4");
            Gives(xs + "var n = 0\n[0, 8, 1] loop @i { n += xs[i] except { break } }\nn", "4");
            Prints("3 print \\ catch \\ print", "3\n#done\n");
            Gives(xs + "xs[9] print \\ catch | #done -> 0 | #err _ -> 1", "1");
            Fails(xs + "xs[9] \\ catch \\ require except 0", null);

            Gives(xs + "yes ? xs[8] else 5 except 10", "10");
            Gives(xs + "[0, 9] map @i => xs[i] \\ catch \\ recover [3]", "[3]");
            Gives(xs + "[0, 9] map @i => (xs[i] except 3)", "[4, 3]");
            Gives(xs + "func n: int 'read' -> int => n = 0 ? xs[8] else 1 + ((n - 1) read)\n1 + (10 read except 5)", "6");
            Gives("type state = #waiting | #running | #done\nlet s: state | err = #err \"bad\"\ns recover #waiting", "#waiting");
            Gives("let x: (int?)? = #ok #none\nx require", "#none");
            Gives("let x: int? | err = #ok 3\nx | #err _ -> 0 | @v -> v default 5", "3");
            Gives("let x: int? | err = #none\nx recover [1][2] \\ default 7", "7");
            Gives("let x: int? | err = #err \"bad\"\nx default [1][2] \\ recover 7", "7");
            Gives("let x: int | err = 3\nx \\ catch \\ catch \\ require", "3");
            Fails("let x: int | err = #err \"bad\"\nx require except 5", "line 2, column 3: bad");
            Fails("1 \\ catch | @x -> 0 | #err _ -> 1", null);
            Fails("let x: int | err = #ok 3", null);
            Fails("1 except @m { m := \"bad\"\n 2 }", null);

            // Each fallback removes only its own alternative, in either order.
            const string list = "let values: [int? | err] = [#ok 3, #none, #err \"bad\"]\n";
            Gives(list + "values map @v => (v default 5 \\ recover 7)", "[3, 5, 7]");
            Gives(list + "values map @v => (v recover 7 \\ default 5)", "[3, 5, 7]");
            Gives(list + "values map @v => (v recover 7)", "[#ok 3, #none, #ok 7]");
            Gives(list + "values map @v => (v default 5)", "[3, 5, #err \"bad\"]");
            Gives(list + "func v: int? | err 'inc' -> int? | err => (v require) + 1\nvalues map inc", "[#ok 4, #none, #err \"bad\"]");
            Gives(list + "func v: int? | err 'get' -> int | err => v require \"missing\"\nvalues map get", "[3, #err \"missing\", #err \"bad\"]");
            Fails(list + "func v: int? | err 'get' -> int | err => v require", null);
            Fails(list + "func v: int? | err 'get' -> int? => v require", null);
            Gives(xs + "xs at 9 \\ catch \\ default 6 \\ recover xs[8]", "6");
            Gives(xs + "{ let n = xs[8]\n xs at n } \\ catch \\ default xs[8] \\ recover 7", "7");
            Gives(xs + "func n: int 'read' -> int? { { let v = xs at n \\ require\n v } except 0 }\n8 read", "#none");
        }

        private void TestOutcomes()
        {
            Gives(_divide + "10 divide 2", "#ok 5");
            Gives(_divide + "10 divide 0", "#none");
            Gives(_price + "5 price", "5");
            Gives(_price + "-5 price", "#err \"age -5\"");
            Gives(_divide + "10 divide 2 \\ default 7", "5");
            Gives(_divide + "10 divide 0 \\ default 7", "7");
            Gives(_price + "-1 price \\ recover 7", "7");
            Gives(_price + "5 price \\ recover 7", "5");
            Gives(_price + "20 price | @p: int -> \"{p}\" | #err @m -> m", "\"10\"");
            Gives(_price + "-2 price | @p: int -> \"{p}\" | #err @m -> m", "\"age -2\"");
            Gives(_divide + "10 divide 2 = #ok 5 & 10 divide 0 = #none", "yes");
            Gives("var s: string? = #ok \"a\"\ns := #none\ns \\ default \"b\"", "\"b\"");
            Gives("var c: int? = #none\nc = #none ? c := #ok 3\nc = #none ? c := #ok 4\nc", "#ok 3");
            // #ok can be left out when returning, in every branch
            Gives("func n: int 'f' -> int?\n | 0 -> #none\n | 1 -> 10\n | 2 -> return 20\n | 3 -> #ok 30\n | _ -> { n * 10 }\n"
                + "\"{0 f} {1 f} {2 f} {3 f} {4 f}\"", "\"#none #ok 10 #ok 20 #ok 30 #ok 40\"");
            Gives("func n: int 'f' -> int? => n = 0 ? #none else n = 1 ? 5 else (n - 1) f\n9 f", "#ok 5");
            // #done | err is an action that can fail
            const string save = "func n: int 'save' -> #done | err {\n n < 0 ? return #err \"no\"\n n = 0 ? return #done\n n print\n #done\n}\n";
            Prints(save + "3 save \\ print\n0 save \\ print\n-1 save \\ print", "3\n#done\n#done\n#err \"no\"\n");
            Gives(save + "func () 'g' -> #done | err { #done }\n() g", "#done");

            // #done has nothing to tell, so its case can be omitted if no value is expected
            Prints(save + "3 save | #err @m -> m print\n-1 save | #err @m -> m print\n\"end\" print", "3\nno\nend\n");
            Prints("5 print \\ catch | #err @m -> m print\n\n[1][4] print \\ catch | #err @m -> m print", "5\nThere is no element 4: the list goes from 0 to 0.\n");
            Prints(save + "func n: int 'f' -> int {\n n save | #err _ -> return 0\n\n n + 1\n}\n(5 f, -1 f) print", "5\n(6, 0)\n");
            Prints(save + "let f = @n: int => (n save | #err @m -> m print)\n-1 f\n5 f", "no\n5\n");
            Prints(save + "[1, -1] loop @n {\n n save | #err _ -> next\n\n \"ok\" print\n}", "1\nok\n");
            Prints(save + "3 save | #err @m -> m print | #done -> \"ok\" print", "3\nok\n");
            Fails(save + "let x = 2 save | #err _ -> 5", "line 7, column 11: The value #done is not handled.");
            Fails(save + "func n: int 'f' -> int => n save | #err _ -> return 0", "line 7, column 29: The value #done is not handled.");
            Fails(save + "2 save | #done -> \"ok\" print", "line 7, column 3: The value #err _ is not handled.");
            Fails(save + "2 save | #err \"a\" -> \"ok\" print", "line 7, column 3: The value #err _ is not handled.");
            // another type can have this tag with another meaning
            Fails("type state = #done | #waiting\nlet s: state = #done\ns | #waiting -> 1 print", "line 3, column 1: The value #done is not handled.");
            Gives(save + "func () 'g' -> int | err {\n 0 save \\ require\n 0 - 1 \\ save \\ require\n 5\n}\n() g", "#err \"no\"");
            // require
            const string family = _price + "func a: int 'family' b: int -> int | err => (a price \\ require) + (b price \\ require)\n";
            Gives(family + "3 family 30", "15");
            Gives(family + "3 family (-1)", "#err \"age -1\"");
            Gives(family + "(-2) family (-1)", "#err \"age -2\"");
            Gives(_divide + "func n: int 'f' -> string? => \"{100 divide n \\ require}\"\n(5 f) = #ok \"20\" & 0 f = #none", "yes");
            Gives(_divide + "func n: int 'f' -> string | err => \"{100 divide n \\ require (\"zero \" ++ \"n\")}\"\n0 f", "#err \"zero n\"");
            Gives(_divide + "func n: int 'f' -> float | err => 100 divide n \\ require (\"bad \" ++ (n string)) \\ float\n0 f", "#err \"bad 0\"");
            Gives(_divide + "func n: int 'f' -> int? {\n var i = 0\n i < 5 loop {\n  i += 1\n  1 + (2 * (10 divide (n - i) \\ require))\n }\n i\n}\n\"{9 f} {3 f}\"", "\"#ok 5 #none\"");
            Gives("func o: int? 'f' -> int? => o require + 1\n#ok 4 \\ f", "#ok 5");
            // the message is evaluated only if it is needed
            Prints(_divide + "func () 'm' {\n \"called\" print\n \"m\"\n}\nfunc n: int 'f' -> int | err => 10 divide n \\ require (() m)\n5 f \\ print\n0 f \\ print",
                "2\ncalled\n#err \"m\"\n");
            // only the closest function is left
            Gives(_divide + "func () 'f' -> int | err {\n func n: int 'g' -> int? => 1 divide n \\ require\n 0 g \\ default 8\n}\n() f", "8");
            // in the main program
            Gives(_divide + "10 divide 5 \\ require \\ string", "\"2\"");
            Fails(_price + "-1 price \\ require \\ print", "line 5, column 12: age -1");
            Fails(_divide + "1 divide 0 \\ require", "line 2, column 14: The required value is missing.");
            Fails(_divide + "1 divide 0 \\ require \"zero\"", "line 2, column 14: zero");
            // with types and tags of the program
            Gives("type t = #a t? | #none\n#a (#ok (#a #none))", "#a (#ok (#a #none))");
            Gives("type t = #a int | #none\nfunc () 'f' -> int? => #none\nfunc () 'g' -> t => #none\n(() f) = #none & (() g) = #none", "yes");
            IsFormatted("func n: int? 'f' b: string | err -> int | err {\n  var x: int? = #none\n  n require \"a\"\n}");
            IsFormatted("func () 'g' -> #done | err {\n  #done\n}");
        }

        private void TestOutcomeErrors()
        {
            Fails("func n: int 'f' => n = 0 ? #none else #ok n", null);
            Fails("var x: int? = 5", "line 1, column 15: The variable 'x' is of type int? but the value is of type int. Write #ok before the value.");
            Fails("var x: int?", "line 1, column 1: The variable 'x' needs an initial value, as there is no default value for int?.");
            Fails("var x: int?! = 5", null);
            Fails("var x: int! = 5", null);
            Fails("var x: foo? = #none", "line 1, column 1: Unknown type 'foo'.");
            Fails("func () 'f' -> void? => #none", "line 1, column 1: The type 'void?' does not exist, as there is no value.");
            Fails(_divide + "(1 divide 2) + 1", null);
            Fails(_divide + "1 divide 2 \\ recover 1", "line 2, column 14: There is no function 'recover' for (int?, int). Use 'default' to replace a missing value.");
            Fails(_price + "1 price \\ default 1", "line 5, column 11: There is no function 'default' for ((int | err), int). Use 'recover' to replace an error.");
            Fails(_price + "1 price | @p: int -> p", "line 5, column 3: The value #err _ is not handled.");
            // ignored errors
            const string ignored = "This can be an error, which is ignored: use 'require' or cases.";
            Fails(_price + "1 price\n2", "line 5, column 3: " + ignored);
            Fails(_price + "yes ? 1 price", "line 5, column 9: " + ignored);
            Fails(_price + "func () 'f' -> void => 1 price", "line 5, column 26: " + ignored);
            Fails(_price + "no loop {\n 1 price\n}", "line 6, column 4: " + ignored);
            Fails(_price + "1 | 1 -> 1 price | _ -> 2 price\n2", "line 5, column 12: " + ignored);
            // require
            Fails("5 require", "line 1, column 3: 'require' applies to a type with '?' or 'err' but the value is of type int.");
            Fails(_price + "func n: int 'f' -> int => n price \\ require", 
                "line 5, column 37: 'require' can leave the function 'f' with an error, so its return type must be declared with 'err'.");
            Fails(_price + "func n: int 'f' -> int? => n price \\ require", null);
            Fails(_price + "func n: int 'f' => n price \\ require", null);
            Fails(_divide + "func n: int 'f' -> int | err => n divide 0 \\ require",
                "line 2, column 46: 'require' can leave the function 'f' without value, so its return type must be declared with '?'.");
            Fails(_price + "1 price \\ require \"a\"", "line 5, column 19: The message would replace the one of the error, write 'require' alone.");
            Fails(_divide + "1 divide 0 \\ require 5", "line 2, column 22: The message of 'require' is of type string but the value is of type int.");
            Fails(_divide + "1 divide 0 \\ require \"a\"; \"b\"", null);
            Fails("() require", null);
            Fails("var require = 1", null);
            Fails("func n: int 'require' => n", null);
        }

        private void TestTags()
        {
            const string shape = "type shape = #circle float | #rectangle (float, float) | #empty\n";
            const string tree = "type tree = #empty | #node (tree, int, tree)\n";
            const string area = shape + "func s: shape 'area' -> float\n  | #circle @r -> 3.0 * r * r\n"
                + "  | #rectangle (@w, @h) -> w * h\n  | #empty -> 0.0\n";

            Gives(shape + "#circle 2.5", "#circle 2.5");
            Gives(shape + "#empty", "#empty");
            Gives("type t = #a (int, string, t) | #end\n#a (-1, \"x\", #a (2, \"y\", #end))", 
                "#a (-1, \"x\", #a (2, \"y\", #end))");
            Gives("type t =\n  | #a\n  | #b int\n#b 1", "#b 1");
            Gives("var r = #b 1 = #b 1\ntype t = #a | #b int\nr", "yes");
            Gives(area + "#circle 2.0 \\ area", "12.0");
            Gives(area + "#rectangle (2.0, 3.0) \\ area", "6.0");
            Gives(area + "#empty \\ area", "0.0");
            Gives(area + "var s: shape = #circle 1.0\ns := #empty\n\"{s}: {s area}\"", "\"#empty: 0.0\"");
            Gives("func n: float 'double' => n * 2.0\n" + shape + "#circle (2.0 double)", "#circle 4.0");
            Prints(shape + "#circle 2.5 \\ print", "#circle 2.5\n");
            // equality
            Gives(shape + "#circle 1.0 = #circle 1.0 & #circle 1.0 != #circle 2.0 & #circle 1.0 = #circle 1.0", "yes");
            // the same tag in several types is chosen according to what is expected
            Gives(shape + tree + "var s: shape = #empty\nvar t: tree = #empty\nt = #empty & s = #empty", "yes");
            Gives(shape + tree + "func s: shape 'f' => 1\nfunc n: int 'f' => 2\n#empty \\ f", "1");
            Gives(shape + tree + "func n: int 'f' -> tree => n = 0 ? #empty else #node (#empty, n, #empty)\n0 f", "#empty");
            Gives(shape + tree + "func n: int 'f' -> tree {\n n = 0 ? return #empty\n #node (#empty, n, #empty)\n}\n0 f", "#empty");
            // user functions can replace the ones provided for all types
            Gives(shape + "func s: shape 'string' => \"shape\"\n#empty \\ string", "\"shape\"");
        }

        private void TestTuples()
        {
            Gives("(2, 3)", "(2, 3)");
            Gives("(-1, \"a\", [1, 2], (yes, 2.0))", "(-1, \"a\", [1, 2], (yes, 2.0))");
            Gives("(\n  1 + 1,\n  2\n)", "(2, 2)");
            Prints("(1, \"a\") print\n(1, 2) \\ print", "(1, \"a\")\n(1, 2)\n");
            Gives("(1, 2) = (1, 2) & (1, 2) != (2, 1)", "yes");
            Gives("var a: (int, string) = (1, \"a\")\na := (2, \"b\")\n\"{a}\"", "\"(2, \"\"b\"\")\"");
            Gives("var a: int^3 = (1, 2, 3)\na", "(1, 2, 3)");
            Gives("var a: [int^2] = []\na ++= [(1, 2)]\na ++= [(3, 4)]\na[1]", "(3, 4)");
            Gives("var a: int^2? = #ok (1, 2)\na", "#ok (1, 2)");
            Gives("var a: (int?, int^2) = (#none, (1, 2))\na", "(#none, (1, 2))");
            Gives("var a: ([int], int) = ([], 1)\na", "([], 1)");
            Gives("func p: (int, int) 'sum' => p | (@a, @b) -> a + b\n(1, 2) sum", "3");
            Gives("func p: int^2 'swap' -> int^2\n | (@a, @b) -> (b, a)\n(1, 2) \\ swap", "(2, 1)");
            Gives("func n: int 'divide' d: int => (n div d, n mod d)\n17 divide 5", "(3, 2)");
            Gives("[1, 2] map @x => (x, x * x)", "[(1, 1), (2, 4)]");
            Gives("[(2, \"b\"), (1, \"a\")] sort @p; @q => p string < (q string)", "[(1, \"a\"), (2, \"b\")]");
            Gives("var f: (int^2 => int) = @p => (p | (@a, @b) -> a * b)\n(3, 4) f", "12");
            Prints("[(1, \"a\"), (2, \"b\")] loop\n| (1, @s) -> s print\n| (@n, _) -> n print", "a\n2\n");
            // patterns
            const string axis = "func p: int^2 'f' -> string\n | (0, 0) -> \"origin\"\n | (0, _), (_, 0) -> \"axis\"\n | (< 0, @y) -> \"left {y}\"\n | _ -> \"other\"\n";
            Gives(axis + "\"{(0, 0) f} {(0, 3) f} {(3, 0) f} {(-1, 5) f} {(1, 5) f}\"", "\"origin axis axis left 5 other\"");
            Gives("(yes, no) | (yes, _) -> 1 | (no, yes) -> 2 | (no, no) -> 3", "1");
            Gives("((1, 2), 3) | ((@a, _), @b) -> a + b", "4");
            Gives("var n = 2\n5 | (n + 3) -> 1 | _ -> 2", "1");
            // a tuple is a copy
            Gives("var l = [1]\nvar t = (l, l)\nl[0] := 2\nt | (@a, _) -> {\n var c = a\n c[0] := 3\n}\n\"{l} {t}\"", "\"[2] ([1], [1])\"");
            IsFormatted("var a: (int, [string]) = (1, [\"a\"])\n(1 + 2, (3, 4)) = (3, (3, 4))\na\n| (1, _) -> 1\n| (_, @b) -> 2");

            Fails("var a: (int, int)", "line 1, column 1: The variable 'a' needs an initial value, as there is no default value for (int, int).");
            Fails("var a: (int, int) = (1, 2.0)", "line 1, column 21: The variable 'a' is of type (int, int) but the value is of type (int, float).");
            Fails("(1, )", "line 1, column 5: Expression expected.");
            Fails("(1, ())", "line 1, column 5: There is no value to put in the tuple.");
            Fails("(1, 2) | (1, _) -> 1", "line 1, column 1: The value (_, _) is not handled.");
            Fails("(1, 2) | (@a, @b, @c) -> 1", "line 1, column 10: The value is of type (int, int) but the pattern is a tuple of 3 values.");
            Fails("5 | (@a, @b) -> 1", "line 1, column 5: The value is of type int but the pattern is a tuple of 2 values.");
            Fails("(1, 2) | (@a, _) -> 1 | _ -> 2", "line 1, column 25: This case is never reached, previous ones already handle it.");
            Fails("var a: int^1 = 5", "line 1, column 12: Expecting the number of values after '^', from 2 to 100.");
            Fails("var a: (int, void) = 5", "line 1, column 1: The type '(int, void)' does not exist, as there is no value.");
            Fails("var a = 1\n(a, 2) := (3, 4)", null);
        }

        private void TestTagsAsTypes()
        {
            // a tag does not need to be defined
            Gives("var p = #point (2, 3)\np := #point (4, 5)\np", "#point (4, 5)");
            Gives("#empty", "#empty");
            Gives("#point (2, 3) = #point (2, 3)", "yes");
            Gives("#a (#b 1)", "#a (#b 1)");
            Gives("#a #b 1", "#a (#b 1)");
            Gives("[1, 2] map @x => #square x", "[#square 1, #square 2]");
            Gives("#point (2, 3) | #point (@x, @y) -> x + y", "5");
            Gives("func n: int 'f' => #a n\n1 f", "#a 1");
            // only one value after a tag
            Gives("func n: int 'g' p: #point int^2; m: int => m\n1 g #point (1, 2); 3", "3");
            // the tag is a type
            Gives("func p: #point int^2 'x'\n | #point (@x, _) -> x\n#point (2, 3) \\ x", "2");
            Gives("func p: #point int^2 'f' => 2\nfunc p: #point int^3 'f' => 3\n(#point (1, 2) \\ f) + (#point (1, 2, 3) \\ f) * 10", "32");
            Gives("func () 'f' -> #none => #none\n() f", "#none");
            Gives("func n: int 'f' -> (#a int)? => n = 0 ? #none else #a n\n\"{0 f} {1 f}\"", "\"#none #ok (#a 1)\"");
            Gives("var a: #a int? = #a (#ok 1)\na", "#a (#ok 1)");
            Gives("var l: [#a int] = [#a 1, #a 2]\nl count", "2");
            // names given to types
            const string points = "type point2 = #point int^2\ntype point3 = #point int^3\n";
            Gives(points + "func p: point2 'f' => 2\nfunc p: point3 'f' => 3\n\"{#point (1, 2) \\ f} {#point (1, 2, 3) \\ f}\"", "\"2 3\"");
            Gives(points + "var p = #point (1, 2)\nvar q: point2 = p\nvar r: #point (int, int) = q\nr", "#point (1, 2)");
            Gives("type pair = (int, int)\ntype ids = [id]\ntype id = int\nvar a: pair = (1, 2)\nvar b: ids = [5]\nvar c: id\n\"{a} {b} {c}\"", "\"(1, 2) [5] 0\"");
            Gives("type test = (int => bool)\nfunc n: int 'f' t: test => n t\n5 f @x => x > 3", "yes");
            Gives("type a = #x b\ntype b = [a]\nvar v: a = #x [#x []]\nv", "#x [#x []]");
            Gives("type b = [a]\ntype a = #x b\nvar v: b = [#x []]\nv", "[#x []]");
            // a value can be given to any type that accepts its tag
            const string shape = "type shape = #circle float | #empty\ntype other = #empty | #line int\n";
            Gives(shape + "var c = #circle 1.0\nvar s: shape = c\ns := #empty\n\"{c} {s}\"", "\"#circle 1.0 #empty\"");
            Gives(shape + "func s: shape 'f' => 1\nvar c = #circle 1.0\nc f", "1");
            Gives(shape + "func s: shape 'f' => 1\nfunc c: #circle float 'f' => 2\nvar s: shape = #circle 1.0\n\"{#circle 1.0 \\ f} {s f}\"", "\"2 1\"");
            Gives(shape + "func s: shape 'string' => \"shape\"\nvar e = #empty\ne string", "\"shape\"");
            Gives(shape + "var e = #empty\nvar s: shape = #empty\nvar o: other = e\ns = e & e = s & o = #empty", "yes");
            Gives(shape + "var e = #empty\nvar s: shape = #circle 1.0\nvar r = yes ? e else s\nr := s\nr", "#circle 1.0");
            Gives(shape + "var e = #empty\nvar s: shape = #circle 1.0\nvar r = 1 | 1 -> e | _ -> s\nr := s\nr", "#circle 1.0");
            Gives(shape + "func n: int 'f' -> shape {\n var e = #empty\n n = 0 ? return e\n n = 1 ? #circle 1.0 else (n - 1) f\n}\n\"{0 f} {5 f}\"", "\"#empty #circle 1.0\"");
            Gives(shape + "func n: int 'f' -> shape? {\n var e = #empty\n e\n}\n0 f", "#ok #empty");
            Gives(shape + "var c = #circle 1.0\nvar l: [shape] = [c, #empty]\nl", "[#circle 1.0, #empty]");
            Gives(shape + "var c = #circle 1.0\nvar t: (shape, int) = (c, 1)\nt", "(#circle 1.0, 1)");
            Gives("var x = #ok 5\nvar y: int? = x\nvar z: int | err = 5\ny default 0 + (z recover 0)", "10");
            IsFormatted("type point = #point (int, int)\ntype pair = (int, int)\ntype o = #a | #b [int]\nfunc p: point 'f' q: #a int -> #none => #none\n#point (1, 2) = #point (3, 4)\nvar v: (#a int)? = #none");

            Fails("var p = #point (2, 3)\np := #empty", "line 2, column 6: The variable 'p' is of type #point (int, int) but the value is of type #empty.");
            Fails(shape + "var s = #circle 1.0\ns := #empty", null);
            Fails(shape + "var l = [#circle 1.0, #empty]", null);
            Fails(shape + "var a = yes ? #circle 1.0 else #empty", "line 3, column 9: The value is of type #circle float or #empty depending on the condition.");
            Fails(shape + "func s: shape 'f' => 1\nfunc o: other 'f' => 2\n#empty \\ f", 
                "line 5, column 10: There are several functions 'f' for (#empty): (shape) or (other). Store the value in a variable with a type to choose.");
            Fails(points + "func p: point2 'f' => 1\nfunc p: #point int^2 'f' => 2", "line 4, column 1: The function 'f' is already defined for (#point (int, int)).");
            Fails("type a = #x radius: float", "line 1, column 13: What a tag contains has no name, write only the type: '#tag int', or a record: '#tag {. name: int }'.");
            Fails("type a = [a]", "line 1, column 1: The type 'a' cannot contain itself without a record or a tag.");
            Fails("type a = b\ntype b = a", null);
            Fails("var x = #a ()", null);
            Fails("var p: #point int^2 = #point (1, 2)\np | #point -> 1", "line 2, column 5: The tag #point contains a value of type (int, int), write for example '#point _'.");
            Fails("#empty | #empty _ -> 1", "line 1, column 10: The tag #empty contains no value.");
        }

        private void TestChoices()
        {
            const string types = "type point = #point int^2\ntype circle = #circle (point, int)\n"
                + "type shape = point | circle | #empty\ntype element = shape | #text string\n";
            const string area = types + "func s: shape 'area'\n | #point _ -> 0\n | #circle (_, @r) -> 3 * r * r\n | #empty -> 0\n";
            Gives(area + "#circle (#point (1, 2), 2) \\ area", "12");
            Gives(area + "var c: circle = #circle (#point (1, 2), 2)\nc area", "12");
            Gives(types + "var s: shape = #empty\nvar d: element = s\nd := #text \"a\"\n\"{s} {d}\"", "\"#empty #text \"\"a\"\"\"");
            Gives(types + "var d: element = #text \"a\"\nd | #point _ -> 1 | #circle _ -> 2 | #empty -> 3 | #text _ -> 4", "4");
            Gives(types + "var p = #point (1, 2)\nvar s: shape = p\nvar d: element = #empty\nd := yes ? p else s\ns = d & d = s & p = d", "yes");
            // the order of definitions and of tags does not matter
            Gives("type a = b | #x\ntype b = #y int | #z\nvar v: a = #y 1\nv", "#y 1");
            Gives("type a = #x | #y\ntype b = #y | #x\nvar v: a = #x\nvar w: b = v\nvar l: [a] = [w]\nl", "[#x]");
            Gives("type a = #x | #y\ntype b = #y | #z\ntype c = a | b\nvar v: c = #z\nv", "#z");
            Gives("type a = #x int\ntype b = #x int\ntype c = a | b\nvar v: c = #x 1\nv", "#x 1");
            Gives("type r = int? | #err string\nfunc n: int 'f' -> int? => n\nvar v: r = 1 f\nv := #err \"e\"\nv", "#err \"e\"");
            Gives("type r = #none | #ok int\nfunc n: int 'f' -> r => n = 0 ? #none else n\n(5 f \\ default 1) + (0 f \\ default 1)", "6");
            // types containing themselves
            Gives("type tree = leaf | node\ntype leaf = #leaf\ntype node = #node (tree, tree)\nfunc t: tree 'size' -> int\n | #leaf -> 1\n | #node (@a, @b) -> a size + b size\n"
                + "let n: node = #node (#leaf, #node (#leaf, #leaf))\nn size", "3");
            Gives("type a = #x b | #end\ntype b = #y a | #stop\ntype c = a | b\nvar v: c = #x (#y #end)\nv", "#x (#y #end)");
            Gives("type d = #p (d?, #x [e])\ntype e = #x [e]\nvar v: d = #p (#none, #x [#x []])\nv | #p (_, @x) -> {\n var y: e = x\n y\n}", "#x [#x []]");
            // choices without name
            Gives("func p: (#a int | #b) 'f' => p | #a @n -> n | #b -> 0\n(#a 5 \\ f) + (#b \\ f)", "5");
            Gives(types + "func p: (point | #none) 'f' => 1\nfunc p: shape 'f' => 2\n(#none \\ f) + (#circle (#point (1, 2), 3) \\ f)", "3");
            Gives("var a: (#a | #b)? = #ok #b\nvar b: [(#a | #b)] = [#a, #b]\n\"{a} {b}\"", "\"#ok #b [#a, #b]\"");
            // the most specific function
            const string f = types + "func s: shape 'f' => 1\nfunc d: element 'f' => 2\n";
            Gives(f + "var s: shape = #empty\nvar d: element = s\n[#empty \\ f, s f, d f, #text \"a\" \\ f]", "[1, 1, 2, 2]");
            // lists, tuples and functions
            Gives(types + "var l = [#point (1, 2)]\nvar s: [shape] = l\ns ++= [#empty]\nl[0] := #point (3, 4)\n\"{l} {s}\"", "\"[#point (3, 4)] [#point (1, 2), #empty]\"");
            Gives(types + "var l = [#point (1, 2)]\nvar s: [shape] = [#empty]\ns ++= l\ns ++ l", "[#empty, #point (1, 2), #point (1, 2)]");
            Gives(area + "func l: [shape] 'total' => l map 'area' \\ reduce 0; '+'\nvar c: [circle] = [#circle (#point (1, 2), 1), #circle (#point (1, 2), 2)]\nc total", "15");
            Gives(area + "var c = [#circle (#point (1, 2), 1)]\nc map 'area'", "[3]");
            Gives(area + "var f: (circle => int) = 'area'\nvar g: (shape => int) = 'area'\nf := g\nvar c = #circle (#point (1, 2), 1)\n(c f) + (c g)", "6");
            Gives(area + "var g: (shape => int) = 'area'\n[#empty, #empty] map g", "[0, 0]");
            Prints(area + "[#empty] loop 'print'\nfunc s: shape 'show' => \"{s}\" print\n[#empty] loop 'show'\nvar h = @s: shape => s print\n[#empty] loop h", "#empty\n#empty\n#empty\n");
            Gives(types + "var t = (#empty, [#empty])\nvar u: (shape, [element]) = t\nu", "(#empty, [#empty])");
            IsFormatted("type a = #x int\ntype b = a | #y | int?\nfunc p: a | #z 'f' q: [#x int | #none] -> int => 1\nvar l: b = #y");

            Fails(types + "var d: element = #empty\nvar s: shape = d", "line 6, column 16: The variable 's' is of type shape but the value is of type element.");
            Fails("type a = #x int\ntype b = #x int^2\ntype c = a | b", "line 3, column 1: The tag #x is several times in 'c', with different contents.");
            Fails("type a = #x int | #x string", "line 1, column 1: The tag #x is several times in 'a', with different contents.");
            Fails("type a = b | #x\ntype b = a | #y", "line 1, column 1: The type 'a' cannot contain itself without a record or a tag.");
            Fails("type a = a | #x", "line 1, column 1: The type 'a' cannot contain itself without a record or a tag.");
            Fails("type a = foo | #x", "line 1, column 1: Unknown type 'foo'.");
            Fails(types + "var l: [shape] = []\nvar p: [point] = l", null);
            Fails(area + "var g: (element => int) = 'area'", null);
            Fails(types + "var s: shape = #empty\ns | #point _ -> 1 | #empty -> 2", "line 6, column 1: The value #circle _ is not handled.");
        }

        private void TestRecursiveRecords()
        {
            const string Folder = "type folder = {. name: string, folders: [folder] }\nfunc f: folder 'total' -> int => 1 + (f.folders map total \\ sum)\n"
                + "let a: folder = {. name = \"a\", folders = [{. name = \"b\", folders = [] }, {. name = \"c\", folders = [{. name = \"d\", folders = [] }] }] }\n";
            Gives(Folder + "a total", "4");
            Gives(Folder + "a.folders[1].folders", "[{. name = \"d\", folders = [] }]");
            Gives(Folder + "let b = a with .name = \"z\"\n(b = a, (b with .name = \"a\") = a, b total)", "(no, yes, 4)");
            Gives(Folder + "var b = a\nb.folders[0].name := \"x\"\nb.folders ++= [a]\n(b total, a total, b.folders[0].name)", "(8, 4, \"x\")");
            // a record with the same data can be given
            Gives(Folder + "let b = {. name = \"e\", folders = [a] }\nlet c: folder = b\n(b total, c = b)", "(5, yes)");
            Gives(Folder + "let c: folder | int = {. folders = [a], name = \"e\" }\nc | @f: folder -> f total | @i: int -> i", "5");
            Gives("type person = {. name: string, boss: person? = #none }\nfunc p: person 'top' -> string\n | {. boss = #ok @b } -> b top\n | {. name = @n } -> n\n"
                + "let ada: person = {. name = \"Ada\" }\nlet bob: person = {. name = \"Bob\", boss = #ok ada }\n(bob top, ada)", "(\"Ada\", {. name = \"Ada\", boss = #none })");
            Gives("type t = {. v: int, sub: [string -> t] = [], size -> int => 1 + (sub values \\ map @.size \\ sum) }\n"
                + "let x: t = {. v = 1, sub = [\"a\" -> {. v = 2 }, \"b\" -> {. v = 3, sub = [\"c\" -> {. v = 4 }] }] }\nx.size", "4");
            Gives("type T-tree = {. value: T, children: [T-tree] = [] }\nany T func t: T-tree 'size' -> int => 1 + (t.children map size \\ sum)\n"
                + "let a: int-tree = {. value = 1, children = [{. value = 2 }] }\nlet b: string-tree = {. value = \"b\" }\n(a size, b size)", "(2, 1)");
            Gives("type link = {. value: int, rest: link? }\nvar l: link = {. value = 0, rest = #none }\n1..=50000 loop @i { l := {. value = i, rest = #ok l } }\nlet m = l\n(m = l, m.value)", "(yes, 50000)");

            // through other types
            Gives("type item = folder | file\ntype folder = {. name: string, items: [item] }\ntype file = {. title: string, parent: folder? }\n"
                + "let i: [item] = [{. title = \"t\", parent = #none }, {. name = \"x\", items = [] }]\ni", "[{. title = \"t\", parent = #none }, {. name = \"x\", items = [] }]");
            Gives("type p = {. n: int, c: #none | #some p }\nlet x: p = {. n = 1, c = #some {. n = 2, c = #none } }\nx", "{. n = 1, c = #some {. n = 2, c = #none } }");
            Gives("type a = {. b: [string -> c] }\ntype c = [a]\nlet x: c = [{. b = [\"k\" -> [{. b = [] }]] }]\nx", "[{. b = [\"k\" -> [{. b = [] }]] }]");
            Gives("type blue = {. name: string, inside: [green] }\ntype green = {. name: string, inside: [blue] }\nlet x: blue = {. name = \"a\", inside = [{. name = \"b\", inside = [] }] }\nx",
                "{. name = \"a\", inside = [{. name = \"b\", inside = [] }] }");
            Gives(Folder + "let t = a formatJson\nlet b: folder | err = t parseJson\nb = a", "yes");
            IsFormatted("type folder = {. name: string, folders: [folder] }");

            // identified by its name
            Fails("type a = {. n: int, l: [a] }\ntype b = {. n: int, l: [b] }\nlet x: a = {. n = 1, l = [] }\nlet y: b = x", 
                "line 4, column 12: The variable 'y' is of type b but the value is of type a. The field 'l' is of type [b].");
            Fails("type a = {. n: int, l: [a] }\ntype b = {. n: int, l: [a], c -> int => n }\nlet x: a = {. n = 1, l = [] }\nlet y: b = x", 
                "line 4, column 12: The variable 'y' is of type b but the value is of type a. A type containing itself is different from the other ones.");

            // without end
            Fails("type a = {. b: a }", "line 1, column 1: The type 'a' always needs itself, so it can have no value. The field 'b' could be of type a?.");
            Fails("type a = {. n: int, b: b }\ntype b = {. a: (int, a) }", 
                "line 1, column 1: The type 'a' always needs itself, so it can have no value. The field 'b' could be of type b?.");
            Fails("type T-a = {. v: T, b: T-a }", null);
            Fails("type a = #a a", "line 1, column 1: The type 'a' always needs itself, so it can have no value.");
            Fails("type a = #a a | #b [a]\ntype b = #c b | #d b", "line 2, column 1: The type 'b' always needs itself, so it can have no value.");
            Fails("type a = [string -> a]", "line 1, column 1: The type 'a' cannot contain itself without a record or a tag.");
            Fails("type T-t = {. v: T, l: [[T]-t] }\nlet x: int-t = {. v = 1, l = [] }", "line 1, column 1: The type 't' always needs itself with other types.");
            Fails("type T-t = #a | #b (T, T)-t\nlet x: int-t = #a", "line 1, column 1: The type 't' always needs itself with other types.");

            // choices that both contain themselves
            Fails("type a = int | [a]\ntype b = int | string | [b]\nlet x: a = [1]\nlet y: b = x", "line 4, column 12: The variable 'y' is of type b but the value is of type a.");
        }

        private void TestTypesInChoices()
        {
            const string value = "type value = int | string | [int]\n";
            const string show = value + "func v: value 'show' -> string\n | 0 -> \"zero\"\n | < 0 -> \"negative\"\n | @n: int -> \"int {n + 1}\"\n"
                + " | \"\" -> \"empty\"\n | @s: string -> \"string \" ++ s\n | @l: [int] -> \"list of {l count}\"\n";
            Gives(show + "[0 show, -3 show, 5 show, \"\" show, \"a\" show, [1, 2] show]", 
                "[\"zero\", \"negative\", \"int 6\", \"empty\", \"string a\", \"list of 2\"]");
            Gives(value + "var v: value = 5\nv := \"a\"\nv", "\"a\"");
            Gives(value + "var l: [value] = [1, \"a\", [2]]\nl", "[1, \"a\", [2]]");
            Gives(value + "var l: [value] = [1, 2]\nl ++= [\"a\"]\nl[0] := []\nl", "[[], 2, \"a\"]");
            Prints(value + "var v: value = \"a\"\nv print\nv := 1\nv print\n\"{v}\" print", "a\n1\n1\n");
            Gives("func v: (int | string) 'f' => v | _: int -> 1 | _: string -> 2\n\"{5 f}{\"a\" f}\"", "\"12\"");
            Gives("func v: (bool | float) 'f' => v | yes -> 1 | no -> 2 | @x: float -> 3\n[yes f, no f, 2.5 f]", "[1, 2, 3]");
            // comparison
            Gives(value + "var v: value = 5\nvar w: value = \"a\"\n[v = 5, 5 = v, v = 6, v = \"a\", v = w, w != v, w = \"a\", v = [5]]", "[yes, yes, no, no, no, yes, yes, no]");
            Gives(value + "var n = 5\n(5 | n -> 1 | _ -> 2) + (n = 5 ? 10 else 20)", "11");
            Gives(value + "var n = 5\nvar v: value = 5\nv | n -> 1 | != 0 -> 2 | _ -> 3", "1");
            // with tags and other choices
            const string mixed = "type point = #point int^2\ntype a = int | point\ntype b = a | string | #none\n";
            Gives(mixed + "func v: b 'f' -> int\n | @n: int -> n\n | #point (@x, _) -> x * 10\n | @s: string -> 100\n | #none -> 0\nvar x: a = 5\n[x f, #point (2, 3) \\ f, \"a\" f, #none \\ f]", "[5, 20, 100, 0]");
            Gives(mixed + "func v: b 'f' -> string\n | @x: a -> \"a {x}\"\n | @x: (string | #none) -> \"other {x}\"\n[5 f, #point (2, 3) \\ f, \"a\" f, #none \\ f]", 
                "[\"a 5\", \"a #point (2, 3)\", \"other a\", \"other #none\"]");
            Gives(mixed + "func v: b 'f' -> int\n | @p: point -> 1\n | _ -> 2\n[5 f, #point (2, 3) \\ f]", "[2, 1]");
            Gives("type r = int | #err string\nfunc n: int 'f' -> r => n < 0 ? #err \"negative\" else n\n\"{1 f} {(-1) f}\"", "\"1 #err \"\"negative\"\"\"");
            // a type containing itself
            const string json = "type nested = int | string | [nested] | #null\n";
            Gives(json + "var j: nested = [1, \"a\", [2, #null, []]]\nj", "[1, \"a\", [2, #null, []]]");
            Gives(json + "func j: nested 'sum' -> int\n | @n: int -> n\n | @l: [nested] -> l map 'sum' \\ reduce 0; '+'\n | _ -> 0\n[1, \"a\", [2, [3, 4]], #null] \\ sum", "10");
            // tuples, optional values, functions
            Gives("func v: (int | int^2 | int^3) 'f' => v | @a: int -> a | (@a, @b) -> a + b | (@a, _, 0) -> a | _: int^3 -> 0\n[5 f, (1, 2) f, (7, 1, 0) f, (7, 1, 1) f]", "[5, 3, 7, 0]");
            Gives("var v: (int | string)? = #ok 5\nvar w = v \\ default \"a\"\nv := #none\n\"{w} {v \\ default \"a\"}\"", "\"5 a\"");
            Gives("var t: ((int | string), int) = (\"a\", 1)\nt := (2, 3)\nt | (@n: int, @m) -> n + m | _ -> 0", "5");
            Gives("var v: (int | (int => int)) = @x => x + 1\nv | @n: int -> n | @f: (int => int) -> 5 f", "6");
            Gives("var f: ((int | string) => int) = @v => (v | @n: int -> n | _ -> 0)\n[1, 2] map f", "[1, 2]");
            Gives("[1, 2] map @x: int => x + 1", "[2, 3]");
            // brackets are only needed when nothing else tells where the type ends
            Gives("let l: [int | string] = [1, \"a\"]\nlet m: [(int | string)] = l\nm", "[1, \"a\"]");
            Gives("let l: [int => int] = [@x => x + 1, @x => x * 2]\nlet m: [(int => int)] = l\nm map @f => 5 f", "[6, 10]");
            Gives("let l: [int; int => int] = ['+', '-']\nl map @f => 5 f 3", "[8, 2]");
            Gives("let l: [() => int] = [() => 5]\nl map @f => () f", "[5]");
            Gives("let t: (int | string, int => int) = (\"a\", @x => x + 1)\nt | (_, @f) -> 5 f", "6");
            Gives("let t: (int; int => int, int) = ('+', 3)\nt | (@f, @n) -> 5 f n", "8");
            Gives("var v: int | string = 5\nv := \"a\"\nv", "\"a\"");
            Gives("type test = (int => bool)\nlet l: [test] = [@n => n > 0, 'even']\nfunc n: int 'even' -> bool => n mod 2 = 0\nl map @f => 5 f", "[yes, no]");
            Gives("type op = (int; int => int)\ntype make = (() => op)\nlet m: make = () => '-'\nlet o = () m\n5 o 3", "2");
            Gives("func f: (int => int) 'twice' n: int => n f \\ f\n(@x => x * 3) twice 2", "18");
            // choice in the header of a function
            Gives("func v: int | string 'f' w: int | string; n: int -> int | string => n = 0 ? v else w\n\"{5 f \"a\"; 0}{5 f \"a\"; 1}\"", "\"5a\"");
            Gives("func n: int 'f' -> int | #none\n | 0 -> #none\n | _ -> n\n\"{0 f} {1 f}\"", "\"#none 1\"");
            Gives("let f = @v: int | string => (v | @n: int -> n | _ -> 0)\n(5 f) + (\"a\" f)", "5");
            const string nextLine = "After the type that is returned, '|' adds another type. Write the cases on the next line.";
            Fails("func n: int 'f' -> int | 0 -> 1", "line 1, column 26: " + nextLine);
            Fails("func n: int? 'f' -> int | #none -> 1 | #ok @n -> n", "line 1, column 33: " + nextLine);
            Fails("func n: int 'f' -> 5", null);
            // choice and function
            Gives("var f: ((int | string) => int) = @v => (v | @n: int -> n | _ -> 0)\n(5 f) + (\"a\" f)", "5");
            Gives("var f: (int => (int | string)) = @n => n > 3 ? 5 else 6\n5 f | @n: int -> n | _ -> 0", "5");
            Gives("var f: ((int | string); int => int) = @v; @n => (v | @m: int -> m - n | _ -> n)\n(5 f 3) + (\"a\" f 3)", "5");
            Gives("var f: (int => (int => int)) = @a => @b => a - b\nlet g = 5 f\n3 g", "2");
            Gives("var f: ((int => int) => int) = @g => 5 g\n(@x => x + 1) f", "6");
            Gives("var v: int | (int => int) = @x => x + 1\nv | @n: int -> n | @f: (int => int) -> 5 f", "6");
            Gives("type v = int | (string => int) | (() => int)\nfunc v: v 'f' => v | @n: int -> n | @g: (string => int) -> \"a\" g | @g: (() => int) -> () g\nlet g: v = @s: string => 2\nlet h: v = () => 3\n[1 f, g f, h f]", "[1, 2, 3]");
            Gives("let l: [(int => int) | string] = [\"a\", @x => x + 1]\nl map @v => (v | @s: string -> 0 | @f: (int => int) -> 5 f)", "[0, 6]");
            const string both = "Brackets are needed to have both '|' and '=>', for example '(int | string) => int' or 'int | (string => int)'.";
            Fails("var f: (int | string => int) = 5", "line 1, column 22: " + both);
            Fails("let l: [int => int | string] = []", "line 1, column 13: " + both);
            Fails("let l: [int | string; int => int] = []", "line 1, column 27: " + both);
            Fails("var f: (int => int => int) = 5", "line 1, column 20: Brackets are needed to have several '=>', for example 'int => (int => int)' for a function that returns a function.");
            const string inBrackets = "The type of a function is in brackets here, for example '(int => bool)'.";
            Fails("type op = int; int => int", "line 1, column 14: " + inBrackets);
            Fails("type op = int => int", "line 1, column 15: " + inBrackets);
            Fails("type op = () => int", "line 1, column 11: " + inBrackets);
            Fails("type v = int | string => int", "line 1, column 23: " + inBrackets);
            Fails("var f: int => int = @x => x", "line 1, column 12: " + inBrackets);
            Fails("var f: () => int = () => 5", "line 1, column 8: " + inBrackets);
            Fails("let l: [int | string] = 5", "line 1, column 25: The variable 'l' is of type [int | string] but the value is of type int.");
            Fails("let l: [int => int] = 5", "line 1, column 23: The variable 'l' is of type [int => int] but the value is of type int.");
            Fails("var f: (int -> bool) = @n => n > 0", "line 1, column 13: The type of a function is written with '=>', for example '(int => bool)'.");
            Fails("func n: int 'f' f: (int; int -> bool) => 1", "line 1, column 30: The type of a function is written with '=>', for example '(int => bool)'.");
            Fails("let l: [int; int] = []", "line 1, column 17: Expecting => token.");
            // values of lists keep a precise type, so that they can be recognized
            const string lists = "type c = #c int\ntype s = c | #e\ntype v = int | [s]\nfunc x: v 'f' => x | _: int -> 1 | @l: [s] -> 2\n";
            Gives(lists + "let l: [c] = [#c 1]\nlet a: v = l\nlet m: [[s]] = [l]\nlet n: [[c]] = [l]\nlet o: [[s]] = n\n[a f, l f, m[0] f, o[0] f]", "[2, 2, 2, 2]");
            Fails(lists + "let n: [[c]] = [[#c 1]]\nlet o: [v] = n", null);
            Gives(lists + "let n = [1, 2]\nlet o: [v] = n\no map 'f'", "[1, 1]");
            // the most specific function
            Gives("func v: (int | string) 'f' => 1\nfunc n: int 'f' => 2\nlet v: (int | string) = 5\n[v f, 5 f, \"a\" f]", "[1, 2, 1]");
            Prints("func v: (int | string) 'print' {\n v | @n: int -> \"int {n}\" print | @s: string -> s print\n}\nlet v: (int | string) = 5\nv print\n5 print", "int 5\n5\n");
            // without choice
            Gives("5 | @n: int -> n", "5");
            Gives("(1, 2) | (@a: int, _: int) -> a", "1");
            Gives("(yes ? 5 else 6) | (@n: int) -> n", "5");
            Gives("type a = int\ntype b = int | a\nvar x: b = 5\nx + 1", "6");
            IsFormatted("type op = (int => int)\nlet l: [int; int => int] = ['+']\nlet m: [int | string] = [1]\nlet t: (int | string, bool) = (1, yes)\nvar f: (int => int) = @x => x\nvar g: ((int | string) => int) = @v: int | string => 1\nfunc f: (int => int) 'f' v: int | string -> int | #none => 1\ntype a = int | (string => int) | #x");
            IsFormatted("type a = int | [string] | #x\nvar v: int | string = 5\nv\n| @n: int -> n\n| _: string -> 0");

            const string v5 = "var v: (int | string) = 5\n";
            Fails(v5 + "v + 1", "line 2, column 3: There is no function '+' for ((int | string), int). It exists for (int, int) or (float, float) or (decimal, decimal) or (percent, percent) or other types.");
            Fails(v5 + "var n: int = v", "line 2, column 14: The variable 'n' is of type int but the value is of type (int | string).");
            Fails(v5 + "v := 2.5", "line 2, column 6: The variable 'v' is of type (int | string) but the value is of type float.");
            Fails(v5 + "v | @n: int -> n", "line 2, column 1: The value _: string is not handled.");
            Fails(v5 + "v | 0 -> 0 | _: string -> 1", "line 2, column 1: The value _: int is not handled.");
            Fails(v5 + "v | _: int -> 0 | 5 -> 1 | _ -> 2", "line 2, column 19: This case is never reached, previous ones already handle it.");
            Fails(v5 + "v | _: int -> 0 | _: string -> 1 | _ -> 2", "line 2, column 36: This case is never reached, previous ones already handle it.");
            Fails(v5 + "v | _: float -> 0 | _ -> 2", "line 2, column 5: The value is of type (int | string), so it cannot be of type float.");
            Fails("5 | _: string -> 0 | _ -> 2", "line 1, column 5: The value is of type int, so it cannot be of type string.");
            Fails("var v: (bool | int) = 5\nv | yes -> 1 | _: int -> 2", "line 2, column 1: The value no is not handled.");
            Fails("var v: (int | string)", "line 1, column 1: The variable 'v' needs an initial value, as there is no default value for (int | string).");
            // comparing different types is still a mistake
            Fails(v5 + "1 = \"a\"", null);
            Fails("type a = int | void", "line 1, column 1: There is no value of type void to have in a choice.");
            Fails("type a = int | int", "line 1, column 1: The type int is several times in 'a'.");
            Fails("type a = int | a", "line 1, column 1: The type 'a' cannot contain itself without a record or a tag.");
            Fails("5 | @n: -> 1", null);
        }

        private void TestRecords()
        {
            const string ada = "type person = #person {. name: string, age: int }\nvar ada: person = #person {. name = \"Ada\", age = 36 }\n";
            Gives("{. x = 3, y = 4 }", "{. x = 3, y = 4 }");
            Gives("{. x = 3, y = 4 }.y", "4");
            Gives("var p = {.x = 3, y = 4}\np.x + p.y", "7");
            Gives("var p = {.\n  x = 3\n  y = 4,\n\n  z = 5\n}\np", "{. x = 3, y = 4, z = 5 }");
            Gives(ada + "ada", "#person {. name = \"Ada\", age = 36 }");
            Gives(ada + "ada.name ++ \"{ada.age + 1}\"", "\"Ada37\"");
            // the order does not matter
            Gives("var p = {. x = 3, y = 4 }\np := {. y = 5, x = 6 }\n\"{p} {p = {. y = 5, x = 6 }} {p != {. y = 5, x = 6 }}\"", "\"{{. x = 6, y = 5 }} yes no\"");
            Gives("func p: {. a: int, b: string } 'f' => p.b\n{. b = \"x\", a = 1 } f", "\"x\"");
            Prints("func n: int 'f' -> int {\n n print\n n\n}\nvar p = {. x = 1, y = 2 }\np := {. y = 3 f, x = 4 f }\np print", "3\n4\n{. x = 4, y = 3 }\n");
            // a keyword is a name between backticks
            Gives("var p = {. `type` = 1, `next` = 2 }\np.`next` := 5\np.`type` + p.`next`", "6");
            Gives("{. `next` = 2, `area` = 3 }", "{. `next` = 2, area = 3 }");
            Gives("type t = {. value: int, `next`: [t2], sum -> int => value + (`next` map @.x \\ reduce 0; '+') }\ntype t2 = {. x: int }\n"
                + "let r: t = {. value = 1, `next` = [{. x = 2 }] }\nr.sum", "3");
            Gives("type t = {. a: int, `next` -> int => a + 1, c -> int => `next` * 2 }\nlet r: t = {. a = 1 }\nr details", "\"{{. a = 1, `next` => 2, c => 4 }}\"");
            Gives("type T-t = {. `type`: T, `else`: [T] }\nlet r: int-t = {. `type` = 1, `else` = [2] }\nr | {. `type` = @`type` } -> `type`", "1");
            Gives("var `let` = 1\n`let` := `let` + 1\nlet normal = `let`\nnormal", "2");
            Gives("func `loop`: int '`next`' `var`: int -> int => `loop` + `var`\n1 `next` 2", "3");
            Gives("func a: int '`next`' -> int => a + 1\n([1] map `next`, [1] map '`next`', [1] map @`yes` => `yes` + 1)", "([2], [2], [2])");
            Gives("func a: int '`next`' -> bool => a = 1\n1 !`next`", "no");
            Gives("type `type` = #a int | #b\nlet x: `type` = #a 1\nlet l: [`type`] = [x]\nl", "[#a 1]");
            Gives("[1, 2]\n  | [@`next`, ...@`else`] -> (`next`, `else`)\n  | _ -> (0, [])", "(1, [2])");
            Gives("[1, 2] loop @`next` { `next` print }", "()");
            Fails("let r = {. next = 1 }", "line 1, column 12: 'next' is a keyword. To use it as a name, write `next`.");
            Fails("type t = {. type: int }", "line 1, column 13: 'type' is a keyword. To use it as a name, write `type`.");
            Gives("var p = {. `type` = 1, `next` = {. `else` = 2 } }\np.type += 1\np.next.else := 5\n(p.type, p.next.else, p.`next`.else, [p] map @.next.else)", "(2, 5, 5, [5])");
            Gives("let c = {. `next` = @x: int => x + 1 }\n(5 c.next, 5 \\ c.next, [5] map c.next)", "(6, 6, [6])");
            Gives("type t = {. a: int, `next` -> int => a + 1 }\nlet r: t = {. a = 1 }\nr.next mod 2 = 0 ? r.next else 0", "2");
            Fails("let r = {. a = 1 }\nr.next", "line 2, column 2: There is no field 'next' in {. a: int }.");
            Fails("let next = 1", "line 1, column 5: 'next' is a keyword. To use it as a name, write `next`.");
            Fails("func next: int 'f' => 1", "line 1, column 6: 'next' is a keyword. To use it as a name, write `next`.");
            Fails("func a: int 'next' => 1", "line 1, column 14: 'next' is a keyword. To use it as a name, write `next`.");
            // '@' is enough to tell that it is a name, but it is then read with backticks
            Gives("[1] map @next => `next` + 1", "[2]");
            Gives("let {. `type` = @type } = {. `type` = 5 }\n`type`", "5");
            Gives("[1, 2]\n  | [@next, ...@else] -> (`next`, `else`)\n  | _ -> (0, [])", "(1, [2])");
            const string Hidden = " There is a value named 'next' here: to use it, write `next`.";
            Fails("[1] map @next => next + 1", "line 1, column 18: 'next' is outside of a loop." + Hidden);
            Fails("[1] loop @next { next print }", "line 1, column 23: Unexpected token 'print'" + Hidden);
            Fails("[1] loop @type { type print }", "line 1, column 18: A type must be defined outside of blocks." + Hidden.Replace("next", "type"));
            Fails("[1] map @type => type * 2", "line 1, column 18: Instruction expected." + Hidden.Replace("next", "type"));
            Fails("[1] map @else => 1 + else", "line 1, column 22: Right operand expected." + Hidden.Replace("next", "else"));
            Fails("var `next` = 1\nlet a = next", "line 2, column 9: Expression expected." + Hidden);
            Warns("[1] loop @next { next }", "()", "line 1, column 18: 'next' is an instruction for the loop." + Hidden);
            Fails("let `next = 1", "line 1, column 5: Expecting a name between backticks, for example `next`.");
            Fails("let `a b` = 1", "line 1, column 5: Expecting a name between backticks, for example `next`.");
            // changes
            Gives(ada + "ada.age := 40\nada.age += 1\nada.name ++= \"!\"\nada", "#person {. name = \"Ada!\", age = 41 }");
            Gives("var a = {. x = 1 }\nvar b = a\nb.x := 2\n\"{a.x}{b.x}\"", "\"12\"");
            Gives(ada + "var bob = ada\nbob.name := \"Bob\"\nlet l = [ada, bob]\nada.age := 1\nl map @p => p.name ++ (p.age string)", "[\"Ada36\", \"Bob36\"]");
            Gives("var a = {. l = [1, 2] }\nvar b = a\nb.l[0] := 5\nb.l ++= [3]\nlet c = b.l\nb.l[1] := 6\n[a.l, b.l, c]", "[[1, 2], [5, 6, 3], [5, 2, 3]]");
            Gives("var l = [{. x = 1 }, {. x = 2 }]\nlet m = l\nl[1].x := 5\nl[0] := {. x = 4 }\n(l, m)", "([{. x = 4 }, {. x = 5 }], [{. x = 1 }, {. x = 2 }])");
            Gives("var a = {. s = {. x = 1, y = 2 }, t = 3 }\nlet b = a.s\na.s.x := 7\nlet c = a\na.s.y += 8\n[a.s, b, c.s]", "[{. x = 7, y = 10 }, {. x = 1, y = 2 }, {. x = 7, y = 2 }]");
            Gives("var a = (#p {. x = 1 }, 2)\nvar r = (a | (@p, _) -> p)\nr.x := 5\n(a, r)", "((#p {. x = 1 }, 2), #p {. x = 5 })");
            Gives("var a = {. x = 1 }\nlet f = () => a.x\na.x := 2\n[() f, a.x]", "[1, 2]");
            Gives("var a = {. x = 1 }\nfunc p: {. x: int } 'f' {\n var q = p\n q.x += 1\n q\n}\n[a f, a, (a f) f]", "[{. x = 2 }, {. x = 1 }, {. x = 3 }]");
            Gives("var a = {. x = 1 }\nfunc () 'inc' {\n a.x += 1\n}\n() inc\n() inc\na", "{. x = 3 }");
            Gives("var l = [{. x = 1 }]\nl loop @p {\n l[0].x += 1\n var q = p\n q.x := 9\n}\nl", "[{. x = 2 }]");
            Gives("var a: (int | {. x: int }) = 5\na := {. x = 2 }\na | _: int -> 0 | {. x = @x } -> x", "2");
            Gives("type tree = #empty | #node {. left: tree, value: int, right: tree }\nfunc t: tree 'sum' -> int\n | #empty -> 0\n | #node @n -> n.left sum + n.value + n.right sum\n#node {. value = 1, left = #empty, right = #node {. value = 2, left = #empty, right = #empty } } \\ sum", "3");
            // types
            Gives("let r: {. x: int, f: int => int } = {. x = 5, f = @n => n + 1 }\nlet f = r.f\nr.x f", "6");
            Gives("type p = {. id: int | string, tags: [int] }\nvar a: p = {. tags = [], id = \"a\" }\na.id := 5\na", "{. id = 5, tags = [] }");
            Gives("type c = #c int\ntype s = c | #e\nlet a = {. s = #c 1 }\nvar b: {. s: s } = a\nb.s := #e\n(a, b)", "({. s = #c 1 }, {. s = #e })");
            Gives(ada + "var o: person? = #ok ada\nlet n = (o \\ default #person {. age = 0, name = \"?\" }).name\nn", "\"Ada\"");
            Gives("type person = #person {. person: int }\nlet a: person = #person {. person = 1 }\na.person", "1");
            Gives("var p = {. x = 1 }\n\"{p.x}{ {. y = 2 } }\"", "\"1{{. y = 2 }}\"");
            // patterns
            Gives(ada + "ada | #person {. name = @n } -> n", "\"Ada\"");
            Gives(ada + "func p: person 'f' -> string\n | #person {. age < 18 } -> \"minor\"\n | #person {. name = \"Ada\", age = @a } -> \"Ada {a}\"\n | #person {. age = 18, name = @n } -> n\n | _ -> \"?\"\n[ada f, #person {. name = \"B\", age = 18 } \\ f, #person {. name = \"B\", age = 1 } \\ f, #person {. name = \"B\", age = 19 } \\ f]", "[\"Ada 36\", \"B\", \"minor\", \"?\"]");
            Gives("{. a = yes, b = no } | {. a = no } -> 1 | {. b = yes } -> 2 | {. a = yes, b = no } -> 3", "3");
            Gives("type v = {. x: int } | {. x: int, y: int } | int^2 | int^3\nfunc v: v 'f' => v | {. x = @x } -> x | {. x = @x, y = @y } -> x + y | (@a, _) -> a | (@a, _, _) -> a\n[{. x = 1 } f, {. y = 5, x = 1 } f, (3, 0) f, (4, 0, 0) f]", "[1, 6, 3, 4]");
            Gives("type v = {. x: int } | {. y: int } | int^2 | int^3\nlet l: [v] = [{. x = 1 }, {. y = 1 }, (1, 1), (1, 1, 1)]\n[l[0] = l[1], l[1] = l[2], l[2] = l[3], l[3] = l[3]]", "[no, no, no, yes]");
            IsFormatted("type person = #person {. name: string, test: int => bool, id: int | string }\nvar p = {. x = 3, y = [1] }\np.x := 4\np.y[0] += p.x\n{. x = yes ? 1 else 2 }.x print\np\n| {. x = 0 } -> 1\n| {. x > 5, @y } -> y[0]\n| _ -> 3");
            // errors
            Fails(ada + "ada.agee", "line 3, column 4: There is no field 'agee' in #person {. name: string, age: int }.");
            Fails(ada + "ada.agee := 5", "line 3, column 10: There is no field 'agee' in #person {. name: string, age: int }.");
            Fails(ada + "ada.age := \"a\"", "line 3, column 12: The field 'age' is of type int but the value is of type string.");
            Fails(ada + "let bob = ada\nbob.age := 5", "line 4, column 9: 'bob' cannot be modified, as it is defined with 'let'.");
            Fails("let n = 5\nn.x", "line 2, column 2: There is no field 'x' as the value is of type int.");
            Fails(ada + "var o: person? = #none\no.name", "line 4, column 2: There is no field 'name' as the value is of type (#person {. name: string, age: int })?. Use cases to know what it contains.");
            Fails(ada + "ada := #person {. name = \"Bob\" }", "line 3, column 8: The variable 'ada' is of type #person {. name: string, age: int } but the value is of type #person {. name: string }. The field 'age' is missing.");
            Fails("var p: {. x: int } = {. x = 1, y = 2 }", "line 1, column 22: The variable 'p' is of type {. x: int } but the value is of type {. x: int, y: int }. There is no field 'y'.");
            Fails("var p: {. x: int } = {. z = 1 }", "line 1, column 22: The variable 'p' is of type {. x: int } but the value is of type {. z: int }. There is no field 'z', but 'x' is missing.");
            Fails("var p: {. x: int } = {. x = \"a\" }", "line 1, column 22: The variable 'p' is of type {. x: int } but the value is of type {. x: string }. The field 'x' is of type int.");
            Fails("var p: {. x: int }", "line 1, column 1: The variable 'p' needs an initial value, as there is no default value for {. x: int }.");
            Fails("{. x = 1, x = 2 }", "line 1, column 11: There are several fields named 'x'.");
            Fails("{. x: 1 }", "line 1, column 5: The value of a field is written after '=', for example '{. age = 36 }'.");
            Fails("var p: {. x = int } = 5", "line 1, column 13: The type of a field is written after ':', for example '{. age: int }'.");
            Fails("{. }", "line 1, column 1: An empty record needs a type where every field has a default value.");
            Fails("{. x = 5.}", "line 1, column 10: Expecting the name of a field.");
            Fails("{. x = 1", "line 1, column 9: Expecting } token.");
            Fails(ada + "ada | #person {. agee = 5 } -> 1", "line 3, column 15: There is no field 'agee' in {. name: string, age: int }.");
            Fails(ada + "ada | #person {. age = 5 } -> 1", null);
            Fails("{. a = yes, b = no } | {. a = no } -> 1 | {. b = yes } -> 2", "line 1, column 1: The value {. a = yes, b = no } is not handled.");
            Fails("{. a = 1 } | {. a = _ } -> 1 | _ -> 2", "line 1, column 32: This case is never reached, previous ones already handle it.");
            Fails("type v = {. x: int, a: int } | {. x: int, b: int }\nfunc v: v 'f' => v | {. x = @x } -> x", "line 2, column 22: Several types have these fields: {. x: int, a: int } and {. x: int, b: int }. Mention the other fields, or write '@name: type'.");
        }

        /// <summary>
        /// Fields having the same name as their value, written once: "{. name }" and "{. @name }"
        /// </summary>
        private void TestSameNames()
        {
            const string Ada = "let name = \"Ada\", age = 36\n";
            Gives(Ada + "{. name, age }", "{. name = \"Ada\", age = 36 }");
            Gives(Ada + "{. name, age = 5 }", "{. name = \"Ada\", age = 5 }");
            Gives(Ada + "{. age = 5, name }", "{. age = 5, name = \"Ada\" }");
            Gives(Ada + "{.\n  name\n  age\n}", "{. name = \"Ada\", age = 36 }");
            Gives(Ada + "{. name\n  age = 5 }", "{. name = \"Ada\", age = 5 }");
            Gives(Ada + "{. a = {. name } }", "{. a = {. name = \"Ada\" } }");
            Gives(Ada + "\"{ {. age } }\"", "\"{{. age = 36 }}\"");
            Gives("func name: string 'f' age: int => {. name, age }\n\"Tim\" f 5", "{. name = \"Tim\", age = 5 }");
            Gives("type t = {. x: float, y: int = 2, z -> int => y + 1 }\nlet x = 1.5\nlet r: t = {. x }\n(r, r.z)", "({. x = 1.5, y = 2 }, 3)");
            Gives("let text = \"a < b\"\n<< {text} >> fillHtml {. text }", "#html \"a &lt; b\"");
            Gives("let x = 5\nlet r = {. x = 1, y = 2 }\nr with {. x, y += 1 }", "{. x = 5, y = 3 }");
            Gives("let `next` = 1\n{. `next` } | {. @next } -> `next` + 1", "2");
            // patterns
            Gives("{. x = 1, y = 2 } | {. @x, @y } -> (x, y)", "(1, 2)");
            Gives("{. x = 1, y = 2 } | {. @x, y > 5 } -> x | {. y = @a, @x } -> a * 10 + x", "21");
            Gives("{. x = 1, y = 2 } | {.\n  @x\n  @y\n} -> x + y", "3");
            Gives("#p {. x = 1, y = 2 } | #p {. @y } -> y", "2");
            Gives("{. a = {. x = 1 } } | {. a = {. @x } } -> x", "1");
            Gives("func {. @x: int, @y: int } 'sum' => x + y\n{. x = 1, y = 2 } sum", "3");
            Gives("func {. @x: int, y = _: int } 'f' => x\n{. x = 1, y = 2 } f", "1");
            Gives("any T func {. @x: T, @y: T } 'swap' => {. x = y, y = x }\n{. x = 1, y = 2 } swap", "{. x = 2, y = 1 }");
            Gives("let {. @x } = {. x = 1, y = 2 }\nx", "1");
            Gives("[{. x = 1, y = 2 }] map {. @x, @y } => x + y", "[3]");
            Prints("[{. x = 1, y = 2 }] loop {. @x, @y } { \"{x}{y}\" print }", "12\n");
            Gives("type v = {. x: int | string }\nlet r: v = {. x = 1 }\nr | {. @x: int } -> x | _ -> 0", "1");
            IsFormatted("let x = 3\nlet r = {. x, y = x }\nr with {. x, y += 1 }\nr\n| {. @x, y > 5 } -> x\n| {. x = @y } -> y");
            IsFormatted("func {. @x: int, y = @z: int } 'f' => x + z\n{. x = 1, y = 2 } f");
            // errors
            Fails("{. name }", "line 1, column 4: There is no variable 'name' here.");
            Fails("let a = {. b = 1 }\n{. a.b }", "line 2, column 5: Write the name of the field before its value: 'b = a.b'.");
            Fails("let a = {. b = {. c = 1 } }\n{. x = 1, a.b.c }", "line 2, column 12: Write the name of the field before its value: 'c = a.b.c'.");
            Fails("let a = {. b = 1 }\n{. a.b + 1 }", "line 2, column 5: Write the name of the field before its value: 'name = a.b ...'.");
            Fails("let x = 1\n{. x y }", "line 2, column 6: Expecting '='.");
            Fails("let x = 1\n{. x, x = 2 }", "line 2, column 7: There are several fields named 'x'.");
            Fails("let x = 1\n{. @x }", "line 2, column 4: The name of a field is written without '@' when it is not inside a pattern: 'x'.");
            Fails("type t = {. @x: int }", "line 1, column 13: The name of a field is written without '@' when it is not inside a pattern: 'x'.");
            Fails("type t = {. x }", "line 1, column 15: The type of a field is written after ':', for example '{. age: int }'.");
            Fails("{. x = 1 } | {. x } -> 2", "line 1, column 17: In a pattern, the name given to a value starts with '@': '{. @x }'.");
            Fails("{. x = 1 } | {. @x, x = 2 } -> 2", "line 1, column 21: There are several fields named 'x'.");
            Fails("{. x = 1 } | {. @x > 1 } -> 2 | _ -> 1", "line 1, column 17: The name of a field is written without '@' before '>': 'x > ...'.");
            Fails("{. x = 1 } | {. @x = @y } -> y", "line 1, column 17: The name of a field is written without '@' before '=': 'x = ...'.");
            Fails("{. x = 1 } | {. @y } -> y", "line 1, column 14: There is no field 'y' in {. x: int }.");
        }

        /// <summary>
        /// A pattern can be between brackets, in particular as the parameter of a lambda
        /// </summary>
        private void TestPatternsInBrackets()
        {
            Gives("[{. x = 1, y = 2 }] map ({. @x, @y }) => x + y", "[3]");
            Gives("[{. x = 1, y = 2 }] map ({. x = @a }) => a", "[1]");
            Gives("[(1, 2)] map ((@a, @b)) => a + b", "[3]");
            Gives("{. x = 1 } | ({. @x }) -> x", "1");
            Gives("[1, 2] | ([@a, ...]) -> a | _ -> 0", "1");
            // expressions
            Gives("[3, 4, 9] map @n => (n | ((1 + 2)) -> \"a\" | ((1 + 2)) + 1 -> \"b\" | ((1 + 2) * 3) -> \"c\" | _ -> \"d\")", "[\"a\", \"b\", \"c\"]");
            const string Parameter = "The parameter of a lambda starts with '@', for example '@x => x + 1'.";
            Fails("[1] map (x) => x", "line 1, column 9: " + Parameter);
            Fails("[1] map (5) => 1", "line 1, column 9: " + Parameter);
            Fails("[1, 2] reduce 0; (x); (y) => x + y", "line 1, column 23: " + Parameter);
        }

        private void TestPatternsOutsideOfCases()
        {
            Gives("func #point (@ax: int, @ay: int) 'plus' #point (@bx: int, @by: int) => #point (ax + bx, ay + by)\n#point (1, 2) \\ plus #point (3, 4)", "#point (4, 6)");
            Gives("func {. x = @ax: int, y = @ay: int } 'plus' {. x = @bx: int, y = @by: int } => {. x = ax + bx, y = ay + by }\n{. x = 1, y = 2 } plus {. y = 3, x = 9 }", "{. x = 10, y = 5 }");
            Gives("type shape = #circle float | #empty\nfunc _: shape 'area' -> float\n | #circle @r -> r * r\n | _ -> 0.0\n#circle 2.0 \\ area", "4.0");
            Gives("func (@a: int, @b: int) 'f' -> int\n | (0, _) -> 100 + b\n | _ -> a + b\n[(0, 2) f, (1, 2) f]", "[102, 3]");
            Gives("func #circle @r: float 'area' => 3.0 * r * r\n#circle 2.0 \\ area", "12.0");
            Gives("func n: int 'f' (@a: int, _: int); _: string => n + a\n1 f (2, 3); \"a\"", "3");
            Gives("func (@a: (int | string), @b: (int => int)) 'f' => (a, 5 b)\n(\"a\", @x => x + 1) f", "(\"a\", 6)");
            Gives("func (@n: int, @acc: int) 'g' -> int => n = 0 ? acc else (n - 1, acc + n) g\n(100000, 0) g", "5000050000");
            Gives("func (@a: int, @b: int) 'f' {\n func x: int 'inner' => x + a * b\n let g = @y: int => y + b\n [5 inner, 1 g]\n}\n(2, 3) f", "[11, 4]");
            Gives("func (@l: [int], _: int) 'f' {\n var m = l\n m[0] := 9\n (l, m)\n}\n([1, 2], 3) f", "([1, 2], [9, 2])");
            Gives("[(1, 2), (3, 4)] map (@x, @y) => x * y", "[2, 12]");
            Gives("[#p (1, 2), #p (3, 4)] map #p (@x, _) => x", "[1, 3]");
            Gives("[#c 1, #c 2] map (#c @r) => r + 1", "[2, 3]");
            Gives("[{. x = 1, y = 2 }] map {. x = @a } => a", "[1]");
            Gives("[1, 2] map _ => 0", "[0, 0]");
            Gives("[(1, 2), (3, 4)] reduce (0, 0); (@a, @b); (@c, @d) => (a + c, b + d)", "(4, 6)");
            Gives("let f = (@x: int, @y: int) => x + y\nlet g = @n: int; (@x: int, _: int) => x + n\nlet h: (int^2 => int) = (@x, _) => x\n[(1, 2) f, 1 g (5, 6), (1, 2) h]", "[3, 6, 1]");
            Gives("func f: (int => int) 'twice' g: (int => int) => 5 f \\ g\n[(@x => x + 1) twice @y => y * 2, (@x => x + 1) twice (@y => y * 2)]", "[12, 12]");
            Gives("func n: int 'f' g: (int => int) => n g\nfunc n: int 'f' m: int; g: (int => int) => n g + m\n5 f (3); @x => x * 2", "13");
            Gives("var s = 0\nvar l = [(1, 2), (3, 4), (5, 6)]\nl loop (@a, @b) {\n a = 1 ? next\n a = 5 ? break\n s += b\n}\ns", "4");
            Gives("var s = 0\n[#c 1, #c 2] loop #c @r { s += r }\n[{. x = 1, y = 2 }] loop {. y = @a }\n{ s += a }\ns", "5");
            Gives("func a: int 'divide' b: int => (a div b, a mod b)\nlet (@quotient, @rest) = 17 divide 5\n\"{quotient}, {rest}\"", "\"3, 2\"");
            Gives("let {. name = @n, size = (@w, _) } = {. name = \"A\", size = (3, 4) }\n(n, w)", "(\"A\", 3)");
            Gives("let (@a: int?, @b: int) = (#ok 1, 2)\n(a \\ default 5) + b", "3");
            Gives("let (@a, @b) = (1, 2)\nfunc () 'g' => a + b\n[() g, [1] map (@x => x + a) \\ at 0 \\ default 0]", "[3, 2]");
            IsFormatted("func #point (@x: int, _: int) 'f' (@a: (int => int), @b: int); _: int | string\n  => 1\nlet (@x, @y) = (1, 2)\n[(1, 2)] map ((@a, @b) => a)\n[#c 1] map ((#c @r) => r)\n[1] map (_ => 0)\n[(1, 2)] loop (@a, @b) {\n  a print\n}\nlet f = @n: int; (@a: int, _: int) => a");
            Fails("func #point int^2 'f' => 1", "line 1, column 13: Expecting a name and a type, as the parameters tell the types that a function accepts: '@name: type'.");
            Fails("func #point (x: int, y: int) 'f' => 1", "line 1, column 14: The name of a value starts with '@' in a pattern: '@x: type'.");
            Fails("func #point (@x, @y: int) 'f' => 1", "line 1, column 14: The type of '@x' is needed, as the parameters tell the types that a function accepts: '@x: type'.");
            Fails("func (@x: int, 0) 'f' => 1", "line 1, column 16: Expecting a name and a type, as the parameters tell the types that a function accepts: '@name: type'.");
            Fails("func @x: int 'f' => 1", "line 1, column 6: The name of a parameter is written without '@' when it is not inside a pattern: 'x: type'.");
            Fails("func (@x: int) 'f' => 1", "line 1, column 6: Write a parameter without brackets: 'name: type'.");
            Fails("func x: int 'f' (@x: int, _: int) => 1", "line 1, column 18: There are several captures named '@x'.");
            Fails("func (@x: int, _: int) 'f' {\n x := 5\n}", "line 2, column 2: '@x' cannot be modified. Copy it to a variable if needed: 'var copy = x'.");
            Fails("func _: void 'f' => 1", "line 1, column 1: A parameter cannot be void.");
            Fails("type t = #a int | #b int\nlet l: [t] = [#a 1]\nl map (#a @x) => x", "line 3, column 7: All the values must be accepted here, but #b _ is not. Use cases to distinguish them.");
            Fails("let (@x, 0) = (1, 2)", "line 1, column 5: All the values must be accepted here. Use cases to distinguish them.");
            Fails("let (@x, @y) = 5", "line 1, column 5: The value is of type int but the pattern is a tuple of 2 values.");
            Fails("let x = 1\nlet (@x, @y) = (1, 2)", "line 2, column 1: The variable 'x' is already defined in this block.");
            Fails("var (@x, @y) = (1, 2)", "line 1, column 5: Use 'let' to name the values that a value contains.");
            Fails("let f = (@x, @y) => x", "line 1, column 9: The type of '(@x, @y)' is not known here, write the type of each value: '@name: type'.");
            Fails("yes loop (@a, @b) { }", "line 1, column 1: There is no value to use, as the loop repeats while a condition is true.");
            Fails("5 = _", null);
        }

        private void TestNumericGenerics()
        {
            const string values = "let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\n";
            const string pair = "any T func a: T 'pair' b: T => (a, b)\n";
            Gives(values + pair + "(n pair x, x pair n, n pair d, d pair n)",
                "((3.0, 1.5), (1.5, 3.0), (3, 2.5), (2.5, 3))");
            Gives(values + pair + "func a: int 'pair' b: float => 42\nn pair x", "42");
            Gives(values + "any T func a: T 'three' b: T; c: T => [a, b, c]\nn three n; x", "[3.0, 3.0, 1.5]");
            Fails(values + pair + "x pair d",
                "line 5, column 3: There is no function 'pair' for (float, decimal). It exists for (any T, any T).");
            Fails("let xs = [1]\nxs has 2.5", null);
            Fails("5% min 2°", null);
            Gives("let p: percent = undef\nlet a: angle = -inf\n(p = undef, a = -inf, 1° max inf, undef min 8%)",
                "(yes, yes, inf, undef)");
            Gives("let a: angle = undef\na\n| undef -> 1\n| _ -> 0", "1");
            Gives("let p: percent = inf\np\n| inf -> 1\n| _ -> 0", "1");
            Gives("([1°, 2°] reduce inf; min, [1%, 3%] reduce (-inf); max)", "(1°, 3%)");
            Gives("let f: (int; int => int) = 'min'\n3 f 4", "3");
        }

        private void TestCodepointLiterals()
        {
            Gives("(#0 ordinal, #55295 ordinal, #57344 ordinal, #1114111 ordinal)", "(0, 55295, 57344, 1114111)");
            Gives("(#65 = \"A\", #128512 ordinal, 13 codepoint = #ok #13)", "(yes, 128512, yes)");
            Gives("#10\n| #13 -> 1\n| #10 -> 2\n| _ -> 0", "2");
            Gives("let cr = #13\nlet lf = #10\n\"{cr}{lf}\" codes \\ map ordinal", "[13, 10]");
            Gives("[\"a\", \"b\"] join #44", "\"a,b\"");
            Gives("[#65, #66] join #44", "\"A,B\"");
            Gives("\"a,b\" split #44", "[\"a\", \"b\"]");
            Gives("#3d", "#3d");
            IsFormatted("let lf = #10\nlf ordinal");
            foreach (var literal in new[] { "#55296", "#57343", "#1114112", "#999999999999999999999" })
                Fails("let c = " + literal, $"line 1, column 9: {literal} is not a valid Unicode scalar value. Use 0 to 55295 or 57344 to 1114111.");
        }

        private void TestGenerics()
        {
            Gives("any T func list: [T] 'second' -> T? => list at 1\n([1, 2, 3] second, [\"a\"] second)", "(#ok 2, #none)");
            Gives("any T, U\nfunc (@a: T, @b: U) 'swap' => (b, a)\n((1, \"a\") swap) swap", "(1, \"a\")");
            Gives("any T like int func {. x = @ax: T, y = @ay: T } 'plus' {. x = @bx: T, y = @by: T } => {. x = ax + bx, y = ay + by }\n({. x = 1, y = 2 } plus {. y = 3, x = 4 }, {. x = 1.5, y = 2.0 } plus {. x = 3.0, y = 4.0 })", "({. x = 5, y = 5 }, {. x = 4.5, y = 6.0 })");
            Gives("any T func a: T 'same' b: T => a = b\n[1 same 1, \"a\" same \"b\", [#a] same [#a]]", "[yes, no, yes]");
            Gives("any T, U func l: [T] 'convert' f: (T => U) -> [U] {\n var r: [U] = []\n l loop @x { r ++= [x f] }\n r\n}\nfunc n: int 'half' => n float / 2.0\n([1, 2] convert @x => \"n{x}\", [1, 2] convert 'half', [[1, 2], [3]] convert 'count')", "([\"n1\", \"n2\"], [0.5, 1.0], [2, 1])");
            Gives("any T func a: T 'both' f: (T => bool); g: (T => bool) => a f & a g\n5 both @x => x > 1; @x => x < 9", "yes");
            Gives("any T like int func l: [T] 'max' -> T? {\n l count = 0 ? return #none\n var m = l[0]\n l loop @x { x > m ? m := x }\n #ok m\n}\n([3, 9, 2] max, [\"b\", \"z\"] max, [1.5, 0.5] max)", "(#ok 9, #ok \"z\", #ok 1.5)");
            Gives("any T func o: T? 'either' d: T -> T => o | #ok @x -> x | #none -> d\n[#ok 5 \\ either 3, #none \\ either 3]", "[5, 3]");
            Gives("any T func x: T 'rec' n: int -> T => n = 0 ? x else x rec (n - 1)\n\"a\" rec 100000", "\"a\"");
            Gives("any T func a: T 'f' => (a, a) g\nany U func a: U 'g' -> U => a\n1 f", "(1, 1)");
            Gives("any T func #p (@x: T, _: T) 'x' => x\n#p (1, 2) \\ x", "1");
            Gives("any T func l: [T] 'f' => \"list\"\nfunc l: [int] 'f' => \"int\"\nany T func x: T 'f' => \"any\"\n([1] f, [\"a\"] f, 5 f)", "(\"int\", \"list\", \"any\")");
            Gives("var k = 10\nfunc () 'outer' {\n any T func x: T 'in' => (x, k)\n var k = \"hidden\"\n k print\n [\"a\" in, \"b\" in]\n}\n() outer", "[(\"a\", 10), (\"b\", 10)]");
            Gives("func a: int 'g' {\n any T func x: T 'h' => (x, a)\n let f: (string => (string, int)) = 'h'\n [\"x\" f, \"y\" h]\n}\n5 g", "[(\"x\", 5), (\"y\", 5)]");
            Gives("any T func l: [T] 'add' x: T -> [T] => l ++ [x]\nlet e: [string] = []\n(e add \"a\" \\ add \"b\", [[1]] add [])", "([\"a\", \"b\"], [[1], []])");
            Gives("type shape = #c int | #r (int, int)\nany T func l: [T] 'add' x: T -> [T] => l ++ [x]\nlet e: [shape] = [#c 1]\ne add #r (1, 2)", "[#c 1, #r (1, 2)]");
            Gives("any T like int func a: T 'f' { \"{a + a}\" }\n[1 f, 1.5 f]", "[\"2\", \"3.0\"]");
            Gives("type T-tree = #empty | #node (T-tree, T, T-tree)\nany T func _: T-tree 'size' -> int\n | #empty -> 0\n | #node (@l, _, @r) -> l size + 1 + r size\nany T like int func t: T-tree 'insert' x: T -> T-tree\n | #empty -> #node (#empty, x, #empty)\n | #node (@l, @v, @r) -> x < v ? #node (l insert x, v, r) else #node (l, v, r insert x)\nvar t: int-tree = #empty\nt := t insert 5 \\ insert 3 \\ insert 8\n(t, t size)", "(#node (#node (#empty, 3, #empty), 5, #node (#empty, 8, #empty)), 3)");
            Gives("type T-tree = #empty | #node (T-tree, T, T-tree)\nany T func _: T-tree 'size' -> int\n | #empty -> 0\n | #node (@l, _, @r) -> l size + 1 + r size\nany T like int func t: T-tree 'insert' x: T -> T-tree\n | #empty -> #node (#empty, x, #empty)\n | #node (@l, @v, @r) -> x < v ? #node (l insert x, v, r) else #node (l, v, r insert x)\n[#node (#empty, \"a\", #empty) \\ size, #node (#empty, 1, #node (#empty, 2, #empty)) \\ size]", "[1, 2]");
            Gives("type K-V-table = [(K, V)]\nany K, V func t: K-V-table 'find' key: K -> V? {\n t loop (@k, @v) { k = key ? return #ok v }\n #none\n}\nlet t: string-int-table = [(\"a\", 1), (\"b\", 2)]\n[t find \"b\", t find \"z\"]", "[#ok 2, #none]");
            Gives("type T-chain = #nil | #cons (T, T-chain)\ntype rose = #rose (int, rose-chain)\nlet r: rose = #rose (1, #cons (#rose (2, #nil), #nil))\nr", "#rose (1, #cons (#rose (2, #nil), #nil))");
            Gives("type T-chain = #nil | #cons (T, T-chain)\nlet a: int-chain? = #none\nlet b: int?-chain = #cons (#ok 1, #nil)\nlet c: int-chain-chain = #nil\nlet d: (int, string)-chain = #cons ((1, \"a\"), #nil)\nlet e: int-chain^2 = (#nil, #nil)\n(a, b, c, d, e)", "(#none, #cons (#ok 1, #nil), #nil, #cons ((1, \"a\"), #nil), (#nil, #nil))");
            Gives("type T-chain = #nil | #cons (T, T-chain)\ntype K-V-table = [(K, V)]\nlet a: string-int-chain-table = [(\"a\", #cons (1, #nil))]\nlet b: string-chain-int-table = [(#nil, 1)]\nlet c: string-(int-chain)-table = a\nc = a", "yes");
            Gives("type T-box = #box T\nany T func #box @x: T 'open' => x\nlet b: (int => int)-box = #box (@x => x + 1)\nlet f = b open\n(4 f, #box \"a\" \\ open)", "(5, \"a\")");
            Gives("type T-t = #a T-opt | #b T\ntype T-opt = T-t | #no\nlet x: int-t = #a (#a #no)\nx", "#a (#a #no)");
            Gives("var like = 5\nlike + 1", "6");
            IsFormatted("type K-V-table = [(K, V)]\nany T func list: [T] 'second' -> T? => list at 1\nany T like int, U\nfunc {. x = @ax: T, y = @ay: U } 'plus' {. x = @bx: T, y = @by: U }\n  => {. x = ax + bx, y = ay }\nany T func t: T-int-table 'f' {\n  1\n}");
            Fails("any T like int func a: T 'add' b: T => a + b\nyes add no", "line 2, column 5: 'add' cannot be used with T = bool: There is no function '+' for (bool, bool). It exists for (int, int) or (float, float) or (decimal, decimal) or (percent, percent) or other types.");
            Fails("any T func a: T 'add' b: T => a + b", "line 1, column 33: There is no function '+' for (any T, any T). As T can be anything, write for example 'any T like int' to use what an int can do.");
            Fails("any T like int func a: T 'add' b: T => a ++ b", null);
            Fails("any T func a: T 'same' b: T => a = b\n1 same \"a\"", "line 2, column 3: There is no function 'same' for (int, string). It exists for (any T, any T).");
            Fails("any T\nvar x = 5", "line 2, column 1: Expecting 'func' after 'any T'.");
            Fails("any T func () 'f' => 5", "line 1, column 7: The type 'T' must be in the parameters or in the declared result of 'f', as it is deduced from them.");
            Fails("any int func x: int 'f' => x", "line 1, column 9: 'int' is already the name of a type. Choose another name for the one that can be anything.");
            Fails("any T, T func x: T 'f' => x", "line 1, column 8: The type 'T' is several times after 'any'.");
            Fails("any T func x: T 'f' => x\nany T func y: T 'f' => y", "line 2, column 7: The function 'f' is already defined for (any T).");
            Fails("any T func x: T 'f' => x\nlet g = 'f'", "line 2, column 9: The function 'f' applies to several types: store it in a variable with a type to choose.");
            Fails("any T func x: T 'f' n: int -> int => n = 0 ? 0 else [x] f (n - 1)\n1 f 3", "line 1, column 57: The function 'f' always needs to call itself with other types.");
            Fails("type T-tree = #empty | #node (T-tree, T, T-tree)\nany T func _: T-tree 'size' -> int\n | #empty -> 0\n | #node (@l, _, @r) -> l size + 1 + r size\nany T like int func t: T-tree 'insert' x: T -> T-tree\n | #empty -> #node (#empty, x, #empty)\n | #node (@l, @v, @r) -> x < v ? #node (l insert x, v, r) else #node (l, v, r insert x)\n#empty \\ size", "line 8, column 10: The type 'T' of the function 'size' cannot be deduced here. Store the value in a variable with a type.");
            Fails("any T func x: T 'f' => x\nlet y: T = 5", "line 2, column 1: Unknown type 'T'.");
            Fails("let y: int-chain = 5", "line 1, column 1: Unknown type 'chain'.");
            Fails("type T-chain = #nil | #cons (T, T-chain)\nlet x: chain = #nil", "line 2, column 1: The type 'chain' needs a type before it: 'T-chain'.");
            Fails("type T-chain = #nil | #cons (T, T-chain)\nlet x: int-string-chain = #nil", "line 2, column 1: There are too many types in 'int-string-chain'.");
            Fails("type K-V-map = [(K, V)]\nlet x: int-map = []", "line 2, column 1: The type 'map' needs 2 types before it: 'K-V-map'.");
            Fails("type person = #p\nlet x: int-person = #p", "line 2, column 1: The type 'person' does not apply to other types.");
            Fails("type T-t = #a | #b T-t-t", "line 1, column 1: The type 't' always needs itself with other types.");
            Fails("type int-t = #a int", "line 1, column 1: 'int' is already the name of a type. Choose another name for the one that can be anything.");
            Fails("type t = #a\ntype T-t = #b T", "line 2, column 1: The type 't' is already defined.");
            Warns("any T func x: T 'f' {\n 5\n x\n}\n(1 f, \"a\" f)", "(1, \"a\")", "line 2, column 2: This has no effect, as its value is not used.");
        }

        private void TestFallback()
        {
            Gives("let xs = [7]\nxs at 0 \\ default xs[9]", "7");
            Gives("let n: int | err = 4\nn recover [1][9]", "4");
            Gives("var d = [1 -> 2]\nd[1] default [1][9] += 3\nd[1]", "#ok 5");
            const string notValue = "' cannot be used as a value, because it evaluates its second parameter only if it is needed.";
            const string eager = " Both arguments are evaluated before the lambda runs.";
            const string binary = "line 1, column 29: 'default" + notValue + " Write '@x; @y => x default y'." + eager;
            const string negated = "column 33: 'default" + notValue + " Write '@x; @y => !(x default y)'." + eager;
            Fails("let f: (int?; int => int) = 'default'", binary);
            Fails("let f: ((int | err); int => int) = 'recover'", "line 1, column 36: 'recover" + notValue + " Write '@x; @y => x recover y'." + eager);
            Fails("let f: (int?; int => int) = default", binary);
            Fails("let f: (int?; int => bool) = 'default'", "line 1, column 30: 'default" + notValue);
            Fails("let f = 'default'", "line 1, column 9: 'default" + notValue);
            Fails("let f: (bool?; bool => bool) = !default", "line 1, " + negated);
            Fails("let l: [string?] = [#none]\nl map default",
                "line 2, column 7: 'default" + notValue + " Write a lambda, for example: @x => x default \"\"");
            Fails("let l: [bool | err] = [yes]\nl map recover",
                "line 2, column 7: 'recover" + notValue + " Write a lambda, for example: @x => x recover no");

            // An unrelated overload must not make a native fallback available through negation.
            const string otherDefault = "func a: int 'default' b: int -> int => a + b\n";
            Fails(otherDefault + "let f: (bool?; bool => bool) = !default", "line 2, " + negated);
            Fails(otherDefault + "let f: (bool?; bool => bool) = !'default'", "line 2, " + negated);
            Fails("let default = 5\nlet f: (bool?; bool => bool) = !'default'", "line 2, " + negated);
            const string otherRecover = "func a: int 'recover' b: int -> bool => a > b\n";
            Fails(otherRecover + "let f: ((bool | err); bool => bool) = !recover",
                "line 2, column 40: 'recover" + notValue + " Write '@x; @y => !(x recover y)'." + eager);
            Gives(otherRecover + "let f: (int; int => bool) = !recover\n1 f 2", "yes");
            Gives(otherDefault + "let f: (bool?; bool => bool) = @x; @y => !(x default y)\nlet x: bool? = #ok yes\nx f no", "no");
            Gives("let x: int? = #none\nlet f: (int?; int => int) = @a; @b => a default b\nx f 8", "8");
            Gives("let l: [int?] = [#ok 1, #none]\nl map @x => x default 0", "[1, 0]");
            Gives("func a: int 'default' b: int -> int => a = 0 ? b else a\nlet f: (int; int => int) = 'default'\n0 f 4", "4");
            Fails("func a: int 'default' b: int -> int => a = 0 ? b else a\nlet f: (int?; int => int) = 'default'", null);
            Gives("let default = 5\ndefault + 1", "6");
            Fails("func a: int 'inc' -> int => a + 1\n2 max inc inf", "line 2, column 7: To apply 'inc' to the result of 'max', write '\\' between them: 'max \\ inc'.");
            Fails("func a: int 'inc' -> int => a + 1\n2 max inc undef", "line 2, column 7: To apply 'inc' to the result of 'max', write '\\' between them: 'max \\ inc'.");
            Gives("func x: int? 'add' y: int => (x default 0) + y\nlet f = 'add'\nlet x: int? = #ok 3\nx f 8", "11");
            const string fallback = "func () 'other' {\n \"called\" print\n 9\n}\n";
            Prints(fallback + "let x: int? = #none\nx default () other \\ print", "called\n9\n");
            Prints(fallback + "let x: int | err = #err \"bad\"\nx recover () other \\ print", "called\n9\n");
            Gives("func x: int? 'get' -> int | err {\n let y: int | err = #err \"bad\"\n x default (y require)\n}\n#ok 2 \\ get", "2");
        }

        private void TestSpecialNumbers()
        {
            Gives("[5 div 0, -5 div 0, 0 div 0, 5 mod 0]", "[inf, -inf, undef, undef]");
            Gives("[9223372036854775806 + 1, -9223372036854775806 - 1, 9223372036854775806 + 9223372036854775806, 4611686018427387904 * 2, -4611686018427387904 * 2]", "[inf, -inf, inf, inf, -inf]");
            Gives("[9223372036854775805 + 1, 0 - 9223372036854775806, 4611686018427387903 * 2, 3037000500 * 3037000500, -4611686018427387904 * -2]", "[9223372036854775806, -9223372036854775806, 9223372036854775806, inf, inf]");
            Gives("[5.0 / 0.0, -5.0 / 0.0, 0.0 / 0.0]", "[inf, -inf, undef]");
            Gives("var x: int = inf\n[x - x, x + 1, x * -2, x div 5, 5 div x, 5 mod x, x mod 5, -x, x * 0, x div 0, x div x]", "[undef, inf, -inf, inf, 0, 5, undef, -inf, undef, inf, undef]");
            Gives("var x: float = inf\n[x - x, x + 1.0, x * -2.0, x / 5.0, 5.0 / x, 5.0 mod x, x mod 5.0, -x, x * 0.0, x / 0.0, x / x]", "[undef, inf, -inf, inf, 0.0, 5.0, undef, -inf, undef, inf, undef]");
            Gives("var x: int = undef\n[x + 1, x - x, x * 0, 1 div x, x mod 2, -x]", "[undef, undef, undef, undef, undef, undef]");
            Gives("var x: int = undef\n[x = x, x != x, x < 5, x > 5, x <= x, x >= x, x = 5, x < inf, x > -inf]", "[yes, no, no, no, yes, yes, no, no, no]");
            Gives("var x: float = undef\n[x = x, x != x, x < 5.0, x > 5.0, x <= x, x >= x, [x] = [x]]", "[yes, no, no, no, yes, yes, yes]");
            Gives("[5 + inf, inf + 5, 5 - -inf]", "[inf, inf, inf]");
            Gives("[1.5 < inf, inf < 1.5, -inf < 1.5]", "[yes, no, yes]");
            Gives("(-inf float, undef float, inf int)", "(-inf, undef, inf)");
            Gives("var maximum: float = -inf\nmaximum < -1e300", "yes");
            Gives("([inf, 5], [inf, 5.5, -inf])", "([inf, 5], [inf, 5.5, -inf])");
            Gives("func n: int 'f' => n = 0 ? inf else n\n[0 f, 3 f]", "[inf, 3]");
            Gives("func n: int 'g' -> string\n | undef -> \"undef\"\n | -inf -> \"small\"\n | < 0 -> \"negative\"\n | inf -> \"big\"\n | _ -> \"number\"\n[undef, -inf, -4, inf, 4] map 'g'", "[\"undef\", \"small\", \"negative\", \"big\", \"number\"]");
            Gives("type value = int | string\nfunc n: value 'h' -> string\n | inf -> \"inf\"\n | _ -> \"x\"\n(inf h, \"a\" h, 5 h)", "(\"inf\", \"x\", \"x\")");
            Gives("type number = int | float\nfunc n: number 'h' -> string\n | @i: int -> i = inf ? \"big int\" else \"int\"\n | @f: float -> f = inf ? \"big float\" else \"float\"\n[(inf int) h, (inf float) h, 5 h]", "[\"big int\", \"big float\", \"int\"]");
            Gives("type number = int | float\nfunc n: number 'h' => 1\n5 = inf", "no");
            Gives("[3, 9, 2] reduce (-inf); @a; @b => a > b ? a else b", "9");
            Gives("([3, undef, 1, inf, -inf, 2] sort '<', [3.0, undef, 1.0] sort '>')", "([-inf, 1, 2, 3, inf, undef], [3.0, 1.0, undef])");
            Gives("[5 finite, (5 div 0) finite, (0 div 0) finite]", "[#ok 5, #none, #none]");
            Gives("((1.0 / 0.0) finite, [1, inf] map 'finite')", "(#none, [#ok 1, #none])");
            Gives("let v: int? = #ok (-inf)\nv | #ok -inf -> \"min\" | _ -> \"other\"", "\"min\"");
            Gives("[1, 2] at inf", "#none");
            Gives("1..=inf", "1..=inf");
            Gives("[1..=inf \\ count, 1..<inf \\ count, 5..=-inf \\ count]", "[inf, inf, 0]");
            Gives("var s = 0\n1..=inf loop @i { i > 3 ? break\n s += i }\ns", "6");
            Gives("any T like int func l: [T] 'max' -> T {\n var m: T = -inf\n l loop @x { x > m ? m := x }\n m\n}\n([1, 5] max, [1.5] max)", "(5, 1.5)");
            Gives("func l: [int] 'average' => (l reduce 0; '+') div l count\n([1, 2, 3] average, [] average)", "(2, undef)");
            Gives("(1e30 int, -1e30 int, (0.0 / 0.0) int, (5 div 0) float, (-5 div 0) float, (0 div 0) float)", "(inf, -inf, undef, inf, -inf, undef)");
            Gives("\"{1 / 0} {-1.0 / 0.0}\"", "\"inf -inf\"");
            Gives("{. x = 5 } = {. x = inf }", "no");
            IsFormatted("var x: int = undef\nx = (-inf) ? -inf else 5 - inf\nx f (-inf)");
            IsFormatted("func n: int 'g' -> string\n  | undef -> \"undef\"\n  | -inf -> \"small\"\n  | < 0 -> \"negative\"\n  | inf -> \"big\"\n  | _ -> \"number\"");
            Fails("var m = inf", "line 1, column 9: The type of inf is ambiguous: write for example 'inf float', or store it in a variable with a type.");
            Fails("inf print", "line 1, column 1: The type of inf is ambiguous: write for example 'inf float', or store it in a variable with a type.");
            Fails("let s: string = inf", "line 1, column 17: inf is a number but a value of type string is needed.");
            Fails("type number = int | float\nfunc n: number 'h' -> int\n | inf -> 1\n | _ -> 2", "line 3, column 4: The type of inf is ambiguous: write for example 'inf float', or store it in a variable with a type.");
            Gives("type t = #inf | #undef\nlet v: t = #inf\nv", "#inf");
            Gives("let `inf` = 7\n`inf`", "7");
            Gives("let p = {. `undef` = 3 }\np.undef", "3");
            Fails("let inf = 3", null);
            Fails("type t = inf | #a", "line 1, column 10: Missing type.");
            Fails("type t = undef int", "line 1, column 10: Missing type.");
            Fails("[1, 2][5 div 0]", "line 1, column 7: There is no element inf: the list goes from 0 to 1.");
            Fails("undef..=5", "line 1, column 6: A range cannot start with undef.");
            Fails("1..=undef", "line 1, column 2: A range cannot end with undef.");
            Fails("func n: int 'g' -> string\n | undef -> \"undef\"\n | -inf -> \"small\"\n | < 0 -> \"negative\"\n | inf -> \"big\"\n", null);
        }

        private void TestDictionaries()
        {
            Gives("var stock = [\"pen\" -> 5]\nfunc item: string 'sell' n: int -> #done | err {\n stock[item] require \"unknown item\" -= n\n #done\n}\n[\"pen\" sell 2, \"ink\" sell 1, \"pen\" sell 1]", "[#done, #err \"unknown item\", #done]");
            Gives("var stock = [\"pen\" -> 5]\nfunc item: string 'sell' n: int -> #done | err {\n stock[item] require \"unknown item\" -= n\n #done\n}\nlet r = [\"pen\" sell 2, \"ink\" sell 1]\nstock", "[\"pen\" -> 3]");
            Gives("func () 'f' -> [int -> [int]]? {\n var d = [1 -> [1]]\n d[1] require ++= [2]\n d[1] \\ require ++= [3]\n d\n}\n() f", "#ok [1 -> [1, 2, 3]]");
            Gives("var d = [1 -> 5]\nd[1] require *= 2\nd", "[1 -> 10]");
            Fails("var d = [1 -> 5]\nd[2] require \"missing\" += 2", "line 2, column 6: missing");
            Fails("var d = [1 -> 5]\nd[2] require += 2", "line 2, column 6: The required value is missing.");
            Fails("var d = [1 -> 5]\nd[1] require := 2", "line 2, column 14: ':=' replaces the value without reading it, so 'require' has no use.");
            Fails("var d = [5]\nd[0] require += 2", "line 2, column 14: 'require' is only useful here for a key that can be missing in a dictionary.");
            Fails("var d = [1 -> 5]\nfunc () 'f' {\n d[1] require += 2\n}", null);
            IsFormatted("d[1] require \"missing\" += 2\nd[1] require += 2");
            Gives("var c: [string -> int] = []\n[\"a\", \"b\", \"a\"] loop @w { c[w] default 0 += 1 }\nc", "[\"a\" -> 2, \"b\" -> 1]");
            Gives("var g: [int -> [int]]\n1..=5 loop @n { g[n mod 2] default [] ++= [n] }\ng", "[1 -> [1, 3, 5], 0 -> [2, 4]]");
            Gives("var c = [1 -> 5]\nc[1] \\ default 0 *= 2\nc[2] default (-3) -= 2\nc", "[1 -> 10, 2 -> -5]");
            Gives("var c: [string -> bool]\nc[\"a\"] default yes &= no\nc[\"b\"] default yes &= yes\nc", "[\"a\" -> no, \"b\" -> yes]");
            Gives("var n = 0\nvar c: [int -> int]\nfunc () 'following' -> int {\n n += 1\n n\n}\nc[() following] default 10 += 1\n(n, c)", "(1, [1 -> 11])");
            Gives("var l = [[\"a\" -> 1], [\"b\" -> 2]]\nl[1][\"b\"] default 0 += 1\nl[0][\"b\"] default 0 += 1\nl", "[[\"a\" -> 1, \"b\" -> 1], [\"b\" -> 3]]");
            Gives("var p = {. names = [\"a\" -> 1.5] }\np.names[\"b\"] default 0.0 += 2.0\np", "{. names = [\"a\" -> 1.5, \"b\" -> 2.0] }");
            Gives("var a = [\"x\" -> 1]\nvar b = a\nb[\"x\"] default 0 += 1\n(a, b)", "([\"x\" -> 1], [\"x\" -> 2])");
            Gives("any K func l: [K] 'counts' -> [K -> int] {\n var r: [K -> int]\n l loop @x { r[x] default 0 += 1 }\n r\n}\n([1, 2, 1] counts, [\"a\"] counts)", "([1 -> 2, 2 -> 1], [\"a\" -> 1])");
            Fails("var c = [\"a\" -> 1]\nc[\"a\"] default 0 := 2", "line 2, column 18: ':=' replaces the value without reading it, so 'default' has no use.");
            Fails("var c = [1]\nc[0] default 0 += 2", "line 2, column 16: 'default' is only useful here for a key that can be missing in a dictionary.");
            Fails("var c = [\"a\" -> 1]\nc[\"a\"] default \"x\" += 2", null);
            Fails("var c = [\"a\" -> 1]\nc[\"a\"] default 0 += \"x\"", null);
            Fails("let c = [\"a\" -> 1]\nc[\"a\"] default 0 += 1", null);
            Fails("var c = 5\nc default 0 += 1", null);
            IsFormatted("c[\"a\"] default (-3) += 1\nc[1] default [] ++= [x]");
            Gives("let a = [\"Ada\" -> 36, \"Tim\" -> 12]\n(a[\"Ada\"], a[\"Zoe\"], a count, a keys, a values, a has \"Tim\", a has \"x\")", "(#ok 36, #none, 2, [\"Ada\", \"Tim\"], [36, 12], yes, no)");
            Gives("var a: [string -> int] = []\na[\"x\"] := 1\na[\"y\"] := 2\na[\"x\"] := 3\na", "[\"x\" -> 3, \"y\" -> 2]");
            Gives("var a: [string -> int]\nlet b = a\na ++= [\"a\" -> 1, \"b\" -> 2]\na ++= [\"a\" -> 5]\n(a, a without \"a\", a without \"c\", b)", "([\"a\" -> 5, \"b\" -> 2], [\"b\" -> 2], [\"a\" -> 5, \"b\" -> 2], [])");
            Gives("[\"a\" -> 1, \"b\" -> 2] ++ [\"c\" -> 3, \"a\" -> 4]", "[\"a\" -> 4, \"b\" -> 2, \"c\" -> 3]");
            Gives("var c: [string -> int] = []\n[\"a\", \"b\", \"a\"] loop @w { c[w] := c[w] default 0 + 1 }\nc", "[\"a\" -> 2, \"b\" -> 1]");
            Gives("var a = [\"x\" -> 1]\nvar b = a\nb[\"x\"] := 2\nb[\"y\"] := 2\n(a, b)", "([\"x\" -> 1], [\"x\" -> 2, \"y\" -> 2])");
            Gives("var a = [\"x\" -> [1]]\nvar b = a[\"x\"] default []\nb[0] := 2\n(a, b)", "([\"x\" -> [1]], [2])");
            Gives("func d: [int -> int] 'add' -> [int -> int] {\n var r = d\n r[5] := 6\n r\n}\nlet d = [1 -> 2]\n(d add, d)", "([1 -> 2, 5 -> 6], [1 -> 2])");
            Gives("[\"a\" -> 1, \"b\" -> 2] = [\"b\" -> 2, \"a\" -> 1]", "yes");
            Gives("[\"a\" -> 1, \"b\" -> 2] = [\"b\" -> 1, \"a\" -> 1]", "no");
            Gives("[\"a\" -> 1] = [\"b\" -> 1]", "no");
            Gives("[\"a\" -> 1] != [\"a\" -> 1, \"b\" -> 1]", "yes");
            Gives("let k = \"a\"\n[k -> 1, \"a\" -> 2]", "[\"a\" -> 2]");
            Gives("let a = [\"Ada\" -> 36, \"Tim\" -> 12]\n(a where (_, @n) => n > 18, a map (@k, @n) => \"{k} {n}\")", "([\"Ada\" -> 36], [\"Ada 36\", \"Tim 12\"])");
            Gives("let a = [\"Ada\" -> 36, \"Tim\" -> 12]\na sort (_, @x); (_, @y) => x < y", "[(\"Tim\", 12), (\"Ada\", 36)]");
            Gives("let a = [\"Ada\" -> 36, \"Tim\" -> 12]\na reduce 0; @s; (_, @n) => s + n", "48");
            Gives("let a = [\"Ada\" -> 36, \"Tim\" -> 12]\nvar t = \"\"\na loop (@k, @n) { t ++= \"{k}={n} \" }\na loop @p { t ++= \"{p}\" }\nt", "\"Ada=36 Tim=12 (\"\"Ada\"\", 36)(\"\"Tim\"\", 12)\"");
            Gives("var d = [\"a\" -> 1]\nd loop (@k, @v) { d[\"{k}{k}\"] := v + 1 }\nd", "[\"a\" -> 1, \"aa\" -> 2]");
            Gives("[(1, 2) -> \"a\", (2, 3) -> \"b\"][(2, 3)]", "#ok \"b\"");
            Gives("([[1, 2] -> 1][[1, 2]], [[1 -> 2, 3 -> 4] -> 1][[3 -> 4, 1 -> 2]], [{. x = 1 } -> 2][{. x = 1 }], [yes -> 1][no])", "(#ok 1, #ok 1, #ok 2, #none)");
            Gives("type color = #red | #rgb int^3\nlet n: [color -> string] = [#red -> \"red\", #rgb (1, 2, 3) -> \"x\"]\n(n[#rgb (1, 2, 3)], n[#red], n[#rgb (3, 2, 1)])", "(#ok \"x\", #ok \"red\", #none)");
            Gives("type color = #red | #rgb int^3\nfunc n: [color -> color] 'f' => n[#red]\nlet n = [#red -> #red]\nn f", "#ok #red");
            Gives("type key = int | string\nlet d: [key -> int] = [1 -> 1, \"1\" -> 2]\n(d[1], d[\"1\"], d[\"2\"])", "(#ok 1, #ok 2, #none)");
            Gives("([1.5 -> 1, undef -> 2, inf -> 3][undef], [inf -> 1, 2 -> inf])", "(#ok 2, [inf -> 1, 2 -> inf])");
            Gives("type nested = int | string | [nested] | [string -> nested] | #null\nfunc j: nested 'size' -> int\n | @l: [nested] -> l map 'size' \\ reduce 0; '+'\n | @o: [string -> nested] -> o values \\ size\n | _ -> 1\nlet j: nested = [\"a\" -> 1, \"b\" -> [1, 2], \"c\" -> [\"d\" -> #null], \"e\" -> []]\n(j size, j)", "(4, [\"a\" -> 1, \"b\" -> [1, 2], \"c\" -> [\"d\" -> #null], \"e\" -> []])");
            Gives("any K, V func d: [K -> V] 'get' k: K; other: V -> V => d[k] default other\n([\"a\" -> 1] get \"b\"; 5, [1 -> 1.5] get 1; 0.0)", "(5, 1.5)");
            Gives("any K, V func d: [K -> V] 'swap' -> [V -> K] {\n var r: [V -> K] = []\n d loop (@k, @v) { r[v] := k }\n r\n}\n[\"a\" -> 1, \"b\" -> 2] swap", "[1 -> \"a\", 2 -> \"b\"]");
            Gives("type K-V-table = [K -> V]\nlet t: string-int-table = [\"a\" -> 1]\nt[\"a\"]", "#ok 1");
            Gives("type point = {. x: int, names: [string -> int] }\nvar p: point = {. x = 1, names = [] }\np.names[\"a\"] := 5\np", "{. x = 1, names = [\"a\" -> 5] }");
            Gives("var l = [[\"a\" -> 1], [\"b\" -> 2]]\nl[1][\"c\"] := 3\nl", "[[\"a\" -> 1], [\"b\" -> 2, \"c\" -> 3]]");
            Gives("let d: [string -> int?] = [\"a\" -> #ok 5, \"b\" -> #none]\n(d[\"a\"], d[\"b\"], d[\"c\"])", "(#ok (#ok 5), #ok #none, #none)");
            Gives("let f: [string -> (int => int)] = [\"inc\" -> @x => x + 1, \"dec\" -> @x => x - 1]\nf[\"inc\"] | #ok @g -> 5 g | #none -> 0", "6");
            Gives("let e: [string -> int] = []\n(e = [], e count, e)", "(yes, 0, [])");
            Gives("func d: [string -> int] 'total' => d values \\ reduce 0; '+'\n([] total, [\"a\" -> 5] total)", "(0, 5)");
            Gives("let m = [\n \"a\" -> 1,\n \"b\" ->\n  2\n]\nm", "[\"a\" -> 1, \"b\" -> 2]");
            Gives("let d: [int -> string] = [5 -> \"five\"]\nd[5] \\ require", "\"five\"");
            Gives("var d: [int -> int] = []\n0..<50000 loop @i { d ++= [i -> i]\n d[i mod 10] := i }\n(d count, d[3])", "(50000, #ok 49993)");
            Gives("\"{[\"a\" -> 1]}\"", "\"[\"\"a\"\" -> 1]\"");
            IsFormatted("let a: [string -> int] = [\"Ada\" -> 30 + 6, \"Tim\" -> 12]\nvar b: [(int | string) -> [int -> int]] = []\na[\"Ada\"] default 0 + 1\na loop (@name, @age) {\n  name print\n}");
            Fails("var c = [\"a\" -> 1]\nc[\"a\"] += 1", "line 2, column 8: There may be no value for this key. Tell what to use in this case, for example: c[\"a\"] default 0 += 1");
            Fails("var c = [\"a\" -> \"x\"]\nc[\"a\"] ++= \"y\"", "line 2, column 8: There may be no value for this key. Tell what to use in this case, for example: c[\"a\"] default \"\" ++= \"y\"");
            Fails("var c = [\"a\" -> [1, 2]]\nc[\"a\"][0] := 1", null);
            Fails("[\"a\" -> 1, \"a\" -> 2]", "line 1, column 12: The key \"a\" is several times in the dictionary.");
            Fails("[1 -> 2, 3]", "line 1, column 11: Either all the values have a key before '->', or none of them.");
            Fails("[1, 2 -> 3]", "line 1, column 7: Either all the values have a key before '->', or none of them.");
            Fails("[1 -> 2, \"a\" -> 3]", "line 1, column 10: The key is of type int but the value is of type string.");
            Fails("[1 -> 2, 3 -> \"a\"]", "line 1, column 15: The value of a key is of type int but the value is of type string.");
            Fails("[\"a\" -> 1][5]", "line 1, column 12: The key is of type string but the value is of type int.");
            Fails("let d = [\"a\" -> 1]\nd[\"a\"] + 1", null);
            Fails("let d = [\"a\" -> 1]\nd[\"a\"] := 2", null);
            Fails("var d: [string -> void]", "line 1, column 1: The type '[string -> void]' does not exist, as there is no value.");
            Fails("type t = [t -> int]", null);
            Fails("var d = []", null);
        }

        private void TestListPatterns()
        {
            Gives("func l: [int] 'sum' -> int\n | [] -> 0\n | [@first, ...@rest] -> first + rest sum\n([1, 2, 3] sum, [] sum)", "(6, 0)");
            Gives("func l: [int] 'f' -> string\n | [] -> \"none\"\n | [@a] -> \"one {a}\"\n | [@a, @b] -> \"two {a} {b}\"\n | [@a, ...@m, @b] -> \"{a} {m} {b}\"\n([] f, [1] f, [1, 2] f, [1, 2, 3] f, [1, 2, 3, 4] f)", "(\"none\", \"one 1\", \"two 1 2\", \"1 [2] 3\", \"1 [2, 3] 4\")");
            Gives("func l: [int] 'f' => l\n | [0, ...] -> \"zero\"\n | [..., 0] -> \"ends\"\n | [1, ..., < 5] -> \"small\"\n | _ -> \"x\"\n([0] f, [1, 0] f, [1] f, [1, 9, 4] f)", "(\"zero\", \"ends\", \"x\", \"small\")");
            Gives("[1, 2] | [...@all] -> all count", "2");
            Gives("[1, 2, 3] | [...@start, _] -> start | _ -> [0]", "[1, 2]");
            Gives("let [...@a] = [1, 2]\na", "[1, 2]");
            Gives("let l = [1, 2, 3]\nvar r = l | [_, ...@rest] -> rest | _ -> []\nr[0] := 9\n(l, r)", "([1, 2, 3], [9, 3])");
            Gives("let l = [[1], [2]]\nvar r = l | [_, ...@rest] -> rest | _ -> []\nr[0][0] := 9\n(l, r)", "([[1], [2]], [[9]])");
            Gives("type t = #a | #b\nlet l: [t] = [#a, #b]\nl | [] -> 0 | [#a, ...] -> 1 | [#b, ...] -> 2", "1");
            Gives("type t = #a | #b\nlet l: [t] = [#a, #b]\nl | [#a, #b] -> 1 | _ -> 0", "1");
            Gives("func l: [bool] 'f' => l\n | [] -> 0\n | [yes, ...] -> 1\n | [..., no] -> 2\n | [no, ..., yes] -> 3\n([] f, [yes, no] f, [no] f, [no, yes] f)", "(0, 1, 2, 3)");
            Gives("type nested = int | [nested] | [string -> nested]\nfunc j: nested 'f' -> int\n | [] -> 0\n | [@a, ...] -> 1 + a f\n | @n: int -> n\n | _: [string -> nested] -> 9\n([[5]] f, [] f, [\"a\" -> 1] f)", "(7, 0, 9)");
            Gives("let d: [int -> int] = []\nd | [] -> \"empty\" | _ -> \"x\"", "\"empty\"");
            Gives("type v = int | [int -> int]\nlet d: v = [1 -> 2]\nd | [] -> \"empty\" | _ -> \"x\"", "\"x\"");
            Gives("[1 -> 2] | [1 -> 2] -> \"same\" | _ -> \"x\"", "\"same\"");
            Gives("[1, 2] | [1] ++ [2] -> \"same\" | _ -> \"x\"", "\"same\"");
            Gives("([1, 2], 3) | ([@a, ...], @b) -> a + b | ([], @b) -> b", "4");
            Gives("[[1], []] | [[@a], []] -> a | _ -> 0", "1");
            Gives("[1, 2] | [1, -2] -> 1 | [1, < 5] -> 2 | _ -> 3", "2");
            Gives("[(1, \"a\"), (2, \"b\")] | [(@n, _), (_, @s)] -> \"{n}{s}\" | _ -> \"\"", "\"1b\"");
            Gives("func w: [string] 'lastOne' -> string?\n | [] -> #none\n | [@first, ...@rest] -> rest reduce first; @a; @b => b > a ? b else a\n([\"b\", \"c\", \"a\"] lastOne, [] lastOne)", "(#ok \"c\", #none)");
            Gives("any T func l: [T] 'reverse' -> [T]\n | [] -> []\n | [@a, ...@r] -> (r reverse) ++ [a]\n([1, 2, 3] reverse, [\"a\", \"b\"] reverse)", "([3, 2, 1], [\"b\", \"a\"])");
            Gives("[1, 2] | [\n 1,\n ...@r\n ] -> r | _ -> []", "[2]");
            Gives("#ok [1, 2] | #ok [@a, ...] -> a | _ -> 0", "1");
            Fails("[1, 2] | [@a, ...] -> 0", "line 1, column 1: The value [] is not handled.");
            Fails("[1, 2] | [] -> 0 | [@a] -> 1", "line 1, column 1: The value [_, _] is not handled.");
            Fails("[1, 2] | [] -> 0 | [_, _, ...] -> 1", "line 1, column 1: The value [_] is not handled.");
            Fails("type t = #a | #b\nlet l: [t] = []\nl | [] -> 0 | [#a, ...] -> 1 | [#b] -> 2", "line 3, column 1: The value [#b, _] is not handled.");
            Fails("[1, 2] | [] -> 0 | [_, ...] -> 1 | _ -> 2", "line 1, column 36: This case is never reached, previous ones already handle it.");
            Fails("[1, 2] | [..., 1] -> 0 | [_, ...] -> 1 | [1] -> 2 | _ -> 3", "line 1, column 42: This case is never reached, previous ones already handle it.");
            Fails("let [@a, ...] = [1, 2]", null);
            Fails("5 | [] -> 1 | _ -> 2", "line 1, column 5: The value is of type int but the pattern is a list.");
            Fails("[1] | [..., ...] -> 1 | _ -> 2", "line 1, column 13: There can be only one '...' in a list.");
            Fails("[1] | [...rest] -> 1 | _ -> 2", "line 1, column 8: Expecting '...' alone or followed by a name, for example '...@rest'.");
            Fails("type v = [int] | [string]\nfunc x: v 'f' => x | [] -> 0 | _ -> 1", null);
            Fails("[1] | [@a, ...@a] -> 1 | _ -> 2", null);
            IsFormatted("a\n| [] -> 0\n| [1, ...] -> 1\n| [@b, ...@rest, #x (_, 2)] -> 2\n| [...] -> 3");
        }

        private void TestPipeAssignment()
        {
            Gives("var l = [3, 1, 2]\nl \\= sort '<'\nl \\= dropAt 0\nl \\= map @x => x * 10\nl \\= without 30\nl", "[20]");
            Gives("var l = [3, 1, 2, 5]\nl \\= where @x => x > 1 \\ sort '<' \\ dropAt 0\nl", "[3, 5]");
            Gives("var l = [1, 2, 3]\nl \\=\n  without 1 \\\n  dropAt 0\nl", "[3]");
            Gives("var l = [[3, 1], [2]]\nl[0] \\= sort '<'\nl[0] \\= without 1 \\ without 7\nl", "[[3], [2]]");
            Gives("var g = [{. cards = [1, 2], name = \"a\" }]\ng[0].cards \\= dropAt 1\ng", "[{. cards = [1], name = \"a\" }]");
            Gives("var d: [int -> [int]]\nd[1] default [3, 1] \\= sort '<'\nd[1] require \\= dropAt 0\nd", "[1 -> [3]]");
            Gives("var d = [\"a\" -> 1, \"b\" -> 2]\nd \\= without \"a\"\nd", "[\"b\" -> 2]");
            Gives("var x = 5\nfunc n: int 'double' => n * 2\nx \\= double \\ double\nx", "20");
            Gives("var a = [1, 2]\nvar b = a\nb \\= dropAt 0\n(a, b)", "([1, 2], [2])");
            Gives("var l = [1, 2, 3]\n1..=2 loop @x { l \\= without x }\nl", "[3]");
            Gives("var l = [1, 2, 3]\n(l count) > 2 ? l \\= dropAt 0 else l \\= without 1\nl", "[2, 3]");
            Gives("([1, 2, 1] has 2, [1] has 2, [1, 2, 1] without 1, [1] without 5)", "(yes, no, [2], [1])");
            Gives("([\"a\", \"b\", \"c\"] dropAt 1, [(1, \"a\")] has (1, \"a\"), [[1], [2]] without [1])", "([\"a\", \"c\"], yes, [[2]])");
            Gives("([1] at 0, [\"a\"] at 0, [1.5] first, [(1, 2)] last, [[1]] first)", "(#ok 1, #ok \"a\", #ok 1.5, #ok (1, 2), #ok [1])");
            Gives("([1.5, undef] without undef, [inf, 1] has inf)", "([1.5], yes)");
            Fails("var d = [1 -> [1]]\nd[1] \\= dropAt 0", "line 2, column 6: There may be no value for this key. Tell what to use in this case, for example: d[1] default [] \\= ...");
            Fails("var l = [1, 2]\nl \\= count", "line 2, column 6: The variable 'l' is of type [int] but the value is of type int.");
            Fails("var l = [[1, 2]]\nl[0] \\= count", "line 2, column 6: The element of 'l' is of type [int] but the value is of type int.");
            Fails("let l = [1, 2]\nl \\= without 1", "line 2, column 1: 'l' cannot be modified, as it is defined with 'let'.");
            Fails("var l = [1, 2]\nl \\= dropAt 2", "line 2, column 6: There is no element 2: the list goes from 0 to 1.");
            Fails("var l: [int]\nl \\= dropAt 0", "line 2, column 6: There is no element 0: the list is empty.");
            Fails("var l = [1, 2]\nl \\= 5", "line 2, column 6: Function name between single quotes expected.");
            Fails("5 \\= string", null);
            Fails("func l: [int] 'f' => l\n[\"a\"] f", null);
            Warns("var l = [1]\nl without 1\nl", "[1]", "line 2, column 3: This has no effect, as its value is not used.");
        }

        private void TestSeveralLines()
        {
            Gives("[1\n2\n3]", "[1, 2, 3]");
            Gives("[\n  1\n\n  2, // two\n  3,\n]", "[1, 2, 3]");
            Gives("[1, ]", "[1]");
            Gives("[(1, 2)\n(3, 4)]", "[(1, 2), (3, 4)]");
            Gives("[1\n-2]", "[1, -2]");
            Gives("[1 +\n2]", "[3]");
            Gives("[4\n\\ string]", "[\"4\"]");
            Gives("[\"a\" -> 1\n\"b\" -> 2\n]", "[\"a\" -> 1, \"b\" -> 2]");
            Gives("[\"a\" ->\n1]", "[\"a\" -> 1]");
            Gives("[[1\n2]\n[3]]", "[[1, 2], [3]]");
            Fails("[1 2]", "line 1, column 4: Expecting ] token.");

            Gives("\"\" count", "0");
            Gives("\"hello\" count", "5");
            Gives("\"5 \u20AC\" count", "3");
            Gives("\"e\u0301t\u00E9\" count", "4"); // the first accent is separate
            Gives("\"\U0001F600!\" count", "2");
            Gives("[\"a\", \"bcd\"] map 'count'", "[1, 3]");

            Gives("\"ab\" repeat 3", "\"ababab\"");
            Gives("\"ab\" repeat 0", "\"\"");
            Gives("\"ab\" repeat (-1)", "\"\"");
            Fails("\"ab\" repeat inf", "line 1, column 6: A string cannot be repeated inf times.");
            Fails("\"ab\" repeat 1000000000000", "line 1, column 6: The string would be too long.");
            Gives("\"ab\" left 4", "\"ab  \"");
            Gives("\"ab\" right 4", "\"  ab\"");
            Gives("\"abcde\" left 4", "\"abcde\"");
            Gives("\"e\u0301\" right 3 \\ count", "4"); // two spaces, as the accent is not seen separately
            Gives("\"{5 string \\ right 3}|\"", "\"  5|\"");
            Fails("\"ab\" left undef", "line 1, column 6: The width of a text cannot be undef.");
        }

        private void TestMissingPipe()
        {
            const string inc = "func a: int 'inc' => a + 1\nfunc a: int 'plus' b: int => a + b\nfunc a: int 'half' -> int? => a div 2\n";
            const string hint = "To apply 'inc' to the result of 'inc', write '\\' between them: 'inc \\ inc'.";
            const string quotes = " To use it as a value, write it between quotes.";
            Fails(inc + "5 inc inc", "line 4, column 7: " + hint + quotes);
            Fails(inc + "5 inc inc print", null);
            Fails(inc + "\"{5 inc inc}\"", "line 4, column 9: " + hint + quotes);
            Fails(inc + "5 inc plus 3", "line 4, column 7: To apply 'plus' to the result of 'inc', write '\\' between them: 'inc \\ plus'.");
            Fails(inc + "5 half require", "line 4, column 8: To apply 'require' to the result of 'half', write '\\' between them: 'half \\ require'.");
            Fails("[2, 1] sorted map @x => x", "line 1, column 15: To apply 'map' to the result of 'sorted', write '\\' between them: 'sorted \\ map'.");
            Gives(inc + "5 inc \\ inc", "7");
            Gives(inc + "5 plus (3 inc)", "9");
            Gives(inc + "let inc = 3\n5 plus inc", "8");
            Gives(inc + "5 half \\ require \\ plus 3", "5");

            // a record is described with the name that the program gives to it
            const string point = "type point = {. x: int, y: int }\ntype line = {. start: point, end: point }\n";
            Fails(point + "{. x = 1, y = 2 } f", "line 3, column 19: There is no function 'f' for (point).");
            Fails(point + "var l: [line] = [5]", "line 3, column 18: The element of the list is of type line but the value is of type int.");
            Fails(point + "{. x = 1 } f", "line 3, column 12: There is no function 'f' for ({. x: int }).");
        }

        private void TestSlice()
        {
            const string xs = "let xs = [1, 2, 3]\n";
            Gives(xs + "(xs slice 0; 3, xs slice 1; 2, xs slice 3; 0)", "([1, 2, 3], [2, 3], [])");
            Gives("var a: [int]\na slice 0; 0", "[]");
            Gives(xs + "let f: ([int]; int; int => [int]) = 'slice'\nxs f 1; 1", "[2]");
            Gives("var a = [1, 2, 3]\na \\= slice 1; 2\na", "[2, 3]");
            Gives("var n = 0\nfunc () 'advance' -> int { n += 1\n n }\n[1, 2, 3, 4] slice (() advance); (() advance)", "[2, 3]");
            Gives("var a = [[1], [2], [3]]\nvar b = a slice 1; 2\nb[0][0] := 9\n(a, b)", "([[1], [2], [3]], [[9], [3]])");
            Gives(xs + "(xs skip inf, xs take inf, xs skip (-inf), xs take (-inf))", "([], [1, 2, 3], [1, 2, 3], [])");
            Gives(xs + "(xs skip 4, xs take (-2), xs skip (-2))", "([], [], [1, 2, 3])");
            foreach (var start in new[] { "-1", "4", "inf", "-inf" })
                Fails(xs + $"xs slice ({start}); 0", $"line 2, column 4: The slice cannot start at {start}. Choose a start from 0 to 3.");
            foreach (var count in new[] { "-1", "2", "inf", "9223372036854775806" })
                Fails(xs + $"xs slice 2; ({count})", $"line 2, column 4: The slice cannot have {count} elements. Choose a count from 0 to 1.");
            foreach (var call in new[] { "slice undef; 1", "slice 0; undef", "skip undef" })
                Fails(xs + "xs " + call, "line 2, column 4: The number of elements cannot be undef.");
            Gives("var a: [int]\n(a has 1, a without 1)", "(no, [])");
            Gives("var a = [[1], [2], [1]]\nvar b = a without [1]\nb[0][0] := 9\n(a, b)", "([[1], [2], [1]], [[9]])");
            Gives("(15 clamp 0; 10, 5 clamp 0; 10, (-2) clamp 0; 10)", "(10, 5, 0)");
            Gives("let x = 1.5\nlet n = 2\n(n clamp 0; x, 30% clamp 0%; 20%, 30° clamp 45°; 90°)", "(1.5, 20%, 45°)");
            Gives("(5 clamp 10; 0, 5 clamp 2; 2, 1° clamp 2°; 0°)", "(undef, 2, undef)");
            Gives("(undef clamp 0; 1, 0 clamp undef; 1, 0 clamp 1; undef)", "(undef, undef, undef)");
        }

        private void TestLoopOnDictionary()
        {
            const string D = "let d = [\"a\" -> 1, \"b\" -> 2]\n";
            Prints(D + "d loop @key -> @value { \"{key} = {value}\" print }", "a = 1\nb = 2\n");
            Prints(D + "d loop _ -> @v { v print }\nd loop @k -> _ { k print }", "1\n2\na\nb\n");
            Prints(D + "d loop @k -> @v; @i {\n i = 0 ? next\n (k, v, i) print\n}", "(\"b\", 2, 1)\n");
            Prints("[(1, 2) -> (3, 4)] loop (@a, @b) -> (@c, @d)\n{ (a, b, c, d) print }", "(1, 2, 3, 4)\n");
            Prints(D + "func n: int 'f'\n | 0 -> d loop @k -> @v { v print }\n | _ -> 5 print\n0 f\n1 f", "1\n2\n5\n");
            Prints(D + "d loop (@k, @v) { k print }", "a\nb\n");
            const string OnlyLoop = "'@key -> @value' is only for the instructions of a loop. A function receives the pair: '(@key, @value) => ...'.";
            Fails(D + "d loop @k -> @v => v print", "line 2, column 11: " + OnlyLoop);
            Fails(D + "d where @k -> @v => v > 1", "line 2, column 12: " + OnlyLoop);
            Fails(D + "d loop @k -> @k { k print }", "line 2, column 14: There are several captures named '@k'.");
            Fails("[(1, 2)] loop @a -> @b { a print }", "line 1, column 15: '@key -> @value' is for a dictionary but the value is of type [(int, int)]. Write a tuple: '(@a, @b)'.");
            Fails("[1] loop @a -> @b { a print }", "line 1, column 10: '@key -> @value' is for a dictionary but the value is of type [int].");
        }

        private void TestLoopIndex()
        {
            Prints("[\"a\", \"b\"] loop @x; @i { \"{i}: {x}\" print }", "0: a\n1: b\n");
            Prints("[\"a\"] loop @x;\n @i\n{ (x, i) print }", "(\"a\", 0)\n");
            Prints("[\"a\" -> 1, \"b\" -> 2] loop (@k, @v); @i {\n i = 0 ? next\n \"{i} {k} {v}\" print\n}", "1 b 2\n");
            Prints("5..=6 loop @n; @i { (n, i) print }", "(5, 0)\n(6, 1)\n");
            Prints("5..=6 loop _; @i { i print }", "0\n1\n");
            Prints("1 flow @x => x * 2 loop @x; @i {\n i = 3 ? break\n (x, i) print\n}", "(1, 0)\n(2, 1)\n(4, 2)\n");
            Prints("[[1, 2], [3]] loop @row; @y { row loop @v; @x { \"{x},{y}={v}\" print } }", "0,0=1\n1,0=2\n0,1=3\n");
            Gives("var fs: [(() => int)] = []\n[5, 6] loop _; @i { fs ++= [() => i] }\nfs map (@f => () f)", "[0, 1]");
            Gives("func xs: [int] 'find' n: int -> int? {\n xs loop @x; @i { x = n ? return #ok i }\n #none\n}\n([5, 6] find 6, [5] find 7)", "(#ok 1, #none)");
            Fails("[1] loop @x; @x { x print }", "line 1, column 1: The name 'x' is used for the element and for its index.");
            Fails("[1] loop @x; @i { i := 2 }", "line 1, column 19: '@i' cannot be modified. Copy it to a variable if needed: 'var copy = i'.");
            Fails("[1] loop @x; @i => x print", "line 1, column 10: A function after 'loop' only receives the element. "
                + "To have the index as well, write the instructions between braces: a loop @x; @i { ... }");
            Fails("1 < 2 loop _; @i { i print }", "line 1, column 1: There is no value to use, as the loop repeats while a condition is true.");

            Gives("[\"a\", \"b\"] indexed", "[(\"a\", 0), (\"b\", 1)]");
            Gives("let e: [string] = []\ne indexed", "[]");
            Gives("5..=6 \\ indexed", "[(5, 0), (6, 1)]");
            Gives("[\"a\", \"b\", \"c\"] indexed \\ where (_, @i) => i mod 2 = 0 \\ map (@x, _) => x", "[\"a\", \"c\"]");
            Gives("1 flow @x => x * 2 \\ indexed \\ take 3 \\ list", "[(1, 0), (2, 1), (4, 2)]");

            Gives("[[1, 2], [], [3]] flatten", "[1, 2, 3]");
            Gives("[[[1]], [[2, 3]]] flatten", "[[1], [2, 3]]");
            Gives("let e: [[int]] = []\ne flatten", "[]");
            Fails("[1] flatten", "line 1, column 5: There is no function 'flatten' for ([int]). "
                + "It exists for (any T-flow-flow) or ([any T]-flow) or ([[any T]]).");
            Gives("1..=inf \\ flow \\ map @n => [n, n * 10] \\ flatten \\ take 5 \\ list", "[1, 10, 2, 20, 3]");
            Gives("1..=inf \\ flow \\ map @n => { 1..=n \\ flow } \\ flatten \\ take 6 \\ list", "[1, 1, 2, 1, 2, 3]");
            Gives("1..=5 \\ flow \\ map @n => { 1..=(n - 3) \\ flow } \\ flatten \\ list", "[1, 1, 2]");
            Gives("1..=5000 \\ flow \\ map @n => [n] \\ flatten \\ count", "5000");
            Fails("1..=inf \\ indexed", "line 1, column 11: The range is too long to be a list.");
        }

        private void TestExpectedResult()
        {
            const string Empty = "any T func s: string 'empty' -> [T] => []\n";
            Gives(Empty + "let a: [int] = \"x\" empty\na", "[]");
            Gives(Empty + "func () 'f' -> [string] => \"x\" empty\n() f ++ [\"a\"]", "[\"a\"]");
            Fails(Empty + "\"x\" empty \\ print", "line 2, column 5: The result of 'empty' has the type that is expected, which is not known here. "
                + "Store it in a variable with a type, for example: let x: type = ...");
            Gives("any T func s: string 'nothing' -> T? => #none\nlet a: int? = \"x\" nothing\nlet b: int = \"x\" nothing \\ default 5\n(a, b)", "(#none, 5)");
            Gives("any T func s: string 'load' -> T | err => s parseJson\nlet a: [int] = \"[5]\" load \\ recover []\na", "[5]");
        }

        private void TestJson()
        {
            const string Person = "type person = {. name: string, age: int, email: string = \"none\", nick: string? = #none }\n";
            static string Quote(string text) => "\"" + text.Replace("\"", "\"\"").Replace("{", "{{").Replace("}", "}}").Replace("\n", "\" ++ lf ++ \"") + "\"";
            void Reads(string type, string json, string expected) 
                => Gives($"{Person}let lf = \"{{#10}}\"\nlet x: {type} | err = ({Quote(json)}) parseJson\nx", expected);
            void Writes(string type, string value, string json) 
                => Gives($"{Person}let x: {type} = {value}\nx formatJson = {Quote(json)}", "yes");

            Reads("int", "5", "5");
            Reads("int", " 5.0 ", "5");
            Reads("int", "5e2", "500");
            Reads("int", "9007199254740993", "9007199254740993");
            Reads("percent", "20", "20%");
            Reads("percent", "0.5", "0.5%");
            Reads("angle", "-90", "-90°");
            Reads("float", "1E150", "1E+150");
            Reads("float", "5", "5.0");
            Reads("decimal", "0.1", "0.1");
            Reads("bool", "true", "yes");
            Reads("string", "\"\\u00e9\\t\"", "\"é\t\"");
            Reads("codepoint", "\"é\"", "\"é\"");
            Reads("int?", "null", "#none");
            Reads("int?", "5", "#ok 5");
            Reads("[int?]", "[1, null]", "[#ok 1, #none]");
            Reads("(int, string)", "[1, \"a\"]", "(1, \"a\")");
            Reads("[string -> int]", "{\"a\": 1, \"b\": 2, \"a\": 3}", "[\"a\" -> 3, \"b\" -> 2]");
            Reads("int | string | [int]", "[5]", "[5]");
            Reads("json", "{\"a\": [1, 2.5, null, true, \"x\"]}", "[\"a\" -> [1.0, 2.5, #null, yes, \"x\"]]");
            Reads("json", "null", "#null");
            Reads("person", "{\"name\": \"Ada\", \"age\": 36, \"other\": []}", "{. name = \"Ada\", age = 36, email = \"none\", nick = #none }");
            Reads("person", "{\"nick\": \"T\", \"email\": \"a@b\", \"name\": \"Tim\", \"age\": 5}", "{. name = \"Tim\", age = 5, email = \"a@b\", nick = #ok \"T\" }");

            Reads("person", "{}", "#err \"The field 'name' is missing.\"");
            Reads("person", "{\"name\": \"Ada\"}", "#err \"The field 'age' is missing.\"");
            Reads("{. a: int? }", "{}", "#err \"The field 'a' is missing.\"");
            Reads("{. a: int? }", "{\"a\": null}", "{. a = #none }");
            Reads("int", "null", "#err \"A value of type int is needed but there is null.\"");
            Reads("[float]", "[1, null]", "#err \"[1]: A value of type float is needed but there is null.\"");
            Reads("percent", "\"5%\"", "#err \"A value of type percent is needed but there is \"\"5%\"\".\"");
            Reads("[person]", "[{\"name\": \"Ada\", \"age\": 5}, {\"name\": \"Tim\", \"age\": \"x\"}]", "#err \"[1].age: A value of type int is needed but there is \"\"x\"\".\"");
            Reads("person", "{\"name\": null}", "#err \"name: A value of type string is needed but there is null.\"");
            Reads("[string -> [int]]", "{\"a\": {}}", "#err \"a: A value of type [int] is needed but there is an object.\"");
            Reads("(int, string)", "[1]", "#err \"2 values are needed but there are 1.\"");
            Reads("int", "5.5", "#err \"A value of type int is needed but there is 5.5.\"");
            Reads("int", "12345678901234567890", "#err \"The number 12345678901234567890 is too large for the type int.\"");
            Reads("float", "1E400", "#err \"The number 1E400 is too large for the type float.\"");
            Reads("codepoint", "\"ab\"", "#err \"A value of type codepoint is needed but there is \"\"ab\"\".\"");
            Reads("string", "\"\\ud800\"", "#err \"The text contains invalid characters.\"");
            Reads("int", " ", "#err \"The JSON text is empty.\"");
            Reads("[int]", "[1,\n é]", "#err \"The JSON text is not valid at line 2, column 2.\"");
            Reads("int", "5 6", "#err \"The JSON text is not valid at line 1, column 3.\"");

            Reads("json", new string('[', 65) + new string(']', 65), "#err \"The JSON text has more than 64 levels.\"");
            const string Deep = "func n: int 'nest' j: json -> json => n = 0 ? j else (n - 1) nest [j]\n";
            Gives(Deep + "let j: json = 64 nest 1\nlet k: json | err = j formatJson \\ parseJson\nk = j", "yes");
            Fails(Deep + "65 nest 1 \\ formatJson", "line 2, column 13: The value cannot be written in JSON, as it has more than 64 levels.");

            Writes("[int?]", "[#ok 1, #none]", "[1,null]");
            Writes("[percent]", "[20%, 0.5%]", "[20,0.5]");
            Writes("angle", "-90°", "-90");
            Writes("float", "5", "5");
            Writes("decimal", "1.50", "1.5");
            Writes("[string]", "[\"é€<\", \"a\"\"b\"]", "[\"é€<\",\"a\\\"b\"]");
            Writes("(int, bool)", "(1, no)", "[1,false]");
            Writes("codepoint", "\"a\"", "\"a\"");
            Writes("[string -> int]", "[\"a\" -> 1]", "{\"a\":1}");
            Writes("json", "[\"type\" -> \"circle\", \"radius\" -> 5, \"color\" -> #null]", "{\"type\":\"circle\",\"radius\":5,\"color\":null}");
            Writes("person", "{. name = \"Tim\", age = 5, nick = #none }", "{\"name\":\"Tim\",\"age\":5,\"email\":\"none\",\"nick\":null}");
            Writes("person", "{. name = \"Tim\", age = 5, nick = #ok \"T\" }", "{\"name\":\"Tim\",\"age\":5,\"email\":\"none\",\"nick\":\"T\"}");

            // reading what has been written gives the same value, even if there is a default value
            const string Port = "type c = {. port: int? = #ok 8080, host: string = \"h{1 + 1}\", area -> int => (port default 0) * 2 }\n";
            Gives(Port + "let a: c = {. port = #none }\nlet b: c | err = a formatJson \\ parseJson\n(a formatJson, b = a)", 
                "(\"{{\"\"port\"\":null,\"\"host\"\":\"\"h2\"\"}}\", yes)");
            Gives(Port + "let f: (string => ([c] | err)) = parseJson\n[\"[{{}}]\", \"[2\"] map f", 
                "[[{. port = #ok 8080, host = \"h2\" }], #err \"The JSON text is not valid at line 1, column 3.\"]");
            Gives("[[1], [2]] map formatJson", "[\"[1]\", \"[2]\"]");
            Gives("type T-box = {. content: T, n: int = 3 }\nlet b: int-box | err = \"{{\"\"content\"\": 5}}\" parseJson\nb", "{. content = 5, n = 3 }");
            Gives("func s: string 'load' -> [int] | err {\n let l: [int] = s parseJson \\ require\n l ++ [0]\n}\n(\"[1]\" load, \"[a]\" load)", 
                "([1, 0], #err \"The JSON text is not valid at line 1, column 2.\")");
            Gives("func s: string 'load' -> int | err => s parseJson\n\"5\" load", "5");

            Fails("\"5\" parseJson \\ print", "line 1, column 5: The result of 'parseJson' has the type that is expected, which is not known here. "
                + "Store it in a variable with a type, for example: let x: type | err = ...");
            Fails("let p: int = \"5\" parseJson", "line 1, column 18: The variable 'p' is of type int but the value is of type (int | err).");
            Fails("type s = #circle int | #square int\nlet x: s = #circle 5\nx formatJson", 
                "line 3, column 3: JSON has no equivalent for the tag '#circle'. Convert the value to another type, for example to 'json'.");
            Fails("(1..=5) formatJson", "line 1, column 9: JSON has no equivalent for the type range.");
            Fails("let y: int | percent | err = \"5\" parseJson", "line 1, column 34: In JSON, nothing distinguishes int and percent. Use only one of these types.");
            Fails("[1 -> 2] formatJson", "line 1, column 10: JSON has no equivalent for the type [int -> int]. The keys must be of type string.");
            Fails("let y: int | float | err = \"5\" parseJson", "line 1, column 32: In JSON, nothing distinguishes int and float. Use only one of these types.");
            Fails("any T func x: T 'save' -> string => x formatJson\n(1..=5) save", 
                "line 2, column 9: 'save' cannot be used with T = range: JSON has no equivalent for the type range.");
            Fails("[inf int] formatJson", "line 1, column 11: [0]: inf cannot be written in JSON.");
            Fails("let x: int? = #ok undef\nx formatJson", "line 2, column 3: undef cannot be written in JSON. Use an optional type if there can be no value.");
            Fails("type a = {. b: [float], c: [string -> {. d: float }] }\nlet x: a = {. b = [1], c = [\"x y\" -> {. d = undef }] }\nx formatJson", 
                "line 3, column 3: c.x y.d: undef cannot be written in JSON. Use an optional type if there can be no value.");
            Fails("[5%, -inf percent] formatJson", "line 1, column 20: [1]: -inf cannot be written in JSON.");
        }

        /// <summary>
        /// Real requests to a server, which is stopped afterwards
        /// </summary>
        private void TestServer()
        {
            Compare("path", "a|b c|d/e|é", string.Join('|', Web.WebServer.ReadPath("/a//b%20c/d%2Fe/%C3%A9/")!));
            Compare("empty path", "", string.Join('|', Web.WebServer.ReadPath("/")!));
            foreach (var path in new[] { "/a/../b", "/a/%2e%2E/b", "/a/..%5Cb", "/x%2F../b", "/.", "/a%00" })
                Compare(path, "refused", Web.WebServer.ReadPath(path) == null ? "refused" : "accepted");
            Compare("dots", "a..b|...", string.Join('|', Web.WebServer.ReadPath("/a..b/...")!));
            Compare("query", "a=1|b=x y&z|c=|=d", string.Join('|', Web.WebServer.ReadQuery("a=1&b=x+y%26z&c&=d").Select(q => $"{q.Key}={q.Value}")));
            Compare("address", "/caf%C3%A9?a=%20b%0D%0A", Web.WebFunctions.EncodeAddress("/café?a=%20b\r\n"));

            const string Answer = """
                func r: request 'answer' -> response
                  | #get {. path = [] } -> #html "<b>home</b>"
                  | #get {. path = ["hello", @name], query = @query } -> #text "Hello {name}{query["end"] default "."}"
                  | #post {. path = ["double"], body = @body } ->
                      (body parseInt | #ok @n -> #json (n * 2 \ formatJson) | #none -> #badRequest "Not a number")
                  | #delete {. path = ["files", ...@rest] } -> #text "{rest}"
                  | #get {. path = ["old"] } -> #redirect "/new page"
                  | #get {. path = ["busy"] } -> #error (503, "Later")
                  | #get {. path = ["wrong"] } -> #error (200, "")
                  | #get {. path = ["fail"] } -> #text ([1][5] string)
                  | _ -> #notFound

                """;
            Compare("requests", """
                200 text/html <b>home</b>
                200 text/plain Hello Zoé.
                200 text/plain Hello a b!
                200 application/json 42
                400 text/plain Not a number
                404 text/plain Not found.
                200 text/plain ["a", "b"]
                303 text/plain /new%20page 
                503 text/plain Later
                500 text/plain The server could not answer.
                500 text/plain The server could not answer.
                200 text/html 
                501 text/plain This method is not available.
                400 text/plain The content is not a text in UTF-8.
                200 text/html <b>home</b>
                started
                GET /wrong: The number of an error goes from 400 to 599, but it is 200.
                GET /fail: There is no element 5: the list goes from 0 to 0.
                #done

                """.ReplaceLineEndings("\n"),
                Serve(Answer + "let result = 'answer' serve PORT\nresult print", "GET /", "GET /hello/Zo%C3%A9", "GET /hello/a%20b?end=%21", "POST /double 21", "POST /double x", "GET /double", 
                    "DELETE /files/a/b", "GET /old", "GET /busy", "GET /wrong", "GET /fail", "HEAD /", "OPTIONS /", "POST /double \u00ff", "GET /"));
            Compare("lambda", "200 text/plain #put {. path = [\"a\"], query = [\"b\" -> \"\"], body = \"c\", form = [] }\n"
                + "200 text/plain \n200 text/plain #get {. path = [], query = [] }\n200 text/plain #delete {. path = [], query = [] }\nstarted\n", 
                Serve("(@r => #text \"{r}\") serve PORT \\ require", "PUT /a?b c", "HEAD /", "GET /", "DELETE / x"));
            // the variables that are kept, 'return' and errors that are handled in the function
            Compare("inside a function", "200 text/plain a1\n200 text/plain b\nstarted\n5\n", 
                Serve("func port: int 'start' -> int | err {\n let k = 1\n (@r => {\n  r path \\ isEmpty ? return #text \"a{k}\"\n  ([1][3] string) except \"b\" \\ (@s => #text s)\n }) serve port \\ require\n 5\n}\nPORT start \\ print".Replace(" \\ (@s => #text s)", " | @s -> #text s"), 
                    "GET /", "GET /x"));
            // what is sent does not change if the program modifies its variable afterwards
            Compare("bytes", "200 image/png A!B\n200 text/csv a;b\n200 image/png \n500 text/plain The server could not answer.\nstarted\n"
                + "GET /wrong: The type of a content is for example \"image/png\", but it is \"png\".\n",
                Serve("""
                    let image = "41 21 42" bytes
                    func r: request 'answer' -> response => r
                      | #get {. path = ["a.png"] } -> {
                          var data = image
                          let answer: response = #content ("image/png", data)
                          data[0] := 0
                          answer
                        }
                      | #get {. path = ["a.csv"] } -> #content ("text/csv; charset=utf-8", "a;b" encode #utf8)
                      | #get {. path = ["wrong"] } -> #content ("png", image)
                      | _ -> #notFound
                    'answer' serve PORT \ require
                    """.ReplaceLineEndings("\n"), "GET /a.png", "GET /a.csv", "HEAD /a.png", "GET /wrong"));
            Compare("used port", "200 text/plain a\nstarted\n#err \"The port PORT is already used.\"\n",
                Serve("(@r => { (@q => #text \"b\") serve PORT \\ print\n#text \"a\" }) serve PORT \\ require", "GET /"));

            // with a state, which stays as it was after an exception
            Compare("state", "200 text/plain 0a\n200 text/plain 1b\n500 text/plain The server could not answer.\n500 text/plain The server could not answer.\n"
                + "404 text/plain Not found.\n200 text/plain 3c\nstarted\nGET /fail: There is no element 9: the list goes from 0 to 2.\n"
                + "GET /wrong: The number of an error goes from 400 to 599, but it is 1.\n",
                Serve("""
                    func n: [string] 'answer' r: request -> (response, [string]) => r
                      | #get {. path = ["add", @x] } -> (#text "{n count}{x}", n ++ [x])
                      | #get {. path = ["fail"] } -> { 
                          var m = n
                          m ++= ["z"]
                          (#text m[9], m)
                        }
                      | #get {. path = ["wrong"] } -> (#error (1, ""), [])
                      | _ -> (#notFound, n ++ ["?"])
                    let start: [string] = []
                    start serve 'answer'; PORT \ require
                    """.ReplaceLineEndings("\n"), "GET /add/a", "GET /add/b", "GET /fail", "GET /wrong", "GET /", "GET /add/c"));
            Compare("state in a lambda", "200 text/plain 5\n200 text/plain 6\nstarted\n", 
                Serve("5 serve (@n; @r => (#text \"{n}\", n + 1)); PORT \\ require", "GET /", "GET /"));
            Fails("5 serve (@n; @r => (#notFound, \"a\")); 80 \\ require", "line 1, column 20: The lambda returns (response, int) but the value is of type (response, string).");
            Gives("5 serve (@n; @r => (#notFound, n)); 0", "#err \"A port goes from 1 to 65535, but it is 0.\"");

            Gives("func r: request 'answer' -> response => r | #post {. body = @body } -> #text body | _ -> #notFound\n(#post {. path = [] } \\ answer, #get {. path = [] } \\ answer)", "(#text \"\", #notFound)");
            Gives("func r: request 'answer' -> response => r path = [\"a\"] ? #text \"ok\" else #notFound\n"
                + "let all: [request] = [#get {. path = [\"a\"] }, #post {. path = [\"a\"] }, #put {. path = [\"a\"] }, #patch {. path = [\"a\"] }, #delete {. path = [] }]\nall map answer", 
                "[#text \"ok\", #text \"ok\", #text \"ok\", #text \"ok\", #notFound]");
            Gives("func r: request 'answer' -> response => #notFound\n'answer' serve 0", "#err \"A port goes from 1 to 65535, but it is 0.\"");
            Fails("func r: request 'answer' -> response => #notFound\n'answer' serve 0 \\ require", null);
            Fails("func r: request 'answer' -> response\n | #gte _ -> #notFound\n | _ -> #notFound", "line 2, column 4: There is no tag #gte in the type request.");
            Fails("func r: request 'answer' -> response\n | #get {. path = [\"a\"] } -> #notFound", null);
            Fails("func r: request 'answer' -> response\n | {. path = [\"a\"] } -> #notFound\n | _ -> #notFound", 
                "line 2, column 4: The value is of type request but the pattern is a record. Write a tag before it, for example '#get {. ... }'.");
            Fails("func r: request 'answer' -> response\n | #get {. body = @body } -> #text body\n | _ -> #notFound", "line 2, column 9: There is no field 'body' in readRequest.");
            Fails("func r: request 'answer' -> response => #text \"{r.path}\"", 
                "line 1, column 50: There is no field 'path' as the value is of type request. 'path' is a function: write 'r path'.");
            Fails("var n = 0\nfunc r: request 'answer' -> response {\n n += 1\n #text \"{n}\"\n}\n'answer' serve 80 \\ require", 
                "line 6, column 1: The function 'answer' cannot be used as a value, because it modifies 'n', which is defined outside of it.");
        }

        /// <summary>
        /// Gives the answers to the requests "METHOD /path body", or "FORM /path body" to send a form, then what is written by the server and the program
        /// </summary>
        private string Serve(string source, params string[] requests)
        {
            using (var free = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0))
            {
                free.Start();
                source = source.Replace("PORT", ((System.Net.IPEndPoint)free.LocalEndpoint).Port.ToString());
            }
            var text = "";
            var log = "";
            var port = 0;
            var (onStarted, writeLog, output) = (Web.WebServer.OnStarted, Web.WebServer.Log, Console.Out);
            using var written = new StringWriter { NewLine = "\n" };
            Task? client = null;
            try
            {
                Web.WebServer.Log = message => log += message + "\n";
                Web.WebServer.OnStarted = (server, number) =>
                {
                    port = number;
                    log += "started\n";
                    client = Task.Run(async () =>
                    {
                        try
                        {
                            await SendAll(number);
                        }
                        finally
                        {
                            server.Stop();
                        }
                    });
                };
                Console.SetOut(written);
                new VMApplication(optimize).RunSource(source);
                client?.Wait();
            }
            catch (Exception e)
            {
                log += $"{e.GetType().Name} {e.Message}\n";
            }
            finally
            {
                Console.SetOut(output);
                (Web.WebServer.OnStarted, Web.WebServer.Log) = (onStarted, writeLog);
            }
            return (text + log + written).Replace(port.ToString(), "PORT");

            async Task SendAll(int number)
            {
                using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
                foreach (var request in requests)
                {
                    var parts = request.Split(' ', 3);
                    using var message = new HttpRequestMessage(new(parts[0] == "FORM" ? "POST" : parts[0]), $"http://localhost:{number}{parts[1]}");
                    if (parts.Length == 3)
                        message.Content = new ByteArrayContent(parts[2] == "\u00ff" ? [0xff] : System.Text.Encoding.UTF8.GetBytes(parts[2]));
                    if (parts[0] == "FORM")
                        message.Content!.Headers.ContentType = new("application/x-www-form-urlencoded", "UTF-8");
                    using var response = await client.SendAsync(message);
                    var address = response.Headers.TryGetValues("Location", out var values) ? values.First() + " " : "";
                    text += $"{(int)response.StatusCode} {response.Content.Headers.ContentType?.MediaType} {address}{await response.Content.ReadAsStringAsync()}\n";
                }
            }
        }

        private void TestListCalculations()
        {
            foreach (var (values, results) in new[]
            {
                ("[int] = [3, 1, 2]", "(6, 2.0, 1, 3)"), ("[int] = [1, 2]", "(3, 1.5, 1, 2)"), ("[int] = []", "(0, undef, undef, undef)"),
                ("[float] = [1.5, 2.5]", "(4.0, 2.0, 1.5, 2.5)"), ("[float] = []", "(0.0, undef, undef, undef)"),
                ("[decimal] = [0.1, 0.4]", "(0.5, 0.25, 0.1, 0.4)"), ("[decimal] = []", "(0, undef, undef, undef)"),
                ("[percent] = [20%, 35%]", "(55%, 27.5%, 20%, 35%)"), ("[percent] = []", "(0%, undef, undef, undef)"),
                ("[angle] = [10°, 30°]", "(40°, 20°, 10°, 30°)"), ("[angle] = []", "(0°, undef, undef, undef)"),
                ("[int] = [1, undef]", "(undef, undef, undef, undef)"), ("[float] = [undef, 1]", "(undef, undef, undef, undef)"),
                ("[int] = [1, inf]", "(inf, inf, 1, inf)"),
            })
            {
                // a flow gives the same results as a list
                Gives($"let a: {values}\n(a sum, a average, a min, a max)", results);
                Gives($"let a: {values}\nlet f = a flow\n(f sum, f average, f min, f max)", results);
            }
            Gives("1 flow @x => x * 2 \\ while @x => x < 100 \\ sum", "127");
            Gives("1..=inf \\ flow \\ map (@x => x * x) \\ take 3 \\ average", "4.666666666666667");
            Prints("1..=3 \\ flow \\ map @x => { \"get {x}\" print\nx } \\ average \\ print", "get 1\nget 2\nget 3\n2.0\n");
            Fails("[\"a\"] \\ flow \\ sum", "line 1, column 16: 'sum' applies to numbers but the elements are of type string.");
            Fails("[\"a\"] \\ flow \\ max", "line 1, column 16: 'max' applies to numbers but the elements are of type string. To find the last one in order, write for example: a \\ list \\ last '<'.");
            Gives("([3, 1, 2] sum, [3, 1, 2] average, [3, 1, 2] min, [3, 1, 2] max)", "(6, 2.0, 1, 3)");
            Gives("[1, 2] average", "1.5");
            Gives("([1.5, 2] sum, [1.5, 2.5] average, [1.5, 2] min, [1.5, 2] max)", "(3.5, 2.0, 1.5, 2.0)");
            Gives("let d: [decimal] = [0.1, 0.4]\n(d sum, d average, d min, d max)", "(0.5, 0.25, 0.1, 0.4)");
            Gives("([20%, 35%] sum, [20%, 35%] average, [20%, 35%] min, [20%, 35%] max)", "(55%, 27.5%, 20%, 35%)");
            Gives("([10°, 30°] sum, [10°, 30°] average, [10°, 30°] min, [10°, 30°] max)", "(40°, 20°, 10°, 30°)");
            Gives("let e: [int] = []\n(e sum, e average, e min, e max)", "(0, undef, undef, undef)");
            Gives("let e: [float] = []\n(e sum, e average, e min, e max)", "(0.0, undef, undef, undef)");
            Gives("let e: [decimal] = []\n(e sum, e average, e min, e max)", "(0, undef, undef, undef)");
            Gives("let e: [percent] = []\n(e sum, e average, e min, e max)", "(0%, undef, undef, undef)");
            Gives("let e: [angle] = []\n(e sum, e average, e min, e max)", "(0°, undef, undef, undef)");
            Gives("let e: [int] = []\ne max \\ finite \\ default 5", "5");
            Gives("([1, undef] sum, [1, undef, 0] average, [1, undef, 0] min, [1, undef, 0] max)", "(undef, undef, undef, undef)");
            Gives("let low: [int] = [-inf]\n([1, inf] average, [1, inf] min, low max)", "(inf, 1, -inf)");
            Gives("(1..=4 \\ sum, 1..=4 \\ average, 1..=4 \\ min, 1..=4 \\ max)", "(10, 2.5, 1, 4)");
            Gives("(1..<1 \\ sum, 1..<1 \\ average, 1..<1 \\ min, 1..<1 \\ max)", "(0, undef, undef, undef)");
            Fails("1..=inf \\ sum", "line 1, column 11: 'reduce' would never end, as the range 1..=inf has no end.");
            Gives("[[1, 2], [3]] map sum", "[3, 3]");
            Gives("func l: [int] 'average' => 7\n[1] average", "7");
            Fails("[\"a\"] sum", "line 1, column 7: 'sum' applies to numbers but the elements are of type string.");
            Fails("[yes] average", "line 1, column 7: 'average' applies to numbers but the elements are of type bool.");
            Fails("[\"a\"] min", "line 1, column 7: 'min' applies to numbers but the elements are of type string. To find the first one in order, write for example: a first '<'.");
            Fails("[\"a\"] max", "line 1, column 7: 'max' applies to numbers but the elements are of type string. To find the last one in order, write for example: a last '<'.");

            Gives("([\"b\", \"a\", \"c\"] first '<', [\"b\", \"a\", \"c\"] last '<')", "(#ok \"a\", #ok \"c\")");
            Gives("let e: [string] = []\n(e first '<', e last '<')", "(#none, #none)");
            Gives("[3, 1, 2] first '>' \\ default 0", "3");
            // the same as a sort: equal elements stay in the same order, and undef is at the end
            const string Pairs = "let xs = [(2, 1), (1, 2), (2, 3), (1, 4)]\n";
            Gives(Pairs + "(xs first ((@a, _); (@b, _) => a < b), xs last ((@a, _); (@b, _) => a < b))", "(#ok (1, 2), #ok (2, 3))");
            Gives(Pairs + "let f: ((int, int); (int, int) => bool) = (@a, _); (@b, _) => a < b\n(xs first f = (xs sort f \\ first)) & (xs last f = (xs sort f \\ last))", "yes");
            Gives("([undef, 3, 1] first '<', [3, undef, 1] last '<', [undef, 3, 1] first '>')", "(#ok 1, #ok undef, #ok 3)");
            Fails("[1, 2] first @x => x > 1", "line 1, column 14: The function after 'first' compares two elements, like '<'. "
                + "To find the first one for which a condition is true, write for example: a where @x => ... \\ first");
            Fails("[{. a = 1 }] last @.a", "line 1, column 19: The function after 'last' compares two elements, like '<'. "
                + "To find the last one for which a condition is true, write for example: a where @x => ... \\ last");
            Gives("any T func xs: [T] 'first' f: (T => bool) -> T? => xs where f \\ first\n[1, 2] first @x => x > 1", "#ok 2");
        }

        private void TestTakeAndSkip()
        {
            Gives("[1, 2, 3] take 2", "[1, 2]");
            Gives("[1, 2, 3] skip 2", "[3]");
            Gives("[1, 2, 3] takeLast 2", "[2, 3]");
            Gives("[1, 2, 3] skipLast 2", "[1]");
            Gives("[1, 2, 3] take 5", "[1, 2, 3]");
            Gives("[1, 2, 3] skip inf", "[]");
            Gives("[1, 2, 3] takeLast (-1)", "[]");
            Gives("[1, 2, 3] skipLast 0", "[1, 2, 3]");
            Fails("[1, 2] take undef", "line 1, column 8: The number of elements cannot be undef.");
            Gives("var a = [[1], [2]]\nvar b = a take 1\nb[0][0] := 5\na", "[[1], [2]]");
            Gives("var a = [1, 2, 3]\na \\= skip 1 \\ take 1\na", "[2]");

            const string accents = "\"e\u0301t\U0001F600\""; // e, accent, t, emoji
            Gives("\"hello\" take 3", "\"hel\"");
            Gives("\"hello\" skip 3", "\"lo\"");
            Gives("\"hello\" takeLast 3", "\"llo\"");
            Gives("(\"été\" startsWith \"é\", \"ab\" startsWith \"ab\", \"ab\" startsWith \"b\", \"ab\" startsWith \"abc\")", "(yes, yes, no, no)");
            Gives("(\"été\" endsWith \"é\", \"ab\" endsWith \"ab\", \"ab\" endsWith \"a\", \"ab\" endsWith \"cab\")", "(yes, yes, no, no)");
            Gives("(\"\" startsWith \"a\", \"\" endsWith \"a\", \"ab\" startsWith \"\", \"ab\" endsWith \"\")", "(no, no, yes, yes)");
            Gives("let s = \"cd\"\n(\"cde\" startsWith s, \"abcd\" endsWith s)", "(yes, yes)");
            Fails("\"ab\" startsWith 5", "line 1, column 6: There is no function 'startsWith' for (string, int). "
                + "It exists for (string, string) or (string, codepoint).");
            Gives("\"hello\" skipLast 3", "\"he\"");
            Gives("\"hello\" take 9", "\"hello\"");
            Gives("\"\" takeLast 2", "\"\"");
            Gives(accents + " takeLast 1", "\"\U0001F600\"");
            Gives(accents + " skipLast 1 \\ count", "3");
            Gives("\"hello\" at 1", "#ok \"e\"");
            Gives("\"hello\" at 5", "#none");
            Gives("\"hello\" at (-1)", "#none");
            Gives(accents + " at 3", "#ok \"\U0001F600\"");
            Gives(accents + " at 4", "#none");
            Gives("\"hello\" first \\ default \"?\"", "\"h\"");
            Gives(accents + " last", "#ok \"\U0001F600\"");
            Gives("\"\" last", "#none");
            Gives("[\"a\"] at 0", "#ok \"a\"");

            Gives("\"abc\" codes", "[\"a\", \"b\", \"c\"]");
            Gives(accents + " codes \\ map 'ordinal'", "[101, 769, 116, 128512]");
            Gives(accents + " codes \\ join \"\" \\ count", "4");
            Gives(accents + " chars \\ count", "3");
            Gives(accents + " chars \\ take 1 \\ join \"\" \\ count", "2");
            Gives("[\"a\", \"b\"] join \", \"", "\"a, b\"");
            Gives("var a: [string]\na join \", \"", "\"\"");
            Gives("[\"a\", \"b\"] join", "\"ab\"");
            Gives("\"cba\" codes \\ sort '<' \\ join", "\"abc\"");
            Gives("\"abc\" chars \\ map @c => c ++ c \\ join \\ count", "6");
            Gives("[[\"a\", \"b\"], [\"c\"]] map join", "[\"ab\", \"c\"]");
            Gives("\"abc\" chars \\ map @c => c ++ c \\ join \"-\"", "\"aa-bb-cc\"");
        }

        private void TestCodepoints()
        {
            Gives("var c: codepoint = \"a\"\nc", "\"a\"");
            Gives("\"a\" ordinal", "97");
            Gives("\"{\"a\" ordinal}\"", "\"97\"");
            Gives("233 codepoint", "#ok \"\u00E9\"");
            Gives("(-1) codepoint", "#none");
            Gives("55296 codepoint", "#none");
            Gives("1114112 codepoint", "#none");
            Gives("inf codepoint", "#none");
            Gives("233 codepoint \\ default \"?\" \\ ordinal", "233");
            Gives("(-1) codepoint \\ default \"?\"", "\"?\"");
            Gives("func c: codepoint 'digit' -> int?\n  => c >= \"0\" & c <= \"9\" ? c ordinal - \"0\" ordinal else #none\nfunc text: string 'number' -> int? {\n  var n = 0\n  text codes loop @c { n := n * 10 + (c digit \\ require) }\n  text count > 0 ? n else #none\n}\n\"125\" number", "#ok 125");
            Gives("func c: codepoint 'digit' -> int?\n  => c >= \"0\" & c <= \"9\" ? c ordinal - \"0\" ordinal else #none\nfunc text: string 'number' -> int? {\n  var n = 0\n  text codes loop @c { n := n * 10 + (c digit \\ require) }\n  text count > 0 ? n else #none\n}\n\"12a\" number", "#none");
            Gives("func c: codepoint 'digit' -> int?\n  => c >= \"0\" & c <= \"9\" ? c ordinal - \"0\" ordinal else #none\nfunc text: string 'number' -> int? {\n  var n = 0\n  text codes loop @c { n := n * 10 + (c digit \\ require) }\n  text count > 0 ? n else #none\n}\n\"\" number", "#none");
            Gives("func c: codepoint 'shifted' {\n  c < \"a\" or c > \"z\" ? return c\n  (c ordinal - \"a\" ordinal + 3) mod 26 + \"a\" ordinal \\ codepoint \\ default c\n}\n\"hello xyz\" codes \\ map 'shifted' \\ join \"\"", "\"khoor abc\"");
            Gives("var counts: [codepoint -> int]\n\"hello\" codes loop @c { counts[c] default 0 += 1 }\n(counts[\"l\"], counts)", "(#ok 2, [\"h\" -> 1, \"e\" -> 1, \"l\" -> 2, \"o\" -> 1])");
            Gives("\"hello\" has \"l\"", "yes");
            Gives("\"hello\" has \"lo\"", "yes");
            Gives("\"hello\" has \"ol\"", "no");
            Gives("\"hello\" has \"\"", "yes");
            Gives("\"hello\" !has \"L\"", "yes");
            Gives("let c = \"abc\" codes\n\"cde\" has c[2]", "yes");
            Gives("let s = \"b\"\n\"abc\" has s", "yes");
            Gives("\"abcde\" codes \\ where @c => \"aeiou\" has c", "[\"a\", \"e\"]");
            Fails("\"abc\" has 5", "line 1, column 7: There is no function 'has' for (string, int). It exists for (string, string) or (string, codepoint) or ([any T], any T).");
            // the version for a codepoint is preferred when both are possible
            Gives("func text: string 'startsWith' c: codepoint => \"{text first = #ok c} codepoint\"\nfunc text: string 'startsWith' start: string => \"{text take (start count) = start} string\"\n\"hello\" startsWith \"h\"", "\"yes codepoint\"");
            Gives("func text: string 'startsWith' c: codepoint => \"{text first = #ok c} codepoint\"\nfunc text: string 'startsWith' start: string => \"{text take (start count) = start} string\"\n\"hello\" startsWith \"he\"", "\"yes string\"");
            Gives("func text: string 'startsWith' c: codepoint => \"{text first = #ok c} codepoint\"\nfunc text: string 'startsWith' start: string => \"{text take (start count) = start} string\"\nlet h = \"h\"\n\"hello\" startsWith h", "\"yes string\"");
            Gives("func c: codepoint 'f' b: int => 1\nfunc c: string 'f' b: string => 2\n\"a\" f \"b\"", "2");
            Gives("func c: codepoint 'f' b: int => 1\nfunc c: string 'f' b: string => 2\n\"a\" f 5", "1");
            Gives("func c: codepoint 'kind' -> string\n  | \"a\", \"e\" -> \"vowel\"\n  | > \"z\" -> \"special\"\n  | _ -> \"other\"\n\"aby~\" codes \\ map 'kind'", "[\"vowel\", \"other\", \"other\", \"special\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nc = \"a\"", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n\"a\" = c", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n\"b\" > c", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\ncs has \"b\"", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n[\"c\", \"a\"] = cs", "no");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n\"x\" ++ c", "\"xa\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nc ++ \"xy\"", "\"axy\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nc string", "\"a\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nyes ? \"z\" else c", "\"z\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nno ? c else \"z\"", "\"z\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n[\"z\", c]", "[\"z\", \"a\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\ncs ++ [\"d\"]", "[\"a\", \"b\", \"c\", \"d\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n[\"d\"] ++ cs", "[\"d\", \"a\", \"b\", \"c\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\ncs sort '>'", "[\"c\", \"b\", \"a\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\ncs join \"-\"", "\"a-b-c\"");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n\"abc\" first = #ok c", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nvar o: int | codepoint = \"z\"\no\n| \"z\" -> 1\n| _ -> 2", "1");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n(c, \"b\") string", "\"(\"\"a\"\", \"\"b\"\")\"");
            // otherwise, it is a string
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nlet l = [\"a\"]\nl ++ [\"bc\"]", "[\"a\", \"bc\"]");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\n[\"a\", \"bc\"] join \"\"", "\"abc\"");
            Gives("let a = \"a\"\n\"a\" = a", "yes");
            Gives("\"a\" ++ \"b\"", "\"ab\"");
            Gives("\"a\" ++ \"bc\"", "\"abc\"");
            Gives("\"a\" < \"b\"", "yes");
            Gives("let cs = \"abc\" codes\nlet c = cs[0]\nvar o: string | codepoint = \"z\"\no\n| _: string -> 1\n| _ -> 2", "1");
            Fails("var c: codepoint = \"ab\"", "line 1, column 20: The variable 'c' is of type codepoint but the value is of type string. It contains 2 code points.");
            Fails("var c: codepoint = \"\"", "line 1, column 20: The variable 'c' is of type codepoint but the value is of type string. It contains 0 code points.");
            Fails("let s = \"a\"\nvar c: codepoint = s", "line 2, column 20: The variable 'c' is of type codepoint but the value is of type string.");
            Fails("var c: codepoint", "line 1, column 1: The variable 'c' needs an initial value, as there is no default value for codepoint.");
            Fails("let s = \"ab\"\ns ordinal", "line 2, column 3: There is no function 'ordinal' for (string). It exists for (codepoint).");
        }

        private void TestParsing()
        {
            Gives("\"12\" parseInt", "#ok 12");
            Gives("\" -12 \" parseInt", "#ok (-12)");
            Gives("\"+5\" parseInt", "#ok 5");
            Gives("\"\" parseInt", "#none");
            Gives("\"-\" parseInt", "#none");
            Gives("\"abc\" parseInt", "#none");
            Gives("\"12a\" parseInt", "#none");
            Gives("\"1 2\" parseInt", "#none");
            Gives("\"1.0\" parseInt", "#none");
            Gives("\"1e3\" parseInt", "#none");
            Gives("\"1,234\" parseInt", "#none");
            Gives("\"9223372036854775807\" parseInt", "#none");
            Gives("\"99999999999999999999\" parseInt", "#none");
            Gives("\"inf\" parseInt", "#none");
            Gives("\"23.40\" parseFloat", "#ok 23.4");
            Gives("\"12\" parseFloat", "#ok 12.0");
            Gives("\" 1.5 \" parseFloat", "#ok 1.5");
            Gives("\"1e3\" parseFloat", "#ok 1000.0");
            Gives("\".5\" parseFloat", "#ok 0.5");
            Gives("\"\" parseFloat", "#none");
            Gives("\"23,40\" parseFloat", "#none");
            Gives("\"1,234.5\" parseFloat", "#none");
            Gives("\"1e999\" parseFloat", "#none");
            Gives("\"Infinity\" parseFloat", "#none");
            Gives("\"NaN\" parseFloat", "#none");
            Gives("\"1.2.3\" parseFloat", "#none");
            Gives("[\"1\", \"b\", \"3\"] map 'parseInt'", "[#ok 1, #none, #ok 3]");
            Gives("func t: string 'read' -> int | err => t parseInt \\ require \"{t} is not a number\"\n\"x\" read", "#err \"x is not a number\"");
            Gives("\"a;b;c\" split \";\"", "[\"a\", \"b\", \"c\"]");
            Gives("\"a;;b;\" split \";\"", "[\"a\", \"\", \"b\", \"\"]");
            Gives("\"\" split \";\"", "[\"\"]");
            Gives("\"a, b\" split \", \"", "[\"a\", \"b\"]");
            Gives("let c = (\"a-b\" codes)[1]\n\"x-y\" split c", "[\"x\", \"y\"]");
            Gives("\"a;;b\" split \";\" \\ where @s => s !isEmpty", "[\"a\", \"b\"]");
            Gives("\"a;b\" split \";\" \\ join \";\"", "\"a;b\"");
            Fails("\"abc\" split \"\"", "line 1, column 7: The separator cannot be empty. Use 'codes' or 'chars' to split everywhere.");
            Gives("\"  a b \" trim", "\"a b\"");
            Gives("\"\" isEmpty", "yes");
            Gives("\" \" isEmpty", "no");
            Gives("[1] isEmpty", "no");
            Gives("var a: [int]\na isEmpty", "yes");
            Gives("var a: [int -> int]\na isEmpty", "yes");
            Gives("(1..<1) isEmpty", "yes");
            Gives("(1..=1) isEmpty", "no");
        }

        private void TestCultures()
        {
            Gives("\"23,40\" parseFloat \"fr-FR\"", "#ok 23.4");
            Gives("\"1 234,5\" parseFloat \"fr-FR\"", "#ok 1234.5");
            Gives("\"-1 234 567\" parseFloat \"fr-FR\"", "#ok (-1234567.0)");
            Gives("\"23.40\" parseFloat \"en-US\"", "#ok 23.4");
            Gives("\"1,234,567.5\" parseFloat \"en-US\"", "#ok 1234567.5");
            Gives("\"1.234,5\" parseFloat \"de-DE\"", "#ok 1234.5");
            Gives("\"12,34,567\" parseFloat \"hi-IN\"", "#ok 1234567.0");
            Gives("\"12\" parseFloat \"fr-FR\"", "#ok 12.0");
            Gives("\"23.40\" parseFloat \"\"", "#ok 23.4");
            Gives("\"23.40\" parseFloat \"fr-FR\"", "#none");
            Gives("\"1,5\" parseFloat \"en-US\"", "#none");
            Gives("\"1.5\" parseFloat \"de-DE\"", "#none");
            Gives("\"1,2345\" parseFloat \"en-US\"", "#none");
            Gives("\",123\" parseFloat \"en-US\"", "#none");
            Gives("\"1,5,0\" parseFloat \"fr-FR\"", "#none");
            Gives("\"1.5,123\" parseFloat \"en-US\"", "#none");
            Gives("\"\" parseFloat \"fr-FR\"", "#none");
            Gives("\"1,,234\" parseFloat \"en-US\"", "#none");
            Gives("\"1 234\" parseInt \"fr-FR\"", "#ok 1234");
            Gives("\"12,5\" parseInt \"fr-FR\"", "#none");
            Gives("23.4 string \"fr-FR\"", "\"23,4\"");
            Gives("-1234.5 string \"en-US\"", "\"-1234.5\"");
            Gives("4.0 string \"fr-FR\"", "\"4,0\"");
            Gives("1234 string \"fr-FR\"", "\"1234\"");
            Gives("(1.0 / 0.0) string \"fr-FR\"", "\"inf\"");
            Gives("let c = app.culture\n(\"1.5\" parseFloat c) = (\"1.5\" parseFloat app.culture)", "yes");
            Gives("func s: string 'parseLocal' => s parseFloat app.culture\n\"12\" parseLocal", "#ok 12.0");
            Fails("\"1\" parseFloat \"french\"", "line 1, column 5: There is no culture 'french'. Write for example \"en-US\" or \"fr-FR\".");
        }

        private void TestCallsWithoutParameters()
        {
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three squared", "9");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three add 4", "7");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three add () three", "6");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n2 add (() three squared)", "11");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three squared + 1", "10");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three squared \\ add 1", "10");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three string", "\"3\"");
            Gives("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\nlet f = () => 5\n() f squared", "25");
            Fails("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three 4", "line 4, column 4: '() three' is a call without parameters.");
            Fails("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\n() three squared add 1", "line 4, column 18: To apply 'add' to the result of 'squared', write '\\' between them: 'squared \\ add'.");
            Fails("func () 'three' => 3\nfunc a: int 'add' b: int => a + b\nfunc a: int 'squared' => a * a\nlet x = 5\n() three x", "line 5, column 10: There is no function 'x' for (int).");
        }

        private void TestFunctionNames()
        {
            Gives("[\" a\", \"b \"] map trim", "[\"a\", \"b\"]");
            Gives("[\"1\", \"x\"] map parseInt", "[#ok 1, #none]");
            Gives("[\"ab\"] map codes", "[[\"a\", \"b\"]]");
            Gives("\"a;;b\" split \";\" \\ where !isEmpty", "[\"a\", \"b\"]");
            Gives("\"a;;b\" split \";\" \\ where isEmpty", "[\"\"]");
            Gives("func a: int 'even' => a mod 2 = 0\n[1, 2, 3] where !even \\ map string", "[\"1\", \"3\"]");
            Gives("func a: int 'even' => a mod 2 = 0\n[1, 2, 3] where !'even'", "[1, 3]");
            Gives("func a: int 'before' b: int => a > b\n[1, 3, 2] sort before", "[3, 2, 1]");
            Gives("func a: int 'before' b: int => a > b\n[1, 3, 2] sort !before", "[1, 2, 3]");
            Gives("func a: int 'max' b: int => a > b ? a else b\n[1, 3, 2] reduce 0; max", "3");
            Gives("let positive = @n: int => n > 0\n[1, -2] where !positive", "[-2]");
            Gives("let positive = @n: int => n > 0\n[1, -2] where positive", "[1]");
            Gives("var n = 0\nfunc a: int 'count' { n += a }\n[1, 2] loop count\nn", "3");
            Gives("var n = 0\nfunc a: int 'record' { n += a }\n1..=3 loop record\nn", "6");
            Gives("let f: (string => string) = trim\n\" a\" f", "\"a\"");
            Gives("func s: string 'apply' f: (string => string) => s f\n\" a\" apply trim", "\"a\"");
            Gives("func s: string 'test' f: (string => bool) => s f\n\" a\" test !isEmpty", "yes");
            Gives("any T, U func x: T 'apply' f: (T => U) => x f\n\" a\" apply trim", "\"a\"");
            Gives("func s: string 'get' -> (string => string) => trim\nlet f = \"\" get\n\" a\" f", "\"a\"");
            Gives("any T func x: T 'same' => x\n[1, 2] map same", "[1, 2]");
            // a variable comes first
            Fails("let trim = 5\n[\" a\"] map trim", "line 2, column 12: 'map' needs a function of type (string => ...) but the value is of type int.");
            Gives("let trim = 5\n[\" a\"] map 'trim'", "[\"a\"]");
            Fails("[\"a\"] map trim count", null);
            Fails("func a: int 'inc' => a + 1\n5 inc print", "line 2, column 7: To apply 'print' to the result of 'inc', write '\\' between them: 'inc \\ print'. To use it as a value, write it between quotes.");
            Fails("[1] map trim", "line 1, column 9: There is no function 'trim' of type (int => ...).");
            Fails("[1] map unknown", "line 1, column 9: There is no variable 'unknown' here.");
            Fails("let f = trim", "line 1, column 9: There is no variable 'trim' here. To call the function, write '() trim' or 'value trim'. To use it as a value, write it between quotes.");
        }

        private void TestFiles()
        {
            var folder = Directory.CreateTempSubdirectory("append").FullName.Replace('\\', '/');
            try
            {
                var file = $"\"{folder}/a.txt\"";
                Gives($"[\"one\", \"\", \"\u00E9t\u00E9\"] writeLines {file} \\ require\n{file} readLines", "[\"one\", \"\", \"\u00E9t\u00E9\"]");
                var ending = Environment.NewLine;
                Gives("app.lineEnding", $"\"{ending}\"");
                Gives($"{file} readText", $"\"one{ending}{ending}\u00E9t\u00E9{ending}\"");
                Gives($"[\"\"] writeLines {file}", "#done");
                Gives($"{file} readText", $"\"{ending}\"");
                Gives($"{file} readLines", "[\"\"]");
                File.WriteAllText($"{folder}/a.txt", "\r\none\rtwo\n\nthree\r\n\r", System.Text.Encoding.UTF8);
                Gives($"{file} readLines", "[\"\", \"one\", \"two\", \"\", \"three\", \"\"]");
                File.WriteAllText($"{folder}/a.txt", "a\r\r\nb\nc");
                Gives($"{file} readLines", "[\"a\", \"\", \"b\", \"c\"]");
                Gives($"\"a\" writeText {file}", "#done");
                Gives($"{file} readText \\ require", "\"a\"");
                Gives($"var none: [string]\nnone writeLines {file} \\ require\n{file} readLines \\ require", "[]");
                File.WriteAllText($"{folder}/a.txt", "x\r\ny", System.Text.Encoding.UTF8);
                Gives($"{file} readLines \\ require \\ map count", "[1, 1]");
                Gives($"func p: string 'load' -> [string] | err => p readLines \\ require \\ map trim\n{file} load", "[\"x\", \"y\"]");
                File.WriteAllBytes($"{folder}/a.txt", [0xE9, 0x74]);
                Gives($"{file} readLines", $"#err \"The file '{folder}/a.txt' is not a text in UTF-8.\"");
                Gives($"[\"x\"] writeLines \"{folder}/c/b.txt\"", $"#err \"The folder of '{folder}/c/b.txt' does not exist.\"");
                Gives($"{file} readText", $"#err \"The file '{folder}/a.txt' is not a text in UTF-8.\"");
                Gives($"\"{folder}/b.txt\" readLines", $"#err \"There is no file '{folder}/b.txt'.\"");
                Gives($"\"{folder}/c/b.txt\" readText", $"#err \"The folder of '{folder}/c/b.txt' does not exist.\"");
                Gives($"\"a\" writeText \"{folder}/c/b.txt\"", $"#err \"The folder of '{folder}/c/b.txt' does not exist.\"");
                Gives($"\"{folder}\" readText", $"#err \"'{folder}' is a folder.\"");
                Gives("app.folder != \"\"", "yes");
                Gives("\"{app.folder}/unknown/a.txt\" readText \\ recover \"?\"", "\"?\"");
                var application = new VMApplication(optimize) { ProgramFolder = folder };
                Compare("app.folder", folder, StringTypeDef.GetValue(application.RunSource("app.folder")));
                Gives("app.name", "\"append\"");
                Compare("app.name", "mygame", StringTypeDef.GetValue(new VMApplication(optimize) { ProgramName = "mygame" }.RunSource("app.name")));
                Compare("app.name", "mygame", StringTypeDef.GetValue(new VMApplication(optimize) { ProgramName = "mygame" }
                    .RunSource("let app = 5\nlet o: windowOptions = {. }\no.title")));
                Gives("let app = 5\napp + 1", "6");
                application = new VMApplication(optimize) { ProgramFolder = folder };
                Compare("combinePath", Path.Combine(folder, "b", "a.txt"), 
                    StringTypeDef.GetValue(application.RunSource("[app.folder, \"b\", \"a.txt\"] combinePath")));
                Gives($"[\"b\", \"{folder}\"] combinePath", $"\"{folder}\"");
                Gives("[\"a.txt\"] combinePath", "\"a.txt\"");
                Gives("var parts: [string]\nparts combinePath", "\"\"");
                Gives("let a = app\na.folder = app.folder", "yes");
                Fails("app.folder := \"x\"", "line 1, column 12: 'app' describes the program that runs, so it cannot be modified.");
                Fails("app.size", "line 1, column 4: There is no field 'size' in {. name: string, folder: string, culture: string, arguments: [string], lineEnding: string }.");
                Warns("app\n1", "1", "line 1, column 1: This has no effect, as its value is not used.");
                Gives("\"\" readText", "#err \"The name of the file is empty.\"");
                Gives($"\"{folder}/b.txt\" readText \\ recover \"?\"", "\"?\"");
                Fails($"\"a\" writeText {file}\n1", "line 1, column 5: This can be an error, which is ignored: use 'require' or cases.");
            }
            finally
            {
                Directory.Delete(folder, recursive: true); // created above
            }
        }

        private void TestIntAsFloat()
        {
            Gives("2.5 * 2", "5.0");
            Gives("1 - 2.5", "-1.5");
            Gives("-1 < 2.5", "yes");
            Gives("1 / 2", "0.5");
            Gives("1 / 2.0", "0.5");
            Gives("[1, 2.5, 3]", "[1.0, 2.5, 3.0]");
            Gives("[1, 2]", "[1, 2]");
            Gives("[[1], [2.5]]", "[[1.0], [2.5]]");
            Gives("[1, 2] ++ [2.5]", "[1.0, 2.0, 2.5]");
            Gives("[1] ++ []", "[1]");
            Gives("[\"a\" -> 1, \"b\" -> 2.5]", "[\"a\" -> 1.0, \"b\" -> 2.5]");
            Gives("[1 -> \"a\", 2.5 -> \"b\"]", "[1.0 -> \"a\", 2.5 -> \"b\"]");
            Gives("var x: float = 1\nx += 2\nx", "3.0");
            Gives("var x: float? = #ok 1\nx", "#ok 1.0");
            Gives("func a: int 'half' -> float => a = 0 ? 0 else a float / 2\n[0 half, 5 half]", "[0.0, 2.5]");
            Gives("func a: int 'half' -> float { a = 0 ? return 1\na float / 2 }\n[0 half, 5 half]", "[1.0, 2.5]");
            Gives("yes ? (no ? 1 else 2) else 2.5", "2.0");
            Gives("5 | 1 -> 2.5 | 2 -> 3 | _ -> 4", "4.0");
            Gives("5 | 1 -> 2 | 2 -> 3 | _ -> 4.5", "4.5");
            Gives("2.0 | 2 -> \"two\" | _ -> \"other\"", "\"two\"");
            Gives("type t = string | float\nvar v: t = 3\nv | 3 -> \"three\" | _ -> \"other\"", "\"three\"");
            Gives("type t = int | float\nvar v: t = 3\nv", "3");
            Gives("func a: int 'f' => \"int\"\nfunc a: float 'f' => \"float\"\n5 f", "\"int\"");
            Gives("func a: int 'f' b: string => \"int\"\nfunc a: float 'f' b: float => \"float\"\n5 f 6", "\"float\"");
            Gives("any T func a: T 'pair' b: T => [a, b]\n1 pair 2.5", "[1.0, 2.5]");
            Gives("[1.5, 2.5] reduce 0; @a; @x => a + x", "4.0");
            Gives("func n: int 'countOne' x: float => n + 1\n[1.5, 2.5] reduce 0; countOne", "2");
            Gives("[1.5, 2.5] reduce 0; @n: int; @x => n + 1", "2");
            Gives("[1.5, 2.5] has 2", "no");
            Gives("[2.5, 3.5] map @x => x * 2", "[5.0, 7.0]");
            Gives("{. x = 1, y = 2.5 }", "{. x = 1, y = 2.5 }");
            Gives("let x: float = 9007199254740992\nx = 9007199254740992.0", "yes");
            Gives("let n = 5\nn + 2.5", "7.5");
            Gives("2.5 * (1 / 2)", "1.25");
            Fails("let n = 5\nlet x: float = n", "line 2, column 16: The variable 'x' is of type float but the value is of type int.");
            Fails("var x: float = 9007199254740993", "line 1, column 16: The number 9007199254740993 cannot be exactly a float. To use the nearest one, write '9007199254740993.0'.");
            Fails("let n: int = 2.0", "line 1, column 14: The variable 'n' is of type int but the value is of type float.");
        }

        private void TestDecimal()
        {
            Gives("let p: decimal = 23.40\np", "23.4");
            Gives("let p: decimal = 23.40\np decimals 2", "\"23.40\"");
            Gives("let p: decimal = 23.40\np * 100", "2340");
            Gives("let p: decimal = 23.40\nlet n = 3\np * n", "70.2");
            Gives("let p: decimal = 23.40\nlet n = 3\nn * p", "70.2");
            Gives("let p: decimal = 23.40\np * 1E2", "2340");
            Gives("let p: decimal = 23.40\np + 0.1", "23.5");
            Gives("let p: decimal = 23.40\np > 20", "yes");
            Gives("let p: decimal = 23.40\nlet n = 20\np > n", "yes");
            Gives("let p: decimal = 23.40\np / 3", "7.8");
            Gives("let p: decimal = 23.40\n-p", "-23.4");
            Gives("let p: decimal = 23.40\np mod 1", "0.4");
            Gives("0.1 + 0.2 = 0.3", "no");
            Gives("0.1 decimal + 0.2 = 0.3", "yes");
            Gives("1.20 decimal * 1.00", "1.2");
            Gives("1.20 decimal = 1.2", "yes");
            Gives("1.2 decimal + 1.234", "2.434");
            Gives("0 decimal", "0");
            Gives("5 decimal", "5");
            Gives("1.234567890123456789 decimal", "1.234567890123456789");
            Gives("1E-3 decimal", "0.001");
            Gives("1.5E3 decimal", "1500");
            Gives("let f = 0.1\nf decimal", "0.1");
            Gives("let n = 5\nn decimal / 2", "2.5");
            Gives("let p: decimal = 23.40\np int", "23");
            Gives("let p: decimal = 23.40\np float", "23.4");
            Gives("-2.9 decimal \\ int", "-2");
            Gives("1 decimal / 0", "inf");
            Gives("-1 decimal / 0", "-inf");
            Gives("0 decimal / 0", "undef");
            Gives("5 decimal mod 0", "undef");
            Gives("5 decimal / inf", "0");
            Gives("inf decimal", "inf");
            Gives("inf decimal - 1", "inf");
            Gives("inf decimal * 0", "undef");
            Gives("5 decimal mod inf", "5");
            Gives("9E27 decimal * 1E10", "inf");
            Gives("-9E27 decimal * 1E10", "-inf");
            Gives("undef decimal = undef", "yes");
            Gives("1 decimal < inf", "yes");
            Gives("undef decimal < 1", "no");
            Gives("inf decimal \\ int", "inf");
            Gives("1E20 decimal \\ int", "inf");
            Gives("5 decimal \\ finite", "#ok 5");
            Gives("5 decimal / 0 \\ finite", "#none");
            Gives("let f = 1e300\nf decimal", "inf");
            Gives("\"23.40\" parseDecimal", "#ok 23.4");
            Gives("\" -1 \" parseDecimal", "#ok (-1)");
            Gives("\"x\" parseDecimal", "#none");
            Gives("\"1 234,50\" parseDecimal \"fr-FR\"", "#ok 1234.5");
            Gives("\"5\" parseDecimal \\ default 0", "5");
            Gives("\"5\" parseDecimal \\ default 0.5", "5");
            Gives("let p: decimal = 23.40\np string \"fr-FR\"", "\"23,4\"");
            Gives("let p: decimal = 23.40\n\"{p} {p decimals 2}\"", "\"23.4 23.40\"");
            Gives("2.5 decimals 2", "\"2.50\"");
            Gives("5 decimals 2", "\"5.00\"");
            Gives("0.125 decimal \\ decimals 2", "\"0.13\"");
            Gives("-0.001 decimal \\ decimals 2", "\"0.00\"");
            Gives("-0.001 decimals 2", "\"0.00\"");
            Gives("inf decimal \\ decimals 2", "\"inf\"");
            Gives("2.5 decimal \\ round 0", "3");
            Gives("-0.125 decimal \\ round 2", "-0.13");
            Gives("(2.5 decimals 0, 0.5 decimals 0, 0.125 decimals 2, -2.5 decimals 0)", "(\"3\", \"1\", \"0.13\", \"-3\")");
            Gives("(0.1 decimals 20, 1e22 decimals 1)", "(\"0.10000000000000000555\", \"10000000000000000000000.0\")");
            Gives("(0.49999999999999994 decimals 0, 5e-324 decimals 2, 0.0 decimals 1)", "(\"0\", \"0.00\", \"0.0\")");
            Gives("(2.5 round 0, -2.5 round 0, 1.25 round 1, 5 round 1)", "(3.0, -3.0, 1.3, 5.0)");
            Gives("(-0.01 round 1, 1 / 3 \\ round 3, 1e300 round 2)", "(0.0, 0.333, 1E+300)");
            Gives("(inf float \\ round 1, undef float \\ round 1)", "(inf, undef)");
            Gives("(2.1 round, 2.5 round, -2.5 round, 3.5 round)", "(2, 3, -3, 4)");
            Gives("let modes: [roundingMode] = [#up, #down, #halfUp, #halfDown, #halfEven]\n[2.1, 2.5, -2.5, 3.5, -2.1] map @x => { modes map @m => x round m }", "[[3, 2, 2, 2, 2], [3, 2, 3, 2, 2], [-2, -3, -2, -3, -2], [4, 3, 4, 3, 4], [-2, -3, -2, -2, -2]]");
            Gives("let modes: [roundingMode] = [#up, #down, #halfUp, #halfDown, #halfEven]\nlet l: [decimal] = [2.1, 2.5, -2.5, 3.5, -2.1]\nl map @x => { modes map @m => x round m }", "[[3, 2, 2, 2, 2], [3, 2, 3, 2, 2], [-2, -3, -2, -3, -2], [4, 3, 4, 3, 4], [-2, -3, -2, -2, -2]]");
            Gives("(2.345 round 2; #down, 0.125 round 2; #halfEven, -1.25 round 1; #up)", "(2.34, 0.12, -1.2)");
            Gives("(0.125 decimal \\ round 2; #halfEven, 1.005 decimal \\ round 2, 0.5 decimal \\ round 28)", "(0.12, 1.01, 0.5)");
            Gives("(1e100 round, -1e100 round, (undef float) round, (inf decimal) round, 1e25 decimal \\ round)", "(inf, -inf, undef, inf, inf)");
            Gives("(inf float) round #down", "inf");
            Gives("(79228162514264337593543950335 decimal) round 3", "79228162514264337593543950335");
            Gives("(12.5% round, 12.34% round 1; #up, 22.5° round #down)", "(13%, 12.4%, 22°)");
            Gives("(5 round, 5 round 1)", "(5, 5.0)");
            Gives("[10, 20, 30][1.6 round]", "30");
            Gives("[1.5, 2.5] map round", "[2, 3]");
            Fails("1.5 decimal \\ round 29", "line 1, column 15: The number of decimals must be between 0 and 28 but it is 29.");
            Fails("1.5 round #foo", "line 1, column 5: There is no function 'round' for (float, #foo). "
                + "It exists for (float) or (float, roundingMode) or (decimal) or (decimal, roundingMode) or other types.");
            Fails("1.5 round -1", "line 1, column 11: 'round -1' is misleading. Write 'round - 1' to subtract, "
                + "or 'round (-1)' to give a negative number to the function.");
            Fails("let n = 2\n\"abc\" take -n", "line 2, column 12: 'take -n' is misleading. Write 'take - n' to subtract, "
                + "or 'take (-n)' to give a negative number to the function.");
            Fails("2 * 1.5 round -inf", "line 1, column 15: 'round -inf' is misleading. Write 'round - inf' to subtract, "
                + "or 'round (-inf)' to give a negative number to the function.");
            Fails("1.5 round -(1 + 1)", "line 1, column 11: 'round -...' is misleading. Write 'round - ...' to subtract, "
                + "or 'round (-...)' to give a negative number to the function.");
            Gives("let n = 5\n(n -1, 1.5 round - 1, 1.5 round-1, \"abc\" take (-1))", "(4, 1, 1, \"\")");
            Gives("1.5 round -\n1", "1");
            Fails("1.5 round (-1)", "line 1, column 5: The number of decimals must be between 0 and 1000 but it is -1.");
            Fails("let d: decimal = 2.345 round 2", "line 1, column 24: The variable 'd' is of type decimal but the value is of type float. "
                + "Write 'decimal' after the first number to calculate exactly.");
            Gives("let l: [decimal] = [1, 2.5]\nl", "[1, 2.5]");
            Gives("let p: decimal = 23.40\n[1, 2.5, p]", "[1, 2.5, 23.4]");
            Gives("let p: decimal = 23.40\n[p] has 23.4", "yes");
            Gives("let l: [decimal] = [0.1, 0.2]\nl reduce 0; '+'", "0.3");
            Gives("let l: [decimal] = [0.1, 0.2]\nl map @x => x * 2", "[0.2, 0.4]");
            Gives("let l: [decimal] = [0.3, 0.1]\nl sort '<'", "[0.1, 0.3]");
            Gives("var d: [decimal -> string] = [1.20 -> \"a\"]\nd[1.2]", "#ok \"a\"");
            Gives("var x: decimal\nvar d = [x -> \"a\"]\nd[0]", "#ok \"a\"");
            Gives("var x: decimal\nx += 2\nx += 0.5\nx", "2.5");
            Gives("let p: decimal = 23.40\nyes ? 0 else p", "0");
            Gives("let p: decimal = 23.40\nno ? 0.5 else (yes ? 1 else p)", "1");
            Gives("let p: decimal = 23.40\n5 | 1 -> 0 | 2 -> 1.5 | _ -> p", "23.4");
            Gives("let p: decimal = 23.40\np | 23.4 -> \"a\" | _ -> \"b\"", "\"a\"");
            Gives("type t = string | decimal\nvar v: t = 3.5\nv | 3.5 -> \"a\" | _ -> \"b\"", "\"a\"");
            Gives("func a: decimal 'half' => a / 2\n[5 half, 2.5 half]", "[2.5, 1.25]");
            Gives("func a: float 'f' => \"float\"\nfunc a: decimal 'f' => \"decimal\"\n2.5 f", "\"float\"");
            Gives("func a: float 'f' => \"float\"\nfunc a: decimal 'f' => \"decimal\"\n(2.5 decimal) f", "\"decimal\"");
            Gives("any T func a: T 'same' => a\n2.5 decimal \\ same", "2.5");
            Gives("#circle (-1.5 decimal)", "#circle (-1.5)");
            Gives("79228162514264337593543950335.0 decimal", "79228162514264337593543950335");
            Fails("let p: decimal = 23.40\nlet f = 0.5\np * f", "line 3, column 3: There is no function '*' for (decimal, float). A float is not exact: to mix them, convert one of them with 'decimal' or 'float'.");
            Fails("let n = 5\nlet p: decimal = n", "line 2, column 18: The variable 'p' is of type decimal but the value is of type int.");
            Fails("let p: decimal = 1E30", "line 1, column 18: The number 1E30 cannot be exactly a decimal, which has up to 28 digits.");
            Fails("let p: decimal = 0.12345678901234567890123456789", "line 1, column 18: The number 0.12345678901234567890123456789 cannot be exactly a decimal, which has up to 28 digits.");
            Fails("let p: decimal = 1E-300", "line 1, column 18: The number 1E-300 cannot be exactly a decimal, which has up to 28 digits.");
            Fails("2.5 decimals (-1)", "line 1, column 5: The number of decimals must be between 0 and 1000 but it is -1.");
        }

        private void TestDivision()
        {
            Gives("6 / 2", "3.0");
            Gives("-7 / 2", "-3.5");
            Gives("7 div 2", "3");
            Gives("-7 div 2", "-3");
            Gives("7 mod 2", "1");
            Gives("-7 mod 2", "-1");
            Gives("7.5 mod 2", "1.5");
            Gives("7.5 decimal mod 2", "1.5");
            Gives("0 / -5", "0.0");
            Gives("[1 / 0, -1 / 0, 0 / 0]", "[inf, -inf, undef]");
            Gives("5 / inf", "0.0");
            Gives("5 div inf", "0");
            Gives("1 + 7 div 2 * 3", "10");
            Gives("2 * 7 div 4", "3");
            Gives("20 div 3 mod 4", "2");
            Gives("1 + 2 * 3 mod 4", "3");
            Gives("7 div 2 = 3 & 7 mod 2 = 1", "yes");
            Gives("7 div\n2", "3");
            Gives("[7, 9] reduce 100; 'div'", "1");
            Gives("let f: (int; int => int) = 'mod'\n7 f 4", "3");
            Gives("type p = {. x: int }\nfunc a: p 'div' n: int => a.x div n\n{. x = 9 } div 2", "4");
            Gives("any T like int func a: T 'half' b: T => a div b\n9 half 2", "4");
            Gives("var x = 7.0\nx /= 2\nx", "3.5");
            Gives("let d = 1 decimal / 2\nd", "0.5");
            Gives("9007199254740993 div 1", "9007199254740993");
            Gives("7.5 div 2", "3");
            Gives("-7.5 div 2", "-3");
            Gives("7.5 div -2", "-3");
            Gives("20 decimal div 5.5", "3");
            Gives("-20 decimal div 5.5", "-3");
            Gives("-20 decimal mod 5.5", "-3.5");
            Gives("let p: decimal = 5.5\nlet n = 20\n(n div p, n mod p)", "(3, 3.5)");
            Gives("let a = [7, -7, 0, 9007199254740993, -1]\nlet b = [2, -2, 3, -3, 7]\nvar wrong = 0\na loop @x { b loop @y { x != (x div y) * y + x mod y ? wrong += 1 } }\nwrong", "0");
            Gives("let a: [decimal] = [20, -20, 0, 23.40, -23.40, 0.3, 7, -7, 1E15]\nlet b: [decimal] = [5.5, -5.5, 0.1, -0.1, 3, 23.40, 2.333333333333333333333333334, 0.007]\nvar wrong = 0\na loop @x { b loop @y { x != (x div y) * y + x mod y ? wrong += 1 } }\nwrong", "0");
            Gives("7 decimal div 2.333333333333333333333333334", "2");
            Gives("1 div 0.1", "9");
            Gives("1 mod 0.1 > 0", "yes");
            Gives("1 decimal div 0.1", "10");
            Gives("1 decimal mod 0.1", "0");
            Gives("5.0 div 0", "inf");
            Gives("-5 decimal div 0", "-inf");
            Gives("0 decimal div 0", "undef");
            Gives("5 decimal div inf", "0");
            Gives("5.0 div inf", "0");
            Gives("1E25 decimal div 0.5", "inf");
            Fails("let n: int = 7 / 2", "line 1, column 16: The variable 'n' is of type int but the value is of type float. Use 'div' for a division without decimals.");
            Fails("var n = 7\nn /= 2", "line 2, column 3: The variable 'n' is of type int but the value is of type float. Use 'div' for a division without decimals.");
            Fails("func a: int 'half' -> int => a / 2", "line 1, column 32: The function 'half' returns int but the value is of type float. Use 'div' for a division without decimals.");
            Fails("func a: int 'half' -> int? => a = 0 ? #none else a / 2", "line 1, column 31: The value is of type int? or float depending on the condition. Use 'div' for a division without decimals.");
            Gives("var d: decimal = 1 / 2\nd", "0.5");
            Gives("var d: decimal = 1 / 2\nd * (3 / 4)", "0.375");
            Gives("var d: decimal = 1 / 2\nd := d * (3 / 4)\nd", "0.375");
            Gives("var d: decimal = 1 / 2\nd * 3 / 4", "0.375");
            Gives("var d: decimal = 1 / 2\nd + -1 / 4", "0.25");
            Gives("var d: decimal = 1 / 2\n3 / 4 * d", "0.375");
            Gives("let d: decimal = 1 / 3\nd", "0.3333333333333333333333333333");
            Gives("let l: [decimal] = [1 / 2, 3]\nl", "[0.5, 3]");
            Gives("var d: decimal = 1 / 2\n[1 / 4, d]", "[0.25, 0.5]");
            Gives("var d: decimal = 1 / 2\nyes ? 1 / 4 else d", "0.25");
            Gives("var d: decimal = 1 / 2\nno ? d else (yes ? 1 / 4 else 1)", "0.25");
            Gives("var d: decimal = 1 / 2\n5 | 1 -> 1 / 4 | 5 -> 3 / 4 | _ -> d", "0.75");
            Gives("(1 / 3) decimal", "0.3333333333333333333333333333");
            Gives("func a: decimal 'half' => a / 2\n(1 / 2) half", "0.25");
            Gives("func a: decimal 'f' => \"decimal\"\nfunc a: float 'f' => \"float\"\n(1 / 2) f", "\"float\"");
            Gives("func a: int '/' b: int => 7\nlet x = 1 / 2\nx", "7");
            Gives("let d: decimal = 1 / 0\nd", "inf");
            Gives("[1 / 2, 2.5]", "[0.5, 2.5]");
            Gives("2 * (3 / 4)", "1.5");
            Fails("var d: decimal = 1 / 2\nd * (2 * 4 / 3)", "line 2, column 3: There is no function '*' for (decimal, float). A float is not exact: to mix them, convert one of them with 'decimal' or 'float'.");
            Fails("let n = 1\nlet d: decimal = n / 2", "line 2, column 20: The variable 'd' is of type decimal but the value is of type float. Write 'decimal' after the first number to calculate exactly.");
            Fails("let d: decimal = 1.5 / 2", "line 1, column 22: The variable 'd' is of type decimal but the value is of type float. Write 'decimal' after the first number to calculate exactly.");
            Fails("1 <> 2", "line 1, column 3: To tell that two values are different, write '!='.");
            Fails("5 % 2", "line 1, column 3: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("var a = 5\na %= 2", "line 2, column 3: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("var div = 5", null);
        }

        private void TestAmbiguousCalls()
        {
            const string functions = "func a: int 'add' b: int => a + b\nfunc a: int 'sqr' => a * a\nfunc a: int 'clamp' low: int; high: int => a < low ? low else a > high ? high else a\nfunc () 'two' => 2\n";
            Gives(functions + "2 add 3 \\ add 4", "9");
            Gives(functions + "2 add (3 add 4)", "9");
            Fails(functions + "2 add 3 sqr", "line 5, column 9: Put brackets around the argument of 'add' to call 'sqr' inside it. To apply 'sqr' to the result of 'add', write '\\' before it.");
            Fails(functions + "2 add () two sqr", null);
            Fails(functions + "15 clamp 0; 10 sqr", null);
            Fails(functions + "#ok 2 add 3", null);
            Fails(functions + "#ok 2 sqr", null);
            Gives(functions + "#ok () two", "#ok 2");
            Gives("func () 'separator' => \", \"\n[\"a\", \"b\"] join () separator", "\"a, b\"");
            Gives(functions + "2 add (3 sqr)", "11");
            Gives(functions + "2 add 3 \\ sqr", "25");
            Gives(functions + "2 add 3 * 4 add 5", "45");
            Gives(functions + "15 clamp 0; (10 sqr)", "15");
            Gives(functions + "15 clamp (0 add 1); (3 add 4)", "7");
            Gives(functions + "[2 add 3, 4 add 5]", "[5, 9]");
            Gives(functions + "2 add [3 add 4][0]", "9");
            Gives(functions + "[1, 2] map @x => x add 3", "[4, 5]");
            Gives(functions + "() two add 3", "5");
            Gives(functions + "2 add () two", "4");
            Gives(functions + "#ok (2 add 3)", "#ok 5");
            Gives(functions + "(2 add 3) add 4", "9");
            Fails(functions + "2 add 3 add 4", "line 5, column 9: Both 'add' and 'add' have an argument. To apply 'add' to the result of 'add', write '\\' before it. Otherwise, put brackets around the argument of 'add'.");
            Fails(functions + "15 clamp 0; 10 add 4", "line 5, column 16: Both 'clamp' and 'add' have an argument. To apply 'add' to the result of 'clamp', write '\\' before it. Otherwise, put brackets around the argument of 'clamp'.");
            Fails(functions + "15 clamp 0 add 1; 10", "line 5, column 12: Both 'clamp' and 'add' have an argument. To apply 'add' to the result of 'clamp', write '\\' before it. Otherwise, put brackets around the argument of 'clamp'.");
            Fails(functions + "2 add () two add 3", "line 5, column 14: Both 'add' and 'add' have an argument. To apply 'add' to the result of 'add', write '\\' before it. Otherwise, put brackets around the argument of 'add'.");
            Fails(functions + "[1, 2] at 1 default 0", "line 5, column 13: Both 'at' and 'default' have an argument. To apply 'default' to the result of 'at', write '\\' before it. Otherwise, put brackets around the argument of 'at'.");
            Fails(functions + "2 add 3 clamp 0; 10", "line 5, column 9: Both 'add' and 'clamp' have an argument. To apply 'clamp' to the result of 'add', write '\\' before it. Otherwise, put brackets around the argument of 'add'.");
            Fails(functions + "1 + 2 \\ add 3 add 4", "line 5, column 15: Both 'add' and 'add' have an argument. To apply 'add' to the result of 'add', write '\\' before it. Otherwise, put brackets around the argument of 'add'.");
            Fails(functions + "[2 add 3 add 4]", "line 5, column 10: Both 'add' and 'add' have an argument. To apply 'add' to the result of 'add', write '\\' before it. Otherwise, put brackets around the argument of 'add'.");
        }

        private void TestPower()
        {
            Gives("2 ^ 10", "1024");
            Gives("2 ^ 0", "1");
            Gives("0 ^ 0", "1");
            Gives("-2 ^ 2", "-4");
            Gives("(-2) ^ 2", "4");
            Gives("(-2) ^ 3", "-8");
            Gives("2 ^ 3 ^ 2", "512");
            Gives("(2 ^ 3) ^ 2", "64");
            Gives("2 * 3 ^ 2", "18");
            Gives("1 - 2 ^ 2", "-3");
            Gives("2 ^ -1", "0.5");
            Gives("10 ^ -2", "0.01");
            Gives("let n = 4\nn ^ -1", "0.25");
            Gives("let e = -1\n[2 ^ e, 1 ^ e, 0 ^ e, (-1) ^ e]", "[undef, 1, inf, -1]");
            Gives("let e = -3000\n2 ^ e", "undef");
            Gives("2.5 ^ 2", "6.25");
            Gives("2 ^ 0.5 > 1.41", "yes");
            Gives("4 ^ 0.5", "2.0");
            Gives("let x = 1.5\nlet n = 2\nx ^ n", "2.25");
            Gives("(1.5 decimal) ^ 3", "3.375");
            Gives("(2 decimal) ^ -2", "0.25");
            Gives("(0 decimal) ^ -1", "inf");
            Gives("(10 decimal) ^ 30", "inf");
            Gives("(-10 decimal) ^ 31", "-inf");
            Gives("2 ^ 62", "4611686018427387904");
            Gives("2 ^ 63", "inf");
            Gives("(-2) ^ 63", "-inf");
            Gives("10 ^ 100", "inf");
            Gives("(-1) ^ 1000000001", "-1");
            Gives("let x: int = undef\n[x ^ 0, 1 ^ x]", "[undef, undef]");
            Gives("func () 'two' => 2\n(() two) ^ 3", "8");
            Gives("let x: int = inf\n[x ^ 2, x ^ 0, 2 ^ x, (-x) ^ 3]", "[inf, 1, inf, -inf]");
            Gives("(-1.0) ^ 0.5", "undef");
            Gives("func a: int 'add' b: int => a + b\n3^2 add 4^2", "25");
            Gives("let a = [3]\na[0] ^ 2", "9");
            Gives("let r = {. x = 3 }\nr.x ^ 2 + 1", "10");
            Gives("var a = 3\na ^= 2\na", "9");
            Gives("let x = 3\n-x ^ 2", "-9");
            Gives("[2, 3] reduce 2; '^'", "64");
            Gives("type p = {. x: int }\nfunc a: p '^' n: int => a.x ^ n\n{. x = 3 } ^ 2", "9");
            Gives("2 ^\n3", "8");
            Fails("2 ^", "line 1, column 4: Right operand expected.");
            Fails("1.5 decimal ^ 3", "line 1, column 13: To apply '^' to the result of 'decimal', put brackets around the call.");
            Fails("func () 'two' => 2\n() two ^ 3", "line 2, column 8: To apply '^' to the result of 'two', put brackets around the call.");
            Fails("(1.5 decimal) ^ 0.5", "line 1, column 15: There is no function '^' for (decimal, float). It exists for (int, int) or (float, float) or (float, int) or (decimal, int).");
        }

        private void TestPercent()
        {
            const string variables = "let price: decimal = 50\nlet f = 2.5\nlet n = 200\nvar rate = 10%\n";
            Gives("20%", "20%");
            Gives("12.5%", "12.5%");
            Gives("12.50%", "12.5%");
            Gives("-5%", "-5%");
            Gives("20 %", "20%");
            Gives("0.1% + 0.2%", "0.3%");
            Gives("100% - 20%", "80%");
            Gives("1e2%", "100%");
            Gives("50% * 20%", "10%");
            Gives("20% / 40%", "0.5");
            Gives("3 * 10%", "0.3");
            Gives("200 * 20%", "40");
            Gives("20% * 200", "40");
            Gives("2.5 * 20%", "0.5");
            Gives("3.0 * 10%", "0.3");
            Gives("60 / 120%", "50");
            Gives("60.0 / 120%", "50.0");
            Gives("30% / 4", "7.5%");
            Gives("30% / 2.5", "12%");
            Gives("5 / 0%", "inf");
            Gives("0 / 0%", "undef");
            Gives("20% float", "0.2");
            Gives("20% decimal", "0.2");
            Gives("20% string", "\"20%\"");
            Gives("0.25 percent", "25%");
            Gives("(1 / 4) percent", "25%");
            Gives("(1 / 3) percent \\ round 1", "33.3%");
            Gives("(1 / 3) percent \\ decimals 2", "\"33.33%\"");
            Gives("(1 / 0) percent", "inf");
            Gives("(1 / 0) percent \\ decimals 2", "\"inf\"");
            Gives("(0 / 0) percent \\ finite", "#none");
            Gives("20% finite", "#ok 20%");
            Gives("12.5% string \"fr-FR\"", "\"12,5%\"");
            Gives("\"rate: {20%}\"", "\"rate: 20%\"");
            Gives("20% = 20.0%", "yes");
            Gives("5% < 20%", "yes");
            Gives("[20%, 5%] sort '<'", "[5%, 20%]");
            Gives("[10%, 20%] reduce 0%; '+'", "30%");
            Gives("20% | 20% -> \"a\" | _ -> \"b\"", "\"a\"");
            Gives("#ok (-5%)", "#ok (-5%)");
            Gives("type t = int | percent\nlet a: t = 20%\na | @n: int -> \"int\" | @p: percent -> \"{p}\"", "\"20%\"");
            Gives("func p: percent 'half' => p / 2\n30% half", "15%");
            Gives("let p: percent = 5%\n-p", "-5%");
            Gives(variables + "price * 20%", "10");
            Gives(variables + "price * 120%", "60");
            Gives(variables + "price * (100% - 20%)", "40");
            Gives(variables + "f * 20%", "0.5");
            Gives(variables + "n * 12.5%", "25");
            Gives(variables + "rate += 20%\nrate", "30%");
            Gives(variables + "rate * n", "20");
            Gives(variables + "(f / 200.0) percent", "1.25%");
            Gives(variables + "(n / 100) percent", "200%");
            Gives(variables + "var p = price\np *= 120%\np", "60");
            Gives(variables + "price * rate + 1", "6");
            Fails(variables + "price + 20%", "line 5, column 7: There is no function '+' for (decimal, percent). To increase by 20%, write '* 120%'.");
            Fails(variables + "n - 20%", "line 5, column 3: There is no function '-' for (int, percent). To decrease by 20%, write '* 80%'.");
            Fails(variables + "f + rate", "line 5, column 3: There is no function '+' for (float, percent). A percentage applies to a number with '*'.");
            Fails(variables + "20% + f", "line 5, column 5: There is no function '+' for (percent, float). A percentage applies to a number with '*'.");
            Fails(variables + "n percent", "line 5, column 3: There is no function 'percent' for (int). If it is the number before the sign, divide it by 100: '(n / 100) percent'.");
            Fails(variables + "n%", "line 5, column 2: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails(variables + "n % 2", "line 5, column 3: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails(variables + "rate %= 2", "line 5, column 6: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("20 percent", "line 1, column 4: Write '20%' for a percentage.");
            Fails("5 % 2", "line 1, column 3: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("5 % (1 + 1)", "line 1, column 3: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("20%%", "line 1, column 4: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("(1 + 2)%", "line 1, column 8: '%' only follows a number, like in '20%'. The remainder of a division is written with 'mod'.");
            Fails("let x: float = 10 * 20%", null);
            Gives("let x: decimal = 10 * 20%\nx", "2");
            Fails("0.12345678901234567890123456789%", "line 1, column 1: The number 0.12345678901234567890123456789 cannot be exactly a percentage, which has up to 28 digits.");
        }

        /// <summary>
        /// Lists can use the same memory, but changing one must never change another one
        /// </summary>
        private void TestSharedLists()
        {
            Gives("let a = [1, 2, 3, 4]\nvar b = a skip 1\nb[0] := 9\n(a, b)", "([1, 2, 3, 4], [9, 3, 4])");
            Gives("var a = [1, 2, 3, 4]\nlet b = a skip 1\na[1] := 9\n(a, b)", "([1, 9, 3, 4], [2, 3, 4])");
            Gives("let a = [1, 2, 3, 4]\nlet b = a ++ [5]\nlet c = a ++ [6]\n(a, b, c)", "([1, 2, 3, 4], [1, 2, 3, 4, 5], [1, 2, 3, 4, 6])");
            Gives("let a = [1, 2, 3, 4]\nlet b = [5] ++ a\nlet c = [6] ++ a\n(a, b, c)", "([1, 2, 3, 4], [5, 1, 2, 3, 4], [6, 1, 2, 3, 4])");
            Gives("let a = [1, 2, 3, 4]\nlet b = a ++ [5]\nlet c = b ++ [6]\nlet d = b ++ [7]\n(b, c, d)", "([1, 2, 3, 4, 5], [1, 2, 3, 4, 5, 6], [1, 2, 3, 4, 5, 7])");
            Gives("let a = [1, 2, 3, 4]\nvar b = a take 3\nb ++= [9]\n(a, b)", "([1, 2, 3, 4], [1, 2, 3, 9])");
            Gives("let a = [1, 2, 3, 4]\nlet b = [0] ++ (a skip 1)\n(a, b)", "([1, 2, 3, 4], [0, 2, 3, 4])");
            Gives("var a = [1, 2, 3]\na ++= a\na ++= a\na", "[1, 2, 3, 1, 2, 3, 1, 2, 3, 1, 2, 3]");
            Gives("var a = [[1], [2], [3], [4]]\nlet b = a skip 1\na[1][0] := 9\n(a, b)", "([[1], [9], [3], [4]], [[2], [3], [4]])");
            Gives("var a = [[1], [2]]\nlet b = a ++ a\na[0] ++= [5]\n(a, b)", "([[1, 5], [2]], [[1], [2], [1], [2]])");
            Gives("var a = [1, 2, 3, 4]\na | [@x, ...@rest] -> {\n  a[1] := 9\n  rest\n} | [] -> []", "[2, 3, 4]");
            Gives("var l: [int]\n0..<100 loop @i { l := [i] ++ l ++ [i] }\n[l count, l[0], l[99], l[100], l[199]]", "[200, 99, 0, 0, 99]");
            Gives("func l: [int] 'sumTo' total: int -> int\n| [] -> total\n| [@first, ...@rest] -> rest sumTo (total + first)\n0..<50000 \\ list \\ sumTo 0", "1249975000");
        }

        private void TestUserInput()
        {
            Gives("app.arguments", "[]");
            Gives("app.arguments first \\ default \"none\"", "\"none\"");
            string Run(string source, string input, params string[] arguments)
            {
                var (usualInput, usualOutput) = (Console.In, Console.Out);
                var output = new StringWriter { NewLine = "\n" };
                try
                {
                    Console.SetIn(new StringReader(input));
                    Console.SetOut(output);
                    new VMApplication(optimize) { Arguments = arguments }.RunSource(source);
                }
                finally
                {
                    Console.SetIn(usualInput);
                    Console.SetOut(usualOutput);
                }
                return output.ToString();
            }
            Compare("arguments", "[\"a b\", \"5\"]\n5\n", Run("app.arguments print\napp.arguments[1] print", "", "a b", "5"));
            Compare("argument cases", "5\n", Run("app.arguments\n| [@only] -> only print\n| _ -> \"one number\" print", "", "5"));
            Compare("ask", "Name? Hello Ada\n", Run("let name = \"Name? \" ask \\ default \"you\"\n\"Hello {name}\" print", "Ada\nTim\n"));
            Compare("ask at the end", "? #ok \"\"\n? #none\n", Run("\"? \" ask \\ print\n\"? \" ask \\ print", "\n"));
            Compare("ask again", "? ? 12\n", Run("func q: string 'askInt' -> int? {\n  let answer = q ask \\ require\n  answer parseInt | #ok @n -> #ok n | #none -> q askInt\n}\n"
                + "\"? \" askInt \\ default 0 \\ print", "x\n12\n"));
            Compare("ask to pause", "Press Enter", Run("\"Press Enter\" ask\n1", "\n"));
            Warns("func a: string 'f' {\n  a ask\n  1\n}\n2", "2");
            Fails("5 ask", null);
        }

        private void TestSession()
        {
            void Check(params (string Source, string? Expected)[] parts)
            {
                var session = new Session(optimize);
                foreach (var (source, expected) in parts)
                {
                    string actual;
                    try
                    {
                        session.RunNext(source);
                        actual = session.Description ?? "()";
                    }
                    catch (AppendException e)
                    {
                        actual = expected == null ? "ERR" : "ERR " + e.Describe(source);
                    }
                    Compare("session: " + source, expected ?? "ERR", actual);
                }
            }

            Check(("let f: (int => int) = @x => x", "()"),
                ("[f] has f", "yes"), ("[f] without f", "[]"),
                ("any T like int func a: T 'sumWith' b: T => a + b", "()"),
                ("yes sumWith no", null), ("yes sumWith no", null),
                ("[1, 2] without 1", "[2]"));
            Check(("[1] first", "#ok 1"),
                ("func x: int 'bad' -> int native", null),
                ("[\"hi\"] last", "#ok \"hi\""),
                ("[1] first", "#ok 1"));
            Check(("1 + 2", "3"),
                ("+ 4", "7"),
                ("* 2 + 1", "15"),
                ("\\ string", "\"15\""),
                ("previous count", "2"),
                ("previous := 5", "ERR line 1, column 1: 'previous' cannot be modified, as it is defined with 'let'."));
            Check(("let a = 5", "()"),
                ("func x: int 'f' => x + a", "()"),
                ("let a = \"b\"", "()"),
                ("a", "\"b\""),
                ("1 f", "6"),
                ("func x: int 'f' => x * 10", "()"),
                ("1 f", "10"));
            Check(("var n = 1", "()"),
                ("n := 2\nlet a = [1][3]", "ERR line 2, column 12: There is no element 3: the list goes from 0 to 0."),
                ("n", "2"),
                ("a", "ERR line 1, column 1: There is no variable 'a' here."),
                ("func x: int 'f' => x + z", "ERR line 1, column 24: There is no variable 'z' here."),
                ("1 f", "ERR line 1, column 3: There is no function 'f' for (int)."),
                ("type t = #a unknown", null),
                ("type t = #a int", "()"),
                ("let v: t = #a 5\nv", "#a 5"));
            Check(("var c = 0", "()"),
                ("func () 'up' { c += 1 }", "()"),
                ("() up", "()"),
                ("() up", "()"),
                ("c", "2"),
                ("let f = @x: int => x + c", "()"),
                ("c := 10", "()"),
                ("[1, 2] map f", "[3, 4]"),
                ("var l: [int]", "()"),
                ("l ++= [c]\nl", "[10]"),
                ("l ++ l", "[10, 10]"),
                ("previous count", "2"),
                ("l[0] := 0\nl", "[0]"));
            Check(("type t = {. a: int, b -> int => a * 2 }\nlet r: t = {. a = 1 }\nr", "{. a = 1, b => 2 }"),
                ("previous", "{. a = 1, b => 2 }"),
                ("@x: int => x", "(int => int)"),
                ("type u = {. a: int, l -> int => [1][a] }\nlet u: u = {. a = 3 }\nu", "ERR line 1, column 36: There is no element 3: the list goes from 0 to 0."),
                ("5", "5"));
            Check(("\"12\" parseInt", "#ok 12"),
                ("| #ok @n -> n\n| #none -> 0", "12"),
                ("| \"a\" -> 0", null));
            Check(("\\ print", "ERR line 1, column 1: There is no previous value."),
                ("func n: int 'down' -> int => n = 0 ? 0 else (n - 1 \\ down)", "()"),
                ("100 down", "0"),
                ("func n: int 'deep' -> int => 1 + (n + 1 \\ deep)", "()"),
                ("0 deep", "ERR Too many nested calls. It happened in: func n: int 'deep' -> int => 1 + (n + 1 \\ deep)"),
                ("5", "5"));

            var stopped = new Session(optimize);
            using var timer = new Timer(_ => stopped.Interrupt(), null, 50, 50);
            var message = "";
            try
            {
                stopped.RunNext("var n = 0\nyes loop { n += 1 }");
            }
            catch (RunException e)
            {
                message = e.Message;
            }
            Compare("interrupted loop", "Interrupted.", message);

            string Write(string input)
            {
                var (usualInput, usualOutput) = (Console.In, Console.Out);
                var output = new StringWriter { NewLine = "\n" };
                try
                {
                    Console.SetIn(new StringReader(input));
                    Console.SetOut(output);
                    new InteractiveConsole(optimize).Run();
                }
                finally
                {
                    Console.SetIn(usualInput);
                    Console.SetOut(usualOutput);
                }
                return output.ToString().Split('\n', 2)[1];
            }
            Compare("console", "> 3\n> 6\n> hello\n> ", Write("1 + 2\n* 2\n\"hello\" print\n:quit\n5"));
            Compare("console with several lines", "> . . . . > 25\n> \n", Write("func x: int 'sqr' {\n\n  // comment\n  x * x\n}\n5 sqr"));
            Compare("console with cases", "> 1\n> \n", Write("5 | 5 -> 1 | _ -> 2\n"));
            Compare("console with cases on other lines", "> 5\n> . . 2\n> \n", Write("5\n| 4 -> 1\n| _ -> 2\n\n"));
            Compare("unfinished", "> . line 1, column 4: Right operand expected.\n> 2\n> \n", Write("5 +\n\n2"));
            Compare("reset", "> > > line 1, column 1: There is no variable 'a' here.\n> \n", Write("let a = 1\n:reset\na"));
        }

        private void TestDrawings()
        {
            Gives("(400, 100) circle 40", "(400, 100) circle 40");
            Gives("(1.5, 2) circle 0.5", "(1.5, 2) circle 0.5");
            Gives("let t = 2.5\n(t * 2, 10) circle 3", "(5, 10) circle 3");
            Gives("(0, 0) rectangle (10, 20) \\ color #green", "(0, 0) rectangle (10, 20) \\ color #green");
            Gives("(0, 0) line (10, 20) \\ move (1, 0.5)", "(1, 0.5) line (11, 20.5)");
            Gives("(0, 0) text \"a\" \\ color #rgb (1, 2, 3)", "(0, 0) text \"a\" \\ color #rgb (1, 2, 3)");
            Gives("[(0, 0) circle 1, (1, 1) line (2, 2)] move (1, 1) \\ color #red", "[(1, 1) circle 1 \\ color #red, (2, 2) line (3, 3) \\ color #red]");
            Gives("(0, 0) circle 1 = ((0, 0) circle 1.0)", "yes");
            Gives("(0, 0) circle 1 = ((0, 0) circle 2)", "no");
            Gives("(0, 0) circle 1 \\ color #black \\ string", "\"(0, 0) circle 1\"");
            Gives("let a = (0, 0) circle 1\nlet b = a color #blue\na", "(0, 0) circle 1");
            Gives("func c: drawingColor 'dot' => (0, 0) circle 1 \\ color c\n(#pink) dot", "(0, 0) circle 1 \\ color #pink");
            Gives("type color = #red | #green\nlet c: color = #red\n(0, 0) circle 1 \\ color c", "(0, 0) circle 1 \\ color #red");
            Gives("var p: [drawing]\np ++= [(0, 0) circle 1]\np count", "1");
            Gives("func a: int 'circle' b: int => a * b\n3 circle 4", "12");
            Gives("type shape = #circle int\n#circle 5", "#circle 5");
            Gives("let line = 5\nlet text = \"a\"\nline", "5");
            Gives("(1, 2) circle 3 \\ svg (20, 10)", "\"<svg xmlns=\"\"http://www.w3.org/2000/svg\"\" width=\"\"20\"\" height=\"\"10\"\">\n  <rect width=\"\"100%\"\" height=\"\"100%\"\" fill=\"\"white\"\"/>\n  <circle cx=\"\"1\"\" cy=\"\"2\"\" r=\"\"3\"\" fill=\"\"#000000\"\"/>\n</svg>\n\"");
            Gives("(0, 0) text \"<b>&\" \\ svg \\ has \"&lt;b&gt;&amp;</text>\"", "yes");
            Gives("(10, 10) rectangle (-4, 5) \\ svg \\ has \"x=\"\"6\"\" y=\"\"10\"\" width=\"\"4\"\" height=\"\"5\"\"\"", "yes");
            Gives("[(0, 0) line (5, 6) \\ color #red] svg \\ has \"stroke=\"\"#dc2828\"\"\"", "yes");
            Fails("(0, 0) circle inf", null);
            FailsWith("(1 / 0, 2) circle 1", "A drawing cannot be drawn with inf.");
            FailsWith("(0, 0) circle 1 \\ color #rgb (300, 0, 0)", "The parts of a color go from 0 to 255, but there is 300.");
            Fails("(0, 0) circle 1 \\ color #turquoise", null);
            FailsWith("(0, 0) circle 1 \\ svg (0, 10)", "The width and the height go from 1 to 10000, but the size is (0, 10).");

            void FailsWith(string source, string message)
            {
                var text = "";
                try
                {
                    new VMApplication(optimize).RunSource(source);
                }
                catch (RunException e)
                {
                    text = e.Message;
                }
                Compare(source, message, text);
            }

            // without opening a window
            Compare("show", "(0, 0) circle 1\nclosed\n(1, 1) circle 2\nclosed\n",
                FindShown("(0, 0) circle 1 \\ show\n[(1, 1) circle 2] show (30, 20)", out _));
            foreach (var (source, expected) in new[] {
                ("@time => [(time * 50, 100) circle 40] \\ animate (400, 200)", "(0, 100) circle 40\n(25, 100) circle 40\n(50, 100) circle 40\nclosed\n"),
                ("(@time => (time, 1) circle 4) animate", "(0, 1) circle 4\n(0.5, 1) circle 4\n(1, 1) circle 4\nclosed\n"),
                ("func t: float 'scene' => [(t, 0) circle 1, (0, 0) line (1, 1)]\nscene animate (9, 9)", "(0, 0) circle 1, (0, 0) line (1, 1)\n(0.5, 0) circle 1, (0, 0) line (1, 1)\n(1, 0) circle 1, (0, 0) line (1, 1)\nclosed\n"),
                ("let r = 7.0\nfunc () 'go' { (@t => { \nlet x = t * 2\nreturn [(x, 0) circle r] }) animate (9, 9) }\n() go\n() go", "(0, 0) circle 7\n(1, 0) circle 7\n(2, 0) circle 7\nclosed\n(0, 0) circle 7\n(1, 0) circle 7\n(2, 0) circle 7\nclosed\n"),
                ("let f: (float => [drawing]) = @t => []\nf animate (9, 9)", "\n\n\nclosed\n"),
                ("(@t => (0..<2 \\ map @i => ((i float, t) circle 1))) animate (9, 9)", "(0, 0) circle 1, (1, 0) circle 1\n(0, 0.5) circle 1, (1, 0.5) circle 1\n(0, 1) circle 1, (1, 1) circle 1\nclosed\n"),
                ("(@t => [(1 / t, 0) circle 1]) animate (9, 9)", "closed\n"),
                // with options
                ("@t => (t, 1) circle 4 \\ animate {. title = \"a\" }", "(0, 1) circle 4\n(0.5, 1) circle 4\n(1, 1) circle 4\nclosed\n"),
                ("func t: float 'scene' => [(t, 0) circle 1]\nlet o: windowOptions = {. fullscreen = yes }\n'scene' animate o", "(0, 0) circle 1\n(0.5, 0) circle 1\n(1, 0) circle 1\nclosed\n"),
                // with the size of the canvas
                ("(@t; @size => size circle t) animate (9, 7)", "(9, 7) circle 0\n(9, 7) circle 0.5\n(9, 7) circle 1\nclosed\n"),
                ("(@t; (@w, @h) => [(w, t) circle 1, (0, h) circle 2]) animate {. canvas = #dpi 48 }", "(450, 0) circle 1, (0, 450) circle 2\n(450, 0.5) circle 1, (0, 450) circle 2\n(450, 1) circle 1, (0, 450) circle 2\nclosed\n"),
                ("func t: float 'scene' size: float^2 -> drawing => size circle t\nscene animate (9, 7)", "(9, 7) circle 0\n(9, 7) circle 0.5\n(9, 7) circle 1\nclosed\n"),
                ("(0, 0) circle 1 \\ show {. canvas = #dpi 96, windowSize = (300, 200) }", "(0, 0) circle 1\nclosed\n"),
                ("[(0, 0) circle 1] show {. fullscreen = yes }", "(0, 0) circle 1\nclosed\n"),
            })
            {
                Compare(source, expected, FindShown(source, out var regenerated));
                Compare("(regenerated) " + regenerated, expected, FindShown(regenerated, out _));
            }
            Fails("(@t => 5) animate (9, 9)", null);
            Fails("@t => (t, 0) circle 1 \\ animate {. fullscren = yes }", "line 1, column 25: There is no function 'animate' for ((float => (drawing | [drawing])), {. fullscren: bool }). It exists for "
                + "((float; (float, float) => (drawing | [drawing])), windowOptions) or ((float; (float, float) => (drawing | [drawing]))) or ((float; (float, float) => (drawing | [drawing])), (float, float)) or ((float => (drawing | [drawing])), windowOptions) or other types. There is no field 'fullscren'.");
            Fails("[] show {. title = 5 }", null);
            Fails("(0, 0) circle 1 \\ show {. title = 5 }", "line 1, column 19: There is no function 'show' for (drawing, {. title: int }). It exists for ([drawing], windowOptions) or ([drawing]) or ([drawing], (float, float)) or (drawing, windowOptions) or other types. The field 'title' is of type string.");
            Fails("(0, 0) circle 1 \\ show {. windowSize = 0% }", "line 1, column 19: The size of a window goes from 1% to 100% of the screen, but it is 0%.");
            Fails("func a: int 'apply' f: (int => int) => a f\n\"a\" apply @x => x", "line 2, column 5: There is no function 'apply' for (string, ...). It exists for (int, (int => int)).");
            Fails("(@a; @b => [(a, b) circle 1]) animate (9, 9)", null);
            Fails("(9, 9) animate", null);
            Fails("5 animate", null);
            Fails("func t: float 'scene' => t\nscene animate", null);
            Fails("(9, 9) animate \"a\"", null);

            string FindShown(string source, out string regenerated)
            {
                var usual = Drawings.DrawingFunctions.Open;
                var shown = "";
                try
                {
                    Drawings.DrawingFunctions.Open = options => new TestWindow(options.IsAnimated ? 3 : 1, text => shown += text, options.Canvas);
                    Run(source, out _, out regenerated); // after an error, what is shown before is compared
                }
                finally
                {
                    Drawings.DrawingFunctions.Open = usual;
                }
                return shown;
            }
        }

        /// <summary>
        /// Only what is true for any number is tested. The counts are far enough from the average to never fail in practice.
        /// </summary>
        private void TestRandom()
        {
            Gives("5..=5 \\ random", "5");
            Gives("(5..<6) random", "5");
            Gives("-3..=-3 \\ random", "-3");
            Gives("[\"a\"] random", "\"a\"");
            Gives("[[7]] random \\ random", "7");
            Gives("[[1], [2]] map random", "[1, 2]");
            Gives("0..<1000 \\ map @_ => (() random) \\ where @x => x < 0.0 or x >= 1.0", "[]");
            Gives("let xs = 0..<6000 \\ map @_ => (1..=6 \\ random)\nlet n = 1..=6 \\ map @n => (xs where @x => x = n \\ count)\n(n reduce 0; '+', n where @c => c < 700 or c > 1300)", "(6000, [])");
            Gives("let xs = 0..<200 \\ map @_ => (0..<2 \\ random)\n(xs has 0, xs has 1, xs has 2)", "(yes, yes, no)");
            Gives("let xs = 0..<200 \\ map @_ => ([\"a\", \"b\"] random)\n(xs has \"a\", xs has \"b\")", "(yes, yes)");

            Gives("let a = [3, 1, 2, 2]\nlet b = a shuffle\n(a, b sort '<')", "([3, 1, 2, 2], [1, 2, 2, 3])");
            Gives("let e: [int] = []\ne shuffle", "[]");
            Gives("var first = [0, 0, 0]\n0..<3000 loop {\n  let i = [0, 1, 2] shuffle \\ first \\ default 0\n  first[i] += 1\n}\nfirst where @c => c < 700 or c > 1300", "[]");
            Gives("0..<100 \\ list \\ shuffle \\ sort '<' \\ last", "#ok 99");

            Fails("1..=6 random", "line 1, column 7: There is no function 'random' for (int). To apply it to a range, write for example '1..=6 \\ random'.");
            Fails("1..=6 count", null);
            Fails("\"abc\" random", null);
            Fails("3..<3 \\ random", "line 1, column 9: There is no number to choose, as the range 3..<3 is empty.");
            Fails("1..=inf \\ random", "line 1, column 11: A random number cannot be chosen in the range 1..=inf, as it has no end.");
            Fails("let e: [int] = []\ne random", "line 2, column 3: There is no number to choose, as the range 0..<0 is empty.");
            Gives("let e: [int] = []\ne random except 5", "5");
            Gives("func n: int 'random' => n + 1\n5 random", "6");
        }

        /// <summary>
        /// Games with a window of three images: see <see cref="TestWindow"/>
        /// </summary>
        private void TestPlay()
        {
            // where the canvas is in the window
            var fit = new Drawings.FitCanvas(new(800, 600));
            Compare("wide area", "(100, 0), (800, 600)", Place(fit, new(1000, 600)));
            Compare("high area", "(0, 300), (800, 600)", Place(fit, new(1600, 1800)));
            Compare("area with 48 units per inch", "(0, 0), (500, 300)", Place(new Drawings.DpiCanvas(48), new(1000, 600)));
            Compare("point in a wide area", "(400, 300)", fit.PlaceIn(new(2000, 1200)).FromWindow(new(1000, 600)).ToString());
            Compare("point in a high area", "(800, 1500)", fit.PlaceIn(new(1600, 1800)).ToWindow(new(400, 600)).ToString());
            Compare("window for a canvas", "(1200, 900)", new Drawings.WindowOptions("", fit, true).FindWindowSize(new(1500, 1200)).ToString());
            Compare("window for a resolution", "(750, 600)", new Drawings.WindowOptions("", new Drawings.DpiCanvas(96), true) { WorkspacePart = 0.5 }
                .FindWindowSize(new(1500, 1200)).ToString());

            static string Place(Drawings.Canvas canvas, Drawings.Point area)
            {
                var placement = canvas.PlaceIn(area);
                return $"{placement.Offset}, {placement.Size}";
            }

            foreach (var (source, expected) in new[] {
                ("func t: float 'dot' => (t, 0) circle 1\n0.0 play {. draw = dot, step = @t; @i => t + i.seconds }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) circle 1\n(0.5, 0) circle 1\n(1, 0) circle 1\nclosed\n1.0\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => (i.held has #right ? n + 1 else n) }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) circle 1\n(1, 0) circle 1\n(2, 0) circle 1\nclosed\n2\n"),
                ("0 play {.\n  step = @n; @i => i.held has #right ? n + 1 else n\n  draw = @n => (n float, 0) circle 1\n}; {.\n  canvas = #fit (9, 9)\n} \\ print", "(0, 0) circle 1\n(1, 0) circle 1\n(2, 0) circle 1\nclosed\n2\n"),
                ("0 play {. draw = @n => [(n float, 0) circle 1], step = @n; @i => n + (i.pressed count) }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) circle 1\n(2, 0) circle 1\n(2, 0) circle 1\nclosed\n2\n"),
                ("func i: input 'step' n: int -> int {\ni print\nn }\n0 play {. draw = @n => [], step = @n; @i => i step n }; {. canvas = #fit (9, 9) }", "{. seconds = 0.0, held = [], pressed = [], mouse = (0.0, 0.0), clicked = no, canvas = (9.0, 9.0) }\n\n{. seconds = 0.5, held = [#right, #letter \"q\"], pressed = [#right, #digit 4], mouse = (3.0, 4.0), clicked = no, canvas = (9.0, 9.0) }\n\n{. seconds = 0.5, held = [#right], pressed = [], mouse = (5.0, 6.0), clicked = yes, canvas = (9.0, 9.0) }\n\nclosed\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => (i.held has #letter \"q\" ? n + 1 else n) }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) circle 1\n(1, 0) circle 1\n(1, 0) circle 1\nclosed\n1\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => (i.pressed has #digit 4 ? n + 1 else n) }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) circle 1\n(1, 0) circle 1\n(1, 0) circle 1\nclosed\n1\n"),
                ("(0.0, no) play {. draw = @p => ((0, 0) text \"{p}\"), step = @_; @i => { let (@x, _) = i.mouse\n(x, i.clicked) } }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) text \"(0.0, no)\"\n(0, 0) text \"(3.0, no)\"\n(0, 0) text \"(5.0, yes)\"\nclosed\n(5.0, yes)\n"),
                ("[0] play {. draw = @l => ((0, 0) text \"{l}\"), step = @l; @_ => { var m = l\nm ++= [m count]\nm } }; {. canvas = #fit (9, 9) } \\ print", "(0, 0) text \"[0, 1]\"\n(0, 0) text \"[0, 1, 2]\"\n(0, 0) text \"[0, 1, 2, 3]\"\nclosed\n[0, 1, 2, 3]\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => 1 div n }; {. canvas = #fit (9, 9) } \\ print", "closed\nERROR line 1, column 37: A drawing cannot be drawn with inf."),
                ("(0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => 1 div n }; {. canvas = #fit (9, 9) }) except 7 \\ print", "closed\n7\n"),
                ("func start: int 'game' { let k = 2\nreturn start play {. draw = @n => ((n * k \\ float, 0) circle 1), step = @n; @i => n + k }; {. canvas = #fit (9, 9) } }\n1 game \\ print\n2 game \\ print", "(6, 0) circle 1\n(10, 0) circle 1\n(14, 0) circle 1\nclosed\n7\n(8, 0) circle 1\n(12, 0) circle 1\n(16, 0) circle 1\nclosed\n8\n"),
                ("let draw: (int => [drawing]) = @n => [(n float, 0) circle 1]\nlet step: (int; input => int) = @n; @_ => n + 1\n0 play {. draw = draw, step = step }; {. canvas = #fit (9, 9) } \\ print", "(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => 1.5 }; {. canvas = #fit (9, 9) }", "ERROR line 1, column 64: The lambda returns int but the value is of type float."),
                ("0 play {. draw = @n => n, step = @n; @i => n }; {. canvas = #fit (9, 9) }", "ERROR line 1, column 24: The lambda returns (drawing | [drawing]) but the value is of type int."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n => n }; {. canvas = #fit (9, 9) }", "ERROR line 1, column 54: The type of '@n' is not known here, write it: '@n: type'."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n }; {. canvas = #fit (0, 9) }", "ERROR line 1, column 3: The width and the height go from 1 to 10000, but the size is (0, 9)."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n }; {. canvas = 9 }", "ERROR line 1, column 3: There is no function 'play' for (int, {. draw: int => (drawing | [drawing]), step: int; input => int }, {. canvas: int }). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions). The field 'canvas' is of type (#fit (float, float) | #dpi float)."),
                ("0 play (9, 9); @n => []; @n; @i => n", "ERROR line 1, column 3: There is no function 'play' for (int, (int, int), ...). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions)."),
                ("0 play {. draw = @n => [] }; {. canvas = #fit (9, 9) }", "ERROR line 1, column 3: There is no function 'play' for (int, {. draw: int => (drawing | [drawing]) }, {. canvas: #fit (int, int) }). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions). The field 'step' is missing."),
                ("0 play {. draw = @n => { (n float, 0) circle 1 }, step = @n; @i => {\nn = 0 ? return 5\nn + 1 } }; {. canvas = #fit (9, 9) } \\ print", "(5, 0) circle 1\n(6, 0) circle 1\n(7, 0) circle 1\nclosed\n7\n"),
                ("0 play (9, 9)", "ERROR line 1, column 3: There is no function 'play' for (int, (int, int)). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions)."),
                ("type T = int\nlet n: T = 0\nn play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. canvas = #fit (9, 9) } \\ print", "(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("func a: int 'play' b: int => a + b\n1 play 2 \\ print\n0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. canvas = #fit (9, 9) } \\ print", "3\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => (i.held has #lft ? n + 1 else n) }; {. canvas = #fit (9, 9) } \\ print", "ERROR line 1, column 72: There is no function 'has' for ([inputKey], #lft). It exists for (string, string) or (string, codepoint) or ([any T], any T)."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => (i.held has #letter \"ab\" ? n + 1 else n) }; {. canvas = #fit (9, 9) } \\ print", "ERROR line 1, column 72: There is no function 'has' for ([inputKey], #letter string). It exists for (string, string) or (string, codepoint) or ([any T], any T)."),
                // options with default values
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 } \\ print", "append, #fit (800, 600), 80%\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. title = \"Apples\" } \\ print", "Apples, #fit (800, 600), 80%\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. title = \"a\" ++ \"b\", canvas = #fit (9, 9) } \\ print", "ab, #fit (9, 9), 80%\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("let o: windowOptions = {. }\n(o.title, o.canvas) print\n0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; (o with .title = \"New\") \\ print", "(\"append\", #fit (800.0, 600.0))\nNew, #fit (800, 600), 80%\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("type T = int\nlet f: T-playFunctions = {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }\n0 play f; {. canvas = #fit (9, 9) } \\ print", "(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n3\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. titel = \"a\" }", "ERROR line 1, column 3: There is no function 'play' for (int, {. draw: int => (drawing | [drawing]), step: int; input => int }, {. titel: string }). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions). There is no field 'titel'."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. title = 5 }", "ERROR line 1, column 3: There is no function 'play' for (int, {. draw: int => (drawing | [drawing]), step: int; input => int }, {. title: int }). It exists for (any T, any T-playFunctions, windowOptions) or (any T, any T-playFunctions). The field 'title' is of type string."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. canvas = #dpi 96, windowSize = (400, 300), fullscreen = yes }", "append, #dpi 96, (400, 300), full screen\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. canvas = #fit (4.5, 3), windowSize = 50% }", "append, #fit (4.5, 3), 50%\n(1, 0) circle 1\n(2, 0) circle 1\n(3, 0) circle 1\nclosed\n"),
                ("(0.0, 0.0) play {. draw = @p => [p circle 1], step = @_; @i => i.canvas }; {. canvas = #dpi 48 } \\ print", "append, #dpi 48, 80%\n(450, 450) circle 1\n(450, 450) circle 1\n(450, 450) circle 1\nclosed\n(450.0, 450.0)\n"),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. windowSize = 150% }", "ERROR line 1, column 3: The size of a window goes from 1% to 100% of the screen, but it is 150%."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. windowSize = 0% }", "ERROR line 1, column 3: The size of a window goes from 1% to 100% of the screen, but it is 0%."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. windowSize = undef }", "ERROR line 1, column 3: The size of a window goes from 1% to 100% of the screen, but it is undef."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. windowSize = (0, 300) }", "ERROR line 1, column 3: The width and the height go from 1 to 10000, but the size is (0, 300)."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => n + 1 }; {. canvas = #dpi 0 }", "ERROR line 1, column 3: The number of units per inch goes from 1 to 10000, but it is 0.0."),
                ("let f: float-playFunctions = {. draw = @x => [], step = @x; @i => x + i.seconds }\n0.5 play f \\ print", "append, #fit (800, 600), 80%\n\n\n\nclosed\n1.5\n"),
                ("type T-playFunctions = [T]", "ERROR line 1, column 1: The type 'playFunctions' is already defined."),
                ("0 play {. draw = @n => (n float, 0) circle 1, step = @n; @i => { i.pressed loop\n| #letter @c -> c print\n| #digit @d -> d print\n| _ -> \"other\" print\nn } }; {. canvas = #fit (9, 9) }", "(0, 0) circle 1\nother\n4\n(0, 0) circle 1\n(0, 0) circle 1\nclosed\n"),
            })
            {
                var played = Play(source, out var regenerated);
                Compare(source, expected, played);
                if (!played.Contains("ERROR"))
                    Compare("(regenerated) " + regenerated, expected, Play(regenerated, out _));
            }

            // what is drawn is written with what is printed
            string Play(string source, out string regenerated)
            {
                var usual = Drawings.DrawingFunctions.Open;
                try
                {
                    Drawings.DrawingFunctions.Open = options =>
                    {
                        if (options != new Drawings.WindowOptions("append", new Drawings.FitCanvas(new(9, 9)), IsAnimated: true))
                            Console.Write($"{options.Title}, {options.Canvas}, {options.WindowSize?.ToString() ?? $"{options.WorkspacePart * 100}%"}{(options.IsFullScreen ? ", full screen" : "")}\n");
                        return new TestWindow(3, Console.Write, options.Canvas);
                    };
                    var result = Run(source, out var output, out regenerated);
                    return output + (result.StartsWith("ERROR") || result.StartsWith("CRASH") ? result : "");
                }
                finally
                {
                    Drawings.DrawingFunctions.Open = usual;
                }
            }
        }

        /// <summary>
        /// Values that are calculated one after the other, when they are needed
        /// </summary>
        private void TestFlows()
        {
            Gives("1..=inf \\ flow \\ map @x => x * x \\ take 3 \\ list", "[1, 4, 9]");
            Gives("[5, 6] flow \\ list", "[5, 6]");
            Gives("let e: [int] = []\nlet f = e flow\n(f list, f count, f isEmpty, f first)", "([], 0, yes, #none)");
            Gives("let f = (1..=10) flow\n(f count, f isEmpty, f first, f where @x => x mod 5 = 0 \\ list)", "(10, no, #ok 1, [5, 10])");
            Gives("let f = (1..=5) flow\n(f skip 2 \\ list, f skip 9 \\ list, f skip (-1) \\ count, f take 0 \\ list, f take 9 \\ count, f take inf \\ count)", "([3, 4, 5], [], 5, [], 5, 5)");
            Gives("[\"a\", \"bc\"] flow \\ map @s => s count \\ list", "[1, 2]");
            Gives("(1..=4) flow \\ reduce 0; '+'", "10");
            Gives("(1..=3) flow \\ reduce \"\"; (@s; @n => \"{s}{n}\")", "\"123\"");
            Gives("func n: int 'multiples' -> int-flow => 1..=inf \\ flow \\ map @i => i * n\n7 multiples \\ skip 2 \\ first", "#ok 21");
            Gives("func f: int-flow 'total' => f reduce 0; '+'\n[1, 2] flow \\ total", "3");
            Gives("0..<20000 \\ flow \\ map @x => x + 1 \\ where @x => x mod 2 = 0 \\ count", "10000");
            Gives("1..=inf \\ flow \\ skip 20000 \\ first", "#ok 20001");
            Gives("[[1, 2], [3]] flow \\ map @l => l count \\ list", "[2, 1]");
            Gives("var a = [1, 2]\nlet f = a flow\na := [3]\nf list", "[1, 2]");

            // from a value and a function giving the next one
            Gives("1 flow @x => x * 2 \\ take 5 \\ list", "[1, 2, 4, 8, 16]");
            Gives("\"a\" flow @s => \"{s}b\" \\ take 3 \\ list", "[\"a\", \"ab\", \"abb\"]");
            Gives("(0, 1) flow (@a, @b) => (b, a + b) \\ map (@a, _) => a \\ take 8 \\ list", "[0, 1, 1, 2, 3, 5, 8, 13]");
            Gives("func n: int 'double' => n * 2\n1 flow double \\ skip 3 \\ first", "#ok 8");
            Gives("1 flow @x => x + 1 \\ skip 20000 \\ first", "#ok 20001");
            Prints("1 flow @x => { \"after {x}\" print\nx + 1 } \\ take 2 \\ list \\ print", "after 1\n[1, 2]\n");
            Fails("5 flow @x => \"a\"", "line 1, column 14: The lambda returns int but the value is of type string.");

            // while stops at the first value that is not suitable
            Gives("1 flow @x => x * 2 \\ while @x => x < 100 \\ list", "[1, 2, 4, 8, 16, 32, 64]");
            Gives("([1, 2, 5, 1] while @x => x < 3, [1, 2, 5, 1] where @x => x < 3)", "([1, 2], [1, 2, 1])");
            Gives("(1..=inf \\ while @x => x * x < 50, 1..=3 \\ while @x => x > 1, 1..=3 \\ while @x => x > 0)", "([1, 2, 3, 4, 5, 6, 7], [], [1, 2, 3])");
            Gives("let while = 3\nwhile + 1", "4");
            Fails("var x = 1\nwhile x < 10 { x += 1 }", "line 2, column 1: To repeat while a condition is true, write for example 'x < 10 loop { ... }'.");
            Fails("var x = 1\nwhile (x < 10) { x += 1 }", "line 2, column 1: To repeat while a condition is true, write for example 'x < 10 loop { ... }'.");
            Fails("var x = 1\nx < 10 while { x += 1 }", "line 2, column 8: To repeat while a condition is true, write for example 'x < 10 loop { ... }'.");
            Fails("{ while yes { 1 print } }", "line 1, column 3: To repeat while a condition is true, write for example 'x < 10 loop { ... }'.");

            // nothing is calculated before it is needed, and it is calculated again each time
            Prints("let f = 1..=inf \\ flow \\ map @x => { \"get {x}\" print\nx }\n\"start\" print\nf take 2 \\ list \\ print\nf first \\ print", "start\nget 1\nget 2\n[1, 2]\nget 1\n#ok 1\n");

            Prints("1..=inf \\ flow loop @x {\n  x = 2 ? next\n  x > 4 ? break\n  x print\n}", "1\n3\n4\n");
            Prints("[\"a\", \"b\"] flow loop | \"a\" -> \"first\" print | _ -> \"other\" print", "first\nother\n");
            Prints("(1..=2) flow loop print", "1\n2\n");
            Prints("(1..=2) flow loop { \"hip\" print }", "hip\nhip\n");
            Prints("[(1, \"a\"), (2, \"b\")] flow loop (@n, @s) { \"{n}{s}\" print }", "1a\n2b\n");
            Prints("let f = (1..=2) flow\nf loop @x { f loop @y { \"{x}{y}\" print } }", "11\n12\n21\n22\n");
            Gives("func f: int-flow 'find' -> int {\n  f loop @x { x > 5 ? return x }\n  0\n}\n(1..=inf) flow \\ find", "6");
            Gives("{ (0..<3) flow \\ map @i => [1, 2][i] \\ list } \\ catch", "#err \"There is no element 2: the list goes from 0 to 1.\"");
            Gives("func () 'total' { var t = 0\n(0..<9) flow \\ map @i => [1, 2][i] loop @x { t += x }\nt }\n() total except 7", "7");

            Gives("((5..=7) at 1, (5..=7) at 3, (5..=7) at (-1), (1..=inf) at 9, (3..<3) at 0)", "(#ok 6, #none, #none, #ok 10, #none)");

            Fails("1..=inf \\ map @x => x * x \\ take 3", "line 1, column 11: 'map' would never end, as the range 1..=inf has no end. To calculate only the values that are needed, write '\\ flow' before '\\ map'.");
            Fails("1..=inf \\ sort '<'", "line 1, column 11: 'sort' would never end, as the range 1..=inf has no end.");
            Fails("(1..=3) flow \\ sort '<'", "line 1, column 16: 'sort' applies to a list, a range or a dictionary but the value is of type int-flow. To use it, write '\\ list' first.");
            Fails("5 flow", "line 1, column 3: There is no function 'flow' for (int). To apply it to a range, write for example '1..=6 \\ flow'.");
            Fails("type flow = int", "line 1, column 1: The type 'flow' is already defined.");
            Gives("type T-list2 = [T]\nlet flow = 3\nflow", "3");
        }

        private void TestTagContent()
        {
            // the first value tells the type of the parameter of the lambda, even if it is inside a record or a tuple
            Gives("any T func x: T 'apply' r: {. f: (T => T) } -> T { let f = r.f\nreturn x f }\n5 apply {. f = @n => n + 1 }", "6");
            Gives("any T func x: T 'apply' (@f: (T => T), @n: int) -> T => x f\n5 apply (@a => a + 1, 2)", "6");
            Fails("type msg = #none | #some int\nfunc m: msg 'send' => \"sent {m}\"\n#none send", "line 3, column 7: What follows a tag is its content. To apply 'send' to #none, write '#none \\ send'. To use it as a value, write it between quotes.");
            Fails("type msg = #none | #some int\nfunc m: msg 'send' => \"sent {m}\"\n#some 5 send", null);
            Fails("#none print", "line 1, column 7: What follows a tag is its content. To apply 'print' to #none, write '#none \\ print'. To use it as a value, write it between quotes.");
            Fails("#circle 5 print", "line 1, column 11: Put brackets around the content of #circle to call 'print' inside it. To apply 'print' to the tag, write '\\' before it.");
            Fails("#circle ()", null);
            Fails("#some 5 trim", null);
            Fails("#none unknown", "line 1, column 7: There is no variable 'unknown' here.");
            Gives("type msg = #none | #some int\nfunc m: msg 'send' => \"sent {m}\"\n#none \\ send", "\"sent #none\"");
            Gives("type msg = #none | #some int\nfunc m: msg 'send' => \"sent {m}\"\n#some 5 \\ send", "\"sent #some 5\"");
            Gives("func a: int 'inc' => a + 1\nfunc () 'find' -> #ok (int => int) | #none => #ok inc\n() find\n| #ok @f -> 4 f\n| #none -> 0", "5");
            Gives("let send = 3\n#some send", "#some 3");
            Gives("#some (5 float)", "#some 5.0");
        }

        private void TestAngle()
        {
            Gives("90°", "90°");
            Gives("12.50°", "12.5°");
            Gives("-90°", "-90°");
            Gives("90 °", "90°");
            Gives("90°sin", "1.0");
            Gives("0.1° + 0.2°", "0.3°");
            Gives("90° - 100°", "-10°");
            Gives("350° + 20°", "370°");
            Gives("370.5° mod 360°", "10.5°");
            Gives("-90° mod 360°", "-90°");
            Gives("800° div 360°", "2");
            Gives("90° / 360°", "0.25");
            Gives("90° / 2", "45°");
            Gives("90° / 2.5", "36°");
            Gives("2 * 45°", "90°");
            Gives("45° * 2", "90°");
            Gives("2.5 * 90°", "225°");
            Gives("50% * 90°", "45°");
            Gives("0.1° * 3600", "360°");
            Gives("1° / 3 * 3 = 1°", "no");
            Gives("90° = 90.0°", "yes");
            Gives("10° < 9°", "no");
            Gives("[20°, 5°] sort '<'", "[5°, 20°]");
            Gives("[10°, 20°] reduce 0°; '+'", "30°");
            Gives("\"{45°}\"", "\"45°\"");
            Gives("45° string", "\"45°\"");
            Gives("12.5° string \"fr-FR\"", "\"12,5°\"");
            Gives("100° / 3 \\ round 1", "33.3°");
            Gives("100° / 3 \\ decimals 2", "\"33.33°\"");
            Gives("90° / 0", "inf");
            Gives("90° / 0 \\ sin", "undef");
            Gives("90° / 0 \\ finite", "#none");
            Gives("90° finite", "#ok 90°");
            Gives("90° | 90° -> \"a\" | _ -> \"b\"", "\"a\"");
            Gives("#ok (-5°)", "#ok (-5°)");
            Gives("[0°, 30°, 45°, 60°, 90°, 180°, 270°, 360°, -30°, 720°] map sin", "[0.0, 0.5, 0.7071067811865476, 0.8660254037844386, 1.0, 0.0, -1.0, 0.0, -0.5, 0.0]");
            Gives("[0°, 30°, 45°, 60°, 90°, 180°, 270°, 360°, -60°, 720°] map cos", "[1.0, 0.8660254037844386, 0.7071067811865476, 0.5, 0.0, -1.0, 0.0, 1.0, 0.5, 1.0]");
            Gives("[0°, 45°, 60°, 90°, 135°, 180°, 270°, -45°] map tan", "[0.0, 1.0, 1.7320508075688772, inf, -1.0, 0.0, -inf, -1.0]");
            Gives("[0.0, 0.5, 0.5 sqrt, 0.75 sqrt, 1.0, -0.5, -1.0, 1.5] map asin", "[0°, 30°, 45°, 60°, 90°, -30°, -90°, undef]");
            Gives("[0.0, 0.5, 0.5 sqrt, 0.75 sqrt, 1.0, -0.5, -1.0, 1.5] map acos", "[90°, 60°, 45°, 30°, 0°, 120°, 180°, undef]");
            Gives("[0.0, 1.0, 3 sqrt, -1.0, inf, -inf] map atan", "[0°, 45°, 60°, -45°, 90°, -90°]");
            Gives("1 asin", "90°");
            Gives("0.0 sin", "0.0");
            Gives("1.0 cos", "0.5403023058681398");
            Gives("180° radians", "3.141592653589793");
            Gives("90° radians", "1.5707963267948966");
            Gives("180° radians \\ angle", "180°");
            Gives("1.5 angle", "85.9436692696235°");
            Gives("[(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1)] map direction", "[0°, 45°, 90°, 135°, 180°, -135°, -90°]");
            Gives("(1.5, 1.5) direction", "45°");
            Gives("(0, 0) direction", "undef");
            Gives("2 sqrt", "1.4142135623730951");
            Gives("2.25 sqrt", "1.5");
            Gives("-1.0 sqrt", "undef");
            Gives("(-0.0) abs", "0.0");
            Gives("((0% / 0) min 3%, 1° max (0° / 0))", "(undef, undef)");
            Gives("let a: int = -inf\na abs", "inf");
            Gives("[1, 2, 3] reduce 0; 'max'", "3");
            Gives("-5 abs", "5");
            Gives("-2.5 abs", "2.5");
            Gives("-5% abs", "5%");
            Gives("-5° abs", "5°");
            Gives("5 abs", "5");
            Gives("(-1 / 0) abs", "inf");
            Gives("3 min 5", "3");
            Gives("3 max 5", "5");
            Gives("1.5 min 2.5", "1.5");
            Gives("10° max 5°", "10°");
            Gives("10% min 5%", "5%");
            Gives("(0.0 / 0) min 1.0", "undef");
            Gives("1.0 max (0.0 / 0)", "undef");
            Gives("[3, 9, 2] reduce inf; min", "2");
            Gives("let n = 45\nn * 1°", "45°");
            Gives("let a = 45°\na / 1°", "45");
            Gives("let d: decimal = -2.5\nd abs", "2.5");
            Gives("var a: angle\na += 30°\na *= 2\na", "60°");
            Gives("func a: angle 'half' => a / 2\n90° half", "45°");
            Gives("let n = 16\nn sqrt", "4.0");
            Gives("func a: int 'sin' => a * 2\n90 sin", "180");
            Gives("func a: int 'min' b: int => 0\n3 min 5", "0");
            Gives("type t = float | angle\nlet a: t = 20°\na | @n: float -> \"n\" | @b: angle -> \"{b}\"", "\"20°\"");
            Gives("var s = 0°\n0..<3600 loop @i { s += 0.1° }\ns = 360°", "yes");
            Gives("-900..=900 \\ where @i => ((i * 0.1° \\ sin \\ asin) != i * 0.1°)", "[]");
            Gives("0..=1800 \\ where @i => ((i * 0.1° \\ cos \\ acos) != i * 0.1°)", "[]");
            Gives("-899..=899 \\ where @i => ((i * 0.1° \\ tan \\ atan) != i * 0.1°)", "[]");
            Gives("-1799..=1800 \\ where @i => ((i * 0.1° \\ cos, i * 0.1° \\ sin) direction != i * 0.1°)", "[]");
            Gives("-3600..=3600 \\ where @i => ((i * 0.1° \\ radians \\ angle) != i * 0.1°)", "[]");
            Gives("-3600..=3600 \\ where @i => (((i * 0.1° \\ sin) - (i * 0.1° \\ radians \\ sin) \\ abs) > 0.000000000000003)", "[]");
            Gives("-3600..=3600 \\ where @i => (((i * 0.1° \\ cos) - (i * 0.1° \\ radians \\ cos) \\ abs) > 0.000000000000003)", "[]");
            Gives("-360..=360 \\ where @i => ((i * 1° \\ sin) != ((i + 360) * 1° \\ sin) or (i * 1° \\ cos) != ((90 - i) * 1° \\ sin))", "[]");
            Fails("90 sin", "line 1, column 4: An integer can be confused with degrees: write '90°' for degrees or '90.0' for radians.");
            Fails("45 angle", "line 1, column 4: An integer can be confused with degrees: write '45°' for degrees or '45.0' for radians.");
            Fails("let n = 45\nn cos", "line 2, column 3: There is no function 'cos' for (int). To convert the int, write 'n * 1°' if it is in degrees or 'n float' if it is in radians.");
            Fails("let n = 45\nn°", "line 2, column 2: '°' only follows a number, like in '90°'. For something else, multiply it by 1°, like in 'n * 1°'.");
            Fails("20°C", "line 1, column 3: '°' is for angles, and there is no type for temperatures.");
            Fails("90° float", "line 1, column 5: There is no function 'float' for (angle). Write 'a / 1°' for degrees or 'a radians'.");
            Fails("90° + 1", null);
            Fails("90° * 90°", null);
            Fails("5 / 90°", null);
        }

        private void TestMixedNumbers()
        {
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn + x", "4.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx - n", "-1.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn * x", "4.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx / n", "0.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn / x", "2.0");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn div x", "2");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn mod x", "0.0");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx ^ n", "3.375");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn ^ 0.5", "1.7320508075688772");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn < x", "no");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx <= n", "yes");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn = 3.0", "yes");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx != n", "yes");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn > x", "yes");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn >= x", "yes");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn min x", "1.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nx max n", "3.0");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn min d", "2.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nd max n", "3");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn * x + n", "7.5");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\n(1 / 0) + n", "inf");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nlet m: int = inf\nm + x", "inf");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn * 3600 + 60.0", "10860.0");
            Gives("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\n[1, 2] map @i => i * x", "[1.5, 3.0]");
            Gives("var x = 1.5\nlet n = 2\nx += n\nx *= n\nx", "7.0");
            Gives("func a: int '+' b: float => \"mine\"\nlet n = 1\nn + 2.5", "\"mine\"");
            Gives("func a: int 'min' b: float => \"mine\"\nlet n = 1\nn min 2.5", "\"mine\"");
            Gives("func a: int 'plus' b: int => a + b * 0.5\n1 plus 3", "2.5");
            Fails("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nd + x", "line 4, column 3: There is no function '+' for (decimal, float). A float is not exact: to mix them, convert one of them with 'decimal' or 'float'.");
            Fails("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nlet y: float = n", "line 4, column 16: The variable 'y' is of type float but the value is of type int.");
            Fails("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn ++ x", null);
            Fails("let n = 3\nlet x = 1.5\nlet d: decimal = 2.5\nn ^ d", null);
            Fails("var n = 1\nn += 1.5", null);
            Fails("func a: float 'f' b: float => a\nlet n = 1\nn f 2.5", "line 3, column 3: There is no function 'f' for (int, float). To convert the int, write 'float' after it: 'n float'.");
        }

        private void TestSeveralDeclarations()
        {
            Gives("let a = 2, b = a * 3\n(a, b)", "(2, 6)");
            Gives("let x: float = 10, y: float = 7\n(x, y)", "(10.0, 7.0)");
            Gives("let list = [1, 2], point = (3, 4), r = {. a = 1, b = 2 }\n(list, point, r.b)", "([1, 2], (3, 4), 2)");
            Gives("var a: int, b: string, c = 5\na := 1\nb := \"x\"\nc += a\n(a, b, c)", "(1, \"x\", 6)");
            Gives("let a = 1,\n  b = 2,\n\n  c = 3\na + b + c", "6");
            Gives("func n: int 'f' -> int { let i = n, j = i + 1\ni * j }\n4 f", "20");
            Gives("let f = @x: int => x + 1, b = 2\n5 f + b", "8");
            Gives("let k = 5 > 3 ? 1 else 2, l = [1, 2] map @x => x * 2 \\ count, m = k | 1 -> \"one\" | _ -> \"other\"\n(k, l, m)", "(1, 2, \"one\")");
            Fails("var a, b: int", "line 1, column 6: Each variable has its own value or type, for example 'a: int, ...'.");
            Fails("let a, b = 1", "line 1, column 6: A constant needs a value: 'let a = ...'.");
            Fails("let a = 1, b", "line 1, column 13: A constant needs a value: 'let b = ...'.");
            Fails("let a = 1, let b = 2", "line 1, column 12: After a comma, write only the name: 'let' applies to all the variables.");
            Fails("var a = 1, let b = 2", "line 1, column 12: After a comma, write only the name: 'var' applies to all the variables. To use 'let', write it on another line.");
            Fails("let (@a, @b) = (1, 2), c = 3", "line 1, column 24: To name the values that a value contains, write a separate 'let' on its own line.");
            Fails("let c = 3, (@a, @b) = (1, 2)", "line 1, column 12: To name the values that a value contains, write a separate 'let' on its own line.");
            Fails("let c = 3, [@a] = [1]", "line 1, column 12: To name the values that a value contains, write a separate 'let' on its own line.");
            Fails("let a = 1, a = 2", "line 1, column 12: The variable 'a' is already defined in this block.");
            Fails("let a = b, b = 2", "line 1, column 9: There is no variable 'b' here.");
            Fails("let a = 1, b = 2\nb := 5", "line 2, column 1: 'b' cannot be modified, as it is defined with 'let'.");
            Fails("var a = 1, b = 2\na := 5, b := 3", "line 2, column 7: Unexpected token ','");
        }

        private void TestWith()
        {
            const string Ada = "type person = {. name: string, age: int }\nlet ada = {. name = \"Ada\", age = 36 }\n";
            Gives(Ada + "(ada with .age = 37, ada)", "({. name = \"Ada\", age = 37 }, {. name = \"Ada\", age = 36 })");
            Gives(Ada + "ada with {. age = 37, name = \"Ada L.\" }", "{. name = \"Ada L.\", age = 37 }");
            Gives(Ada + "ada with {.\n  age = 37\n  name = \"Ada L.\"\n}", "{. name = \"Ada L.\", age = 37 }");
            // the value stops before a pipe, as in a lambda
            Gives(Ada + "ada with .age = ada.age + 1 \\ string", "\"{{. name = \"\"Ada\"\", age = 37 }}\"");
            Gives(Ada + "ada with .age = 5 > 3 ? 1 else 2 \\ with .name = \"x\"", "{. name = \"x\", age = 1 }");
            Gives(Ada + "(5 > 3 ? ada with .age = 1 else ada with .age = 2).age", "1");
            Gives(Ada + "[ada, ada with .age = 2] map @p => p with .age = p.age * 2 \\ map @.age", "[72, 4]");
            Gives(Ada + "ada with {. age = 1 } = ada", "no");
            Gives(Ada + "var c = ada\nc \\= with .age = 40\nc \\= with .age = 41 \\ with .name = \"x\"\n(c, ada.age)", "({. name = \"x\", age = 41 }, 36)");
            Gives(Ada + "var l = [ada, ada]\nl[0] \\= with {. age = 9 }\nl map @.age", "[9, 36]");
            Gives(Ada + "func p: person 'older' -> person => p with .age = p.age + 1\n(ada older).age", "37");
            Gives(Ada + "func () 'f' => ada\n(() f with .age = 8).age", "8");
            Gives("type page = {. `next`: int }\nlet p: page = {. `next` = 1 }\n(p with .next = 2, p with {. `next` = 3 })", "({. `next` = 2 }, {. `next` = 3 })");
            Prints(Ada + "({ \"a\" print\nada }) with {. age = { \"b\" print\n1 }, name = { \"c\" print\n\"x\" } } \\ print", "a\nb\nc\n{. name = \"x\", age = 1 }\n");
            // fields inside a field, after a tag, and lists that are not changed elsewhere
            const string Line = "type line = {. start: {. x: float, y: float }, n: int? = #none, l: [int] = [], left -> float => start.x }\n"
                + "let l: line = {. start = {. x = 1, y = 2 } }\n";
            Gives(Line + "let m = l with .start.x = 3\n(l.left, m.left, m.start.y)", "(1.0, 3.0, 2.0)");
            Gives(Line + "(l with .n = #ok 5).n", "#ok 5");
            Gives(Line + "var a = [1]\nvar m = l with .l = a\na ++= [2]\nm.l ++= [3]\n(a, m.l, l.l)", "([1, 2], [1, 3], [])");
            Gives("let c = #circle {. r = 1, p = (1, 2) }\n(c with .r = 2, c)", "(#circle {. r = 2, p = (1, 2) }, #circle {. r = 1, p = (1, 2) })");
            Gives("type T-box = {. v: T, n: int = 0 }\nany T func b: T-box 'put' v: T => b with .v = v\nlet b: int-box = {. v = 1 }\nb put 5", "{. v = 5, n = 0 }");
            // calculating from the current value
            const string Game = "type game = {. x: float, n: int, l: [int] = [], ok: bool = yes, p: {. a: int } = {. a = 1 }, right -> float => x + 1 }\nlet g: game = {. x = 1, n = 5 }\n";
            Gives(Game + "let h = g with .x += 5\n(h.x, h.right, g.x)", "(6.0, 7.0, 1.0)");
            Gives(Game + "g with {. x += 5.0, n *= 2 + 1, l ++= [3], ok &= no }", "{. x = 6.0, n = 15, l = [3], ok = no, p = {. a = 1 } }");
            Gives(Game + "(g with .p.a -= 3).p", "{. a = -2 }");
            Gives(Game + "(g with .n ^= 2 \\ with .n -= 1).n", "24");
            Gives(Game + "[1, 2] map @k => g with .n += k \\ map @.n", "[6, 7]");
            Gives(Game + "(g with .n += (g with .n += 1).n).n", "11");
            Gives(Game + "var h = g\nh \\= with .n += 1\nh \\= with .n += 1\n(h.n, g.n)", "(7, 5)");
            Gives("func n: int 'f' g: {. n: int, k: int } -> int => n = 0 ? g.k else (n - 1) f (g with .k += n)\n10 f {. n = 1, k = 0 }", "55");
            Gives("let c = #circle {. r = 1 }\nc with .r += 2", "#circle {. r = 3 }");
            Fails(Game + "g with .n /= 2", "line 3, column 3: The field 'n' is of type int but the value is of type float.");
            Fails(Game + "g with .n += \"a\"", null);
            Fails(Game + "g with .right += 1.0", "line 3, column 3: The field 'right' cannot be modified, as it is calculated from the other ones.");
            Fails(Game + "g with {. x := 1.0 }", "line 3, column 13: The new value is written after '=', for example 'a with .age = 37', or after an operation such as '+='.");
            Fails(Game + "g with .x \\= sqrt", "line 3, column 11: The new value is written after '=', for example 'a with .age = 37', or after an operation such as '+='.");
            Fails("let a = {. x += 1 }", "line 1, column 14: Expecting '='.");
            Fails(Ada + "ada with .agee = 3", "line 3, column 5: There is no field 'agee' in person.");
            Fails(Ada + "ada with {. age = 3, size = 2 }", "line 3, column 5: There is no field 'size' in person.");
            Fails(Ada + "ada with .age = \"x\"", "line 3, column 17: The field 'age' is of type int but the value is of type string.");
            Fails(Line + "l with .n = 5", "line 3, column 13: The field 'n' is of type int? but the value is of type int. Write #ok before the value.");
            Fails(Line + "l with .left = 5.0", "line 3, column 3: The field 'left' cannot be modified, as it is calculated from the other ones.");
            Fails("5 with .age = 3", "line 1, column 3: There is no field 'age' as the value is of type int.");
            Fails(Ada + "ada with age = 3", "line 3, column 10: The fields to change are expected after 'with': write for example 'a with .age = 37' or 'a with {. name = \"Ada\", age = 37 }'.");
            Fails(Ada + "ada with {. }", "line 3, column 5: There is no field to change: write for example 'a with .age = 37' or 'a with {. name = \"Ada\", age = 37 }'.");
            Fails(Ada + "ada with .age := 3", "line 3, column 15: The new value is written after '=', for example 'a with .age = 37', or after an operation such as '+='.");
            Fails(Ada + "ada with .age = 3, .name = \"x\"", "line 3, column 18: To change several fields, use braces, for example 'a with {. name = \"Ada\", age = 37 }'.");
            Fails(Ada + "ada with {. age = 3 } print", "line 3, column 23: To apply 'print' to the result of 'with', write '\\' between them: 'with \\ print'.");
            Fails(Ada + "func p: person 'f' => p\nada f with .age = 1", "line 4, column 7: To apply 'with' to the result of 'f', write '\\' between them: 'f \\ with'.");
            Fails(Ada + "let x = #ok ada with .age = 1", "line 3, column 17: Put brackets around the content of #ok to call 'with' inside it. To apply 'with' to the tag, write '\\' before it.");
            Fails("let with = 3", "line 1, column 5: 'with' is a keyword. To use it as a name, write `with`.");
            Warns(Ada + "ada with .age = 3\n1", "1", "line 3, column 5: This has no effect, as its value is not used.");
        }

        private void TestDefaultFields()
        {
            const string Options = "type options = {. size: (int, int), title: string = \"Append\", limit: int? = #none }\n";
            Gives(Options + "let o: options = {. size = (8, 4) }\no", "{. size = (8, 4), title = \"Append\", limit = #none }");
            Gives(Options + "let o: options = {. title = \"x\", size = (8, 4) }\n(o.title, o.limit)", "(\"x\", #none)");
            Gives(Options + "var o: options = {. size = (8, 4) }\no.title := \"y\"\no := {. size = o.size }\no.title", "\"Append\"");
            Gives(Options + "func o: options 'f' => o.title\n({. size = (1, 2) } f, {. title = \"z\", size = (1, 2) } f)", "(\"Append\", \"z\")");
            Gives(Options + "let l: [options] = [{. size = (1, 2) }, {. size = (3, 4), title = \"b\" }]\nl map @.title", "[\"Append\", \"b\"]");
            Gives(Options + "func () 'f' -> options => {. size = (0, 0) }\n(() f).title", "\"Append\"");
            Gives(Options + "func () 'g' -> options? => {. size = (0, 1) }\n() g", "#ok {. size = (0, 1), title = \"Append\", limit = #none }");
            Gives(Options + "let o: options? = #ok {. size = (8, 4) }\no | #ok @o -> o.title | #none -> \"\"", "\"Append\"");
            Gives(Options + "let o: options | int = {. size = (8, 4) }\no | @o: options -> o.title | @n: int -> \"\"", "\"Append\"");
            Gives("type t = {. a: int = 1, b: float = 2 }\nlet x: t = {. }\n(x, x = {. b = 2.0, a = 1 })", "({. a = 1, b = 2.0 }, yes)");
            Gives("type t = {. a: int = 1, b -> int => a + 1 }\nlet x: t = {. }\nx.b", "2");
            Gives("type t = {.\n  f: (int => int) = @x => x + 1\n  n: int = [1, 2] map @x => x * 2 \\ reduce 0; '+'\n}\nlet x: t = {.\n}\n(5 x.f, x.n)", "(6, 6)");
            Gives("type a = {. b: b = {. } }\ntype b = {. c: int = 4 }\nlet x: a = {. }\nlet y: a = {. b = {. c = 5 } }\n(x.b.c, y.b.c)", "(4, 5)");
            Gives("type t = {. `next`: int = 1 }\nlet x: t = {. }\nx.next", "1");
            // the type is chosen with the fields that are given
            const string Two = "type p = {. a: int = 1, b: int }\ntype q = {. b: int, c: int = 1 }\nfunc x: p 'f' => 1\nfunc x: q 'f' => 2\n";
            Gives(Two + "({. b = 1, a = 2 } f, {. b = 1, c = 2 } f)", "(1, 2)");
            Fails(Two + "{. b = 1 } f", "line 5, column 1: The record could be of several types: p or q. Store it in a variable with a type to choose.");
            // calculated each time it is needed
            Prints("type t = {. n: int = { \"calc\" print\n4 } }\nlet x: t = {. n = 1 }\n\"-\" print\nlet y: t = {. }\nlet z: t = {. }\ny.n print", "-\ncalc\ncalc\n4\n");
            // generic types
            const string Box = "type T-box = {. v: T, l: [T] = [], n: int = 3 }\n";
            Gives(Box + "let b: int-box = {. v = 1 }\nb", "{. v = 1, l = [], n = 3 }");
            Gives(Box + "any T func b: T-box 'f' => b.n\n{. v = \"s\" } f", "3");
            Gives(Box + "any T func v: T 'g' -> T-box => {. v = v }\n(5 g, \"a\" g)", "({. v = 5, l = [], n = 3 }, {. v = \"a\", l = [], n = 3 })");

            Fails(Options + "let o: options = {. titel = \"x\", size = (8, 4) }", "line 2, column 18: The variable 'o' is of type options but the value is of type "
                + "{. titel: string, size: (int, int) }. There is no field 'titel'.");
            Fails(Options + "let o: options = {. title = \"x\" }", "line 2, column 18: The variable 'o' is of type options but the value is of type {. title: string }. The field 'size' is missing.");
            Fails(Options + "let a = {. size = (8, 4) }\nlet o: options = a", "line 3, column 18: The variable 'o' is of type options but the value is of type {. size: (int, int) }. "
                + "The field 'title' is missing. A default value is only used where the record is written.");
            Fails(Options + "let o: options = {. }", "line 2, column 18: An empty record needs a type where every field has a default value. The field 'size' is missing.");
            Fails("let o = {. }", "line 1, column 9: An empty record needs a type where every field has a default value.");
            Fails("type t = {. }", "line 1, column 13: Expecting the name of a field.");
            Fails("type t = {. a: int = 1, b: int = a }", "line 1, column 34: There is no variable 'a' here. A default value cannot depend on a variable or on another field.");
            Fails("let k = 1\ntype t = {. a: int = k }", "line 2, column 22: There is no variable 'k' here. A default value cannot depend on a variable or on another field.");
            Fails("var x = 0\nfunc () 'incr' -> int { x += 1\nx }\ntype t = {. n: int = () incr }", "line 4, column 22: A default value cannot call 'incr', because it modifies 'x', which is defined outside of it.");
            Fails("type t = {. a: int = \"x\" }", "line 1, column 22: The field 'a' is of type int but the value is of type string.");
            Fails("type t = {. a: int? = 5 }", "line 1, column 23: The field 'a' is of type int? but the value is of type int. Write #ok before the value.");
            Fails("type t = {. a: int = }", "line 1, column 22: Expression expected.");
            Fails("type t = {. a: int = 1 } | int", "line 1, column 1: A record with default values needs its own name: define it alone, and then use its name.");
            Fails("let p: {. a: int = 1 } = {. a = 2 }", "line 1, column 18: A default value is written in the definition of a type, for example 'type options = {. title: string = \"Demo\" }'.");
            Fails("type p = {. a: int = 1 }\ntype q = {. a: int = 2 }\nlet p: p = {. }\nlet q: q = p", "line 4, column 12: The variable 'q' is of type q but the value is of type p. "
                + "They have the same data, but not the same default values.");
            Fails("type a = {. t: tree = #node {. } }\ntype tree = #leaf | #node a", "line 1, column 23: The default value of 't' always needs itself.");
        }

        private void TestProperties()
        {
            const string Rect = "type rect = {. width: int, height: int, area -> int => width * height }\n";
            const string R = Rect + "var r: rect = {. width = 2, height = 3 }\n";
            Gives(R + "r.area", "6");
            Gives(R + "r.width := 5\nr.area", "15");
            Gives(R + "let copy = r\nr.width := 5\ncopy.area", "6");
            Gives(R + "r", "{. width = 2, height = 3 }");
            Gives(R + "[r] string", "\"[{{. width = 2, height = 3 }}]\"");
            Gives(R + "r = {. height = 3, width = 2 }", "yes");
            Gives(R + "r = {. width = 1, height = 3 }", "no");
            Gives(R + "let d = [r -> 1]\nd[r] default 0", "1");
            Gives(R + "let t: #rect rect = #rect r\nt.area", "6");
            Gives(R + "let t: #rect rect = #rect {. width = 4, height = 3 }\nt.area", "12");
            Gives(R + "r\n  | {. width = 2, height = @h } -> h\n  | _ -> 0", "3");
            Gives(Rect + "func r: rect 'half' => r.area div 2\n{. width = 3, height = 4 } half", "6");
            Gives(Rect + "func w: int 'square' -> rect => {. width = w, height = w }\n[2, 3] map square \\ map @.area", "[4, 9]");
            Gives("type t = {. b -> int => a * 10, a: int, c -> int => b + 1, }\nlet r: t = {. a = 2 }\nr.c", "21");
            Gives("type t = {.\na: int\nb -> int => {\nlet c = a + 1\nc * c\n}\nc: int\n}\nlet r: t = {. a = 2, c = 1 }\nr.b", "9");
            Gives("type t = {. a: int, b -> [int] => [1, 2] map @x => x + a }\nlet r: t = {. a = 2 }\nr.b", "[3, 4]");
            Gives("type t = {. a: int, b -> int => a + 1, c -> [int] => [1, 2] map @x => x + b }\nlet r: t = {. a = 2 }\nr.c", "[4, 5]");
            Gives("type t = {. a: [int], b -> int => a sort '<' \\ first \\ default 0, c: int }\nlet r: t = {. a = [3, 1], c = 0 }\nr.b", "1");
            Gives("type t = {. a: int, b -> float => a > 1 ? 1 else 2 }\nlet r: t = {. a = 2 }\nr.b", "1.0");
            Gives("type t = {. a: int, b -> int | string => a > 1 ? a else \"no\" }\nlet r: t = {. a = 2 }\nr.b", "2");
            Gives("type t = {. a: int, b -> (int => int) => @x => x + a }\nlet r: t = {. a = 2 }\n3 r.b", "5");
            Gives("type t = {. a: int, b -> int? => [a] first }\nlet r: t = {. a = 2 }\nr.b", "#ok 2");
            Gives("type t = {. a: int, b -> int | err => a \\ f \\ require }\nfunc a: int 'f' -> int | err => a\nlet r: t = {. a = 2 }\nr.b", "2");
            // functions of the program, even when they are defined after
            Gives("let k = 10\ntype t = {. a: int, b -> int => a scaled }\nfunc a: int 'scaled' -> int => a * k\nlet r: t = {. a = 2 }\nr.b", "20");
            Gives("let k = 10\ntype t = {. a: int, b -> int => a scaled }\nfunc a: int 'scaled' -> int => a * k\nfunc r: t 'g' => [r] map @x => x.b + r.b\nlet r: t = {. a = 2 }\nr g", "[40]");
            // the type itself, and types defined after
            Gives("type point = {. x: int, y: int, swapped -> point => {. x = y, y = x } }\nlet p: point = {. x = 1, y = 2 }\np.swapped.swapped.swapped.x", "2");
            Gives("type a = {. x: int, b -> b => {. y = x + 1 } }\ntype b = {. y: int, a -> a => {. x = y * 2 } }\nlet a: a = {. x = 1 }\na.b.a.b.y", "5");
            Gives("type area = {. x: int }\ntype t = {. n: int, area -> area => {. x = n } }\nlet r: t = {. n = 1 }\nr.area.x", "1");
            Gives("type node = {. value: int, rest: list, sum -> int => value + (rest sumOf) }\ntype list = #end | #next node\n"
                + "func l: list 'sumOf' -> int\n  | #end -> 0\n  | #next @n -> n.sum\nlet l: list = #next {. value = 1, rest = #next {. value = 2, rest = #end } }\nl sumOf", "3");
            Fails(R + "r.area := 3", "line 3, column 8: The field 'area' cannot be modified, as it is calculated from the other ones.");
            Fails(R + "r.area += 3", "line 3, column 8: The field 'area' cannot be modified, as it is calculated from the other ones.");
            Fails(R + "r\n  | {. area = 2 } -> 1\n  | _ -> 0", "line 4, column 5: The field 'area' is calculated, so it cannot be in a pattern. Read it with '.area'.");
            Fails("type t = {. n: int, a -> int => b, b -> int => 2 }", "line 1, column 33: The field 'b' is not calculated yet. A calculation can use the fields that have a value, "
                + "and the calculated ones that are written before it.");
            Fails("type t = {. n: int, a -> int => a }", "line 1, column 33: The field 'a' is not calculated yet. A calculation can use the fields that have a value, "
                + "and the calculated ones that are written before it.");
            Fails("type t = {. n: int, a -> int => \"a\" }", "line 1, column 33: The field 'a' is of type int but the value is of type string.");
            Fails("type t = {. a: int, b -> int => { a := 2\na } }", "line 1, column 35: The field 'a' cannot be modified in the calculation of another one.");
            Fails("var n = 1\ntype t = {. a: int, b -> int => a + n }", "line 2, column 37: There is no variable 'n' here. A calculated field only depends on the other fields of the record.");
            Fails("var n = 1\nfunc a: int 'f' -> int { n := 2\na }\ntype t = {. a: int, b -> int => a f }", "line 4, column 23: A calculated field cannot call 'f', because it modifies 'n', which is defined outside of it.");
            Fails(Rect + "let r: rect = {. width = 2, height = 3, area = 6 }", "line 2, column 15: The variable 'r' is of type rect but the value is of type "
                + "{. width: int, height: int, area: int }. The field 'area' is calculated, so its value is not given.");
            Fails(Rect + "let r: rect = {. width = 2 }", "line 2, column 15: The variable 'r' is of type rect but the value is of type {. width: int }. The field 'height' is missing.");
            Fails("let r = {. a = 1, b => 2 }", "line 1, column 21: A calculated field is written in the definition of a type, for example 'type square = {. side: int, area -> int => side * side }'.");
            Fails("let r: {. a: int, b -> int => a } = {. a = 1 }", "line 1, column 21: A calculated field is written in the definition of a type, for example 'type square = {. side: int, area -> int => side * side }'.");
            Fails("type t = {. a: {. b: int, c -> int => b } }", "line 1, column 29: A calculated field is written in the definition of a type, for example 'type square = {. side: int, area -> int => side * side }'.");
            Fails("type t = {. a: int, b => a }", "line 1, column 23: The type of a calculated field is written after '->', for example 'b -> int => ...'.");
            Fails("type t = {. a: int, b -> int }", "line 1, column 30: Expecting '=>' and the calculation of 'b'.");
            Fails("type t = {. b -> int => 1 }", "line 1, column 10: There is nothing to calculate from: add a field with a value, for example 'side: int'.");
            Fails("type t = {. a: int, b -> int => a } | int", "line 1, column 1: A record with calculated fields needs its own name: define it alone, and then use its name.");
            Fails("type t = {. a: int, b -> int => a }?", "line 1, column 1: A record with calculated fields needs its own name: define it alone, and then use its name.");
            Fails("type t = {. a: int, b -> what => a }", "line 1, column 23: Unknown type 'what'.");
            Fails("type t = {. a: int, a -> int => 1 }", "line 1, column 21: There are several fields named 'a'.");
            Fails("type t = {. a: int, b -> int => c }", "line 1, column 33: There is no variable 'c' here.");

            // types having the same data
            const string Size = Rect + "type size = {. width: int, height: int, length -> float => (width ^ 2 + height ^ 2) ^ 0.5 }\n"
                + "let a = {. width = 3, height = 4 }\nlet r: rect = a\nlet s: size = a\n";
            Gives(Size + "(r.area, s.length)", "(12, 5.0)");
            Gives(Size + "func r: rect 'string' -> string => \"rect {r.width}\"\nfunc s: size 'string' -> string => \"size {s.width}\"\n(\"{r}\", \"{s}\", \"{a}\", s string)",
                "(\"rect 3\", \"size 3\", \"{{. width = 3, height = 4 }}\", \"size 3\")");
            Gives(Size + "func r: rect 'f' => 1\nfunc s: size 'f' => 2\nfunc a: {. width: int, height: int } 'f' => 3\n(r f, s f, a f)", "(1, 2, 3)");
            Gives(Size + "func r: rect 'f' => r.area\n(a f, [a] map f, [a] map 'f')", "(12, [12], [12])");
            Gives(Size + "func a: {. width: int, height: int } 'f' => a.width\n(r f, s f, [s] map f)", "(3, 3, [3])");
            Gives(Size + "let l = [a]\nlet m: [rect] = l\nm map @.area", "[12]");
            Gives(Size + "let l: [rect] = [a, r, {. width = 1, height = 1 }]\nl map @.area", "[12, 12, 1]");
            Gives(Size + "let l = [{. width = 1, height = 1 }, r]\nl map @.area", "[1, 12]");
            Gives(Size + "let x: int = (a.width = 3 ? {. width = 1, height = 1 } else r).area\nx", "1");
            Gives(Size + "let x: [int -> size] = [1 -> a]\nx map (@_, @v) => v.length", "[5.0]");
            Gives(Size + "(r = a, a = r)", "(yes, yes)");
            Gives(Size + "let b: {. width: int, height: int } = r\nlet t: size = b\nt.length", "5.0");
            // a choice recognizes the type
            const string Choice = Size + "func x: (rect | size | int) 'kind' -> string\n  | @r: rect -> \"rect {r.area}\"\n  | @s: size -> \"size {s.length}\"\n  | @n: int -> \"int\"\n";
            Gives(Choice + "(r kind, s kind, 5 kind)", "(\"rect 12\", \"size 5.0\", \"int\")");
            Gives(Choice + "let l = [a]\nlet m: [rect] = l\nlet n: [rect | size] = m\nn map @x => x kind", "[\"rect 12\"]");
            Gives(Choice + "let l = [(a, 1)]\nlet m: [(size, int)] = l\nlet n: [(rect | size, int)] = m\nn map (@x, @_) => x kind", "[\"size 5.0\"]");
            Gives(Choice + "let f: ({. width: int, height: int } => size) = @a => a\nr \\ f \\ kind", "\"size 5.0\"");
            Fails(Choice + "a kind", null);
            Fails(Size + "let x: rect | size = a", "line 6, column 22: The variable 'x' is of type (rect | size) but the value is of type "
                + "{. width: int, height: int }. It could be of several types: rect or size. Store the value in a variable with a type to choose.");
            Fails(Size + "let t: size = r", "line 6, column 15: The variable 't' is of type size but the value is of type rect. They have the same data, but not the same calculated fields.");
            Fails(Size + "a.area", "line 6, column 2: There is no field 'area' in {. width: int, height: int }. It is calculated for the type rect: declare this type, for example 'let a: rect = ...'.");
            Fails(Size + "func r: rect 'f' => 1\ns f", null);
            Fails(Size + "func r: rect 'f' => 1\nfunc s: size 'f' => 2\na f", "line 8, column 3: There are several functions 'f' for ({. width: int, height: int }): (rect) or (size). Store the value in a variable with a type to choose.");
            Fails(Size + "r = s", null);

            // generic types
            const string Pair = "type T-pair = {. a: T, b: T, swapped -> T-pair => {. a = b, b = a }, both -> [T] => [a, b] }\n";
            Gives(Pair + "let p: int-pair = {. a = 1, b = 2 }\n(p.swapped.a, p.both)", "(2, [1, 2])");
            Gives(Pair + "let p: int-pair = {. a = 1, b = 2 }\nlet q: string-pair = {. a = \"x\", b = \"y\" }\n(p.swapped.swapped.both, q.swapped.both)", "([1, 2], [\"y\", \"x\"])");
            Gives(Pair + "any T func p: T-pair 'one' => p.swapped.a\nlet p: int-pair = {. a = 1, b = 2 }\n(p one, {. a = \"x\", b = \"y\" } one)", "(2, \"y\")");
            Gives("let p: int-pair = {. a = 1, b = 2 }\nfunc p: int-pair 'f' => p.both\n" + Pair + "p f", "[1, 2]");
            Fails("type T-t = {. a: T, b -> int => a + 1 }", null);

            // reading a field
            Gives(R + "[r, r] map @.area", "[6, 6]");
            Gives(R + "[r] map @.area \\ reduce 1; '+'", "7");
            Gives("[{. a = {. b = 5 } }] map @.a.b", "[5]");
            Gives("let f: ({. a: int } => int) = @.a\n{. a = 4 } f", "4");
            Gives("any T func l: [T] 'firstOf' f: (T => int) => l[0] f\n[{. a = 7 }] firstOf @.a", "7");
            Gives("[{. a = yes }, {. a = no }] where @.a \\ count", "1");
            Fails("[{. a = 5 }] where @.a > 3", "line 1, column 24: '@.a' only reads a field. To do more, give a name to the value: '@p => p.a > ...'.");
            Fails("[{. a = 5 }] map @.a * @.a", "line 1, column 22: '@.a' only reads a field. To do more, give a name to the value: '@p => p.a * ...'.");
            Fails("[{. a = 5 }] map @.a float", "line 1, column 22: '@.a' only reads a field. To do more, give a name to the value: '@p => p.a float'. "
                + "To apply 'float' to the result, write '\\' before it.");
            Fails("[{. a = [5] }] map @.a[0]", "line 1, column 23: '@.a' only reads a field. To do more, give a name to the value: '@p => p.a [...]'.");
            Fails("let f = @.a", "line 1, column 9: The type of the value is not known here, write it: '@p: type => p.a'.");
            Fails("[{. a = 5 }] map @.b", "line 1, column 19: There is no field 'b' in {. a: int }.");
            Fails("@", null);

            // function in a field
            const string C = "let c = {. following = @x: int => x + 1, zero = () => 0, add = @a: int; @b: int => a + b }\n";
            Gives(C + "5 c.following", "6");
            Gives(C + "5 \\ c.following \\ c.following", "7");
            Gives(C + "() c.zero", "0");
            Gives(C + "5 c.add 3", "8");
            Gives(C + "[1, 2] map c.following", "[2, 3]");
            Gives(C + "var n = 5\nn \\= c.following\nn", "6");
            Gives("let c = {. in = {. even = @x: int => x mod 2 = 0 } }\n5 !c.in.even", "yes");
            Fails(C + "5 c.add", "line 2, column 3: The function 'c.add' is of type (int; int => int) but the number of parameters here is 1.");
            Fails(C + "5 c.following print", "line 2, column 15: " + Parsing.Parser.DescribeMissingPipe("c.following", "print"));
            Fails("let c = {. n = 3 }\n5 c.n", "line 2, column 3: 'c.n' is not a function, as it is of type int.");

            // field or function
            const string F = "func r: {. a: int, b: int } 'sum' => r.a + r.b\nlet r = {. a = 1, b = 2 }\n";
            Fails(F + "r.sum", "line 3, column 2: There is no field 'sum' in {. a: int, b: int }. 'sum' is a function: write 'r sum'.");
            Fails(F + "[r] map @.sum", "line 3, column 10: There is no field 'sum' in {. a: int, b: int }. 'sum' is a function: write 'sum' without '@.'.");
            Fails(F + "[{. c = r }] map @.c.sum", "line 3, column 21: There is no field 'sum' in {. a: int, b: int }. 'sum' is a function: write '@p => p.c sum'.");
            Fails("let l = [1]\nl.count", "line 2, column 2: There is no field 'count' as the value is of type [int]. 'count' is a function: write 'l count'.");
            Fails("let l = [1]\nl.map", "line 2, column 2: There is no field 'map' as the value is of type [int]. 'map' is a function: write 'l map ...'.");
            Fails(R + "r area", "line 3, column 3: There is no function 'area' for (rect). 'area' is a field: write 'r.area'.");
            Fails(R + "let l = [r]\nl map area", "line 4, column 7: 'area' is a field: write 'l map @.area' to read it.");
            Fails(R + "let l = [r]\nl map 'area'", "line 4, column 7: 'area' is a field: write 'l map @.area' to read it.");
            Fails("func f: ({. a: int } => int) 'go' => {. a = 1 } f\na go", "line 2, column 1: 'a' is a field: write '@.a' for a function that reads it.");
            Warns("func r: {. a: int, b: int } 'a' => r.b\n{. a = 1, b = 2 } a", "2", "line 1, column 1: The function 'a' has the name of a field of {. a: int, b: int }. "
                + "As 'a a' and 'a.a' can be confused, rename one of them.");
            Warns("type pair = {. a: int, b: int }\nfunc r: pair 'a' => r.b\n{. a = 1, b = 2 } a", "2", "line 2, column 1: The function 'a' has the name of a field of pair. "
                + "As 'a a' and 'a.a' can be confused, rename one of them.");
            Warns("type t = {. a: int, b -> int => a }\nfunc r: t 'b' => 2\n{. a = 1 } b", "2", "line 2, column 1: The function 'b' has the name of a field of t. "
                + "As 'a b' and 'a.b' can be confused, rename one of them.");
        }

        private void TestOwnText()
        {
            void Prints(string source, string expected)
            {
                Run(source, out var output, out var regenerated);
                Compare("output: " + source, expected, output);
                Run(regenerated, out output, out _);
                Compare("output: (regenerated) " + regenerated, expected, output);
            }

            const string Size = "func r: {. w: int, h: int } 'string' -> string => \"{r.w} x {r.h}\"\nlet r = {. w = 2, h = 3 }\n";
            Gives(Size + "r string", "\"2 x 3\"");
            Gives(Size + "\"it is {r}.\"", "\"it is 2 x 3.\"");
            Gives(Size + "[r] map 'string'", "[\"2 x 3\"]");
            Gives(Size + "\"{[r]}\"", "\"[{{. w = 2, h = 3 }}]\""); // the data, as for the strings in a list
            Gives(Size + "r details", "\"{{. w = 2, h = 3 }}\"");
            Prints(Size + "r \\ print", "2 x 3\n");
            Prints(Size + "[r] print", "[{. w = 2, h = 3 }]\n");
            Prints(Size + "[r, r] loop print", "2 x 3\n2 x 3\n");
            Prints(Size + "[r] loop 'print'", "2 x 3\n");
            Prints(Size + "let f: ({. w: int, h: int } => void) = 'print'\nr f", "2 x 3\n");
            Prints(Size + "any T func l: [T] 'showAll' { l loop print }\n[r] showAll", "2 x 3\n");
            Prints(Size + "func r: {. w: int, h: int } 'print' { \"own\" print }\nr print", "own\n");
            // the function can write the data
            Gives("\"a\" string", "\"a\"");
            Gives("any T func l: [T] 'texts' => l map @x => x string\n([\"a\"] texts, [1] texts)", "([\"a\"], [\"1\"])");
            Gives("func r: {. w: int } 'string' -> string => \"<{r}>\"\n{. w = 2 } string", "\"<{{. w = 2 }}>\"");
            // type of a choice, and variable outside of the function
            Prints("type shape = #circle float | #empty\nlet k = 2\nfunc s: shape 'string' -> string => \"{s} {k}\"\n"
                + "#circle 2.0 \\ print\nlet s: shape = #empty\n[s] loop print", "#circle 2.0 2\n#empty 2\n");
            Prints("any T func l: [T] 'string' -> string => \"{l count} elements\"\n[1, 2] print", "[1, 2]\n"); // like '[1, 2] string'
            // without its type, it is not known yet when it is used before
            Fails("func () 'f' { {. w = 2 } print }\nfunc r: {. w: int } 'string' => \"a\"", null);

            // details
            const string Calculated = "type c = {. e: int, d -> int => 5 }\ntype t = {. a: int, b -> int => a * 2, c -> c => {. e = 0 } }\nlet r: t = {. a = 1 }\n";
            Gives(Calculated + "r details", "\"{{. a = 1, b => 2, c => {{. e = 0, d => 5 }} }}\"");
            Gives(Calculated + "[r] map details", "[\"{{. a = 1, b => 2, c => {{. e = 0, d => 5 }} }}\"]");
            Gives(Calculated + "let x = {. a = 1 }\nlet l = [(x, 1)]\nlet m: [(t, int)] = l\n(l details, m details)", 
                "(\"[({{. a = 1 }}, 1)]\", \"[({{. a = 1, b => 2, c => {{. e = 0, d => 5 }} }}, 1)]\")");
            Gives(Calculated + "let x: t | int = r\nlet y: t? = #ok r\n(x details, y details)", 
                "(\"{{. a = 1, b => 2, c => {{. e = 0, d => 5 }} }}\", \"#ok {{. a = 1, b => 2, c => {{. e = 0, d => 5 }} }}\")");
            Gives("let k = 3\nfunc n: int 'f' -> int => n * k\ntype t = {. a: int, b -> int => a f }\nfunc r: t 'g' -> string { let h = @x: t => x details\nr h }\n{. a = 2 } g", "\"{{. a = 2, b => 6 }}\"");
            Gives("let k = 3\nfunc n: int 'f' -> int => n * k\ntype t = {. a: int, b -> int => a f }\nlet r: t = {. a = 2 }\n[r] map 'details'", "[\"{{. a = 2, b => 6 }}\"]");
            Gives("[#a 1, #a (-2)] details", "\"[#a 1, #a (-2)]\"");
            Gives("(@x: int => x, \"a\") details", "\"((int => int), \"\"a\"\")\"");
            Gives("\"a\" details", "\"\"\"a\"\"\"");
            Gives("[1, 2] map details", "[\"1\", \"2\"]");
            Gives("type t = {. a: int, following -> t => {. a = a + 1 } }\nlet r: t = {. a = 1 }\nr details", 
                "\"{{. a = 1, following => {{. a = 2, following => {{. a = 3, following => {{. a = 4, following => ... }} }} }} }}\"");
            Prints("type t = {. a: int, b -> int => a * 2 }\nlet r: t = {. a = 1 }\nr \\ inspect \\ print", "{. a = 1, b => 2 }\n{. a = 1 }\n");
            Prints("[1, 2] \\ inspect \\ map @x => x * 2 \\ print", "[1, 2]\n[2, 4]\n");
            Prints("[1, 2] loop inspect", "1\n2\n");
            Prints("(@x: int => x) inspect", "(int => int)\n");
            Prints("var l = [1]\nvar m = l inspect\nl[0] := 5\nm print", "[1]\n[1]\n");
            Fails("func a: int 'details' => 1", "line 1, column 1: 'details' shows what a value really contains, so it cannot be defined again. "
                + "To choose the text of a value, define 'string'.");
            Fails("let f = @x: int => x\nf print", "line 2, column 3: A function has no text. To show its result, call it first. To show its type, use 'inspect'.");
        }

        private void TestMatch()
        {
            const string opt = "type opt = #some int | #none\n";
            const string describe = "func n: int 'f' -> string\n | 0, 1 -> \"small\"\n | < 0 -> \"negative\"\n | _ -> \"big\"\n";
            Gives(describe + "0 f ++ 1 f ++ -3 f ++ 7 f", "\"smallsmallnegativebig\"");
            Gives("5\n| 1 -> \"a\"\n| _ -> \"b\"", "\"b\"");
            Gives("5 | 1 -> \"a\" | _ -> \"b\"", "\"b\"");
            Gives("\"x\" ++ \"y\" | \"xy\" -> 1 | _ -> 2", "1");
            Gives("2.5 | >= 2.5 -> 1 | _ -> 2", "1");
            Gives("-1 | -1 -> 1 | _ -> 2", "1");
            Gives("1 < 2 | yes -> 1 | no -> 2", "1");
            Gives("var a = 5\n5 | != a -> 1 | a -> 2 | _ -> 3", "2");
            Gives("var a = 3 | @x -> x + 1\na", "4");
            Gives("var r = 0\n3 | 3 -> r := 1 | _ -> r := 2\nr", "1");
            Gives("3 | @x -> {\n var y = x\n y * 2\n}", "6");
            // a condition inside a case, including on several lines
            Gives("var x = 0\n0\n| 0 -> x > 1 ? \"a\"\nelse \"b\"\n| _ -> \"c\"", "\"b\"");
            Gives("var x = 0\n5\n| 0 -> x > 1 ? \"a\" else \"b\"\n| _ -> \"c\"", "\"c\"");
            // matches inside matches need brackets
            Gives("1\n| 1 -> (2\n  | 1 -> \"a\"\n  | _ -> \"b\")\n| _ -> \"c\"", "\"b\"");
            Gives("1\n| 1 -> {\n  2\n  | 1 -> \"a\"\n  | _ -> \"b\"\n}\n| _ -> \"c\"", "\"b\"");
            Gives("\"{1 | 1 -> \"a\" | _ -> \"b\"}\"", "\"a\"");
            // nested patterns
            const string pair = opt + "type pair = #pair (opt, opt)\nfunc p: pair 'f' -> int\n"
                + " | #pair (#some @a, #some @b) -> a * 10 + b\n | #pair (#some 7, #none) -> 700\n"
                + " | #pair (#some @a, _) -> a\n | #pair (#none, #some > 5) -> 6\n | #pair (#none, _) -> 0\n";
            Gives(pair + "#pair (#some 1, #some 2) \\ f", "12");
            Gives(pair + "#pair (#some 7, #none) \\ f", "700");
            Gives(pair + "#pair (#some 8, #none) \\ f", "8");
            Gives(pair + "#pair (#none, #some 9) \\ f", "6");
            Gives(pair + "#pair (#none, #some 5) \\ f", "0");
            // control flow and captures in nested functions
            Gives(opt + "func o: opt 'f' {\n o\n | #none -> return -1\n | #some @n -> {\n  func () 'g' => n + 1\n  () g * 2\n }\n}\n#some 4 \\ f", "10");
            Gives(opt + "var i = 0\nyes loop {\n i += 1\n i | 3 -> break | _ -> next\n}\ni", "3");
            // the subject is evaluated only once
            Prints("func n: int 'say' {\n n print\n n\n}\n5 say | 1 -> \"a\" print | 5 -> \"b\" print | _ -> \"c\" print", "5\nb\n");
            // tail calls and long lists
            const string list = "type list = #nil | #cons (int, list)\n"
                + "func n: int 'build' l: list -> list\n | 0 -> l\n | _ -> (n - 1) build #cons (n, l)\n"
                + "func l: list 'sum' acc: int -> int\n | #nil -> acc\n | #cons (@h, @t) -> t sum (acc + h)\n";
            Gives(list + "(3 build #nil) sum 0", "6");
            Gives(list + "3 build #nil", "#cons (1, #cons (2, #cons (3, #nil)))");
            Gives(list + "(200000 build #nil) sum 0", "20000100000");
            Gives(list + "200000 build #nil = 200000 build #nil", "yes");
            Gives(list + "(200000 build #nil) string != \"\"", "yes");
        }

        private void TestTagErrors()
        {
            const string shape = "type shape = #circle float | #rectangle (float, float) | #empty\n";
            Fails("var x: foo = #a", "line 1, column 1: Unknown type 'foo'.");
            Fails(shape + "var s: shape = #circle", "line 2, column 16: The variable 's' is of type shape but the value is of type #circle. It accepts #circle with a value of type float.");
            Gives(shape + "var s: shape = #circle 1\ns", "#circle 1.0");
            Fails(shape + "var s: shape", "line 2, column 1: The variable 's' needs an initial value, as there is no default value for shape.");
            Fails(shape + "() f\nvar s: shape = #empty\nfunc () 'f' -> shape => s", null);
            Fails(shape + "func () 'g' {\n func () 'f' -> shape => s\n () f\n}\nvar s: shape = #empty\n", null);
            Fails(shape + "func () 'g' -> shape {\n var r = () h\n var s: shape = #empty\n func () 'h' -> shape => s\n r\n}\n() g", null);
            Fails("type a = #x\ntype a = #y", "line 2, column 1: The type 'a' is already defined.");
            Fails("type int = #x", "line 1, column 1: The type 'int' is already defined.");
            Fails("type a = #x | #x", "line 1, column 1: The tag #x is several times in 'a'.");
            Fails("type a = #x foo", "line 1, column 1: Unknown type 'foo'.");
            Fails("func () 'f' {\n type a = #x\n}", "line 2, column 2: A type must be defined outside of blocks.");
            Fails("var _ = 1", null);
            // cases that are missing or useless
            Fails(shape + "func s: shape 'f'\n | #circle _ -> 1\n | #empty -> 2", "line 2, column 1: The value #rectangle _ is not handled.");
            Fails(shape + "func s: shape 'f'\n | #circle 0.0 -> 1\n | #rectangle _ -> 3\n | #empty -> 2", "line 2, column 1: The value #circle _ is not handled.");
            Fails("5 | 1 -> 2", "line 1, column 1: Some values are not handled, add a case '| _ -> ...'.");
            Fails("yes | yes -> 2", "line 1, column 1: The value no is not handled.");
            Fails("type o = #s bool | #n\ntype p = #p (o, o)\nvar x: p = #p (#n, #n)\nx | #p (#n, _) -> 1 | #p (_, #n) -> 2 | #p (#s yes, _) -> 3", 
                "line 4, column 1: The value #p (#s no, #s _) is not handled.");
            Fails("5 | _ -> 1 | 2 -> 3", "line 1, column 14: This case is never reached, previous ones already handle it.");
            Fails(shape + "func s: shape 'f'\n | #empty -> 1\n | #empty -> 2\n | _ -> 3", "line 4, column 4: This case is never reached, previous ones already handle it.");
            Fails(shape + "func s: shape 'f'\n | #empty, #circle @r -> 1\n | _ -> 3", "line 3, column 12: There cannot be a capture when there are several patterns.");
            Fails(shape + "func s: shape 'f'\n | #rectangle (@a, @a) -> 1\n | _ -> 3", "line 3, column 20: There are several captures named '@a'.");
            Fails(shape + "func s: shape 'f'\n | #square -> 1", "line 3, column 4: There is no tag #square in the type shape.");
            Fails(shape + "func s: shape 'f'\n | #circle -> 1", "line 3, column 4: The tag #circle contains a value of type float, write for example '#circle _'.");
            Fails("5 | \"a\" -> 1 | _ -> 2", null);
            Gives("5 | 1 -> 1 | _ -> 2.5", "2.5");
            Fails("5 | -> 1", "line 1, column 5: Pattern expected.");
        }

        private void TestLogic()
        {
            foreach (var (a, b, and, or, xor) in new[] { ("no", "no", "no", "no", "no"), ("no", "yes", "no", "yes", "yes"),
                ("yes", "no", "no", "yes", "yes"), ("yes", "yes", "yes", "yes", "no") })
            {
                Gives($"{a} & {b}", and);
                Gives($"{a} or {b}", or);
                Gives($"{a} xor {b}", xor);
            }
            Gives("!yes", "no");
            Gives("!!yes", "yes");
            Gives("not yes", "no");
            Gives("not not yes", "yes");
            // priorities
            Gives("yes or yes & no", "yes");
            Gives("(yes or yes) & no", "no");
            Gives("1 < 2 & 2 < 3", "yes");
            Gives("!no & no", "no");
            Gives("not no & no", "yes");
            Gives("!(1 = 2)", "yes");
            Gives("not 1 = 2", "yes");
            Gives("not yes ? 1 else 2", "2");
            Gives("yes &\nno", "no");
            Gives("func a: bool 'neg' => !a\nyes & no neg", "yes");
            Gives("func a: bool 'and' b: bool => a & b\nyes and !no", "yes");
            // negated functions
            const string even = "func n: int 'even' => n mod 2 = 0\n";
            Gives(even + "5 !even", "yes");
            Gives(even + "4 !even & yes", "no");
            Gives(even + "!(5 !even)", "no");
            Gives(even + "2 + 3 \\ !even", "yes");
            Gives("func a: int 'divides' b: int => b mod a = 0\n3 !divides 10 & 5 divides 10", "yes");
            Gives("func a: int 'f' b: bool => a > 1 & b\n2 f !no", "yes");
            Gives("func a: int 'f' b: bool => a > 1 & b\n2 !f !no", "no");
            Gives("func a: bool 'g' b: bool => a & b\n" + even + "yes g (5 !even)", "yes");
            Gives("func 'done' => no\n() !done", "yes");
            Fails("func n: int 'inc' => n + 1\n5 !inc", "line 2, column 4: There is no function '!' for (int). It exists for (bool).");
            // the right operand is evaluated only if needed
            Gives("var d = 0\nd != 0 & 10 / d > 1", "no");
            Gives("var d = 0\nd = 0 or 10 / d > 1", "yes");
            Prints("func n: int 'say' {\n n print\n n > 0\n}\n0 say & 1 say\n2 say or 3 say\n4 say & 5 say", "0\n2\n4\n5\n");
            Gives("var a = yes\na &= no\na", "no");
            // comparisons
            Gives("yes = yes", "yes");
            Gives("yes != yes", "no");
            Gives("\"a\" = \"a\" & \"a\" != \"b\"", "yes");
            Gives("var a = \"x\"\na ++ \"y\" = \"xy\"", "yes");
            Gives("\"a\" < \"b\" & \"b\" > \"a\" & \"a\" <= \"a\" & \"ab\" >= \"a\"", "yes");
            Gives("\"Z\" < \"a\"", "yes");

            Fails("yes & not no", "line 1, column 7: 'not' applies to everything after it: use '!' or put brackets around it.");
            Fails("yes &", "line 1, column 6: Right operand expected.");
            Fails("1 & yes", "line 1, column 1: The operand of '&' is of type bool but the value is of type int.");
            Fails("yes or 1", "line 1, column 8: The operand of 'or' is of type bool but the value is of type int.");
            Fails("!1", "line 1, column 1: There is no function '!' for (int). It exists for (bool).");
            Fails("1 < 2 < 3", null);
            Fails("var a = 1\na &= yes", "line 2, column 1: The operand of '&' is of type bool but the value is of type int.");
        }

        private void TestStrings()
        {
            Gives("\"a\" ++ \"b\" ++ \"c\"", "\"abc\"");
            Gives("\"a\" ++ (1 + 2) string", "\"a3\"");
            Gives("1.0 string ++ yes string", "\"1.0yes\"");
            Gives("var s = \"a\"\ns ++= \"b\"\ns ++= s\ns", "\"abab\"");
            Gives("var s: string\ns ++ \"b\"", "\"b\"");
            Gives("var n = 5\n\"n = {n}\"", "\"n = 5\"");
            Gives("\"{1}{2.0} {no}{\"x\"}\"", "\"12.0 nox\"");
            Gives("\"{ 1 + 2 * 3 }, {1 < 2 ? \"a\" else \"b\"}\"", "\"7, a\"");
            Gives("\"{{{1}}} \"\"{2}\"\"\"", "\"{{1}} \"\"2\"\"\"");
            // strings and blocks inside values
            Gives("\"a{\"b{\"c\" ++ \"}}\"}\"}d\"", "\"abc}}d\"");
            Gives("\"{yes ? { 1 } else { 2 }}\"", "\"1\"");
            Gives("func a: int 'f' b: string => \"{a}{b}\"\n\"<{1 f \"x\"}>\"", "\"<1x>\"");
            Gives("func a: int 'f' {\n \"x{a > 5 ? return \"big\" else a}\"\n}\n6 f ++ 1 f", "\"bigx1\"");
            Prints("var n = 2\n\"{n} * 2 = {n * 2}\" print", "2 * 2 = 4\n");
        }

        /// <summary>
        /// Texts between "&lt;&lt;" and ">>"
        /// </summary>
        private void TestRawTexts()
        {
            Gives("<<abc>>", "\"abc\"");
            Gives("<< <html> ... </html> >>", "\"<html> ... </html>\"");
            Gives("<<\t a  b \t>>", "\"a  b\"");
            Gives("<<>> isEmpty & << >> isEmpty", "yes");
            Gives("<<a>> ++ <<b>>", "\"ab\"");
            // nothing has a meaning inside
            Gives("<<{\"name\": \"Ada\"}>>", "\"{{\"\"name\"\": \"\"Ada\"\"}}\"");
            Gives("<<{{x}} \"\" } // /* \\ ' ` << < > «»>>", "\"{{{{x}}}} \"\"\"\" }} // /* \\ ' ` << < > «»\"");
            // the last signs are the end
            Gives("<<<b>a</b>>>", "\"<b>a</b>\"");
            Gives("<<<<a>>>>", "\"<<a>>\"");
            Gives("<<a>> count + <<<b>>> count", "4");
            // several lines
            foreach (var ending in new[] { "\n", "\r\n", "\r" })
            {
                Gives("let a = <<\n  <p>\n    x\n\n  </p>\n>>\na = \"<p>{#10}  x{#10}{#10}</p>\"".Replace("\n", ending), "yes");
                Gives("let a = <<1\n   2\n  3>>\na = \"1{#10} 2{#10}3\"".Replace("\n", ending), "yes");
            }
            Gives("<<\n\ta\n  b\n>> = \"a{#10}  b\"", "yes");
            Gives("<<\n\t a\n\t  b\n>> = \"a{#10} b\"", "yes");
            Fails("<<\na\n>>\n1 2", "line 4, column 3: Unexpected token '2'");
            // where a string is accepted
            Gives("\"a {<<}\">> ++ \"b\"} c\"", "\"a }}\"\"b c\"");
            Gives("<<a>> | <<b>> -> 1 | <<a>> -> 2 | _ -> 3", "2");
            Gives("let c: codepoint = <<{>>\nc", "\"{{\"");
            Gives("let n: [int] = <<[1, 2]>> parseJson \\ recover []\nn", "[1, 2]");
            Gives("1 < 2 & 3 > 2 & 2 <= 2 & 2 >= 2", "yes");

            Fails("1\n<<abc>", "line 2, column 1: This text is not closed: '>>' is missing.");
            Fails("\"{<<a}\"", "line 1, column 3: This text is not closed: '>>' is missing.");
            Fails("1 >> 2", "line 1, column 3: '>>' is the end of a text that begins with '<<'.");
            Fails("«a»", "line 1, column 1: Write a text between '<<' and '>>', or between '\"'.");
        }

        /// <summary>
        /// Forms, and HTML with values inside
        /// </summary>
        private void TestHtml()
        {
            Compare("form", "200 text/plain [\"a\" -> \"1 \u00e9+\", \"b\" -> \"\", \"c\" -> \"x\r\ny\"]\n200 text/plain []\n200 text/plain []\nstarted\n",
                Serve("(@r => (r | #post @sent -> #text \"{sent.form}\" | _ -> #text \"[]\")) serve PORT \\ require", "FORM / a=1+%C3%A9%2B&b=&c=x%0D%0Ay", "POST / a=1", "GET /?a=1"));
            Gives("func r: request 'answer' -> response => r | #post {. form = @form } -> #text (form[\"a\"] default \"?\") | _ -> #notFound\n"
                + "(#post {. path = [] } \\ answer, #post {. path = [], form = [\"a\" -> \"b\"] } \\ answer)", "(#text \"?\", #text \"b\")");

            Gives("<< <p>{a}</p> >> fillHtml [\"a\" -> \"b\"]", "#html \"<p>b</p>\"");
            Gives("<<{a}>> fillHtml [\"a\" -> << <b title=\"x\">&'</b> >>]", "#html \"&lt;b title=&quot;x&quot;&gt;&amp;&#39;&lt;/b&gt;\"");
            Gives("<<{a}{b}{a}>> fillHtml [\"a\" -> \"<\", \"b\" -> #html \"<b>\"]", "#html \"&lt;<b>&lt;\"");
            Gives("<<{a}>> fillHtml [\"a\" -> [#html \"<p>\", #html \"</p>\"]]", "#html \"<p></p>\"");
            Gives("<< <ul>{items}</ul> >> fillHtml [\"items\" -> ([\"<\", \"b\"] map @x => << <li>{x}</li> >> fillHtml [\"x\" -> x])]", 
                "#html \"<ul><li>&lt;</li><li>b</li></ul>\"");
            // what is inserted is not read again
            Gives("<<{a}{b}>> fillHtml [\"a\" -> \"{{b}}\", \"b\" -> #html \"{{a}}\"]", "#html \"{{b}}{{a}}\"");
            // only a name in braces is replaced
            Gives("<<a { color: red } {} { a } {1} {\u00e9t\u00e9_1}>> fillHtml [\"\u00e9t\u00e9_1\" -> \"b\"]", "#html \"a {{ color: red }} {{}} {{ a }} {{1}} b\"");
            Gives("\"a\" fillHtml []", "#html \"a\"");
            Gives("func n: int 'page' -> response => n > 0 ? <<{n}>> fillHtml [\"n\" -> n string] else #notFound\n(1 page, 0 page)", "(#html \"1\", #notFound)");
            Gives("let f = 'fillHtml'\nf = 'fillHtml'", "yes");
            Gives("<<{a} {b}>> fillHtml [\"a\" -> \"1\"] \\ catch | #err @m -> m | _ -> \"\"", 
                "\"There is no value for {{b}} in the HTML. Write for example: [\"\"b\"\" -> \"\"...\"\"]\"");
            Fails("<<{a}>> fillHtml [\"a\" -> [\"b\"]]", null);
            Gives("<<{a} {b}>> fillHtml [\"a\" -> 1, \"b\" -> \"<\"]", "#html \"1 &lt;\"");
            Gives("<<{a}>> fillHtml [\"a\" -> 1, \"b\" -> 2] \\ catch | #err @m -> m | _ -> \"\"", "\"The value 'b' is not used, as there is no {{b}} in the HTML.\"");
            Gives("\"<a b=''>\" escapeHtml", "#html \"&lt;a b=&#39;&#39;&gt;\"");
            Gives("[\"<\", \"b\"] map escapeHtml", "[#html \"&lt;\", #html \"b\"]");
        }

        /// <summary>
        /// Record given to fillHtml, whose names are checked before running
        /// </summary>
        private void TestHtmlRecords()
        {
            Gives("<< <p>{a} {b} {c}</p> >> fillHtml {. a = \"<b>\", b = 2, c = #html \"<i>\" }", "#html \"<p>&lt;b&gt; 2 <i></p>\"");
            Gives("func s: string 'line' -> #html string => << <li>{s}</li> >> fillHtml {. s = s }\n<<{l}>> fillHtml {. l = [\"a\", \"<\"] map line }", "#html \"<li>a</li><li>&lt;</li>\"");
            Gives("any T func h: string 'page' x: T -> #html string => h fillHtml x\n<<{a}>> page {. a = \"&\" }", "#html \"&amp;\"");
            Gives("let f: (string; {. a: int } => #html string) = 'fillHtml'\n<<{a}>> f {. a = 3 }", "#html \"3\"");
            Gives("let d: [string -> string] = [\"a\" -> \"b\"]\n<<{a}>> fillHtml d", "#html \"b\"");
            Fails("let page = <<{a}{b}>>\npage fillHtml {. a = 1 }", "line 2, column 6: There is no value for {b} in the HTML. Write for example: {. b = \"...\" }");
            Fails("let page = <<{a}>>\npage fillHtml {. a = 1, b = 2 }", "line 2, column 6: The value 'b' is not used, as there is no {b} in the HTML.");
            Fails("let what = \"<\"\n\"<p>{what}</p>\" fillHtml {. what = what }", "line 2, column 17: Between quotes, {what} is replaced before 'fillHtml', without protection. Write the HTML between '<<' and '>>'.");
            // what is inserted in the text can contain names
            Gives("let body = <<{x}>>\n\"<p>{body}</p>\" fillHtml {. x = 1 }", "#html \"<p>1</p>\"");
            // this text is only known when running
            Gives("var h = <<{a}>>\nh ++= <<{b}>>\nh fillHtml {. a = 1, b = 2 }", "#html \"12\"");
            Gives("var h = <<{a}>>\nh fillHtml {. a = 1, b = 2 } \\ catch | #err @m -> m | _ -> \"\"", "\"The value 'b' is not used, as there is no {{b}} in the HTML.\"");
            Fails("<<{a}>> fillHtml {. a = [\"x\"] }", "line 1, column 9: The field 'a' is of type [string], which is not possible in HTML.");
            Fails("<<{a}>> fillHtml 5", "line 1, column 9: 'fillHtml' needs a record or a dictionary of type [string -> htmlValue], but the value is of type int.");
            Fails("type p = {. a: int, b -> int => a * 2 }\nlet x: p = {. a = 1 }\n<<{a}{b}>> fillHtml x", "line 3, column 12: There is no value for {b} in the HTML. Write for example: {. b = \"...\" }");
        }

        private void TestServeFiles()
        {
            Gives("[\"cat.png\", \"a.b.JPEG\", \"png\", \"x.\", \"s.xyz\", \"\"] map contentType", 
                "[\"image/png\", \"image/jpeg\", \"application/octet-stream\", \"application/octet-stream\", \"application/octet-stream\", \"application/octet-stream\"]");
            Gives("(\"a.html\" contentType, \"a.JS\" contentType)", "(\"text/html; charset=utf-8\", \"text/javascript; charset=utf-8\")");

            var folder = Directory.CreateTempSubdirectory("append").FullName.Replace('\\', '/');
            try
            {
                Directory.CreateDirectory($"{folder}/site/sub");
                Directory.CreateDirectory($"{folder}/site2");
                File.WriteAllText($"{folder}/site/index.html", "A");
                File.WriteAllText($"{folder}/site/sub/index.html", "B");
                File.WriteAllText($"{folder}/site/sub/c.CSS", "C");
                File.WriteAllText($"{folder}/site/.env", "D");
                File.WriteAllText($"{folder}/secret.txt", "E");
                File.WriteAllText($"{folder}/site2/f.txt", "F");

                void Answers(string path, string expected) => Gives($"{path} serveFileFrom \"{folder}/site\"", expected);
                Answers("[]", "#content (\"text/html; charset=utf-8\", \"41\" bytes)");
                Answers("[\"sub\"]", "#content (\"text/html; charset=utf-8\", \"42\" bytes)");
                Answers("[\"sub\", \"c.CSS\"]", "#content (\"text/css; charset=utf-8\", \"43\" bytes)");
                foreach (var path in new[] { "[\".env\"]", "[\"none.txt\"]", "[\"sub\", \"none\"]", "[\"index.html\", \"index.html\"]", "[\"..\", \"secret.txt\"]", 
                    "[\"../secret.txt\"]", "[\"sub\", \"..\", \"..\", \"secret.txt\"]", "[\"..\\secret.txt\"]", $"[\"{folder}/secret.txt\"]", "[\"sub/c.CSS\"]", 
                    "[\"index.html.\"]", "[\"index.html \"]", "[\"index.html::$DATA\"]", "[\"INDEX~1.HTM\"]", "[\"\"]", "[\".\"]", "[\"..\", \"site2\", \"f.txt\"]" })
                    Answers(path, "#notFound");
                Gives($"let p = [\"sub\", \"new.txt\"] pathInside \"{folder}/site\" \\ require\np split \"new\" \\ count", "2");
                Gives($"[\"..\"] pathInside \"{folder}/site\"", "#none");
                Fails($"[\"a\"] pathInside \"{folder}/none\"", $"line 1, column 7: There is no folder '{folder}/none'.");

                // a link is followed if it stays in the folder. On Windows, making one needs a permission.
                if (!OperatingSystem.IsWindows())
                {
                    Directory.CreateSymbolicLink($"{folder}/site/out", $"{folder}/site2");
                    Directory.CreateSymbolicLink($"{folder}/site/inner", "sub");
                    File.CreateSymbolicLink($"{folder}/site/s.txt", "../secret.txt");
                    Directory.CreateSymbolicLink($"{folder}/site/round", "round");
                    Directory.CreateSymbolicLink($"{folder}/other", "site");
                    Answers("[\"out\", \"f.txt\"]", "#notFound");
                    Answers("[\"s.txt\"]", "#notFound");
                    Answers("[\"round\"]", "#notFound");
                    Answers("[\"inner\", \"c.CSS\"]", "#content (\"text/css; charset=utf-8\", \"43\" bytes)");
                    Gives($"[\"sub\", \"c.CSS\"] serveFileFrom \"{folder}/other\"", "#content (\"text/css; charset=utf-8\", \"43\" bytes)");
                }

                Compare("files", "200 text/html A\n200 text/css C\n404 text/plain Not found.\n404 text/plain Not found.\nstarted\n",
                    Serve($"func r: request 'answer' -> response => r | #get {{. path = @path }} -> path serveFileFrom \"{folder}/site\" | _ -> #notFound\n'answer' serve PORT \\ require", 
                        "GET /", "GET /sub/c.CSS", "GET /.env", "POST /"));
            }
            finally
            {
                Directory.Delete(folder, recursive: true); // created above
            }
        }

        private void TestRecordToDictionary()
        {
            // a type having both does not change how they are compared
            Gives("type mix = int | float | decimal | string\nlet n = 3\nlet x = 3.0\nvar m: mix = 3\n(n = x, n != x, x = 3, 1.2 decimal = 1.2, m = 3, 3 = m, m = x)", "(yes, no, yes, yes, yes, yes, no)");
            Gives("{. a = 1, b = 2 } dictionary", "[\"a\" -> 1, \"b\" -> 2]");
            Gives("let d = {. name = \"Ada\", age = 36 } dictionary\n(d[\"age\"], d[\"name\"], d[\"x\"], d count)", "(#ok 36, #ok \"Ada\", #none, 2)");
            Gives("let d: [string -> int | string | bool] = {. a = 1 } dictionary\nd", "[\"a\" -> 1]");
            Gives("[{. a = 1 }, {. a = 3 }] map dictionary", "[[\"a\" -> 1], [\"a\" -> 3]]");
            Gives("{. a = #none, b = 3 } dictionary", "[\"a\" -> #none, \"b\" -> 3]");
            Gives("var r = {. xs = [1, 2] }\nlet d = r dictionary\nr.xs[0] := 9\n(d, r)", "([\"xs\" -> [1, 2]], {. xs = [9, 2] })");
            Gives("type p = {. a: int = 1, b -> int => a * 2 }\nlet x: p = {. }\nx dictionary", "[\"a\" -> 1]");
            Fails("let d: [string -> int] = {. a = 1, b = \"x\" } dictionary", "line 1, column 46: The field 'b' is of type string, which is not possible in a dictionary of type [string -> int].");
            Fails("5 dictionary", "line 1, column 3: 'dictionary' applies to a record but the value is of type int.");
        }

        private void TestLines()
        {
            Gives("\"a{#10}b\" lines", "[\"a\", \"b\"]");
            Gives("\"a{#13}{#10}b{#13}c\" lines", "[\"a\", \"b\", \"c\"]");
            Gives("\"{#13}{#10}one{#13}two{#10}{#10}three{#13}{#10}{#13}\" lines", "[\"\", \"one\", \"two\", \"\", \"three\", \"\"]");
            // a final separator ends the last line
            Gives("\"a{#10}\" lines", "[\"a\"]");
            Gives("\"a{#13}{#10}{#13}{#10}\" lines", "[\"a\", \"\"]");
            Gives("\"{#10}\" lines", "[\"\"]");
            Gives("\"\" lines", "[]");
            Gives("\"abc\" lines", "[\"abc\"]");
            Gives("<<\n  a\n    b\n>> lines", "[\"a\", \"  b\"]");
            Gives("[\"x{#10}y\", \"z\"] map lines", "[[\"x\", \"y\"], [\"z\"]]");
            Gives("let lines = \"a{#10}b\" lines\nlines count", "2");
        }

        private void TestBytes()
        {
            Gives("\"89 50 4e 47\" bytes", "\"89 50 4E 47\" bytes");
            Gives("<<\n  89 50\n  4E 47 >> bytes \\ string", "\"89 50 4E 47\"");
            Gives("\"\" bytes", "\"\" bytes");
            Gives("\"89 50\" bytes \\ string \\ bytes", "\"89 50\" bytes");
            Gives("[0, 65, 255] bytes", "\"00 41 FF\" bytes");
            Gives("[] bytes", "\"\" bytes");
            Gives("\"00 41 FF\" bytes \\ list", "[0, 65, 255]");
            Gives("\"{\"0A\" bytes}!\"", "\"0A!\"");
            Gives("[\"0A 0B\" bytes, \"\" bytes]", "[\"0A 0B\" bytes, \"\" bytes]");
            Gives("#ok (\"0A\" bytes)", "#ok (\"0A\" bytes)");
            Gives("\"0A 0B\" bytes \\ details", "\"\"\"0A 0B\"\" bytes\"");
            Gives("var data: bytes\ndata ++= \"01\" bytes\ndata", "\"01\" bytes");
            Prints("\"0A 0B\" bytes \\ print", "0A 0B\n");
            // a word is not understood as bytes
            const string Explanation = "Write two hexadecimal digits for each one, with spaces between them, like ";
            const string Encoding = " For the bytes of a text, use 'encode #utf8'.";
            Fails("\"cafe\" bytes", $"line 1, column 1: 'cafe' is not a byte. {Explanation}\"CA FE\" bytes.{Encoding}");
            Fails("let f = 1\n<< 01 2 >> bytes", $"line 2, column 1: '2' is not a byte. {Explanation}\"0A FF\" bytes.{Encoding}");
            Fails("func () 'f' => \"hello\" bytes\n1", $"line 1, column 16: 'hello' is not a byte. {Explanation}\"0A FF\" bytes.{Encoding}");
            Fails("let s = \"0x41\"\ns bytes", $"line 2, column 3: '0x41' is not a byte. {Explanation}\"0A FF\" bytes.{Encoding}");
            Fails("[1, 256] bytes", "line 1, column 10: A byte is between 0 and 255 but there is 256.");
            Fails("[-1] bytes", "line 1, column 6: A byte is between 0 and 255 but there is -1.");

            const string Data = "let data = \"00 01 02 03 FF\" bytes\n";
            Gives(Data + "data count", "5");
            Gives(Data + "data[4]", "255");
            Gives(Data + "data[#end 1]", "3");
            Gives(Data + "data[1..<3]", "\"01 02\" bytes");
            Gives(Data + "data[1..=3]", "\"01 02 03\" bytes");
            Gives(Data + "data[#end 1 ..= #end 0]", "\"03 FF\" bytes");
            Gives(Data + "data[1..=3][1..<3][0]", "2");
            Gives(Data + "data slice (1..<1)", "\"\" bytes");
            Gives(Data + "(data at 4, data at 5, data at (-1))", "(#ok 255, #none, #none)");
            Gives(Data + "(data at #end 0, data at #end 5)", "(#ok 255, #none)");
            Gives(Data + "(data first, data last, \"\" bytes \\ first)", "(#ok 0, #ok 255, #none)");
            Gives(Data + "(data take 2, data skip 3)", "(\"00 01\" bytes, \"03 FF\" bytes)");
            Gives(Data + "(data takeLast 2, data skipLast 3)", "(\"03 FF\" bytes, \"00 01\" bytes)");
            Gives(Data + "(data take 9, data skip 9, data take (-1))", "(\"00 01 02 03 FF\" bytes, \"\" bytes, \"\" bytes)");
            Gives(Data + "(data isEmpty, data take 0 \\ isEmpty)", "(no, yes)");
            Gives(Data + "data[3..=4] ++ data[0..=1]", "\"03 FF 00 01\" bytes");
            Gives(Data + "data[1..=2] = \"01 02\" bytes", "yes");
            Gives(Data + "data[1..=2] != \"01 02\" bytes", "no");
            Gives(Data + "[data[1..=2], data] has (\"01 02\" bytes)", "yes");
            Gives(Data + "[data[1..=2] -> \"a\"][\"01 02\" bytes]", "#ok \"a\"");
            Gives(Data + "data list \\ where @x => x > 1 \\ bytes", "\"02 03 FF\" bytes");
            Gives(Data + "data flow \\ map @b => 255 - b \\ bytes", "\"FF FE FD FC 00\" bytes");
            Gives(Data + "data flow \\ while @b => b < 3 \\ list", "[0, 1, 2]");
            Gives(Data + "var total = 0\ndata flow loop @b { total += b }\ntotal", "261");
            Gives("\"\" bytes \\ flow \\ bytes", "\"\" bytes");
            Gives("1..=3 \\ flow \\ bytes", "\"01 02 03\" bytes");
            Fails("254..=256 \\ flow \\ bytes", "line 1, column 20: A byte is between 0 and 255 but there is 256.");
            Gives(Data + "[data[0..=1], \"\" bytes, data[4..=4]] join", "\"00 01 FF\" bytes");
            Gives(Data + "[data[0..=1], \"\" bytes, data[4..=4]] join (\"AA\" bytes)", "\"00 01 AA AA FF\" bytes");
            Gives("var parts: [bytes]\nparts join", "\"\" bytes");
            Fails(Data + "data[5]", "line 2, column 5: Index 5 is out of bounds for a length of 5.");
            Fails(Data + "data[2..<6]", "line 2, column 5: Index 6 is out of bounds for a length of 5.");
            TestWriteBytes();
            Fails("\"00\" bytes \\ formatJson", "line 1, column 14: JSON has no equivalent for the type bytes.");
        }

        private void TestWriteSlices()
        {
            const string List = "var a = [1, 2, 3, 4]\n";
            Gives(List + "a[1..<3] := [8, 9]\na", "[1, 8, 9, 4]");
            Gives(List + "a[0..=3] := [5, 6, 7, 8]\na", "[5, 6, 7, 8]");
            Gives(List + "a[#end 1 ..= #end 0] := [8, 9]\na", "[1, 2, 8, 9]");
            Gives(List + "a[2..<4] := a[0..<2]\na", "[1, 2, 1, 2]");
            Gives(List + "a[1..<4] := a[0..<3]\na", "[1, 1, 2, 3]");
            Gives(List + "a[0..<4] := a\na", "[1, 2, 3, 4]");
            Gives(List + "a[4..<4] := []\na", "[1, 2, 3, 4]");
            Gives(List + "a[1..<3] \\= map @x => x * 10\na", "[1, 20, 30, 4]");
            Gives(List + "a[0..<4] \\= sort '>'\na", "[4, 3, 2, 1]");
            Gives(List + "let n = 1\na[n ..< n + 2] := [0, 0]\na", "[1, 0, 0, 4]");
            Gives("type t = {. items: [int] }\nvar x: t = {. items = [1, 2, 3] }\nx.items[0..<2] := [8, 9]\nx.items", "[8, 9, 3]");
            Gives("var g = [[1, 2], [3, 4]]\ng[1][0..=1] := [8, 9]\ng", "[[1, 2], [8, 9]]");
            // the other variables do not change
            Gives(List + "let b = a\nlet c = a[1..=3]\na[1..<3] := [8, 9]\n(a, b, c)", "([1, 8, 9, 4], [1, 2, 3, 4], [2, 3, 4])");
            Gives("var a = [[1], [2]]\nvar b = [[3], [4]]\na[0..<2] := b\na[0][0] := 9\n(a, b)", "([[9], [4]], [[3], [4]])");
            // the bounds are evaluated once, before the value
            Prints("var a = [1, 2, 3]\nfunc n: int 'say' {\n n print\n n\n}\na[(0 say) ..< (2 say)] := [3 say, 4]\na print", "0\n2\n3\n[3, 4, 3]\n");
            Fails(List + "a[1..<3] := [8]", "line 2, column 10: The size of a slice cannot change: it is 2 but there is 1 to put in it.");
            Fails(List + "a[1..<2] := []", "line 2, column 10: The size of a slice cannot change: it is 1 but there are 0 to put in it.");
            Fails(List + "a[1..<2] ++= [5]", "line 2, column 10: The size of a slice cannot change: it is 1 but there are 2 to put in it.");
            Fails(List + "a[3..<5] := [8, 9]", "line 2, column 10: Index 5 is out of bounds for a length of 4.");
            Fails(List + "a[3..<2] := []", "line 2, column 10: The end of the slice is before its start.");
            Fails(List + "a[1..<3] := 5", "line 2, column 13: The slice of 'a' is of type [int] but the value is of type int.");
            Fails(List + "a[1..<3][0] := 5", "line 2, column 13: Only a whole slice can be changed. To change one element, write its index directly.");
            Fails("let a = [1]\na[0..=0] := [2]", "line 2, column 10: 'a' cannot be modified, as it is defined with 'let'.");
            Fails("var s = \"abc\"\ns[0..<2] := \"de\"", "line 2, column 10: A string cannot be modified by index.");
        }

        private void TestWriteBytes()
        {
            const string Data = "var data = \"00 01 02 03\" bytes\n";
            Gives(Data + "data[0] := 255\ndata", "\"FF 01 02 03\" bytes");
            Gives(Data + "data[#end 0] += 2\ndata", "\"00 01 02 05\" bytes");
            Gives(Data + "data[1] \\= max 7\ndata", "\"00 07 02 03\" bytes");
            Gives(Data + "data[1..<3] := 1000 bytes 16; #unsigned; #little\ndata", "\"00 E8 03 03\" bytes");
            Gives(Data + "data[0..=3] := data[0..=2] ++ data[0..=0]\ndata", "\"00 01 02 00\" bytes");
            Gives(Data + "data[1..<4] := data[0..<3]\ndata", "\"00 00 01 02\" bytes");
            Gives(Data + "0..<4 loop @i { data[i] := 9 - i }\ndata", "\"09 08 07 06\" bytes");
            Gives("type file = {. content: bytes }\nvar f: file = {. content = \"01 02\" bytes }\nf.content[1] := 9\nf.content", "\"01 09\" bytes");
            // the other variables do not change
            Gives(Data + "let copy = data\nlet part = data[1..<3]\ndata[1] := 9\n(data, copy, part)",
                "(\"00 09 02 03\" bytes, \"00 01 02 03\" bytes, \"01 02\" bytes)");
            Gives(Data + "var part = data[1..<3]\npart[0] := 9\n(data, part)", "(\"00 01 02 03\" bytes, \"09 02\" bytes)");
            Gives(Data + "var same = data ++ \"\" bytes\nsame[0] := 9\n(data, same)", "(\"00 01 02 03\" bytes, \"09 01 02 03\" bytes)");
            Gives(Data + "var all = [data, data]\nall[0][0] := 9\ndata[3] := 8\n(data, all)",
                "(\"00 01 02 08\" bytes, [\"09 01 02 03\" bytes, \"00 01 02 03\" bytes])");
            Gives("func b: bytes 'changed' {\n var c = b\n c[0] := 9\n c\n}\nlet b = \"01\" bytes\n(b changed, b)", "(\"09\" bytes, \"01\" bytes)");
            Gives(Data + "let d = [data -> 1]\ndata[0] := 9\n(d[data], d[\"00 01 02 03\" bytes])", "(#none, #ok 1)");
            Fails(Data + "data[0] := 256", "line 2, column 9: A byte is between 0 and 255 but there is 256.");
            Fails(Data + "data[0] -= 1", "line 2, column 9: A byte is between 0 and 255 but there is -1.");
            Fails(Data + "data[4] := 1", "line 2, column 9: Index 4 is out of bounds for a length of 4.");
            Fails(Data + "data[0] := \"FF\" bytes", "line 2, column 17: The element of 'data' is of type int but the value is of type bytes.");
            Fails(Data + "data[0..<2] := \"FF\" bytes", "line 2, column 13: The size of a slice cannot change: it is 2 but there is 1 to put in it.");
            Fails(Data + "data[0..<2] := [1, 2]", "line 2, column 16: The slice of 'data' is of type bytes but the value is of type [int].");
        }

        private void TestEncodings()
        {
            Gives("\"\u00E9t\u00E9\" encode #utf8", "\"C3 A9 74 C3 A9\" bytes");
            Gives("\"\u00E9t\u00E9\" encode #latin1", "\"E9 74 E9\" bytes");
            Gives("\"C3 A9\" bytes \\ decode #utf8", "#ok \"\u00E9\"");
            Gives("\"C3 A9\" bytes \\ decode #latin1", "#ok \"\u00C3\u00A9\"");
            Gives("\"BM\" encode #ascii", "\"42 4D\" bytes");
            Gives("\"42 4D 7F\" bytes \\ decode #ascii \\ require \\ take 2", "\"BM\"");
            Gives("\"42 80\" bytes \\ decode #ascii", "#none");
            Fails("\"\u00E9\" encode #ascii", "line 1, column 5: The character \"\u00E9\" does not exist in #ascii.");
            Gives("\"E9 74\" bytes \\ decode #utf8", "#none");
            Gives("\"\" bytes \\ decode #utf8", "#ok \"\"");
            Gives("let s = \"a{#128512}\"\n(s encode #utf8 \\ decode #utf8) = #ok s", "yes");
            Fails("\"5 \u20AC\" encode #latin1", "line 1, column 7: The character \"\u20AC\" does not exist in #latin1.");
            Fails("\"{#128512}\" encode #latin1", "line 1, column 13: The character \"\U0001F600\" does not exist in #latin1.");
        }

        private void TestBinaryIntegers()
        {
            Gives("\"01 02\" bytes \\ int 16; #unsigned; #big", "258");
            Gives("\"01 02\" bytes \\ int 16; #unsigned; #little", "513");
            Gives("\"FF FE\" bytes \\ int 16; #unsigned; #big", "65534");
            Gives("\"FF FE\" bytes \\ int 16; #signed; #big", "-2");
            Gives("\"80\" bytes \\ int 8; #signed; #big", "-128");
            Gives("\"01 00 00\" bytes \\ int 24; #unsigned; #big", "65536");
            Gives("let data = \"00 00 01 00 05\" bytes\ndata[0..<4] int 32; #signed; #big", "256");
            Gives("1000 bytes 16; #signed; #little", "\"E8 03\" bytes");
            Gives("-2 bytes 32; #signed; #big", "\"FF FF FF FE\" bytes");
            Gives("65535 bytes 16; #unsigned; #little", "\"FF FF\" bytes");
            Gives("-1 bytes 96; #signed; #big \\ count", "12");
            Gives("-32768 bytes 16; #signed; #big", "\"80 00\" bytes");
            Gives("[8, 16, 24, 32, 40, 48, 56, 64] map @n => (-100 bytes n; #signed; #little \\ int n; #signed; #little)",
                "[-100, -100, -100, -100, -100, -100, -100, -100]");
            Fails("65535 bytes 16; #signed; #little", "line 1, column 7: With 16 bits and #signed, a number is between -32768 and 32767 but there is 65535.");
            Fails("-1 bytes 8; #unsigned; #little", "line 1, column 4: With 8 bits and #unsigned, a number is between 0 and 255 but there is -1.");
            Fails("1 bytes 4; #unsigned; #little", "line 1, column 3: The size of an integer is in bits. It must be a multiple of 8 between 8 and 96 but it is 4.");
            Fails("\"01\" bytes \\ int 72; #signed; #big", "line 1, column 14: The size of an integer is in bits. It must be a multiple of 8 between 8 and 64 but it is 72.");
            Fails("\"01\" bytes \\ int 32; #signed; #big", "line 1, column 14: An integer of 32 bits takes 4 bytes but there is 1.");
            Fails("\"01 02\" bytes \\ int 8; #signed; #big", "line 1, column 17: An integer of 8 bits takes 1 byte but there are 2.");
            Fails("undef bytes 64; #signed; #big", "line 1, column 7: Only an integer can be converted to bytes but there is undef.");
            // the special values of an int are not read silently
            const string Advice = " cannot be an int. Read it with 'decimal' instead of 'int'.";
            Fails("\"80 00 00 00 00 00 00 00\" bytes \\ int 64; #signed; #big", "line 1, column 35: The number -9223372036854775808" + Advice);
            Fails("\"80 00 00 00 00 00 00 01\" bytes \\ int 64; #signed; #big", "line 1, column 35: The number -9223372036854775807" + Advice);
            Gives("\"80 00 00 00 00 00 00 02\" bytes \\ int 64; #signed; #big", "-9223372036854775806");
            Gives("\"7F FF FF FF FF FF FF FE\" bytes \\ int 64; #signed; #big", "9223372036854775806");
            Fails("\"7F FF FF FF FF FF FF FF\" bytes \\ int 64; #signed; #big", "line 1, column 35: The number 9223372036854775807" + Advice);
            Fails("\"FF FF FF FF FF FF FF FF\" bytes \\ int 64; #unsigned; #big", "line 1, column 35: The number 18446744073709551615" + Advice);

            Gives("\"FF FF FF FF FF FF FF FF\" bytes \\ decimal 64; #unsigned; #big", "18446744073709551615");
            Gives("\"FF FF FF FF FF FF FF FF FF FF FF FF\" bytes \\ decimal 96; #unsigned; #big", "79228162514264337593543950335");
            Gives("\"00 00 00 00 00 00 00 00 00 00 00 80\" bytes \\ decimal 96; #signed; #little", "-39614081257132168796771975168");
            Gives("18446744073709551615 bytes 64; #unsigned; #big", "\"FF FF FF FF FF FF FF FF\" bytes");
            Gives("79228162514264337593543950335 bytes 96; #unsigned; #big \\ count", "12");
            Gives("\"2\" parseDecimal \\ require \\ bytes 8; #signed; #big", "\"02\" bytes");
            Fails("2.5 decimal \\ bytes 8; #signed; #big", "line 1, column 15: Only an integer can be converted to bytes but there is 2.5.");
            Fails("\"01\" bytes \\ decimal 104; #signed; #big", "line 1, column 14: The size of an integer is in bits. It must be a multiple of 8 between 8 and 96 but it is 104.");
            // a type of the program
            Gives("type point = {. x: int, y: int }\nfunc p: point 'bytes' -> bytes => (p.x bytes 16; #signed; #little) ++ (p.y bytes 16; #signed; #little)\n"
                + "let p: point = {. x = 1, y = -1 }\np bytes", "\"01 00 FF FF\" bytes");
        }

        private void TestBinaryFiles()
        {
            var folder = Directory.CreateTempSubdirectory("append").FullName.Replace('\\', '/');
            try
            {
                var file = $"\"{folder}/a.bin\"";
                Gives($"\"00 0D 0A FF\" bytes \\ writeBytes {file}", "#done");
                Gives($"{file} readBytes", "\"00 0D 0A FF\" bytes");
                Gives($"\"00 0D 0A FF\" bytes \\ skip 2 \\ writeBytes {file} \\ require\n{file} readBytes \\ require", "\"0A FF\" bytes");
                Gives($"\"\" bytes \\ writeBytes {file} \\ require\n{file} readBytes \\ require \\ count", "0");
                Gives($"\"{folder}/b.bin\" readBytes", $"#err \"There is no file '{folder}/b.bin'.\"");
                Gives($"\"01\" bytes \\ writeBytes \"{folder}/c/b.bin\"", $"#err \"The folder of '{folder}/c/b.bin' does not exist.\"");
                Gives($"\"{folder}\" readBytes", $"#err \"'{folder}' is a folder.\"");
            }
            finally
            {
                Directory.Delete(folder, recursive: true); // created above
            }
        }

        private void TestFunctions()
        {
            Gives("func a: int 'inc' => a + 1\n6 inc", "7");
            Gives("func a: int 'inc' => a + 1\n6 inc * 2", "14");
            Gives("func a: int 'inc' => a + 1\n2 * 6 inc", "14");
            Gives("func a: int 'inc' => a + 1\n-6 inc", "-5");
            Gives("func a: int 'sub' b: int => a - b\n10 sub 3", "7");
            Gives("func a: int 'sub' b: int => a - b\n10 sub (-3)", "13");
            Gives("func a: int 'sub' b: int => a - b\n10 sub 3 - 1", "6");
            Gives("func a: int 'f' b: int; c: int => a * 100 + b * 10 + c\n1 f 2; 3", "123");
            Gives("func a: int 'f' b: float => a\n1 f 2.5", "1");
            Gives("func a: int 'f' b: float => b\n1 f 2.5", "2.5");
            // brackets put the call inside the argument, the pipe applies it to the whole
            Gives("func a: int 'add' b: int => a + b\nfunc a: int 'sq' => a * a\n2 add (3 sq)", "11");
            Gives("func a: int 'add' b: int => a + b\nfunc a: int 'sq' => a * a\n2 add 3 \\ sq", "25");
            Gives("func a: int 'add' b: int => a + b\n1 + 2\n  \\ add 3\n  \\ add 4", "10");
            Gives("func () 'f' => 42\n() f", "42");
            Gives("func 'f' => 42\n() f + 1", "43");
            Gives("func () 'f' => 42\n1 + (2 * 3 + () f)", "49");
            Gives("func a: int '+' b: float => a float + b\n1 + 2.5", "3.5");
            Gives("func a: string '-' => \"minus\"\n-\"x\"", "\"minus\"");
            // overloads
            Gives("func a: int 'k' => 1\nfunc a: float 'k' => 2\n0 k * 10 + 0.0 k", "12");
            // return
            Gives("func a: int 'f' {\n a > 5 ? return 1\n 2\n}\n6 f * 10 + 5 f", "12");
            Gives("func a: int 'f' -> int {\n var b = a\n yes loop {\n  b > 5 ? return b\n  b += 1\n }\n}\n1 f", "6");
            Gives("func a: int 'f' {\n a > 5 ? return\n a print\n}\n6 f", "()");
            Warns("func () 'f' -> void => 5\n() f", "()", "line 1, column 24: This has no effect, as its value is not used.");
            Gives("func a: int 'f' {\n 1 + (a > 5 ? return 100 else a)\n}\n6 f + 1 f", "102");
            // recursion
            Gives("func n: int 'fact' -> int => n <= 1 ? 1 else (n - 1) fact * n\n6 fact", "720");
            Gives("func n: int 'fact' -> int => n > 1 ? (n - 1) fact * n else 1\n6 fact", "720");
            Gives("func n: int 'even' -> bool => n = 0 ? yes else (n - 1) odd\n"
                + "func n: int 'odd' -> bool => n = 0 ? no else (n - 1) even\n7 even", "no");
            Gives("var a = 5 later\nfunc a: int 'later' -> int => a + 1\na", "6");
            // tail calls don't use more memory
            Gives("func n: int 'count' acc: int -> int => n = 0 ? acc else (n - 1) count (acc + 1)\n2000000 count 0", "2000000");
            Gives("func n: int 'f' acc: int -> int {\n var k: int\n k += n\n yes loop {\n  n = 0 ? return acc\n  return (n - 1) f (acc + k)\n }\n}\n4 f 0", "10");
        }

        private void TestNestedFunctions()
        {
            Gives("func x: int 'outer' {\n func y: int 'inner' => x + y\n 100 inner\n}\n5 outer", "105");
            Gives("var g = 1\nfunc x: int 'outer' {\n var k = 10\n func () 'inner' {\n  k += x\n  g += 1\n }\n"
                + " () inner\n () inner\n k\n}\n5 outer * 100 + g", "2003");
            // the enclosing frame is the one of the definition, not of the caller
            Gives("func x: int 'outer' {\n func n: int 'inner' -> int => n = 0 ? x else (n - 1) inner + 1\n 3 inner\n}\n5 outer", "8");
            Gives("func x: int 'a' {\n func () 'b' => x\n func y: int 'c' {\n  func () 'd' => () b * 10 + y\n  () d\n }\n 7 c\n}\n4 a", "47");
            Gives("func x: int 'f' -> int {\n func () 'get' => x\n x = 0 ? 0 else (x - 1) f * 10 + () get\n}\n3 f", "123");
        }

        private void TestFormatting()
        {
            // the source code can be generated from the program
            IsFormatted("func n: int 'f' -> int {\n  var a = 1\n  n > 2 ? {\n    a := 2\n    n := 3\n  }\n  yes loop {\n    break\n  }\n  a\n}\n2 f");
            IsFormatted("func a: int 'f' b: int => a - b\n-1 f (-2)\n(1 f 2) f (3 f 4)\n1 - (2 - 3)");
            IsFormatted("4.0 + 1.0\n\"a\"\"b{{\" print\nno");
            IsFormatted("var n = 1\n\"a {n + 1} {{b}} \"\"{\"c\"}\" ++ \"d\"");
            IsFormatted("var a = yes\na & !a or (a xor no)\nnot a & no\n(not a) & no\n!(a & no)");
            IsFormatted("func n: int 'even' => n mod 2 = 0\n5 !even\n!(1 = 2)\n5 !even = no\n() !done\nfunc () 'done' -> bool => yes");
            IsFormatted("type t = #a | #b (int, t)\nfunc x: t 'f' y: int -> int\n  | #a -> y\n  | #b (0, _) -> 0\n"
                + "  | #b (< 0, #b (@n, _)) -> n\n  | #b (_, @tail) -> tail f y\n#b (-1, #b (5, #a)) = #a\n(#a) f 3");
            IsFormatted("var r = 1 + 2\n| 1, 2 -> (5\n| 5 -> 1\n| _ -> 2)\n| _ -> 3 > 4 ? 5 else 6");
            IsFormatted("func () 'f' {\n  return\n}\n() f");
        }

        private void TestErrors()
        {
            Fails("1 2", "line 1, column 3: Unexpected token '2'");
            Fails("1 +", "line 1, column 4: Right operand expected.");
            Fails("(1", "line 1, column 3: Expecting ) token.");
            Fails("{ 1", null);
            Fails("\"abc", "line 1, column 1: Unterminated string.");
            Fails("1\n/* abc", "line 2, column 1: Unterminated comment.");
            Fails("1\n\"a {b}\"", "line 2, column 5: There is no variable 'b' here.");
            Fails("\"a {1 +}\"", "line 1, column 8: Right operand expected.");
            Fails("\"a {1 2}\"", "line 1, column 7: Unexpected token '2'");
            Fails("\"a {}\"", "line 1, column 5: Expression expected.");
            Fails("\"a } b\"", "line 1, column 4: Unexpected }, write }} to have a brace in a string.");
            Fails("\"a {1\"", "line 1, column 6: Unterminated string.");
            Fails("\"a {1", "line 1, column 1: Unterminated string.");
            Fails("\"a {1 print}\"", "line 1, column 7: There is no value to write in the string.");
            Fails("\"a\" ++ 1", "line 1, column 5: There is no function '++' for (string, int). It exists for (string, string) or (string, codepoint) or (codepoint, string) or (bytes, bytes) or other types.");
            Fails("\"a\" ++ 1 + 2 string", "line 1, column 10: There is no function '+' for (int, string). "
                + "It exists for (int, int) or (float, float) or (decimal, decimal) or (percent, percent) or other types.");
            Gives("9223372036854775807 inspect", "9223372036854775807");
            Gives("-9223372036854775807", "-9223372036854775807");
            Gives("9223372036854775807 + 1", "9223372036854775808");
            Gives("var a: decimal = 79228162514264337593543950335\na", "79228162514264337593543950335");
            Gives("9223372036854775807 decimal", "9223372036854775807");
            Gives("[1, 9223372036854775807, 2.5]", "[1, 9223372036854775807, 2.5]");
            Gives("[9223372036854775807 * 2.5, 2.5 * 9223372036854775807]", "[23058430092136939517.5, 23058430092136939517.5]");
            Gives("let y = 1.5\n[y * 9223372036854775808, 9223372036854775808 * y]", "[1.3835058055282164E+19, 1.3835058055282164E+19]");
            Gives("var a: float = 9223372036854775808\na", "9.223372036854776E+18");
            Gives("func x: float 'f' => x\n9223372036854775808 f", "9.223372036854776E+18");
            Gives("func x: float 'f' => \"float\"\nfunc x: decimal 'f' => \"decimal\"\n9223372036854775808 f", "\"decimal\"");
            Fails("var a: float = 9223372036854775807", "line 1, column 16: The number 9223372036854775807 cannot be exactly a float. To use the nearest one, write '9223372036854775807.0'.");
            Fails("var a: int = 9223372036854775807", "line 1, column 14: The variable 'a' is of type int but the value is of type decimal.");
            Fails("79228162514264337593543950336", "line 1, column 1: Number out of range: 79228162514264337593543950336");
            // telling what to convert
            Fails("func x: float 'f' => x\nlet n = 3\nn f", "line 3, column 3: There is no function 'f' for (int). It exists for (float). To convert the int, write 'float' after it: 'n float'.");
            Fails("let n = 3\n(n, 1.5) circle 2", "line 2, column 10: There is no function 'circle' for ((int, float), int). It exists for ((float, float), float). To convert the int, write 'float' after it: 'n float'.");
            Fails("(2 * 3, 1.5) circle 2", "line 1, column 14: There is no function 'circle' for ((int, float), int). It exists for ((float, float), float). To convert the int, write 'float' after it.");
            Fails("func a 'f' => a", "line 1, column 8: Missing type.");
            Fails("func a: int '&' b: int => a", null);
            Fails("[1)", null);
            Fails("1 := 2", null);
            Fails("a", "line 1, column 1: There is no variable 'a' here.");
            Fails("func 'f' => 1\nf", "line 2, column 1: There is no variable 'f' here. To call the function, write '() f' or 'value f'. To use it as a value, write it between quotes.");
            Fails("var a: foo = 1", "line 1, column 1: Unknown type 'foo'.");
            Fails("var a: int = 1.5", "line 1, column 14: The variable 'a' is of type int but the value is of type float.");
            Fails("var a = 1\na := no", "line 2, column 6: The variable 'a' is of type int but the value is of type bool.");
            Fails("var a = 1\nvar a = 2", "line 2, column 1: The variable 'a' is already defined in this block.");
            Fails("var a: int = a", "line 1, column 14: There is no variable 'a' here.");
            Fails("a := 1\nvar a: int", "line 1, column 1: There is no variable 'a' here.");
            Fails("yes ? {\n var a = 7\n}\na", "line 4, column 1: There is no variable 'a' here.");
            Fails("func a: int 'f' => a\n1.5 f", "line 2, column 5: There is no function 'f' for (float). It exists for (int).");
            Fails("func a: int 'f' => a\nfunc b: int 'f' => b", "line 2, column 1: The function 'f' is already defined for (int).");
            Fails("func n: int 'f' => n <= 1 ? 1 else (n - 1) f", 
                "line 1, column 44: The return type of 'f' must be declared (-> type), because it is called before the end of its definition.");
            Fails("func n: int 'f' -> int => 1.5", "line 1, column 27: The function 'f' returns int but the value is of type float.");
            Fails("func n: int 'f' {\n n > 1 ? return 1\n 2.5\n}", "line 3, column 2: The function 'f' returns int but the value is of type float.");
            Fails("func n: int 'f' -> int {\n n > 1 ? return 1\n}", null);
            Gives("var a = yes ? 1 else 2.5\na", "1.0");
            Fails("1 ? 2", "line 1, column 1: The condition is of type bool but the value is of type int.");
            Fails("break", "line 1, column 1: 'break' is outside of a loop.");
            Fails("return 1", "line 1, column 1: 'return' is outside of a function.");
            Fails("func n: int 'f' -> int => n f + 1\n1 f", "line 1, column 29: Too many nested calls.");
        }

        /// <summary>
        /// Checks the final value
        /// </summary>
        private void Gives(string source, string expected)
        {
            var actual = Run(source, out _, out var regenerated);
            Compare(source, expected, actual);
            HasNoWarning(source);
            // the generated source code must be equivalent
            if (regenerated != "")
                Compare("(regenerated) " + regenerated, expected, Run(regenerated, out _, out _));
        }

        private void HasNoWarning(string source)
        {
            if (_warnings.Count > 0)
                _failures.Add($"- {source}{Environment.NewLine}  unexpected warning: {_warnings[0]}");
        }

        /// <summary>
        /// Checks the result of a program that also gives warnings
        /// </summary>
        private void Warns(string source, string expected, params string[] warnings)
        {
            var actual = Run(source, out _, out _);
            Compare(source, expected, actual);
            Compare(source, string.Join("\n", warnings), string.Join("\n", _warnings));
        }

        private void Prints(string source, string expected)
        {
            Run(source, out var output, out _);
            Compare(source, expected, output);
            HasNoWarning(source);
        }

        /// <summary>
        /// Checks that the program is rejected, with the expected message if there is one
        /// </summary>
        private void Fails(string source, string? expected)
        {
            var actual = Run(source, out _, out _);
            if (expected != null)
                Compare(source, "ERROR " + expected, actual);
            else
                Compare(source, "ERROR", actual[..Math.Min(5, actual.Length)]);
        }

        private void IsFormatted(string source)
        {
            Run(source, out _, out var regenerated);
            Compare(source, source, regenerated);
        }

        private void Compare(string source, string expected, string actual)
        {
            _count++;
            if (expected != actual)
                _failures.Add($"- {source}{Environment.NewLine}  expected: {expected}{Environment.NewLine}  actual:   {actual}");
        }

        private string Run(string source, out string output, out string regenerated)
        {
            var console = Console.Out;
            var writer = new StringWriter { NewLine = "\n" };
            var app = new TestApplication(optimize) { OnWarning = warning => _warnings.Add(warning.Describe(source)) };
            _warnings.Clear();
            Console.SetOut(writer);
            try
            {
                return app.RunToLiteral(source);
            }
            catch (AppendException e)
            {
                return "ERROR " + e.Describe(source);
            }
            catch (Exception e)
            {
                return "CRASH " + e;
            }
            finally
            {
                Console.SetOut(console);
                output = writer.ToString();
                regenerated = app.ProgramToString().ReplaceLineEndings("\n");
            }
        }

        private class TestApplication(bool enabled) : VMApplication(enabled)
        {
            public bool IsOptimized(string source)
            {
                var main = new Parsing.Parser(source).Parse();
                MakeChecker().Check(main);
                return ((AST.ASTResolvedCall)main.Instructions[^1]).Function.Optimization != null;
            }

            public void CheckLibrary(string source)
                => new TypeChecker(_globalScope, _types).LoadStandardLibrary(new Parsing.Parser(source).Parse());

            public string RunToLiteral(string source)
            {
                var value = RunSource(source);
                return _types.GetTypeDef(value.TypeId).ToLiteral(value);
            }
        }
    }
}

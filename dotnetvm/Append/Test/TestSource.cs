using Append.Types;

namespace Append.Test
{
    /// <summary>
    /// Runs programs from their source code
    /// </summary>
    internal class TestSource
    {
        private readonly List<string> _failures = [];
        private int _count;

        public void DoTest()
        {
            TestExpressions();
            TestInstructions();
            TestLogic();
            TestStrings();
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
            Gives("-9223372036854775808", "-9223372036854775808");
            Gives("1.5 + 2.5", "4.0");
            Gives(".5 * 2.0", "1.0");
            Gives("1e3", "1000.0");
            Gives("7 % 4", "3");
            Gives("2 >= 2", "yes");
            Gives("2 > 2", "no");
            Gives("2 != 3", "yes");
            Gives("2 = 3", "no");
            Gives("yes", "yes");
            Gives("()", "()");
            Gives("\"say \"\"hi\"\" {{x}}\"", "\"say \"\"hi\"\" {{x}}\"");
            Gives("3.9 int", "3");
            Gives("-3.9 int", "-3");
            Gives("1e30 int", "9223372036854775807");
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
            Gives("1\r\n2", "2");
            Gives("1\r2", "2");
            Gives("1 /* several\n lines */ + 2", "3");
            Gives("// first\n1 /* a */ + /* b */ 2 // end\n// last", "3");
            Gives("var a: int\na", "0");
            Gives("var s: string\ns", "\"\"");
            Gives("var a: int = 1\na += 2\na *= 5\na -= 1\na", "14");
            Gives("var a = 2.5\na := a + 1.0\na", "3.5");
            Gives("var a = 1\n1 > 2 ? a := 5 else a := 6\na", "6");
            Gives("var i = 0\ni < 3 loop i += 1\ni", "3");
            Gives("var i = 0\ni < 3 loop\n{\n i += 1\n}\ni", "3");
            Gives("var i = 0\nloop {\n i += 1\n i > 3 ? break\n}\ni", "4");
            Gives("var i = 0\nvar s = 0\ni < 5 loop {\n i += 1\n i % 2 = 0 ? next\n s += i\n}\ns", "9");
            Gives("var n = 0\nvar i = 0\ni < 3 loop {\n var j = 0\n loop {\n  j += 1\n  n += 1\n  j = 2 ? break\n }\n i += 1\n}\nn", "6");
            // each block has its own variables, set again each time
            Gives("var a = 1\nyes ? {\n var a = 2.5\n a := 3.5\n}\na", "1");
            Gives("var i = 0\nvar s = 0\ni < 3 loop {\n var k: int\n k += 1\n s += k\n i += 1\n}\ns", "3");
            Prints("\"hello\" print\n1 print\n4.0 print\nyes print", "hello\n1\n4.0\nyes\n");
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
            const string even = "func n: int 'even' => n % 2 = 0\n";
            Gives(even + "5 !even", "yes");
            Gives(even + "4 !even & yes", "no");
            Gives(even + "!(5 !even)", "no");
            Gives(even + "2 + 3 \\ !even", "yes");
            Gives("func a: int 'divides' b: int => b % a = 0\n3 !divides 10 & 5 divides 10", "yes");
            Gives("func a: int 'f' b: bool => a > 1 & b\n2 f !no", "yes");
            Gives("func a: int 'f' b: bool => a > 1 & b\n2 !f !no", "no");
            Gives("func a: bool 'g' b: bool => a & b\n" + even + "yes g 5 !even", "yes");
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
            // the argument can be a call, the pipe applies to the whole
            Gives("func a: int 'add' b: int => a + b\nfunc a: int 'sq' => a * a\n2 add 3 sq", "11");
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
            Gives("func a: int 'f' -> int {\n loop {\n  a > 5 ? return a\n  a += 1\n }\n}\n1 f", "6");
            Gives("func a: int 'f' {\n a > 5 ? return\n a print\n}\n6 f", "()");
            Gives("func () 'f' -> void => 5\n() f", "()");
            Gives("func a: int 'f' {\n 1 + (a > 5 ? return 100 else a)\n}\n6 f + 1 f", "102");
            // recursion
            Gives("func n: int 'fact' -> int => n <= 1 ? 1 else (n - 1) fact * n\n6 fact", "720");
            Gives("func n: int 'fact' -> int => n > 1 ? (n - 1) fact * n else 1\n6 fact", "720");
            Gives("func n: int 'even' -> bool => n = 0 ? yes else (n - 1) odd\n"
                + "func n: int 'odd' -> bool => n = 0 ? no else (n - 1) even\n7 even", "no");
            Gives("var a = 5 later\nfunc a: int 'later' -> int => a + 1\na", "6");
            // tail calls don't use more memory
            Gives("func n: int 'count' acc: int -> int => n = 0 ? acc else (n - 1) count (acc + 1)\n2000000 count 0", "2000000");
            Gives("func n: int 'f' acc: int -> int {\n var k: int\n k += n\n loop {\n  n = 0 ? return acc\n  return (n - 1) f (acc + k)\n }\n}\n4 f 0", "10");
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
            IsFormatted("func n: int 'f' -> int {\n  var a = 1\n  n > 2 ? {\n    a := 2\n    n := 3\n  }\n  loop {\n    break\n  }\n  a\n}\n2 f");
            IsFormatted("func a: int 'f' b: int => a - b\n-1 f (-2)\n(1 f 2) f (3 f 4)\n1 - (2 - 3)");
            IsFormatted("4.0 + 1.0\n\"a\"\"b{{\" print\nno");
            IsFormatted("var n = 1\n\"a {n + 1} {{b}} \"\"{\"c\"}\" ++ \"d\"");
            IsFormatted("var a = yes\na & !a or (a xor no)\nnot a & no\n(not a) & no\n!(a & no)");
            IsFormatted("func n: int 'even' => n % 2 = 0\n5 !even\n!(1 = 2)\n5 !even = no\n() !done\nfunc () 'done' -> bool => yes");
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
            Fails("\"a\" ++ 1", "line 1, column 5: There is no function '++' for (string, int). It exists for (string, string).");
            Fails("\"a\" ++ 1 + 2 string", "line 1, column 10: There is no function '+' for (int, string). "
                + "It exists for (int, int) or (float, float).");
            Fails("9223372036854775808", "line 1, column 1: Number out of range: 9223372036854775808");
            Fails("func a 'f' => a", "line 1, column 8: Missing type.");
            Fails("func a: int '^' b: int => a", null);
            Fails("[1)", null);
            Fails("1 := 2", null);
            Fails("a", "line 1, column 1: There is no variable 'a' here.");
            Fails("func 'f' => 1\nf", "line 2, column 1: There is no variable 'f' here. To call the function, write '() f' or 'value f'.");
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
            Fails("var a = yes ? 1 else 2.5", "line 1, column 9: The value is of type int or float depending on the condition.");
            Fails("1 ? 2", "line 1, column 1: The condition is of type bool but the value is of type int.");
            Fails("break", "line 1, column 1: 'break' is outside of a loop.");
            Fails("return 1", "line 1, column 1: 'return' is outside of a function.");
            Fails("1 / 0", "Division by zero.");
            Fails("func n: int 'f' -> int => n f + 1\n1 f", "Too many nested calls.");
        }

        /// <summary>
        /// Checks the final value
        /// </summary>
        private void Gives(string source, string expected)
        {
            var actual = Run(source, out _, out var regenerated);
            Compare(source, expected, actual);
            // the generated source code must be equivalent
            if (regenerated != "")
                Compare("(regenerated) " + regenerated, expected, Run(regenerated, out _, out _));
        }

        private void Prints(string source, string expected)
        {
            Run(source, out var output, out _);
            Compare(source, expected, output);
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

        private static string Run(string source, out string output, out string regenerated)
        {
            var console = Console.Out;
            var writer = new StringWriter { NewLine = "\n" };
            var app = new TestApplication();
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

        private class TestApplication : VMApplication
        {
            public string RunToLiteral(string source)
            {
                var value = RunSource(source);
                return _types.GetTypeDef(value.TypeId).ToLiteral(value);
            }
        }
    }
}

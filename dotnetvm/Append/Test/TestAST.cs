using Append.AST;
using Append.Parsing;

namespace Append.Test
{
    internal class TestAST(bool optimize) : VMApplication(optimize)
    {
        public void DoTest()
        {
            TestFactorialFunctionWhileTrueNoReturn();
            TestFactorialFunctionWhileComparaisonWithReturn();
            TestFactorialFunctionRecursive();
            TestFactorialFunctionRecursiveAccumulationTailCall();
            TestFactorialFunctionRecursiveTailCall();
            TestFloatToInt();
            TestGlobalVar();

            Console.WriteLine("TestAST ok");
        }

        private void TestFactorialFunctionWhileTrueNoReturn()
        {
            Reset();
            var f = new ASTFunction("factorialNoReturn",
                parameters: [("start", "int")],
                body: new ASTBlock([
                    new ASTDefineVar("N", "int", new ASTReadVar("start")),
                    new ASTDefineVar("result", "int", InitialValue: new ASTConst(Value.FromInt(1L))),
                    new ASTLoop(
                        new ASTConst(Value.FromBool(true)),
                        new ASTBlock([
                            new ASTWriteVar("result", new ASTCall("*", [new ASTReadVar("result"), new ASTReadVar("N")])),
                            new ASTWriteVar("N", new ASTCall("-", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))])),
                            new ASTIf(
                                new ASTCall("<=", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]),
                                new ASTBreak())
                        ])),
                    new ASTReadVar("result")
                    ])
                );
            SetMain(new ASTBlock([
                f,
                new ASTCall(f.Name, [new ASTConst(Value.FromInt(6L))])
            ]));
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 720);
            Assert(ProgramToString().ReplaceLineEndings("\n") ==
@"func start: int 'factorialNoReturn' {
  var N: int = start
  var result: int = 1
  yes loop {
    result := result * N
    N := N - 1
    N <= 1 ? break
  }
  result
}
6 factorialNoReturn".ReplaceLineEndings("\n"));
        }

        /// <summary>
        /// Runs the program, then checks that its source code gives the same result
        /// </summary>
        private Value ParseCompileAndRun()
        {
            var source = ProgramToString();
            var result = CompileAndRun();
            Assert(ProgramToString() == source);

            var other = new VMApplication(UseNativeOptimizations);
            var otherResult = other.RunSource(source);
            Assert(other.ProgramToString() == source);
            Assert(otherResult.TypeId == result.TypeId && otherResult.Data.Int == result.Data.Int);
            return result;
        }

        private static void Assert(bool condition, 
            [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(condition))] string? text = null)
        {
            if (!condition)
                throw new Exception("Test failed: " + text);
        }

        private void TestFactorialFunctionWhileComparaisonWithReturn()
        {
            Reset();
            var f = new ASTFunction("factorialWhileComp",
                parameters: [("start", "int")],
                body: new ASTBlock([
                    new ASTDefineVar("N", "int", new ASTReadVar("start")),
                    new ASTDefineVar("result", "int"),
                    new ASTWriteVar("result", new ASTConst(Value.FromInt(1L))),
                    new ASTLoop(
                        new ASTCall(">", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]),
                        new ASTBlock([
                            new ASTWriteVar("result", new ASTCall("*", [new ASTReadVar("result"), new ASTReadVar("N")])),
                            new ASTWriteVar("N", new ASTCall("-", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]))
                        ])),
                    new ASTReturn(new ASTReadVar("result"))
                    ])
                );
            SetMain(new ASTBlock([
                f,
                new ASTCall(f.Name, [new ASTConst(Value.FromInt(6L))])
            ]));
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 720);
            Assert(ProgramToString().ReplaceLineEndings("\n") ==
@"func start: int 'factorialWhileComp' {
  var N: int = start
  var result: int
  result := 1
  N > 1 loop {
    result := result * N
    N := N - 1
  }
  return result
}
6 factorialWhileComp".ReplaceLineEndings("\n"));
        }

        private void TestFactorialFunctionRecursive()
        {
            Reset();
            var f = new ASTFunction("factorialRec",
                parameters: [("N", "int")],
                body: new ASTIfElse(
                    new ASTCall("<=", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]),
                    new ASTConst(Value.FromInt(1L)),
                    new ASTCall("*",
                        [new ASTCall("factorialRec", [new ASTCall("-", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))])]),
                        new ASTReadVar("N")])),
                returnTypeName: "int");
            SetMain(
                new ASTBlock([f, new ASTCall(f.Name, [new ASTConst(Value.FromInt(6L))])])
            );
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 720);
            Assert(ProgramToString().ReplaceLineEndings("\n") ==
@"func N: int 'factorialRec' -> int => N <= 1 ? 1 else (N - 1) factorialRec * N
6 factorialRec".ReplaceLineEndings("\n"));
        }

        private Value TestFactorialFunctionRecursiveAccumulationTailCall()
        {
            Value result;
            Reset();
            var f = FactorialFunctionRecursiveAccumulationTailCall();
            SetMain(new ASTMain([
                f,
                new ASTCall(f.Name,
                [new ASTConst(Value.FromInt(6)), new ASTConst(Value.FromInt(1L))])
                ]));
            result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 720);
            Assert(ProgramToString().ReplaceLineEndings("\n") ==
@"func N: int 'factorialTail' acc: int -> int
  => N <= 1 ? acc else (N - 1) factorialTail (acc * N)
6 factorialTail 1".ReplaceLineEndings("\n"));
            return result;
        }

        private static ASTFunction FactorialFunctionRecursiveAccumulationTailCall()
            => new("factorialTail", 
                parameters: [("N", "int"), ("acc", "int")],
                body: new ASTIfElse(
                    new ASTCall("<=", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]),
                    new ASTReadVar("acc"),
                    new ASTCall("factorialTail", [
                        new ASTCall("-", [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))]),
                        new ASTCall("*", [new ASTReadVar("acc"), new ASTReadVar("N")])
                        ])),
                returnTypeName: "int");

        private void TestFactorialFunctionRecursiveTailCall()
        {
            Reset();
            var f = FactorialFunctionRecursiveTailCall();
            SetMain(new ASTMain([
                f,
                new ASTCall(f.Name, [new ASTConst(Value.FromInt(6L))])
            ]));
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 720);
        }

        private static ASTFunction FactorialFunctionRecursiveTailCall()
        {
            var accumulation = FactorialFunctionRecursiveAccumulationTailCall();
            return new("factorialProxy",
                parameters: [("N", "int")],
                body: new ASTBlock([
                    accumulation,
                    new ASTCall(accumulation.Name, [new ASTReadVar("N"), new ASTConst(Value.FromInt(1L))])
                    ])
                );
        }

        private void TestFloatToInt()
        {
            Reset();
            var addOneFunc = AddOne();
            var callNode = new ASTCall(addOneFunc.Name, [new ASTConst(Value.FromInt(3L))]);
            var compNode = new ASTCall("<", [callNode, new ASTConst(Value.FromInt(8L))]);
            SetMain(new ASTMain([
                addOneFunc,
                compNode
                ]));
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Bool && result.Data.Bool);
        }

        private static ASTFunction AddOne()
            => new("addOne", 
                parameters: [("a", "int")],
                body: new ASTReturn(
                        new ASTCall(
                            "+",
                            [new ASTCall("int",
                                [new ASTConst(Value.FromFloat(1.2))]),
                            new ASTReadVar("a")]))
                );

        private void TestGlobalVar()
        {
            Reset();
            SetMain(new ASTBlock([
                new ASTDefineVar("a", "int"),
                new ASTFunction(
                    "f",
                    body: new ASTWriteVar("a", new ASTConst(Value.FromInt(42)))
                ),
                new ASTCall("f", []),
                new ASTReadVar("a")
            ]));
            var result = ParseCompileAndRun();
            Assert(result.TypeId == Types.TypeId.Int && result.Data.Int == 42);
        }
    }
}

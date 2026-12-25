using Append.AST;

namespace Append
{
    public class VMApplication
    {
        protected readonly Scope _globalScope = new("Global", null);
        protected readonly Types.TypeManager _types = new();
        protected ASTMain? _main;

        /// <summary>
        /// Called for each warning, before running the program
        /// </summary>
        public Action<CompileWarning>? OnWarning { get; set; }

        public VMApplication()
        { 
            Reset();
        }

        protected void Reset()
        {
            _globalScope.Clear();
            _types.Clear();
            Types.NativeTypes.AddNativeTypes(_types, _globalScope);
        }

        /// <summary>
        /// Parses and runs a program
        /// </summary>
        public Value RunSource(string source, bool verbose = false)
        {
            Reset();
            SetMain(new Parsing.Parser(source).Parse());
            return CompileAndRun(verbose);
        }

        /// <summary>
        /// Message if the value of the program is an error, which is then not handled
        /// </summary>
        public string? FindError(Value value)
        {
            return value.Object is Types.TagValue outcome && Types.OutcomeTypeDef.GetValue(outcome) == null
                && _main != null && _main.Type != Types.TypeId.None && _types.GetTypeDef(_main.Type) is Types.OutcomeTypeDef { CanFail: true }
                ? outcome.Content.ToString() : null;
        }

        protected VMThread InitThread()
        {
            return new VMThread(_types);
        }

        protected void SetMain(ASTNode main)
        {
            if (main is ASTMain container)
                _main = container;
            else if (main is ASTBlock block)
                _main = new ASTMain(block.Instructions);
            else
                _main = new ASTMain([main]);
        }

        public string ProgramToString()
        {
            return _main?.ToString() ?? "";
        }

        public Value CompileAndRun(bool verbose = false)
        {
            if (_main == null)
            {
                if (verbose)
                    Console.WriteLine("No main.");
                return Value.Void;
            }
            var checker = new TypeChecker(_globalScope, _types);
            checker.Check(_main);
            foreach (var warning in checker.Warnings)
                OnWarning?.Invoke(warning);
            if (verbose)
                Console.WriteLine(ProgramToString());
            return Run(verbose);
        }

        private Value Run(bool verbose = false)
        {
            if (_main == null)
            {
                if (verbose)
                    Console.WriteLine("No main.");
                return Value.Void;
            }
            var thread = InitThread();
            try
            {
                thread.Run(_main, verbose);
            }
            catch (DivideByZeroException)
            {
                throw new RunException("Division by zero.");
            }
            catch (ArithmeticException)
            {
                throw new RunException("The result is out of range.");
            }
            if (verbose)
            {
                Console.WriteLine("==> " + thread.DebugValue(thread.Value));
                Console.WriteLine();
            }
            return thread.Value;
        }
    }
}

using System.Globalization;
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

        /// <summary>
        /// Folder of the source file, or of the executable once compiled. 
        /// It is the current folder if the program is not in a file.
        /// </summary>
        public string? ProgramFolder { get; set; }

        /// <summary>
        /// Name of the source file without its extension, or null if the program is not in a file
        /// </summary>
        public string? ProgramName { get; set; }

        /// <summary>
        /// What is written after the name of the program when it is run
        /// </summary>
        public string[] Arguments { get; set; } = [];

        /// <summary>
        /// Gives the content of a file from its full path, for the modules
        /// </summary>
        internal Func<string, string> ReadFile { get; init; } = File.ReadAllText;

        private SourceFiles? _files;

        public bool UseNativeOptimizations { get; }

        public VMApplication() : this(true) { }

        public VMApplication(bool useNativeOptimizations)
        {
            UseNativeOptimizations = useNativeOptimizations;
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
            var folder = ProgramFolder ?? Environment.CurrentDirectory;
            _files = new SourceFiles(ReadFile);
            try
            {
                SetMain(_files.Parse(source, new SourceFile { Folder = folder, 
                    FullPath = ProgramName == null ? null : Path.GetFullPath(Path.Combine(folder, ProgramName + SourceFiles.Extension)) }));
                return CompileAndRun(verbose);
            }
            catch (AppendException e)
            {
                _files.Locate(e);
                throw;
            }
        }

        /// <summary>
        /// Message if the value of the program is an error, which is then not handled
        /// </summary>
        public string? FindError(Value value)
        {
            return value.Object is Types.TagValue { Tag.Name: Types.OutcomeTypeDef.ErrorTag } outcome
                && _main != null && _main.Type != Types.TypeId.None && _types.GetTypeDef(_main.Type) is Types.TagTypeDef definition && definition.FindTag("err")?.ContentType == Types.TypeId.String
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
            return _main == null ? "" : _main.File == null ? _main.ToString() : SourceFiles.Describe(_main.ToString(), _main.File);
        }

        public Value CompileAndRun(bool verbose = false)
        {
            if (_main == null)
            {
                if (verbose)
                    Console.WriteLine("No main.");
                return Value.Void;
            }
            var checker = MakeChecker();
            checker.Check(_main);
            foreach (var warning in checker.Warnings)
                OnWarning?.Invoke(_files?.Locate(warning) ?? warning);
            if (verbose)
                Console.WriteLine(ProgramToString());
            return Run(verbose);
        }

        private protected TypeChecker MakeChecker()
        {
            var checker = new TypeChecker(_globalScope, _types)
            {
                UseNativeOptimizations = UseNativeOptimizations,
                AppProperties = [(TypeChecker.AppProgramName, ProgramName ?? "append"), ("folder", ProgramFolder ?? Environment.CurrentDirectory), ("culture", CultureInfo.CurrentCulture.Name),
                    ("arguments", Arguments), ("lineEnding", Environment.NewLine)]
            };
            checker.LoadStandardLibrary(StandardLibrary.Parse());
            return checker;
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
            thread.Run(_main, verbose);
            if (verbose)
            {
                Console.WriteLine("==> " + thread.DebugValue(thread.Value));
                Console.WriteLine();
            }
            return thread.Value;
        }
    }
}

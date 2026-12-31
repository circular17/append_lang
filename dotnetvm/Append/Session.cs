using Append.AST;

namespace Append
{
    /// <summary>
    /// Program that is written progressively. Each part is run at once, and can use what the previous ones have defined.
    /// It is possible to define a name again: the new one is then used by the next parts.
    /// </summary>
    public class Session : VMApplication
    {
        /// <summary>
        /// Constant containing the last value that was given
        /// </summary>
        public const string PreviousName = "previous";

        private readonly TypeChecker _checker;
        private readonly VMThread _thread;
        private Scope _scope;
        private Variable? _previous;

        /// <summary>
        /// All the parts and the modules. Positions are relative to them, as an error can happen in a function of a previous part.
        /// </summary>
        private readonly SourceFiles _files;
        private SourceFile? _file;

        public Session() : this(true) { }

        public Session(bool useNativeOptimizations) : base(useNativeOptimizations)
        {
            _main = new ASTMain([]);
            _checker = MakeChecker();
            _thread = InitThread();
            _files = new SourceFiles(path => ReadFile(path));
            _scope = new Scope("main", _globalScope);
        }

        /// <summary>
        /// Runs a part of the program. When it begins with a pipe, a case or an operator like "+", it applies to the previous value.
        /// If there is an error, the names that it defines are not kept.
        /// </summary>
        public Value RunNext(string source)
        {
            var prefix = FindPrefix(source);
            if (prefix != "" && !HasVariable(PreviousName))
                throw new CompileException("There is no previous value.", source.Length - source.TrimStart().Length);
            _file ??= new SourceFile { Folder = ProgramFolder ?? Environment.CurrentDirectory, IsConsole = true };
            var (uses, types) = (_file.Uses.ToArray(), _file.Types.ToArray());
            try
            {
                var next = _files.Parse(source, _file, prefix);
                var scope = _checker.CheckNext(_main!, next, _scope);
                foreach (var warning in _checker.Warnings)
                    OnWarning?.Invoke(_files.Locate(warning));
                _thread.RunNext(_main!, new ASTBlock([.. next.Modules.Select(m => new ASTBlock(m.Instructions)), 
                    next.Instructions.Length == 0 ? new ASTConst(Value.Void) : new ASTBlock(next.Instructions)]));
                _scope = scope;
                KeepValue(next.Type);
                var value = _thread.Value;
                Description = null;
                if (value.TypeId is not (Types.TypeId.None or Types.TypeId.Void) 
                    && next.Instructions.LastOrDefault() is not ASTDetails { IsInspect: true }) // it is already shown
                {
                    _checker.PrepareDetails(next.Type, _main!);
                    _thread.RunNext(_main!, new ASTDetails(new ASTNativeValue(PreviousName, value) { Type = next.Type }, _types, IsInspect: false));
                    Description = Types.StringTypeDef.GetValue(_thread.Value);
                }
                return value;
            }
            catch (AppendException e)
            {
                _files.ForgetLoaded();
                _file.Uses.Clear();
                _file.Uses.AddRange(uses);
                _file.Types.Clear();
                _file.Types.UnionWith(types);
                var text = _files.Locate(e);
                if (e is RunException && e.FileName == null && !ReferenceEquals(text, source) && e.Position >= 0)
                    throw new RunException($"{e.Message} It happened in: {text.Trim().Split('\n')[0].TrimEnd()}");
                throw;
            }
        }

        /// <summary>
        /// What is implied at the beginning. "- 1" is a negative number, so it does not continue a calculation.
        /// </summary>
        internal static string FindPrefix(string source)
        {
            var start = source.TrimStart();
            return start != "" && "\\|+*/^".Contains(start[0]) && !start.StartsWith("//") && !start.StartsWith("/*") ? PreviousName + " " : "";
        }

        public bool HasVariable(string name) => _scope.TryFindVariable(name, out _);

        /// <summary>
        /// Details of the last value, or null if there is nothing to show
        /// </summary>
        public string? Description { get; private set; }

        /// <summary>
        /// Stops what is running, from another thread
        /// </summary>
        public void Interrupt() => _thread.Interrupt();

        private void KeepValue(Types.TypeId type)
        {
            if (type is Types.TypeId.None or Types.TypeId.Void
                || _scope.TryFindVariable(PreviousName, out var existing) && existing != _previous) // defined by the user
                return;
            _previous = _main!.AddLocalVariable(PreviousName, "", type);
            _previous.Kind = VariableKind.Constant;
            _scope = new Scope("previous", _scope);
            _scope.TryAddVariable(_previous);
            _thread.DefineMainVariable(_main, _previous, _thread.Value.Share());
        }
    }
}

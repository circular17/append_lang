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
        /// All the parts. Positions are relative to it, as an error can happen in a function of a previous part.
        /// </summary>
        private string _text = "";
        private readonly List<(int Start, string Source)> _parts = [];

        public Session() : this(true) { }

        public Session(bool useNativeOptimizations) : base(useNativeOptimizations)
        {
            _main = new ASTMain([]);
            _checker = MakeChecker();
            _thread = InitThread();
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
            _text += prefix;
            var start = _text.Length;
            _parts.Add((start, source));
            _text += source;
            try
            {
                var next = new Parsing.Parser(_text).Parse(start - prefix.Length);
                var scope = new Scope("next", _scope);
                _checker.CheckNext(_main!, next, scope);
                foreach (var warning in _checker.Warnings)
                    OnWarning?.Invoke(new CompileWarning(warning.Message, Math.Max(0, warning.Position - start)));
                _thread.RunNext(_main!, new ASTBlock(next.Instructions));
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
            catch (AppendException e) when (e.Position >= start || e is not RunException && e.Position >= 0)
            {
                e.Position = Math.Max(0, e.Position - start);
                throw;
            }
            catch (RunException e) when (e.Position >= 0)
            {
                var part = _parts.FindLast(p => p.Start <= e.Position);
                if (part.Source == null) // implied value at the beginning
                    throw;
                throw new RunException($"{e.Message} It happened in: {part.Source.Trim().Split('\n')[0].TrimEnd()}");
            }
            finally
            {
                _text += "\n";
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

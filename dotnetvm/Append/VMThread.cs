namespace Append
{
    /// <summary>
    /// Signal returned by AST nodes
    /// </summary>
    internal enum ASTSignal
    {
        /// <summary>
        /// Stay on current node
        /// </summary>
        Continue,
        /// <summary>
        /// Push a new node to run
        /// </summary>
        Enter,
        /// <summary>
        /// Performs a tail call (parameters in the evaluation stack)
        /// </summary>
        TailCall,
        /// <summary>
        /// Jump to a new node to run (not storing current node)
        /// </summary>
        Jump,
        /// <summary>
        /// Node is done (result in current value)
        /// </summary>
        Done,

        /// <summary>
        /// Return from current function (control)
        /// </summary>
        Return,
        /// <summary>
        /// Exit the current loop (control)
        /// </summary>
        Break,
        /// <summary>
        /// Go to next element in the loop (control)
        /// </summary>
        Next,
        Exception
    }

    /// <summary>
    /// State to restore when leaving a function or a loop (return, break, next)
    /// </summary>
    internal struct UnwindHandler
    {
        public AST.ASTNode Creator;
        public int NodeDepth;
        public int EvalDepth;
        public int ReturnStep;
        public int BreakStep;
        public int NextStep;
        public int ExceptionStep;
        public int FrameDepth;
        public int ResourceDepth;

        public readonly int GetStep(ASTSignal signal)
        {
            return signal switch
            {
                ASTSignal.Return => ReturnStep,
                ASTSignal.Break => BreakStep,
                ASTSignal.Next => NextStep,
                ASTSignal.Exception => ExceptionStep,
                _ => throw new NotSupportedException()
            };
        }
    }

    /// <summary>
    /// Thread context with stacks and current instruction
    /// </summary>
    public class VMThread(Types.TypeManager Types)
    {
        private const int MaxFrameCount = 1_000_000;

        /// <summary>
        /// Parameters and local variables of all frames
        /// </summary>
        private readonly Memory.GenericStack _variableStack = new();

        /// <summary>
        /// Frames of the functions being called. Start is the index of the first variable, Parent is
        /// the index of the frame of the enclosing function, which is not necessarily the caller.
        /// A copy contains the variables kept by a function used as a value.
        /// </summary>
        private readonly List<(int Start, int Parent, bool IsCopy)> _frames = [];

        /// <summary>
        /// Adds a frame, taking the parameters from the evaluation stack
        /// </summary>
        internal void EnterFrame(AST.ASTVarContainer container, int parentHops)
            => AddFrame(container, _frames.Count == 0 ? -1 : FindFrame(parentHops));

        /// <summary>
        /// Adds a frame for a function defined in the main program, wherever it is called
        /// </summary>
        internal void EnterFrameFromMain(AST.ASTVarContainer container)
        {
            var main = _frames.Count - 1;
            while (_frames[main].Parent >= 0)
                main = _frames[main].Parent;
            AddFrame(container, main);
        }

        private void AddFrame(AST.ASTVarContainer container, int parent)
        {
            if (_frames.Count == MaxFrameCount)
                throw new RunException("Too many nested calls.") { Catchable = false };

            _frames.Add((_variableStack.Count, parent, false));
            for (int i = 0; i < container.Variables.Count; i++)
                _variableStack.Push(Value.Void);
            InitFrame(container);
        }

        /// <summary>
        /// Sets parameters from the evaluation stack and local variables to their default value
        /// </summary>
        private void InitFrame(AST.ASTVarContainer container)
        {
            var start = _frames[^1].Start;
            for (int i = container.Variables.Count - 1; i >= container.ParameterCount; i--)
                _variableStack.Poke(start + i, Value.DefaultFor(container.Variables[i].TypeId));
            for (int i = container.ParameterCount - 1; i >= 0; i--)
                _variableStack.Poke(start + i, _evaluationStack.Pop());
        }

        /// <summary>
        /// Removes the last frame
        /// </summary>
        internal void ExitFrame()
        {
            _variableStack.Truncate(_frames[^1].Start);
            _frames.RemoveAt(_frames.Count - 1);
        }

        /// <summary>
        /// Prepares the call of a function used as a value, with the variables it has kept
        /// </summary>
        internal void EnterFunctionValue(AST.ASTNode caller, Types.FunctionValue function, int returnStep)
        {
            for (int i = 0; i < function.Frames.Length; i++)
            {
                _frames.Add((_variableStack.Count, i == 0 ? -1 : _frames.Count - 1, true));
                foreach (var value in function.Frames[i])
                    _variableStack.Push(value);
            }
            EnterFrame(function.Function, 0);
            PushUnwind(caller, returnStep: returnStep);
        }

        internal void ExitFunctionValue(AST.ASTNode caller)
        {
            PopUnwind(caller);
            do
                ExitFrame();
            while (_frames.Count > 0 && _frames[^1].IsCopy);
        }

        internal ReadOnlySpan<Value> Arguments(int count)
            => _variableStack.Slice(_frames[^1].Start, count);

        /// <summary>
        /// Reads a variable that may not be defined yet
        /// </summary>
        internal Value PeekVariable(AST.Variable variable, int parentHops)
            => _variableStack.Peek(_frames[FindFrame(parentHops)].Start + variable.Index);

        private int FindFrame(int parentHops)
        {
            var index = _frames.Count - 1;
            for (int i = 0; i < parentHops; i++)
                index = _frames[index].Parent;
            return index;
        }

        internal Value ReadVariable(AST.Variable variable, int parentHops)
        {
            var value = _variableStack.Peek(_frames[FindFrame(parentHops)].Start + variable.Index);
            if (value.IsReference && value.Object == null)
                throw new RunException($"The variable '{variable.Name}' is used before its definition.");
            return value;
        }

        internal void WriteVariable(AST.Variable variable, int parentHops, Value value)
            => _variableStack.Poke(_frames[FindFrame(parentHops)].Start + variable.Index, value);

        private readonly List<UnwindHandler> _unwindStack = [];

        internal void PushUnwind(AST.ASTNode creator, int returnStep = -1, int breakStep = -1, int nextStep = -1, int exceptionStep = -1)
        {
            _unwindStack.Add(new UnwindHandler
            {
                Creator = creator,
                EvalDepth = _evaluationStack.Count,
                NodeDepth = _nodeStack.Count,
                ReturnStep = returnStep,
                BreakStep = breakStep,
                NextStep = nextStep,
                ExceptionStep = exceptionStep,
                FrameDepth = _frames.Count,
                ResourceDepth = _owned.Count
            });
        }
        
        internal void PopUnwind(AST.ASTNode creator)
        {
            if (_unwindStack.Count > 0 && _unwindStack[^1].Creator == creator)
                _unwindStack.RemoveAt(_unwindStack.Count - 1);
            else
                throw new InvalidOperationException();
        }

        /// <summary>
        /// Prepare a tail call: the current frame is reused with new parameters
        /// </summary>
        private void PrepareTailCall(AST.ASTFunction function)
        {
            InitFrame(function);
            RestoreHandler(ASTSignal.Return);
        }

        private void UnwindTo(ASTSignal kind)
        {
            var step = RestoreHandler(kind);
            (_currentNode, _) = _nodeStack.Pop();
            _nodeStep = step;
        }

        /// <summary>
        /// Restores the stacks as they were for the last handler of the signal,
        /// and returns the step to go to
        /// </summary>
        private int RestoreHandler(ASTSignal kind)
        {
            for (int i = _unwindStack.Count - 1; i >= 0; --i)
            {
                var handler = _unwindStack[i];
                var restoreStep = handler.GetStep(kind);
                if (restoreStep != -1)
                {
                    while (_nodeStack.Count > handler.NodeDepth + 1)
                        _nodeStack.Pop();
                    if (kind == ASTSignal.Exception)
                    {
                        while (_frames.Count > handler.FrameDepth)
                            ExitFrame();
                        while (_owned.Count > handler.ResourceDepth)
                            DisposeOwned(_owned[^1]);
                    }
                    _evaluationStack.Truncate(handler.EvalDepth);
                    _unwindStack.RemoveRange(i + 1, _unwindStack.Count - (i + 1));
                    return restoreStep;
                }
            }
            throw new InvalidOperationException();
        }

        /// <summary>
        /// Stack for node navigation
        /// </summary>
        private readonly Stack<(AST.ASTNode Node, int Step)> _nodeStack = new();

        /// <summary>
        /// Current node
        /// </summary>
        private AST.ASTNode? _currentNode;

        /// <summary>
        /// Step in current node
        /// </summary>
        private int _nodeStep;

        /// <summary>
        /// Stack for storing values in expressions
        /// </summary>
        private readonly Memory.GenericStack _evaluationStack = new();

        /// <summary>
        /// Current value of expression
        /// </summary>
        public Value Value = Value.Void;

        /// <summary>
        /// Stores current value to stack
        /// </summary>
        internal void PushValue() => _evaluationStack.Push(Value);

        /// <summary>
        /// Retrieves value from stack
        /// </summary>
        internal void PopValue() => Value = _evaluationStack.Pop();

        /// <summary>
        /// Setup execution with given AST node
        /// </summary>
        public void Start(AST.ASTNode node)
        {
            _currentNode = node;
            _nodeStep = 0;
            _variableStack.Clear();
            _frames.Clear();
            _unwindStack.Clear();
            _nodeStack.Clear();
            _evaluationStack.Clear();
            Value = Value.Void;
        }

        /// <summary>
        /// One step of execution through AST nodes
        /// </summary>
        public bool Step()
        {
            if (_currentNode != null)
            {
                ASTSignal signal;
                AST.ASTNode? nextNode;
                try
                {
                    (signal, nextNode) = _currentNode.Step(this, ref _nodeStep);
                }
                catch (RunException error) when (error.Catchable && _unwindStack.Exists(h => h.ExceptionStep >= 0))
                {
                    UnwindTo(ASTSignal.Exception);
                    Value = Value.FromString(error.Message);
                    return true;
                }
                switch (signal)
                {
                    case ASTSignal.Continue:
                        return true;

                    case ASTSignal.Done:
                        if (_nodeStack.Count > 0)
                        {
                            (_currentNode, _nodeStep) = _nodeStack.Pop();
                            return true;
                        }
                        else
                        {
                            _currentNode = null;
                            _nodeStep = 0;
                            return false;
                        }

                    case ASTSignal.Enter:
                        _nodeStack.Push((_currentNode, _nodeStep));
                        _currentNode = nextNode;
                        _nodeStep = 0;
                        return true;

                    case ASTSignal.TailCall:
                        var function = (AST.ASTFunction?)nextNode;
                        if (function == null)
                            throw new AST.Exceptions.MissingNodeException();
                        PrepareTailCall(function);
                        _currentNode = function;
                        _nodeStep = 0;
                        return true;

                    case ASTSignal.Jump:
                        _currentNode = nextNode;
                        _nodeStep = 0;
                        return true;

                    default:
                        UnwindTo(signal);
                        return true;
                }
            }
            else
                return false;
        }

        /// <summary>
        /// Stops the program as soon as possible. It can be called from another thread.
        /// </summary>
        public void Interrupt() => _isInterrupted = true;

        private volatile bool _isInterrupted;

        public void Run(AST.ASTNode program, bool verbose = false)
        {
            Start(program);
            RunSteps(verbose);
        }

        /// <summary>
        /// Runs something else while keeping the variables of the main program, which can have new ones
        /// </summary>
        internal void RunNext(AST.ASTMain main, AST.ASTNode next)
        {
            _currentNode = next;
            _nodeStep = 0;
            _unwindStack.Clear();
            _nodeStack.Clear();
            _evaluationStack.Clear();
            Value = Value.Void;
            if (_frames.Count == 0)
                _frames.Add((0, -1, false));
            // functions may have been interrupted by an error
            _frames.RemoveRange(1, _frames.Count - 1);
            _variableStack.Truncate(_mainVariableCount);
            AddMainVariables(main);
            RunSteps(verbose: false);
        }

        /// <summary>
        /// Defines a variable of the main program, between two calls to RunNext
        /// </summary>
        internal void DefineMainVariable(AST.ASTMain main, AST.Variable variable, Value value)
        {
            AddMainVariables(main);
            _variableStack.Poke(variable.Index, value);
        }

        private void AddMainVariables(AST.ASTMain main)
        {
            for (; _mainVariableCount < main.Variables.Count; _mainVariableCount++)
                _variableStack.Push(Value.DefaultFor(main.Variables[_mainVariableCount].TypeId));
        }

        private int _mainVariableCount;

        /// <summary>
        /// What must be closed even if the program is stopped by an error
        /// </summary>
        private readonly List<IDisposable> _owned = [];

        internal void Own(IDisposable resource) => _owned.Add(resource);

        internal void DisposeOwned(IDisposable resource)
        {
            _owned.Remove(resource);
            resource.Dispose();
        }

        private void RunSteps(bool verbose)
        {
            _isInterrupted = false;
            try
            {
                while (true)
                {
                    if (_isInterrupted)
                        throw new RunException("Interrupted.");
                    bool stepResult;
                    if (verbose)
                    {
                        var debugInfo = GetStateDebugInfo();
                        stepResult = Step();
                        Console.WriteLine($"{debugInfo} -> value {DebugValue(Value)}");
                    }
                    else
                        stepResult = Step();

                    if (!stepResult)
                        break;
                }
            }
            catch (RunException e) when (e.Position < 0 && _currentNode != null)
            {
                // what is native in "play" has no position, so the one of the call is given
                e.Position = _nodeStack.Select(n => n.Node).Prepend(_currentNode).FirstOrDefault(n => n.Position >= 0)?.Position ?? -1;
                throw;
            }
            finally
            {
                foreach (var resource in _owned.ToArray())
                    DisposeOwned(resource);
            }
        }

        public string DebugValue(Value value)
        {
            if (value.TypeId == Append.Types.TypeId.None)
                return "undefined";
            var typeDef = Types.GetTypeDef(value.TypeId);
            return typeDef.ToLiteral(value);
        }

        public string GetStateDebugInfo()
        {
            return $"[frames={_frames.Count}, unwind={_unwindStack.Count}, nodes={_nodeStack.Count}, evals={_evaluationStack.Count}] {_currentNode?.GetType()?.Name} at {_nodeStep}";
        }

    }
}

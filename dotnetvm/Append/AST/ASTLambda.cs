using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Function without name: "@a; @b => body", "(@a, @b) => body", "() => body". The type checker replaces it by an ASTMakeFunction.
    /// </summary>
    internal class ASTLambda(Parameter[] Parameters, ASTNode Body) : ASTNodeWithoutSubNodes
    {
        /// <summary>
        /// The type name is empty if it is to be deduced
        /// </summary>
        public Parameter[] Parameters { get; } = Parameters;
        public ASTNode Body { get; } = Body;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new Exceptions.UnresolvedCallException();

        /// <summary>
        /// Name of the parameter in "@.name", which cannot be the one of a variable
        /// </summary>
        internal const string FieldOwner = "@";

        /// <summary>
        /// "@.name", which only reads a field
        /// </summary>
        private bool IsFieldReader => Parameters is [{ Name: FieldOwner }];

        internal override string ToString(int surroundingPriority)
        {
            if (IsFieldReader)
                return Body.ToString(surroundingPriority);
            var parameters = Parameters.Length == 0 ? VoidTypeDef.VoidLitteral 
                : string.Join("; ", Parameters.Select(p => p.ToLambdaString()));
            return Operations.Brackets($"{parameters} => {Body.ToString(Operations.Priorty(Operations.Piping))}",
                Operations.Assignment.Split(' ')[0], surroundingPriority);
        }
    }

    /// <summary>
    /// Existing function used as a value: "'name'". The type checker replaces it by an ASTMakeFunction.
    /// </summary>
    internal class ASTFunctionRef(string FunctionName) : ASTNodeWithoutSubNodes
    {
        public string FunctionName { get; } = FunctionName;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new Exceptions.UnresolvedCallException();

        internal override string ToString(int surroundingPriority) => $"'{Operations.FunctionToString(FunctionName)}'";
    }

    /// <summary>
    /// Makes a value from a function, copying the variables it uses
    /// </summary>
    internal class ASTMakeFunction : ASTNodeWithoutSubNodes
    {
        private readonly ASTNode _source;

        public ASTFunction Function { get; }

        /// <summary>
        /// Function or program where the value is made
        /// </summary>
        public ASTVarContainer Container { get; }

        public bool IsLambda => _source is ASTLambda;

        /// <summary>
        /// Variables outside of the function that it uses, directly or by calling other functions
        /// </summary>
        internal Variable[] Captured { get; set; } = [];

        public ASTMakeFunction(ASTNode source, ASTFunction function, ASTVarContainer container, TypeId type)
        {
            _source = source;
            Function = function;
            Container = container;
            Type = type;
            Position = source.Position;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            var frames = new Value[Function.Depth][];
            for (int depth = 0; depth < frames.Length; depth++)
            {
                var size = 0;
                foreach (var variable in Captured)
                    if (variable.Container.Depth == depth)
                        size = Math.Max(size, variable.Index + 1);
                frames[depth] = size == 0 ? [] : new Value[size];
            }
            foreach (var variable in Captured)
                frames[variable.Container.Depth][variable.Index] = 
                    context.PeekVariable(variable, Container.Depth - variable.Container.Depth).Share();
            context.Value = Value.FromObject(new FunctionValue(Function, frames), Type);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => _source.ToString(surroundingPriority);
    }

    /// <summary>
    /// Call of a function contained in a variable or in a field: "a f b; c", "a record.f b; c"
    /// </summary>
    internal class ASTCallValue(ASTNode Function, ASTNode[] Parameters) : ASTNode
    {
        public ASTNode Function { get; internal set; } = Function;

        internal bool MayBeFallback { get; set; }
        internal override string? CalledFunctionName => Function.ToString();

        internal override int SubNodeCount => Parameters.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Parameters[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Parameters[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (MayBeFallback)
                return StepPossibleFallback(context, ref step);
            if (step > 0 && step <= Parameters.Length)
                context.PushValue(); // push previous parameter

            if (step <= Parameters.Length)
            {
                var nextNode = step < Parameters.Length ? Parameters[step] : Function;
                step++;
                return (ASTSignal.Enter, nextNode);
            }
            else if (step == Parameters.Length + 1)
            {
                var function = FunctionValue.Of(context.Value);
                step++;
                context.EnterFunctionValue(this, function, returnStep: step);
                return (ASTSignal.Enter, function.Function);
            }
            else
            {
                context.ExitFunctionValue(this);
                if (Type == TypeId.Void)
                    context.Value = Value.Void;
                return (ASTSignal.Done, null);
            }
        }

        // For (T?; T => T) and (T!; T => T), resolve the function before its
        // second argument. Only the native wrappers may skip that argument.
        private (ASTSignal, ASTNode?) StepPossibleFallback(VMThread context, ref int step)
        {
            switch (step++)
            {
                case 0:
                    return (ASTSignal.Enter, Parameters[0]);
                case 1:
                    context.PushValue();
                    return (ASTSignal.Enter, Function);
                case 2:
                    if (FunctionValue.Of(context.Value).Function.IsFallbackWrapper)
                    {
                        context.PopValue();
                        if (OutcomeTypeDef.GetValue((TagValue)context.Value.Object!) is not Value value)
                            return (ASTSignal.Jump, Parameters[1]);
                        context.Value = value;
                        return (ASTSignal.Done, null);
                    }
                    context.PushValue();
                    return (ASTSignal.Enter, Parameters[1]);
                case 3:
                    var second = context.Value;
                    context.PopValue();
                    var function = FunctionValue.Of(context.Value);
                    context.Value = second;
                    context.PushValue();
                    context.EnterFunctionValue(this, function, returnStep: step);
                    return (ASTSignal.Enter, function.Function);
                default:
                    context.ExitFunctionValue(this);
                    return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Function.ToString(), Parameters, surroundingPriority);
    }
}

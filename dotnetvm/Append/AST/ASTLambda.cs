using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Function without name: "@a; @b => body", "() => body". The type checker replaces it by an ASTMakeFunction.
    /// </summary>
    internal class ASTLambda((string Name, string TypeName)[] Parameters, ASTNode Body) : ASTNodeWithoutSubNodes
    {
        /// <summary>
        /// The type name is empty if it is to be deduced
        /// </summary>
        public (string Name, string TypeName)[] Parameters { get; } = Parameters;
        public ASTNode Body { get; } = Body;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new Exceptions.UnresolvedCallException();

        internal override string ToString(int surroundingPriority)
        {
            var parameters = Parameters.Length == 0 ? VoidTypeDef.VoidLitteral 
                : string.Join("; ", Parameters.Select(p => $"@{p.Name}" + (p.TypeName == "" ? "" : $": {Types.TypeName.RemoveChoiceBrackets(p.TypeName)}")));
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

        internal override string ToString(int surroundingPriority) => $"'{FunctionName}'";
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
    /// Call of a function contained in a variable: "a f b; c"
    /// </summary>
    internal class ASTCallValue(ASTReadVar Function, ASTNode[] Parameters) : ASTNode
    {
        internal override string? CalledFunctionName => Function.VarName;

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

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Function.VarName, Parameters, surroundingPriority);
    }
}

using Append.Types;

namespace Append.AST
{
    internal class ASTWriteVar(string VarName, ASTNode NewValue) : ASTNode
    {
        public string VarName { get; } = VarName;
        public Variable? Variable { get; set; }
        /// <summary>
        /// Number of levels to go up to find the function having the variable
        /// </summary>
        internal int ParentHops { get; set; }


        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            return NewValue;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            NewValue = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable == null)
                throw new Exceptions.UnresolvedVariableException();
            switch (step)
            {
                case 0:
                    step++;
                    return (ASTSignal.Enter, NewValue);

                default:
#if DEBUG
                    if (!context.Value.Matches(Variable.TypeId))
                        throw new Exceptions.InvalidValueTypeException();
#endif
                    context.WriteVariable(Variable, ParentHops, context.Value);
                    context.Value = Value.Void;
                    return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => $"{Parsing.Tokenizer.ToName(VarName)} := {NewValue.ToString(surroundingPriority)}";
    }
}

using Append.AST.Exceptions;
using Append.Types;

namespace Append.AST
{
    public class ASTReadVar(string VarName) : ASTNodeWithoutSubNodes
    {
        public string VarName { get; } = VarName;
        public Variable? Variable { get; set; }
        /// <summary>
        /// Number of levels to go up to find the function having the variable
        /// </summary>
        internal int ParentHops { get; set; }

        /// <summary>
        /// Whether the value is only looked at, without being kept. A list then does not
        /// need to be copied when the variable is modified afterwards.
        /// </summary>
        internal bool IsBorrowed { get; set; }


        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable == null)
                throw new UnresolvedVariableException();
            context.Value = context.ReadVariable(Variable, ParentHops);
            if (!IsBorrowed)
                context.Value.Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Parsing.Tokenizer.ToName(VarName);
    }
}

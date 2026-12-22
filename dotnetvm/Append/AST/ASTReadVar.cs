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


        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable == null)
                throw new UnresolvedVariableException();
            context.Value = context.ReadVariable(Variable, ParentHops);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => VarName;
    }
}

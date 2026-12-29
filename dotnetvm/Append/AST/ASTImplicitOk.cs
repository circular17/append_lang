using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Adds the tag #ok to a value returned without it, by a function returning "type?" or "type? | err"
    /// </summary>
    internal class ASTImplicitOk : ASTNode
    {
        private readonly Tag _tag;

        public ASTNode Returned { get; private set; }

        public ASTImplicitOk(ASTNode returned, TypeId type, Tag tag)
        {
            Returned = returned;
            Type = type;
            Position = returned.Position;
            _tag = tag;
        }

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            return Returned;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Returned = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Returned);
            }
            context.Value = Value.FromObject(new TagValue(_tag, context.Value), Type);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => Returned.ToString(surroundingPriority);
    }
}

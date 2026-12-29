using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Value of a type seen as another one that also accepts it
    /// </summary>
    internal class ASTConvert : ASTNodeWithOptionalSubNode
    {
        private readonly TypeId _valueType;
        private readonly Func<Value, Value>? _changeContent;
        private readonly Dictionary<TypeId, TypeId> _changes;

        /// <param name="type">Type of the node</param>
        /// <param name="valueType">Type that the value has inside of a choice, otherwise the same type</param>
        /// <param name="changes">Types to use instead, from the ones that the value can have in the original choice</param>
        /// <param name="changeContent">Changes also what the value contains, if it is needed</param>
        public ASTConvert(ASTNode converted, TypeId type, TypeId valueType, Dictionary<TypeId, TypeId> changes, 
            Func<Value, Value>? changeContent = null) : base(converted)
        {
            Type = type;
            Position = converted.Position;
            _valueType = valueType;
            _changes = changes;
            _changeContent = changeContent;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, SubNode);
            }
            var value = context.Value;
            context.Value = _changeContent != null ? _changeContent(value) 
                : new Value(_changes.GetValueOrDefault(value.TypeId, _valueType), value.Data, value.Object);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => SubNode!.ToString(surroundingPriority);
    }
}

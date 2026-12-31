using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Loop on the values of a list, a range or a flow, or on the pairs of a dictionary: "a loop @x { }", "a loop function". 
    /// The type checker creates it from an ASTLoop.
    /// </summary>
    internal class ASTEachLoop(ASTLoop Loop, Variable Item, Variable Source, Variable Index) : ASTNode
    {
        /// <summary>
        /// Value to compute once before the loop, with the variable that receives it, if the function to call 
        /// is not known in advance
        /// </summary>
        public (ASTNode Node, Variable Variable)? Function { get; init; }

        /// <summary>
        /// Body preceded by the definition of the captures, if there is a pattern
        /// </summary>
        public ASTNode? Entry { get; init; }

        /// <summary>
        /// Variable of the program that receives the index, or null if it is not used
        /// </summary>
        public Variable? IndexVariable { get; init; }

        internal override int SubNodeCount => Loop.SubNodeCount;
        internal override ASTNode GetSubNode(int index) => Loop.GetSubNode(index);
        internal override void SetSubNode(int index, ASTNode node) => Loop.SetSubNode(index, node);

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            switch (step)
            {
                case 0:
                    step++;
                    return (ASTSignal.Enter, GetSubNode(0));

                case 1:
                    context.WriteVariable(Source, 0, context.Value);
                    context.WriteVariable(Index, 0, Value.FromInt(0));
                    step++;
                    return Function == null ? (ASTSignal.Continue, null) : (ASTSignal.Enter, Function.Value.Node);

                case 2:
                    if (Function != null)
                        context.WriteVariable(Function.Value.Variable, 0, context.Value);
                    context.PushUnwind(this, breakStep: 4, nextStep: 3);
                    step++;
                    return (ASTSignal.Continue, null);

                case 3:
                    if (context.ReadVariable(Source, 0).Object is TagValue { Content.Object: FunctionValue pull })
                    {
                        step = 5;
                        context.EnterFunctionValue(this, pull, returnStep: step);
                        return (ASTSignal.Enter, pull.Function);
                    }
                    var index = context.ReadVariable(Index, 0).Data.Int;
                    if (!TryGetItem(context.ReadVariable(Source, 0), index, Item.TypeId, out var item))
                    {
                        step++;
                        return (ASTSignal.Continue, null);
                    }
                    context.WriteVariable(Item, 0, item);
                    NextIndex(context);
                    return (ASTSignal.Enter, Entry ?? GetSubNode(1));

                case 5:
                    // a flow gives its first value and the flow of the following ones, or #none
                    context.ExitFunctionValue(this);
                    if (((TagValue)context.Value.Object!).Content.Object is not TupleValue { Items: [var first, var rest] })
                    {
                        step = 4;
                        return (ASTSignal.Continue, null);
                    }
                    context.WriteVariable(Item, 0, first.Share());
                    context.WriteVariable(Source, 0, rest);
                    NextIndex(context);
                    step = 3;
                    return (ASTSignal.Enter, Entry ?? GetSubNode(1));

                default:
#if DEBUG
                    if (step != 4)
                        throw new Exceptions.InvalidStepException();
#endif
                    context.PopUnwind(this);
                    context.WriteVariable(Source, 0, Value.Void); // the list is not needed anymore
                    context.Value = Value.Void;
                    return (ASTSignal.Done, null);
            }
        }

        private void NextIndex(VMThread context)
        {
            var index = context.ReadVariable(Index, 0);
            if (IndexVariable != null)
                context.WriteVariable(IndexVariable, 0, index);
            context.WriteVariable(Index, 0, Value.FromInt(index.Data.Int + 1));
        }

        private static bool TryGetItem(Value source, long index, TypeId itemType, out Value item)
        {
            if (source.Object is RangeValue range)
            {
                item = Value.FromInt(range.Start + index);
                return index < range.Count;
            }
            if (source.Object is DictionaryValue dictionary)
            {
                item = index < dictionary.Count ? dictionary.GetPair((int)index, itemType) : default;
                return index < dictionary.Count;
            }
            var items = ListValue.Of(source).Items;
            var found = index < items.Count;
            item = found ? items[(int)index].Share() : default;
            return found;
        }

        internal override string ToString(int surroundingPriority) => Loop.ToString(surroundingPriority);
    }
}

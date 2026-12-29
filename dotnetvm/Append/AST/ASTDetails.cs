using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Text showing everything that a value contains, for the one who writes the program: "a details".
    /// It can also be written at once, giving back the value: "a inspect".
    /// </summary>
    internal class ASTDetails(ASTNode Operand, TypeManager Types, bool IsInspect) : ASTNode
    {
        public const string Details = "details";
        public const string Inspect = "inspect";

        public bool IsInspect { get; } = IsInspect;

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
            => index == 0 ? Operand : throw new IndexOutOfRangeException(nameof(index));
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Operand = node;
        }

        private class Progress(Value value, Func<TypeId, string> nameOf)
        {
            public Value Value { get; } = value;
            public ValueWriter Writer { get; } = new(value, nameOf);
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
            {
                step++;
                return (ASTSignal.Enter, Operand);
            }

            Progress progress;
            if (step == 1)
            {
                step++;
                progress = new Progress(context.Value, type => Types.GetTypeDef(type).Name);
            }
            else
            {
                context.ExitFunctionValue(this);
                var calculated = context.Value;
                context.PopValue();
                progress = (Progress)context.Value.Object!;
                progress.Writer.AddCalculated(calculated);
            }

            if (progress.Writer.Continue() is var (record, property))
            {
                context.Value = new Value(TypeId.Void, default, progress);
                context.PushValue();
                context.Value = record;
                context.PushValue();
                context.EnterFunctionValue(this, property, returnStep: step);
                return (ASTSignal.Enter, property.Function);
            }
            if (IsInspect)
                Console.WriteLine(progress.Writer.Text);
            context.Value = IsInspect ? progress.Value : Value.FromString(progress.Writer.Text);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(IsInspect ? Inspect : Details, [Operand], surroundingPriority);
    }
}

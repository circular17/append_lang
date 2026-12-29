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

        private class Progress(Value value, ValueWriter writer)
        {
            public Value Value { get; } = value;
            public ValueWriter Writer { get; } = writer;
            public TypeId CalculatedType { get; set; }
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
                progress = new Progress(context.Value, new ValueWriter(context.Value, Types, Operand.Type));
            }
            else
            {
                context.PopUnwind(this);
                context.ExitFrame();
                var calculated = context.Value;
                context.PopValue();
                progress = (Progress)context.Value.Object!;
                progress.Writer.AddCalculated(calculated, progress.CalculatedType);
            }

            if (progress.Writer.Continue() is var (record, function))
            {
                progress.CalculatedType = function.ReturnType;
                context.Value = new Value(TypeId.Void, default, progress);
                context.PushValue();
                context.Value = record.Share();
                context.PushValue();
                context.EnterFrameFromMain(function);
                context.PushUnwind(this, returnStep: step);
                return (ASTSignal.Enter, function);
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

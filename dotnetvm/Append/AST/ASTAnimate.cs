using Append.Parsing;
using Append.Drawings;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Shows in a window what a function gives according to the time and the size of the canvas: "f animate options"
    /// </summary>
    /// <param name="sizeType">Type of the second parameter of the function</param>
    internal class ASTAnimate(ASTNode function, ASTNode options, TypeId sizeType) : ASTNode
    {
        /// <summary>
        /// What is kept in the evaluation stack while the function is called
        /// </summary>
        private record Progress(IDrawingWindow Window, FunctionValue Function);

        private readonly ASTNode[] _parameters = [function, options];

        internal override string? CalledFunctionName => DrawingFunctions.Animate;

        internal override int SubNodeCount => _parameters.Length;
        internal override ASTNode GetSubNode(int index) => _parameters[index];
        internal override void SetSubNode(int index, ASTNode node) => _parameters[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            switch (step++)
            {
                case 0:
                    return (ASTSignal.Enter, _parameters[0]);

                case 1:
                    context.PushValue();
                    return (ASTSignal.Enter, _parameters[1]);

                case 2:
                    var options = context.Value;
                    context.PopValue();
                    var function = FunctionValue.Of(context.Value);
                    var window = DrawingFunctions.Open(GameFunctions.ReadOptions(options, isAnimated: true));
                    context.Own(window);
                    return NextImage(context, new Progress(window, function), ref step);

                default:
                    context.ExitFunctionValue(this);
                    var drawings = DrawingFunctions.ToDrawings(context.Value);
                    context.PopValue();
                    var progress = (Progress)context.Value.Object!;
                    progress.Window.Draw(drawings);
                    return NextImage(context, progress, ref step);
            }
        }

        private (ASTSignal, ASTNode?) NextImage(VMThread context, Progress progress, ref int step)
        {
            if (progress.Window.IsClosed)
            {
                context.DisposeOwned(progress.Window);
                context.Value = Value.Void;
                return (ASTSignal.Done, null);
            }
            step = 3;
            context.Value = new Value(TypeId.Void, default, progress);
            context.PushValue();
            context.Value = Value.FromFloat(progress.Window.Time);
            context.PushValue();
            var size = progress.Window.CanvasSize;
            context.Value = Value.FromObject(new TupleValue([Value.FromFloat(size.X), Value.FromFloat(size.Y)]), sizeType);
            context.PushValue();
            context.EnterFunctionValue(this, progress.Function, returnStep: step);
            return (ASTSignal.Enter, progress.Function.Function);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(DrawingFunctions.Animate, _parameters, surroundingPriority);
    }
}

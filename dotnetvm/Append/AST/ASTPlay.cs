using Append.Drawings;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Body of the function "start play {. draw, step }; options". For each image, "step" gives the new state 
    /// and "draw" shows it. The result is the last state.
    /// </summary>
    internal class ASTPlay(ASTNode[] parameters, Func<double, WindowInput, Value> makeInput) : ASTNode
    {
        /// <summary>
        /// What is kept in the evaluation stack while the functions are called
        /// </summary>
        private class Progress(IDrawingWindow window, FunctionValue draw, FunctionValue step, Value state)
        {
            public IDrawingWindow Window { get; } = window;
            public FunctionValue Draw { get; } = draw;
            public FunctionValue Step { get; } = step;
            public Value State { get; set; } = state;
            public double Time { get; set; } = window.Time;
        }

        private const int StepDone = 4;
        private const int DrawDone = 5;

        internal override int SubNodeCount => parameters.Length;
        internal override ASTNode GetSubNode(int index) => parameters[index];
        internal override void SetSubNode(int index, ASTNode node) => parameters[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step < parameters.Length)
            {
                if (step > 0)
                    context.PushValue();
                return (ASTSignal.Enter, parameters[step++]);
            }
            switch (step)
            {
                case StepDone:
                    context.ExitFunctionValue(this);
                    var state = context.Value.Share();
                    context.PopValue();
                    var progress = (Progress)context.Value.Object!;
                    progress.State = state;
                    return Call(context, progress, progress.Draw, [state], step = DrawDone);

                case DrawDone:
                    context.ExitFunctionValue(this);
                    var drawings = DrawingFunctions.ToDrawings(context.Value);
                    context.PopValue();
                    progress = (Progress)context.Value.Object!;
                    progress.Window.Draw(drawings);
                    return NextImage(context, progress, ref step);

                default:
                    var options = context.Value;
                    context.PopValue();
                    var game = RecordValue.Of(context.Value);
                    context.PopValue();
                    var start = context.Value.Share();
                    var window = DrawingFunctions.Open(GameFunctions.ReadOptions(options, isAnimated: true));
                    context.Own(window);
                    return NextImage(context, new Progress(window, FunctionValue.Of(Field(GameFunctions.Draw)), 
                        FunctionValue.Of(Field(GameFunctions.Step)), start), ref step);

                    Value Field(string name) => game.Items[Array.IndexOf(game.FieldNames, name)];
            }
        }

        private (ASTSignal, ASTNode?) NextImage(VMThread context, Progress progress, ref int step)
        {
            if (progress.Window.IsClosed)
            {
                context.DisposeOwned(progress.Window);
                context.Value = progress.State;
                return (ASTSignal.Done, null);
            }
            var time = progress.Window.Time;
            var input = makeInput(time - progress.Time, progress.Window.ReadInput());
            progress.Time = time;
            return Call(context, progress, progress.Step, [progress.State, input], step = StepDone);
        }

        private (ASTSignal, ASTNode?) Call(VMThread context, Progress progress, FunctionValue function, Value[] values, int returnStep)
        {
            context.Value = new Value(TypeId.Void, default, progress);
            context.PushValue();
            foreach (var value in values)
            {
                context.Value = value;
                context.PushValue();
            }
            context.EnterFunctionValue(this, function, returnStep);
            return (ASTSignal.Enter, function.Function);
        }

        internal override string ToString(int surroundingPriority)
            => Parsing.Operations.CallToString(GameFunctions.Play, parameters, surroundingPriority);
    }
}

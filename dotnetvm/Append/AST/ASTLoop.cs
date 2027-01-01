using Append.Types;

using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Loop while a condition is true, or on each value of a list or range: 
    /// "condition loop { }", "a loop @x { }", "a loop function", "a loop | pattern -> body"
    /// </summary>
    internal class ASTLoop(ASTNode Condition, ASTNode Body) : ASTNode
    {
        /// <summary>
        /// Name of the variable having the current value, or null if it is not used
        /// </summary>
        public string? Capture { get; init; }

        /// <summary>
        /// Gives names to what the current value contains: "a loop (@x, @y) { }", or null
        /// </summary>
        public Pattern? Pattern { get; init; }

        /// <summary>
        /// Name of the variable having the index of the current value: "a loop @x; @i { }", or null
        /// </summary>
        public string? IndexCapture { get; init; }

        /// <summary>
        /// Function to call with each value, or null if there is a block or cases. 
        /// The type checker replaces the body by the call.
        /// </summary>
        public ASTNode? Function { get; set; }

        /// <summary>
        /// Whether the loop follows a lambda without braces, although it may be meant to be inside: "a f @x => x loop ..."
        /// </summary>
        public bool IsAfterLambda { get; set; }

        internal const string BracesInLambda = "To have a loop inside a lambda, write braces around it: '=> { ... loop ... }'.";

        /// <summary>
        /// Advice to add to an error about what the loop applies to
        /// </summary>
        internal string LambdaHint => IsAfterLambda ? $" The lambda stops before 'loop'. {BracesInLambda}" : "";

        /// <summary>
        /// Whether the body consists of cases for the current value
        /// </summary>
        public bool HasCases => Body is ASTMatch { IsLoopBody: true };

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            return index == 0 ? Condition : Body;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            if (index == 0)
                Condition = node;
            else
                Body = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            switch (step)
            {
                case 0:
                    context.PushUnwind(this, breakStep: 3, nextStep: 1);
                    step++;
                    return (ASTSignal.Continue, null);

                case 1:
                    step++;
                    return (ASTSignal.Enter, Condition);

                case 2:
#if DEBUG
                    if (context.Value.TypeId != Types.TypeId.Bool)
                        throw new Exceptions.InvalidValueTypeException();
#endif
                    if (context.Value.Data.Bool)
                    {
                        step--;
                        return (ASTSignal.Enter, Body);
                    }
                    else
                    {
                        step++;
                        return (ASTSignal.Continue, null);
                    }

                default:
#if DEBUG
                    if (step != 3)
                        throw new Exceptions.InvalidStepException();
#endif
                    context.PopUnwind(this);
                    context.Value = Value.Void;
                    return (ASTSignal.Done, null);

            }
        }

        internal override string ToString(int surroundingPriority)
        {
            string conditionStr;
            if (Condition is ASTConst c && c.Value.TypeId == TypeId.Bool
                && c.Value.Data.Bool == true)
                conditionStr = "";
            else
                // without brackets, the loop would be in the last branch
                conditionStr = Condition is ASTIfElse ? $"({Condition}) " : $"{Condition.ToString(Operations.Priorty(Operations.Case))} ";

            if (HasCases)
                return $"{conditionStr}loop{Environment.NewLine}{Body}";
            if (Function != null)
                return $"{conditionStr}loop {Function.ToString(Operations.Priorty(Operations.Piping))}";
            var capture = Capture != null ? $"@{Capture} " : Pattern != null ? $"{Pattern} " : "";
            if (IndexCapture != null)
                capture = $"{(capture == "" ? "_" : capture.TrimEnd())}; @{IndexCapture} ";
            return $"{conditionStr}loop {capture}{Body.ToString(surroundingPriority)}";
        }
    }
}

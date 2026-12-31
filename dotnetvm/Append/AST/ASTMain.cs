namespace Append.AST
{
    public class ASTMain(ASTNode[] Instructions) : ASTVarContainer
    {
        public ASTNode[] Instructions { get; } = Instructions;

        /// <summary>
        /// Names that other files can use, or null if it is not a module
        /// </summary>
        internal string[]? Exports { get; init; }

        internal SourceFile.Use[] Uses { get; init; } = [];

        /// <summary>
        /// File containing the instructions, or null if there is no name to share with other files
        /// </summary>
        internal SourceFile? File { get; set; }

        /// <summary>
        /// Modules to run before the program, in this order. They define their variables in the same frame.
        /// </summary>
        internal ASTMain[] Modules { get; set; } = [];

        internal override int SubNodeCount => Instructions.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Instructions[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Instructions[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step == 0)
                context.EnterFrame(this, 0);

            if (step < Modules.Length)
            {
                var module = Modules[step];
                step++;
                return (ASTSignal.Enter, new ASTBlock(module.Instructions));
            }

            if (step < Modules.Length + Instructions.Length)
            {
                var nextNode = Instructions[step - Modules.Length];
                step++;
                return ASTBlock.EnterInstruction(context, nextNode);
            }
            else
            {
#if DEBUG
                if (step > Modules.Length + Instructions.Length)
                    throw new Exceptions.InvalidStepException();
#endif
                if (Instructions.Length == 0)
                    context.Value = Value.Void;
                context.ExitFrame();
                return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
            => string.Join(Environment.NewLine, [.. Exports == null ? Array.Empty<string>() : ["export " + (Exports.Length == 0 ? "()" 
                : string.Join(", ", Exports.Select(e => Parsing.Operations.IsOperator(e) ? $"'{e}'" : Parsing.Tokenizer.ToName(e))))], 
                .. Uses.Select(u => u.ToString()), .. Instructions.Select(i => i.ToString())]);
    }
}

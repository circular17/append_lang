using Append.Types;

namespace Append.AST
{
    internal class ASTDefineVar(string Name, string TypeName, ASTNode? InitialValue = null) : ASTNode
    {
        public string Name { get; } = Name;
        public string TypeName { get; } = TypeName;
        public ASTNode? InitialValue { get; set; } = InitialValue;
        /// <summary>
        /// Whether it is defined with "let" and not "var"
        /// </summary>
        public bool IsConstant { get; init; }
        internal Variable? Variable { get; set; }

        /// <summary>
        /// Whether the variable is a list, which is empty by default
        /// </summary>
        internal bool IsList { get; set; }

        /// <summary>
        /// Whether the variable is a dictionary, which is empty by default as well
        /// </summary>
        internal bool IsDictionary { get; set; }

        internal override int SubNodeCount => InitialValue == null ? 0 : 1;

        internal override ASTNode GetSubNode(int index)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            return InitialValue!;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            InitialValue = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable is null)
                throw new Exceptions.UnresolvedVariableException();
            switch (step)
            {
                case 0:
                    if (InitialValue == null)
                    {
                        context.WriteVariable(Variable, 0, IsList 
                            ? Value.FromObject(new ListValue(), Variable.TypeId)
                            : IsDictionary ? Value.FromObject(new DictionaryValue(), Variable.TypeId) : Value.DefaultFor(Variable.TypeId));
                        context.Value = Value.Void;
                        return (ASTSignal.Done, null);
                    }
                    else
                    {
                        step++;
                        return (ASTSignal.Enter, InitialValue);
                    }

                default:
#if DEBUG
                    if (step != 1)
                        throw new Exceptions.InvalidStepException();
#endif
                    context.WriteVariable(Variable, 0, context.Value);
                    context.Value = Value.Void;
                    return (ASTSignal.Done, null);
            }
        }

        internal override string ToString(int surroundingPriority)
        {
            return $"{(IsConstant ? "let" : "var")} {Parsing.Tokenizer.ToName(Name)}" + (TypeName == "" ? "" : $": {Types.TypeName.RemoveChoiceBrackets(TypeName)}") +
                (InitialValue == null ? "" : $" = {InitialValue}");
        }
    }
}

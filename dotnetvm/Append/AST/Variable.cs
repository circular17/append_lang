using Append.Types;

namespace Append.AST
{
    public enum VariableKind
    {
        /// <summary>
        /// Defined with "var"
        /// </summary>
        Variable,
        /// <summary>
        /// Defined with "let"
        /// </summary>
        Constant,
        Parameter,
        /// <summary>
        /// Defined with "@name" in a loop or in a pattern
        /// </summary>
        Capture
    }

    public class Variable(string name, string typeName, ASTVarContainer container, int index)
    {
        public string Name { get; } = name;
        public string TypeName { get; } = typeName;

        public TypeId TypeId { get; internal set; } = TypeId.None;

        /// <summary>
        /// Only the ones defined with "var" can be modified by the program
        /// </summary>
        public VariableKind Kind { get; internal set; }

        /// <summary>
        /// For a parameter without name, gives names to the values it contains
        /// </summary>
        internal Pattern? Pattern { get; init; }

        /// <summary>
        /// Function or program having the variable in its frame
        /// </summary>
        public ASTVarContainer Container { get; } = container;

        /// <summary>
        /// Position in the frame
        /// </summary>
        public int Index { get; } = index;

        public override string ToString()
            => Pattern is null or TypePattern ? $"{(Pattern == null ? Name : "_")}: {Types.TypeName.RemoveChoiceBrackets(TypeName)}" 
                : Pattern.ToString()!;
    }
}

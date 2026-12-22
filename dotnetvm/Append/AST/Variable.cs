using Append.Types;

namespace Append.AST
{
    public class Variable(string name, string typeName, ASTVarContainer container, int index)
    {
        public string Name { get; } = name;
        public string TypeName { get; } = typeName;

        public TypeId TypeId { get; internal set; } = TypeId.None;

        /// <summary>
        /// Function or program having the variable in its frame
        /// </summary>
        public ASTVarContainer Container { get; } = container;

        /// <summary>
        /// Position in the frame
        /// </summary>
        public int Index { get; } = index;

        public override string ToString()
            => $"{Name}: {TypeName}";
    }
}

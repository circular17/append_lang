using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Name given to a type: "type name = type" or "type name = #tag type | #tag"
    /// </summary>
    public class ASTTypeDef(string Name, (string? Tag, string? ContentTypeName)[] Possibilities)
        : ASTNodeWithoutSubNodes
    {
        public string Name { get; } = Name;

        /// <summary>
        /// Tags with the type of what they contain, if any. For a type that is not a tag, there is only the content.
        /// </summary>
        public (string? Tag, string? ContentTypeName)[] Possibilities { get; } = Possibilities;

        internal string[] TypeNames => [.. Possibilities.Select(p => 
            p.Tag == null ? p.ContentTypeName! : TagTypeDef.NameFor(p.Tag, p.ContentTypeName))];

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"type {Name} = " + string.Join(" | ", TypeNames);
    }
}

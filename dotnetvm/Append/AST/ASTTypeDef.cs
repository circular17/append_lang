namespace Append.AST
{
    /// <summary>
    /// Definition of a type: "type name = #tag field: type; field: type | #tag"
    /// </summary>
    public class ASTTypeDef(string Name, (string Name, (string Name, string TypeName)[] Fields)[] Tags)
        : ASTNodeWithoutSubNodes
    {
        public string Name { get; } = Name;
        public (string Name, (string Name, string TypeName)[] Fields)[] Tags { get; } = Tags;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"type {Name} = " + string.Join(" | ", Tags.Select(tag => 
                $"#{tag.Name} {string.Join("; ", tag.Fields.Select(f => $"{f.Name}: {f.TypeName}"))}".TrimEnd()));
    }
}

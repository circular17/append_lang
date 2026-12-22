namespace Append.Types
{
    /// <summary>
    /// One of the possibilities of a type, with the values it contains
    /// </summary>
    public class Tag(string name, (string Name, TypeId TypeId)[] fields)
    {
        public string Name { get; } = name;
        public (string Name, TypeId TypeId)[] Fields { get; } = fields;
    }

    /// <summary>
    /// Type defined by the program as a choice between tags
    /// </summary>
    public class TagTypeDef(string name) : TypeDef(name, [])
    {
        /// <summary>
        /// Set after the creation, because the fields can refer to the type itself
        /// </summary>
        public Tag[] Tags { get; internal set; } = [];

        public Tag? FindTag(string tagName) => Tags.FirstOrDefault(t => t.Name == tagName);

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}

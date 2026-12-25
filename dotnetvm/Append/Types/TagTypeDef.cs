namespace Append.Types
{
    /// <summary>
    /// Tag with what it contains. There is only one instance for a name and a type of content,
    /// so the same value can belong to several types: see <see cref="TypeManager.FindTag"/>
    /// </summary>
    public class Tag
    {
        public string Name { get; }
        /// <summary>
        /// Type of the value after the tag, or None
        /// </summary>
        public TypeId ContentType { get; }
        public bool HasContent => ContentType != TypeId.None;

        internal Tag(string name, TypeId contentType)
        {
            Name = name;
            ContentType = contentType;
        }
    }

    /// <summary>
    /// Type accepting one tag, or a choice between several ones and other types
    /// </summary>
    public class TagTypeDef(string name) : TypeDef(name, [])
    {
        /// <summary>
        /// Set after the creation, because the content can refer to the type itself
        /// </summary>
        public Tag[] Tags { get; internal set; } = [];

        /// <summary>
        /// Types that are accepted without tag, for a choice. A value then keeps its own type, to be recognized.
        /// </summary>
        public TypeId[] Others { get; internal set; } = [];

        internal bool IsChoice => Tags.Length + Others.Length > 1;

        public Tag? FindTag(string tagName) => Tags.FirstOrDefault(t => t.Name == tagName);

        public static string NameFor(string tagName, string? contentTypeName)
            => "#" + tagName + (contentTypeName == null ? "" : " " + contentTypeName);

        public static string NameForChoice(IEnumerable<string> typeNames) => $"({string.Join(" | ", typeNames.Select(TypeName.RemoveFunctionBrackets))})";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => NestedValue.ToText(value);
    }
}

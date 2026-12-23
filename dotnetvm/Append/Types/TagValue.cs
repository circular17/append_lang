namespace Append.Types
{
    /// <summary>
    /// Value of a type with tags
    /// </summary>
    public class TagValue(Tag tag, Value[] values)
    {
        public Tag Tag { get; } = tag;
        public Value[] Values { get; } = values;
    }
}

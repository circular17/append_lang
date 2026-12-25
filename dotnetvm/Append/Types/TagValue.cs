namespace Append.Types
{
    /// <summary>
    /// Tag with the value after it, which is void if there is none
    /// </summary>
    public class TagValue(Tag tag, Value content)
    {
        public Tag Tag { get; } = tag;
        public Value Content { get; } = content;
    }
}

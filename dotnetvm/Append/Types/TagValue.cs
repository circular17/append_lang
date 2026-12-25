namespace Append.Types
{
    /// <summary>
    /// Tag with the value after it, which is void if there is none
    /// </summary>
    public class TagValue(Tag tag, Value content) : ContainerValue
    {
        public Tag Tag { get; } = tag;
        public Value Content { get; internal set; } = content;

        /// <summary>
        /// This value if it can be modified, otherwise a copy
        /// </summary>
        internal TagValue ToModifiable()
            => IsShared ? new TagValue(Tag, Content.Share()) : this;
    }
}

namespace Append.Types
{
    /// <summary>
    /// Type of a value that can be missing: "type?" is either #ok value or #none, 
    /// "type!" is either #ok value or #err message
    /// </summary>
    public class OutcomeTypeDef : TagTypeDef
    {
        public const string OkTag = "ok";
        public const string NoneTag = "none";
        public const string ErrorTag = "err";
        public const string OptionalSuffix = "?";
        public const string FailableSuffix = "!";
        public static readonly string[] TagNames = [OkTag, NoneTag, ErrorTag];

        /// <summary>
        /// Type of the value when there is one. It can be void for an action that can fail.
        /// </summary>
        public TypeId ValueType { get; }

        /// <summary>
        /// Whether it can be an error, otherwise the value is optional
        /// </summary>
        public bool CanFail { get; }

        public Tag Ok => Tags[0];

        /// <summary>
        /// Tag when there is no value
        /// </summary>
        public Tag Missing => Tags[1];

        public OutcomeTypeDef(string valueTypeName, TypeId valueType, bool canFail)
            : base(valueTypeName + (canFail ? FailableSuffix : OptionalSuffix))
        {
            ValueType = valueType;
            CanFail = canFail;
            Tags = [
                new Tag(OkTag, valueType == TypeId.Void ? [] : [("value", valueType)]),
                canFail ? new Tag(ErrorTag, [("message", TypeId.String)]) : new Tag(NoneTag, [])
            ];
        }

        /// <summary>
        /// Value when there is one
        /// </summary>
        internal static Value? GetValue(TagValue outcome)
        {
            if (outcome.Tag.Name != OkTag)
                return null;
            return outcome.Values.Length == 0 ? Value.Void : outcome.Values[0].Share();
        }
    }
}

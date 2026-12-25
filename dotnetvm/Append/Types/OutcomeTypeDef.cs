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

        internal OutcomeTypeDef(TypeManager types, string valueTypeName, TypeId valueType, bool canFail)
            : base(TypeName.WithSuffix(valueTypeName, canFail ? FailableSuffix : OptionalSuffix))
        {
            ValueType = valueType;
            CanFail = canFail;
            Tags = [
                types.FindTag(OkTag, valueType == TypeId.Void ? TypeId.None : valueType),
                canFail ? types.FindTag(ErrorTag, TypeId.String) : types.FindTag(NoneTag, TypeId.None)
            ];
        }

        /// <summary>
        /// Value when there is one
        /// </summary>
        internal static Value? GetValue(TagValue outcome)
            => outcome.Tag.Name == OkTag ? outcome.Content.Share() : null;
    }
}

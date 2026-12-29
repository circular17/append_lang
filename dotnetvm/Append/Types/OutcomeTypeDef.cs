namespace Append.Types
{
    /// <summary>
    /// T? wraps its value in #ok. Adding err to a type keeps all its alternatives unchanged.
    /// </summary>
    public class OutcomeTypeDef : TagTypeDef
    {
        public const string OkTag = "ok";
        public const string NoneTag = "none";
        public const string ErrorTag = "err";
        public const string DoneTag = "done";
        public const string OptionalSuffix = "?";

        public TypeId ValueType { get; }
        public bool CanFail { get; }
        public bool Optional { get; }
        // For T? | err the tags are ordered #ok, #none, #err.
        public Tag Ok => Tags[0];
        public Tag Missing => Tags[^1];

        internal bool IsMissing(Tag tag)
            => tag == Missing || Optional && tag.Name == NoneTag;

        internal OutcomeTypeDef(TypeManager types, string valueTypeName, TypeId type, bool canFail)
            : base(canFail ? NameForChoice([type == TypeId.Void ? "#done" : TypeName.RemoveChoiceBrackets(valueTypeName), "err"])
                : TypeName.WithSuffix(valueTypeName, OptionalSuffix))
        {
            CanFail = canFail;
            ValueType = type;
            if (!canFail)
            {
                Optional = true;
                Tags = [types.FindTag(OkTag, type), types.FindTag(NoneTag, TypeId.None)];
                return;
            }

            var error = types.FindTag(ErrorTag, TypeId.String);
            if (type == TypeId.Void)
                Tags = [types.FindTag(DoneTag, TypeId.None), error];
            else if (types.GetTypeDef(type) is TagTypeDef choice)
            {
                Tags = [.. choice.Tags, error];
                Others = choice.Others;
                if (choice is OutcomeTypeDef { CanFail: false } optional)
                {
                    Optional = true;
                    ValueType = optional.ValueType;
                }
            }
            else
            {
                Tags = [error];
                Others = [type];
            }
        }

        // Untagged alternatives keep their concrete type, tags carry the containing choice.
        internal static Value AsChoice(Value value, TypeId type)
            => value.Object is TagValue ? new Value(type, value.Data, value.Object) : value;

        internal Value Unwrap(Value value) => ValueType == TypeId.Void ? Value.Void
            : Optional ? ((TagValue)value.Object!).Content.Share() : AsChoice(value, ValueType);
    }
}

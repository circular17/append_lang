namespace Append.Types
{
    /// <summary>
    /// Type that can be anything, in the definition of something generic. There is never a value of this type.
    /// </summary>
    public class OpaqueTypeDef(string freeName) : TypeDef(NameFor(freeName), [])
    {
        public string FreeName { get; } = freeName;

        public static string NameFor(string freeName) => "any " + freeName;

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => throw new NotSupportedException();
    }
}

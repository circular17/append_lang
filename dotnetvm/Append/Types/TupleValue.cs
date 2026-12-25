namespace Append.Types
{
    /// <summary>
    /// Values in a certain order. They cannot be changed separately.
    /// </summary>
    public class TupleValue(Value[] items) : ContainerValue
    {
        public Value[] Items { get; } = items;
    }

    /// <summary>
    /// Several values of possibly different types: "(type, type)"
    /// </summary>
    public class TupleTypeDef(string name, TypeId[] elementTypes) : TypeDef(name, elementTypes)
    {
        public TypeId[] ElementTypes => Parameters;

        public static string NameFor(IEnumerable<string> elementTypeNames) => $"({string.Join(", ", elementTypeNames.Select(TypeName.RemoveBrackets))})";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}

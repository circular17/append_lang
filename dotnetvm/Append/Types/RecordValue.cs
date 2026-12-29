namespace Append.Types
{
    /// <summary>
    /// Values with a name, which can be changed separately. They are in the order of the fields of the type.
    /// </summary>
    public class RecordValue(string[] fieldNames, Value[] items) : TupleValue(items)
    {
        public string[] FieldNames { get; } = fieldNames;

        /// <summary>
        /// This value if it can be modified, otherwise a copy
        /// </summary>
        internal RecordValue ToModifiable()
        {
            if (!IsShared)
                return this;
            foreach (var item in Items)
                item.Share();
            return new RecordValue(FieldNames, [.. Items]);
        }

        /// <summary>
        /// Record of a value, which can be after a tag
        /// </summary>
        internal static RecordValue Of(Value value)
            => (RecordValue)(value.Object is TagValue tag ? tag.Content.Object : value.Object)!;
    }

    /// <summary>
    /// Several values with a name: "{. name: type, name => type }", where "=>" is for the calculated ones. Two types with the same fields
    /// have them in the same order, whatever the order in which they are written.
    /// </summary>
    public class RecordTypeDef(string name, string[] fieldNames, TypeId[] fieldTypes, bool[] isCalculated) : TypeDef(name, fieldTypes)
    {
        public string[] FieldNames { get; } = fieldNames;
        public TypeId[] FieldTypes => Parameters;

        public bool[] IsCalculated { get; } = isCalculated;

        public static string NameFor(IEnumerable<(string Name, string TypeName, bool IsCalculated)> fields)
            => $"{{. {string.Join(", ", fields.Select(f => f.IsCalculated ? $"{f.Name} => {TypeName.RemoveChoiceBrackets(f.TypeName)}" 
                : $"{f.Name}: {TypeName.RemoveBrackets(f.TypeName)}"))} }}";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}

namespace Append.Types
{
    /// <summary>
    /// Integers from a start to an end, included or not: "1..=10", "0..&lt;10"
    /// </summary>
    public record RangeValue(long Start, long End, bool IsEndIncluded)
    {
        public const string Included = "..=";
        public const string Excluded = "..<";

        public long Count
        {
            get
            {
                if (End == Number.Infinity)
                    return Number.Infinity;
                var count = (Int128)End - Start + (IsEndIncluded ? 1 : 0);
                return count <= 0 ? 0 : count > long.MaxValue ? long.MaxValue : (long)count;
            }
        }

        internal static RangeValue Of(Value value) => (RangeValue)value.Object!;

        internal static Value At(Value range, long index, OutcomeTypeDef optional, TypeId result)
        {
            var values = Of(range);
            return Value.FromObject(index >= 0 && index < values.Count && index < Number.Infinity - Math.Max(values.Start, 0)
                ? new TagValue(optional.Ok, Value.FromInt(values.Start + index))
                : new TagValue(optional.Missing, Value.Void), result);
        }

        /// <summary>
        /// Any of the values, with the same probability
        /// </summary>
        internal static Value Random(Value range)
        {
            var values = Of(range);
            if (values.Count == 0)
                throw new RunException($"There is no number to choose, as the range {values} is empty.");
            if (values.End == Number.Infinity)
                throw new RunException($"A random number cannot be chosen in the range {values}, as it has no end.");
            return Value.FromInt(System.Random.Shared.NextInt64(values.Start, values.IsEndIncluded ? values.End + 1 : values.End));
        }

        internal static Value ToList(Value range, TypeId listType)
        {
            var values = Of(range);
            if (values.Count > Array.MaxLength)
                throw new RunException("The range is too long to be a list.");
            var items = new Value[values.Count];
            for (long i = 0; i < values.Count; i++)
                items[i] = Value.FromInt(values.Start + i);
            return Value.FromObject(new ListValue(items), listType);
        }

        public override string ToString() => $"{Start}{(IsEndIncluded ? Included : Excluded)}{IntTypeDef.Format(End)}";
    }

    public class RangeTypeDef() : TypeDef("range", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}

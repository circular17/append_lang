using System.Globalization;

namespace Append.Types
{
    public class IntTypeDef()
        : TypeDef("int", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
        {
            if (long.TryParse(text, CultureInfo.InvariantCulture, out var value))
            {
                if (TypeManager.IsRefType(typeId))
                    return Value.FromObject(value, typeId);
                else
                {
                    if (typeId != TypeId.Int)
                        throw new Exception("Incorrect type id");
                    else
                        return Value.FromInt(value);
                }
                    
            }
            else
                throw new Exception($"Integer litteral expected ({long.MinValue}..{long.MaxValue})");
        }

        public static long GetValue(Value value)
        {
            if (value.IsReference)
                return (long)value.Object!;
            else
                return value.Data.Int;
        }

        public override string ToLiteral(Value value)
        {
            return Format(GetValue(value));
        }

        public static string Format(long value)
            => Number.IsFinite(value) ? value.ToString(CultureInfo.InvariantCulture) : Number.NameOf(Number.ToFloat(value));
    }
}

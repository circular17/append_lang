using System.Globalization;

namespace Append.Types
{
    public class FloatTypeDef()
        : TypeDef("float", [])
    {
        public override Value MakeValueFromLiteral(TypeId typeId, string text)
        {
            if (double.TryParse(text, CultureInfo.InvariantCulture, out var value))
            {
                if (TypeManager.IsRefType(typeId))
                    return Value.FromObject(value, typeId);
                else
                {
                    if (typeId != TypeId.Float)
                        throw new Exception("Incorrect type id");
                    else
                        return Value.FromFloat(value);
                }
            }
            else
                throw new Exception($"Float litteral expected ({double.MinValue}..{double.MaxValue})");
        }

        public static double GetValue(Value value)
        {
            if (value.IsReference)
                return (double)value.Object!;
            else
                return value.Data.Float;
        }

        public override string ToLiteral(Value value)
        {
            return Format(GetValue(value));
        }

        /// <summary>
        /// Text of a float, always distinct from an integer ("4.0")
        /// </summary>
        public static string Format(double value)
        {
            if (!double.IsFinite(value))
                return Number.NameOf(value);
            var text = value.ToString(CultureInfo.InvariantCulture);
            return text.IndexOfAny(['.', 'E']) < 0 ? text + ".0" : text;
        }
    }
}

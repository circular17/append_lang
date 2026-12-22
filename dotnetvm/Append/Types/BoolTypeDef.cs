namespace Append.Types
{
    public class BoolTypeDef()
        : TypeDef("bool", [])
    {
        public static readonly string[] BoolLitterals = ["no", "yes"];

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
        {
            bool value;
            if (text == BoolLitterals[0])
                value = false;
            else if (text == BoolLitterals[1])
                value = true;
            else
                throw new Exception("Bool litteral expected (" + string.Join(", ", BoolLitterals) + ")");

            if (TypeManager.IsRefType(typeId))
                return Value.FromObject(value, typeId);
            else
            {
                if (typeId != TypeId.Bool)
                    throw new Exception("Incorrect type id");
                else
                    return Value.FromBool(value);
            }
        }

        public static bool GetValue(Value value)
        {
            if (value.IsReference)
                return (bool)value.Object!;
            else
                return value.Data.Bool;
        }

        public override string ToLiteral(Value value)
        {
            return GetValue(value) ? BoolLitterals[1] : BoolLitterals[0];
        }
    }
}


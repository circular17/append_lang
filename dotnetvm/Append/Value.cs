using Append.Types;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Append
{
    public struct Value(TypeId typeId, Data64 data, object? obj = null)
    {
        public readonly TypeId TypeId = typeId;
        public Data64 Data = data;

        /// <summary>
        /// Content of a reference type, managed by the .NET garbage collector
        /// </summary>
        public readonly object? Object = obj;

        public static Value Void => new(TypeId.Void, new Data64());

        public static Value FromBool(bool value)
            => new(TypeId.Bool, new Data64 { Bool = value });

        public static Value FromInt(long value)
            => new(TypeId.Int, new Data64 { Int = value });

        public static Value FromFloat(double value)
            => new(TypeId.Float, new Data64 { Float = value });

        /// <summary>
        /// Special values like inf are in the data, and there is then no object
        /// </summary>
        public static Value FromDecimal(decimal value)
            => new(TypeId.Decimal, new Data64(), value);

        public static Value FromCodepoint(long code)
            => new(TypeId.Codepoint, new Data64 { Int = code });

        public static Value FromString(string value)
            => FromObject(value, TypeId.String);

        public static Value FromObject(object obj, TypeId Type)
            => new(Type, new Data64(), obj);

        /// <summary>
        /// Value of a variable before it is defined. There is none for a type with tags, a tuple or a record.
        /// </summary>
        public static Value DefaultFor(TypeId Type)
            => Type == TypeId.String ? FromString("") : Type == TypeId.Bytes ? BytesValue.ToValue(default) : Type == TypeId.Decimal ? FromDecimal(0)
                : Type == TypeId.Percent ? PercentNumber.FromDecimal(FromDecimal(0))
                : Type == TypeId.Angle ? AngleNumber.FromDecimal(FromDecimal(0)) : new(Type, new Data64());

        /// <summary>
        /// Tells that the value is going to be used in several places
        /// </summary>
        internal readonly Value Share()
        {
            if (Object is ContainerValue container)
                container.IsShared = true;
            return this;
        }

        /// <summary>
        /// Whether the value may be of this type. A value can keep a type that is more precise than 
        /// the one it is seen as, when it is in a list or a tuple, or when there is a choice.
        /// </summary>
        internal readonly bool Matches(TypeId type)
            => TypeId == type || TypeManager.IsRefType(type) && type > TypeId.Bytes;

        public readonly bool IsReference => TypeManager.IsRefType(TypeId);

        public override readonly string ToString()
        {
            return TypeId switch
            {
                TypeId.Void => VoidTypeDef.VoidLitteral,
                TypeId.Bool => BoolTypeDef.BoolLitterals[Data.Bool ? 1 : 0],
                TypeId.Int => IntTypeDef.Format(Data.Int),
                TypeId.Float => FloatTypeDef.Format(Data.Float),
                TypeId.Decimal => DecimalNumber.Format(this),
                TypeId.Percent => PercentNumber.Format(this),
                TypeId.Angle => AngleNumber.Format(this),
                TypeId.Codepoint => CodepointTypeDef.Format(Data.Int),
                TypeId.String => (string)Object!,
                TypeId.Range or TypeId.Drawing or TypeId.Bytes => Object!.ToString()!,
                _ when Object is FunctionValue => "<function>",
                _ when Object is TagValue or TupleValue or ListValue or DictionaryValue => NestedValue.ToText(this),
                _ => IsReference ? "<ref>" : "<const>",
            };
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct Data64
    {
        [FieldOffset(0)] public bool Bool;
        [FieldOffset(0)] public long Int;
        [FieldOffset(0)] public double Float;
    }
}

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

        public static Value FromString(string value)
            => FromObject(value, TypeId.String);

        public static Value FromObject(object obj, TypeId Type)
            => new(Type, new Data64(), obj);

        /// <summary>
        /// Value of a variable before it is defined. There is none for a type with tags or a tuple.
        /// </summary>
        public static Value DefaultFor(TypeId Type)
            => Type == TypeId.String ? FromString("") : new(Type, new Data64());

        /// <summary>
        /// Tells that the value is going to be used in several places
        /// </summary>
        internal readonly Value Share()
        {
            if (Object is ListValue list)
                list.IsShared = true;
            return this;
        }

        /// <summary>
        /// Whether the value is suitable for this type. Inside a list or a tuple, a value with a tag 
        /// may keep a type that is more precise than the one it is seen as.
        /// </summary>
        internal readonly bool Matches(TypeId type)
            => TypeId == type || TypeManager.IsRefType(type) && Object is TagValue or TupleValue or ListValue or FunctionValue;

        public readonly bool IsReference => TypeManager.IsRefType(TypeId);

        public override readonly string ToString()
        {
            return TypeId switch
            {
                TypeId.Void => VoidTypeDef.VoidLitteral,
                TypeId.Bool => BoolTypeDef.BoolLitterals[Data.Bool ? 1 : 0],
                TypeId.Int => Data.Int.ToString(CultureInfo.InvariantCulture),
                TypeId.Float => FloatTypeDef.Format(Data.Float),
                TypeId.String => (string)Object!,
                TypeId.Range => Object!.ToString()!,
                _ when Object is FunctionValue => "<function>",
                _ when Object is TagValue or TupleValue or ListValue => NestedValue.ToText(this),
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

using Append.AST;

namespace Append.Types
{
    internal delegate Value NativeImplementation(ReadOnlySpan<Value> args);

    /// <summary>
    /// Optional .NET implementations. An unrecognized signature keeps its checked Append body.
    /// </summary>
    internal static class NativeOptimizations
    {
        public static NativeImplementation? Find(ASTFunction function, TypeManager types)
        {
            var name = function.Name;
            TypeId[] args = [.. function.Parameters.Select(p => p.TypeId)];
            var result = function.ReturnType;
            if (args.Length == 0)
                return null;

            var first = args[0];
            var source = types.GetTypeDef(first);
            if (first is TypeId.Int or TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle
                && result == first && args.All(t => t == first))
                return (name, args.Length) switch
                {
                    ("abs", 1) => a => Abs(a[0]),
                    ("min", 2) => a => Min(a[0], a[1]),
                    ("max", 2) => a => Max(a[0], a[1]),
                    ("clamp", 3) => a => Less(a[2], a[1]) ? Number.FromName(Number.UndefinedName, first)
                        : Min(Max(a[0], a[1]), a[2]),
                    _ => null
                };

            if (name == "isEmpty" && args.Length == 1 && result == TypeId.Bool)
                return source switch
                {
                    ListTypeDef => a => Value.FromBool(ListValue.Of(a[0]).Items.Count == 0),
                    DictionaryTypeDef => a => Value.FromBool(DictionaryValue.Of(a[0]).Count == 0),
                    RangeTypeDef => a => Value.FromBool(RangeValue.Of(a[0]).Count == 0),
                    StringTypeDef => a => Value.FromBool(StringTypeDef.GetValue(a[0]).Length == 0),
                    _ => null
                };

            if (name == "at" && args.Length == 2 && types.GetTypeDef(args[1]) is TagTypeDef
                { IsChoice: false, Tags: [{ Name: "end", ContentType: TypeId.Int }] }
                && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false } item
                && (source is ListTypeDef values && values.ElementType == item.ValueType
                    || first == TypeId.String && item.ValueType == TypeId.Codepoint))
                return a => Indexing.AtEnd(a[0], a[1], item, result);

            if (name is "first" or "last" && args.Length == 1
                && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false } optional)
            {
                bool last = name == "last";
                if (source is ListTypeDef list && optional.ValueType == list.ElementType)
                    return a => ListValue.At(a[0], last ? ListValue.Of(a[0]).Items.Count - 1 : 0, optional, result);
                if (first == TypeId.String && optional.ValueType == TypeId.Codepoint)
                    return a => TextFunctions.FirstOrLast(a[0], last, optional, result);
            }

            if (source is ListTypeDef xs && args.Length == 2)
            {
                if (args[1] == xs.ElementType)
                {
                    if (name == "has" && result == TypeId.Bool)
                        return a => ListValue.Has(a[0], a[1]);
                    if (name == "without" && result == first)
                        return a => ListValue.Without(a[0], a[1]);
                }
                if (args[1] == TypeId.Int && result == first)
                    return name switch
                    {
                        "take" => a => ListValue.TakeOrSkip(a[0], a[1], take: true, last: false),
                        "skip" => a => ListValue.TakeOrSkip(a[0], a[1], take: false, last: false),
                        "takeLast" => a => ListValue.TakeOrSkip(a[0], a[1], take: true, last: true),
                        "skipLast" => a => ListValue.TakeOrSkip(a[0], a[1], take: false, last: true),
                        "dropAt" => a => ListValue.DropAt(a[0], a[1]),
                        _ => null
                    };
            }

            if (args is [TypeId.String, TypeId.Int] && result == TypeId.String)
                return name switch
                {
                    "takeLast" => a => TextFunctions.TakeOrSkipLast(a[0], a[1], take: true),
                    "skipLast" => a => TextFunctions.TakeOrSkipLast(a[0], a[1], take: false),
                    _ => null
                };

            if (types.GetTypeDef(result) is OutcomeTypeDef { CanFail: true, Optional: false } outcome)
            {
                if (name == "readLines" && args is [TypeId.String]
                    && types.GetTypeDef(outcome.ValueType) is ListTypeDef { ElementType: TypeId.String })
                    return a => TextFile.ReadLines(a[0], outcome, result);
                if (name == "writeLines" && args is [_, TypeId.String] && outcome.ValueType == TypeId.Void
                    && source is ListTypeDef { ElementType: TypeId.String })
                    return a => TextFile.WriteLines(a[0], a[1], outcome, result);
            }
            return null;
        }

        private static bool Less(Value a, Value b) => a.TypeId switch
        {
            TypeId.Int => Number.IsLess(a.Data.Int, b.Data.Int),
            TypeId.Float => a.Data.Float < b.Data.Float,
            _ => DecimalNumber.IsLess(a, b)
        };

        // Preserve the choice of operand on ties (including signed zero) and propagate undef.
        private static Value Min(Value a, Value b) => Less(a, b) || Number.IsUndefined(a) ? a : b;
        private static Value Max(Value a, Value b) => Less(a, b) || Number.IsUndefined(b) ? b : a;

        private static Value Abs(Value x)
        {
            if (x.TypeId == TypeId.Float)
                return Value.FromFloat(Math.Abs(x.Data.Float));
            if (x.TypeId == TypeId.Int)
                return x.Data.Int < 0 ? Value.FromInt(Number.Negate(x.Data.Int)) : x;
            if (!DecimalNumber.IsLess(x, Value.FromDecimal(0)))
                return x;
            var positive = DecimalNumber.Negate(x);
            return new Value(x.TypeId, positive.Data, positive.Object);
        }
    }
}

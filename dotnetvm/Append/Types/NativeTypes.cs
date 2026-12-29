using Append.AST;
using Append.Drawings;

namespace Append.Types
{
    internal class NativeTypes
    {
        public static void AddNativeTypes(TypeManager typeManager, Scope scope)
        {
            var voidType = new VoidTypeDef();
            var boolType = new BoolTypeDef();
            var intType = new IntTypeDef();
            var floatType = new FloatTypeDef();
            var stringType = new StringTypeDef();

            RegisterType(typeManager, scope, TypeId.Void, voidType);
            RegisterType(typeManager, scope, TypeId.Bool, boolType);
            RegisterType(typeManager, scope, TypeId.Int, intType);
            RegisterType(typeManager, scope, TypeId.Float, floatType);
            RegisterType(typeManager, scope, TypeId.Codepoint, new CodepointTypeDef());
            RegisterType(typeManager, scope, TypeId.Decimal, new DecimalTypeDef());
            RegisterType(typeManager, scope, TypeId.Percent, new PercentTypeDef());
            RegisterType(typeManager, scope, TypeId.Angle, new AngleTypeDef());

            RegisterType(typeManager, scope, TypeId.BoxedBool, boolType);
            RegisterType(typeManager, scope, TypeId.BoxedInt, intType);
            RegisterType(typeManager, scope, TypeId.BoxedFloat, floatType);
            RegisterType(typeManager, scope, TypeId.String, stringType);
            RegisterType(typeManager, scope, TypeId.Range, new RangeTypeDef());
            RegisterType(typeManager, scope, TypeId.Drawing, new DrawingTypeDef());

            foreach (var operation in BinaryIntrinsic.BinaryIntrinsics)
                AddIntrinsic(typeManager, scope, operation.Name, [operation.LeftType, operation.RightType],
                    operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));

            foreach (var operation in UnaryIntrinsic.UnaryIntrinsics)
                AddIntrinsic(typeManager, scope, operation.Name, [operation.OperandType],
                    operation.ResultType, p => new ASTUnaryIntrinsic(p[0], operation));

            foreach (var type in new[] { TypeId.Bool, TypeId.Int, TypeId.Float, TypeId.Decimal, TypeId.Percent, TypeId.Angle, TypeId.Codepoint, TypeId.String })
                AddDetails(typeManager, scope, type);
            AddCommonFunctions(typeManager, scope, TypeId.Range);
            AddCommonFunctions(typeManager, scope, TypeId.Drawing);
            AddUnary(typeManager, scope, new("count", TypeId.Range, r => Value.FromInt(RangeValue.Of(r).Count), TypeId.Int));
            AddUnary(typeManager, scope, new("isEmpty", TypeId.Range, r => Value.FromBool(RangeValue.Of(r).Count == 0), TypeId.Bool));
            AddBinary(typeManager, scope, new(RangeValue.Included, TypeId.Int, TypeId.Int, 
                (start, end) => MakeRange(start, end, true), TypeId.Range));
            AddBinary(typeManager, scope, new(RangeValue.Excluded, TypeId.Int, TypeId.Int, 
                (start, end) => MakeRange(start, end, false), TypeId.Range));
        }

        /// <param name="pairs">Types of two numbers: an int and a float can be mixed</param>
        public static void AddDirection(TypeManager typeManager, Scope scope, TypeId[] pairs)
        {
            foreach (var pair in pairs)
                AddUnary(typeManager, scope, new(Direction, pair, p =>
                {
                    var items = ((TupleValue)p.Object!).Items;
                    return AngleNumber.Direction(ToFloat(items[0]), ToFloat(items[1]));
                }, TypeId.Angle));

            static double ToFloat(Value number) => number.TypeId == TypeId.Int ? Number.ToFloat(number.Data.Int) : number.Data.Float;
        }

        public const string Direction = "direction";

        public static void AddDrawingFunctions(TypeManager typeManager, Scope scope, TypeId list, TypeId color, TypeId[] pairs, 
            TypeId[] animations)
        {
            foreach (var animation in animations)
                AddIntrinsic(typeManager, scope, DrawingFunctions.Animate, [pairs[0], animation], TypeId.Void, 
                    p => new ASTAnimate(p[0], p[1]));
            foreach (var operation in DrawingFunctions.MakeBinary(list, color, pairs))
                AddBinary(typeManager, scope, operation);
            foreach (var operation in DrawingFunctions.MakeUnary(list))
                AddUnary(typeManager, scope, operation);
        }

        private static Value MakeRange(Value start, Value end, bool isEndIncluded)
        {
            var (first, last) = (start.Data.Int, end.Data.Int);
            if (!Number.IsFinite(first))
                throw new RunException($"A range cannot start with {start}.");
            if (last == Number.Undefined)
                throw new RunException($"A range cannot end with {end}.");
            return Value.FromObject(new RangeValue(first, last, isEndIncluded), TypeId.Range);
        }

        private static void AddUnary(TypeManager typeManager, Scope scope, UnaryIntrinsic operation)
            => AddIntrinsic(typeManager, scope, operation.Name, [operation.OperandType],
                operation.ResultType, p => new ASTUnaryIntrinsic(p[0], operation));

        private static void AddBinary(TypeManager typeManager, Scope scope, BinaryIntrinsic operation)
            => AddIntrinsic(typeManager, scope, operation.Name, [operation.LeftType, operation.RightType],
                operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));

        /// <summary>
        /// Adds the functions of a type of list
        /// </summary>
        /// <param name="optional">Type of an element that can be missing</param>
        public static void AddListFunctions(TypeManager typeManager, Scope scope, TypeId type, 
            TypeId element, TypeId optional, OutcomeTypeDef optionalDefinition)
        {
            Value GetItem(Value list, long index)
            {
                var items = ListValue.Of(list).Items;
                return Value.FromObject(index >= 0 && index < items.Count
                    ? new TagValue(optionalDefinition.Ok, items[(int)index].Share())
                    : new TagValue(optionalDefinition.Missing, Value.Void), optional);
            }

            AddCommonFunctions(typeManager, scope, type);
            AddUnary(typeManager, scope, new("count", type, l => Value.FromInt(ListValue.Of(l).Items.Count), TypeId.Int));
            AddUnary(typeManager, scope, new("isEmpty", type, l => Value.FromBool(ListValue.Of(l).Items.Count == 0), TypeId.Bool));
            AddUnary(typeManager, scope, new("first", type, l => GetItem(l, 0), optional));
            AddUnary(typeManager, scope, new("last", type, l => GetItem(l, ListValue.Of(l).Items.Count - 1), optional));
            AddBinary(typeManager, scope, new("at", type, TypeId.Int, (l, i) => GetItem(l, i.Data.Int), optional));
            AddBinary(typeManager, scope, new("has", type, element, ListValue.Has, TypeId.Bool));
            AddBinary(typeManager, scope, new("without", type, element, ListValue.Without, type));
            AddBinary(typeManager, scope, new("dropAt", type, TypeId.Int, ListValue.DropAt, type));
            AddBinary(typeManager, scope, new("++", type, type, ListValue.Concat, type));
            AddBinary(typeManager, scope, new("take", type, TypeId.Int, ListValue.Take, type));
            AddBinary(typeManager, scope, new("skip", type, TypeId.Int, ListValue.Skip, type));
            AddBinary(typeManager, scope, new("takeLast", type, TypeId.Int, ListValue.TakeLast, type));
            AddBinary(typeManager, scope, new("skipLast", type, TypeId.Int, ListValue.SkipLast, type));
            if (element == TypeId.Int)
                AddUnary(typeManager, scope, new("list", TypeId.Range, r => RangeValue.ToList(r, type), type));
            else if (element == TypeId.Codepoint)
                AddUnary(typeManager, scope, new("codes", TypeId.String, s => TextFunctions.ToCodes(s, type), type));
            else if (element == TypeId.String)
            {
                AddUnary(typeManager, scope, new("chars", TypeId.String, s => TextFunctions.ToCharacters(s, type), type));
                AddBinary(typeManager, scope, new("split", TypeId.String, TypeId.String, (s, by) => TextFunctions.Split(s, by, type), type));
                AddBinary(typeManager, scope, new("split", TypeId.String, TypeId.Codepoint, (s, by) => TextFunctions.Split(s, by, type), type));
            }
            if (element == TypeId.String)
                AddUnary(typeManager, scope, new("combinePath", type, TextFile.CombinePath, TypeId.String));
            if (element is TypeId.Codepoint or TypeId.String)
                AddBinary(typeManager, scope, new("join", type, TypeId.String, TextFunctions.Join, TypeId.String));
        }

        /// <summary>
        /// Adds the functions of a type of dictionary
        /// </summary>
        /// <param name="keys">Type of the list of the keys</param>
        /// <param name="values">Type of the list of the values</param>
        public static void AddDictionaryFunctions(TypeManager typeManager, Scope scope, TypeId type, 
            DictionaryTypeDef definition, TypeId keys, TypeId values)
        {
            static Value MakeList(IEnumerable<Value> items, TypeId type)
                => Value.FromObject(new ListValue([.. items.Select(i => i.Share())]), type);

            AddCommonFunctions(typeManager, scope, type);
            AddUnary(typeManager, scope, new("count", type, d => Value.FromInt(DictionaryValue.Of(d).Count), TypeId.Int));
            AddUnary(typeManager, scope, new("isEmpty", type, d => Value.FromBool(DictionaryValue.Of(d).Count == 0), TypeId.Bool));
            AddUnary(typeManager, scope, new("keys", type, d => MakeList(DictionaryValue.Of(d).Keys, keys), keys));
            AddUnary(typeManager, scope, new("values", type, d => MakeList(DictionaryValue.Of(d).Values, values), values));
            AddBinary(typeManager, scope, new("has", type, definition.KeyType, 
                (d, key) => Value.FromBool(DictionaryValue.Of(d).Contains(key)), TypeId.Bool));
            AddBinary(typeManager, scope, new("without", type, definition.KeyType, DictionaryValue.Without, type));
            AddBinary(typeManager, scope, new("++", type, type, DictionaryValue.Concat, type));
        }

        /// <summary>
        /// Adds the functions that are available for all types containing other values
        /// </summary>
        public static void AddCommonFunctions(TypeManager typeManager, Scope scope, TypeId type)
        {
            foreach (var operation in new BinaryIntrinsic[] {
                new("=", type, type, (l, r) => Value.FromBool(NestedValue.AreEqual(l, r)), TypeId.Bool),
                new("!=", type, type, (l, r) => Value.FromBool(!NestedValue.AreEqual(l, r)), TypeId.Bool) })
                AddIntrinsic(typeManager, scope, operation.Name, [type, type],
                    operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));

            foreach (var operation in new UnaryIntrinsic[] {
                new("string", type, UnaryIntrinsic.ToText, TypeId.String),
                new("print", type, UnaryIntrinsic.Print, TypeId.Void) })
                AddIntrinsic(typeManager, scope, operation.Name, [type],
                    operation.ResultType, p => new ASTUnaryIntrinsic(p[0], operation));
            AddDetails(typeManager, scope, type);
        }

        /// <summary>
        /// Adds the functions showing everything, which are available for all types
        /// </summary>
        public static void AddDetails(TypeManager typeManager, Scope scope, TypeId type)
        {
            AddIntrinsic(typeManager, scope, ASTDetails.Details, [type], TypeId.String, p => new ASTDetails(p[0], typeManager, IsInspect: false));
            AddIntrinsic(typeManager, scope, ASTDetails.Inspect, [type], type, p => new ASTDetails(p[0], typeManager, IsInspect: true));
        }

        /// <summary>
        /// Each fallback removes one alternative. For T? | err, default leaves T | err and recover leaves T?.
        /// </summary>
        public static void AddFallbacks(TypeManager types, Scope scope, TypeId type, OutcomeTypeDef outcome,
            TypeId afterDefault, TypeId afterRecover)
        {
            void Add(string name, TypeId result) => AddIntrinsic(types, scope, name, [type, outcome.ValueType], result,
                p => new ASTFallback(name, p, outcome));
            if (outcome.Optional)
                Add(ASTFallback.Default, afterDefault);
            if (outcome.CanFail)
                Add(ASTFallback.Recover, afterRecover);
        }

        public static void AddOutcomeFunctions(TypeManager typeManager, Scope scope, TypeId type, OutcomeTypeDef definition)
        {
            if (definition.CanFail)
                AddFileFunctions(typeManager, scope, type, definition);
            if (definition.ValueType == TypeId.Void)
                return;
            AddFallbacks(typeManager, scope, type, definition, definition.ValueType, definition.ValueType);

            if (!definition.CanFail && definition.ValueType == TypeId.String)
                AddUnary(typeManager, scope, new("ask", TypeId.String, q => Value.FromObject(TextFunctions.Ask(q) is Value answer
                    ? new TagValue(definition.Ok, answer) : new TagValue(definition.Missing, Value.Void), type), type));

            if (!definition.CanFail && definition.ValueType == TypeId.Codepoint)
            {
                Value ToOptional(Value? code) => Value.FromObject(code != null 
                    ? new TagValue(definition.Ok, code.Value) : new TagValue(definition.Missing, Value.Void), type);
                AddBinary(typeManager, scope, new("at", TypeId.String, TypeId.Int, (s, i) => ToOptional(TextFunctions.At(s, i.Data.Int)), type));
                AddUnary(typeManager, scope, new("first", TypeId.String, s => ToOptional(TextFunctions.At(s, 0)), type));
                AddUnary(typeManager, scope, new("last", TypeId.String, s => ToOptional(TextFunctions.Last(s)), type));
                AddUnary(typeManager, scope, new("codepoint", TypeId.Int, n => ToOptional(TextFunctions.FromNumber(n.Data.Int)), type));
            }

            if (!definition.CanFail && definition.ValueType is TypeId.Int or TypeId.Float or TypeId.Decimal)
            {
                Value ToOptional(Value? number) => Value.FromObject(number != null 
                    ? new TagValue(definition.Ok, number.Value) : new TagValue(definition.Missing, Value.Void), type);
                (string Name, Func<Value, Value?> Parse, Func<Value, Value, Value?> ParseWithCulture) = definition.ValueType switch
                {
                    TypeId.Int => ("parseInt", TextFunctions.ParseInt, CultureFormat.ParseInt),
                    TypeId.Float => ("parseFloat", TextFunctions.ParseFloat, CultureFormat.ParseFloat),
                    _ => ("parseDecimal", (Func<Value, Value?>)DecimalNumber.Parse, (Func<Value, Value, Value?>)CultureFormat.ParseDecimal)
                };
                AddUnary(typeManager, scope, new(Name, TypeId.String, s => ToOptional(Parse(s)), type));
                AddBinary(typeManager, scope, new(Name, TypeId.String, TypeId.String, 
                    (s, culture) => ToOptional(ParseWithCulture(s, culture)), type));
            }

            if (!definition.CanFail && definition.ValueType is TypeId.Int or TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle)
                AddUnary(typeManager, scope, new(Finite, definition.ValueType, n => Value.FromObject(n.TypeId switch
                {
                    TypeId.Float => double.IsFinite(n.Data.Float),
                    TypeId.Decimal or TypeId.Percent or TypeId.Angle => DecimalNumber.IsFinite(n),
                    _ => Number.IsFinite(n.Data.Int)
                } ? new TagValue(definition.Ok, n) : new TagValue(definition.Missing, Value.Void), type), type));
        }

        /// <summary>
        /// Adds the functions on files giving this type: "string | err", "[string] | err" or "#done | err"
        /// </summary>
        private static void AddFileFunctions(TypeManager typeManager, Scope scope, TypeId type, OutcomeTypeDef definition)
        {
            if (definition.ValueType == TypeId.String)
                AddUnary(typeManager, scope, new("readText", TypeId.String, p => TextFile.ReadText(p, definition, type), type));
            else if (definition.ValueType == TypeId.Void)
            {
                AddBinary(typeManager, scope, new("writeText", TypeId.String, TypeId.String, (t, p) => TextFile.WriteText(t, p, definition, type), type));
                if (scope.TryFindType(ListTypeDef.NameFor("string"), out var lines))
                    AddBinary(typeManager, scope, new("writeLines", lines.RefTypeId, TypeId.String, (l, p) => TextFile.WriteLines(l, p, definition, type), type));
            }
            else if (typeManager.GetTypeDef(definition.ValueType) is ListTypeDef { ElementType: TypeId.String })
                AddUnary(typeManager, scope, new("readLines", TypeId.String, p => TextFile.ReadLines(p, definition, type), type));
        }

        internal const string Finite = "finite";

        private static void AddIntrinsic(TypeManager typeManager, Scope scope, string name,
            TypeId[] parameterTypes, TypeId resultType, Func<ASTNode[], ASTNode> intrinsic)
        {
            var function = new ASTFunction(name, 
                [.. parameterTypes.Select((type, i) => ($"p{i}", typeManager.GetTypeDef(type).Name))],
                returnTypeName: typeManager.GetTypeDef(resultType).Name)
            {
                Intrinsic = intrinsic,
                ReturnType = resultType
            };
            for (int i = 0; i < parameterTypes.Length; i++)
                function.Variables[i].TypeId = parameterTypes[i];
            scope.AddFunction(function);
        }

        private static void RegisterType(TypeManager typeManager, Scope scope, TypeId typeId, TypeDef typeDef)
        {
            if (TypeManager.IsRefType(typeId))
                typeManager.AddRefType(typeId, typeDef);
            else
                typeManager.AddValueType(typeId, typeDef);

            scope.AddType(typeId, typeDef);
        }
    }
}

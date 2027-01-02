using Append.AST;
using Append.Drawings;
using Append.Web;

namespace Append.Types
{
    /// <summary>
    /// Implementations of the primitives declared in stdlib. Check the contract even
    /// for the opaque model of a generic function, before running any user code.
    /// </summary>
    internal static class NativeBindings
    {
        public static Func<ASTNode[], ASTNode> Bind(ASTFunction function, TypeManager types)
        {
            var name = function.Name;
            TypeId[] args = [.. function.Parameters.Select(p => p.TypeId)];
            var result = function.ReturnType;

            if (result == TypeId.None)
                throw new CompileException($"Declare the return type of the native function '{name}'.", function.Position);

            if (name == "at" && args is [TypeId.Range, TypeId.Int]
                && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false, ValueType: TypeId.Int } found)
                return Binary((range, i) => RangeValue.At(range, i.Data.Int, found, result));
            if (name == "random" && args is [] && result == TypeId.Float)
                return _ => new ASTNullaryIntrinsic(name, () => Value.FromFloat(Random.Shared.NextDouble()));
            if (name == "random" && args is [TypeId.Range] && result == TypeId.Int)
                return Unary(RangeValue.Random);

            if (result == TypeId.Drawing && args is [var first, var second] && DrawingFunctions.Find(name, first, second, types) is { } draw)
                return Binary(draw);
            if (args is [var drawings, _] && types.GetTypeDef(drawings) is ListTypeDef { ElementType: TypeId.Drawing })
            {
                if (name == "show" && result == TypeId.Void)
                    return Binary(DrawingFunctions.Show);
                if (name == "svg" && result == TypeId.String)
                    return Binary(DrawingFunctions.ToSvg);
            }
            if (name == DrawingFunctions.Animate && args is [var scene, _] && result == TypeId.Void
                && types.GetTypeDef(scene) is FunctionTypeDef { Parameters: [TypeId.Float, var sizeType] })
                return p => new ASTAnimate(p[0], p[1], sizeType);
            if (name == GameFunctions.Play && args is [var state, var functions, _] && state == result && types.GetTypeDef(functions) is RecordTypeDef game)
                return GameFunctions.Bind(types, game);

            if (name == Rounding.Name && args is [var number, .. var rounding] && number is TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle
                && (rounding is [TypeId.Int] or [] || rounding is [.. [] or [TypeId.Int], var mode] && IsChoice(mode, Rounding.Modes))
                && result == (rounding is not [TypeId.Int, ..] && number is TypeId.Float or TypeId.Decimal ? TypeId.Int : number))
                return p => new ASTNativeCall(name, p, values => Rounding.Round(values, result));

            if (name == "slice" && args is [var source, TypeId.Range] && source == result
                && (source is TypeId.String or TypeId.Bytes || types.GetTypeDef(source) is ListTypeDef))
                return Binary(Indexing.Slice);

            if (name == "bytes" && result == TypeId.Bytes)
            {
                if (args is [TypeId.String])
                    return Unary(BytesValue.Parse);
                if (args is [var numbers] && types.GetTypeDef(numbers) is ListTypeDef { ElementType: TypeId.Int })
                    return Unary(BytesValue.FromList);
                if (args is [TypeId.Int or TypeId.Decimal, ..] && IsIntegerFormat())
                    return p => new ASTNativeCall(name, p, BinaryInteger.Write);
            }
            if (name == "join" && args is [var parts, TypeId.Bytes] && result == TypeId.Bytes
                && types.GetTypeDef(parts) is ListTypeDef { ElementType: TypeId.Bytes })
                return Binary(BytesValue.Join);
            if (name == "encode" && args is [TypeId.String, var encoding] && result == TypeId.Bytes && IsChoice(encoding, "utf8", "ascii", "latin1"))
                return Binary(BytesValue.Encode);
            if (args is [TypeId.Bytes, ..])
                switch (name, args, result)
                {
                    case ("count", [_], TypeId.Int):
                        return Unary(BytesValue.Count);
                    case ("++", [_, TypeId.Bytes], TypeId.Bytes):
                        return Binary(BytesValue.Concat);
                    case ("list", [_], _) when types.GetTypeDef(result) is ListTypeDef { ElementType: TypeId.Int }:
                        return Unary(bytes => BytesValue.ToList(bytes, result));
                    case ("at", [_, TypeId.Int], _) when types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false, ValueType: TypeId.Int } optional:
                        return Binary((bytes, i) => BytesValue.At(bytes, i, optional, result));
                    case ("decode", [_, var decoded], _) when IsChoice(decoded, "utf8", "ascii", "latin1") 
                        && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false, ValueType: TypeId.String } text:
                        return Binary((bytes, from) => BytesValue.Decode(bytes, from, text, result));
                    case ("int", _, TypeId.Int) when IsIntegerFormat():
                        return p => new ASTNativeCall(name, p, BinaryInteger.ReadInt);
                    case ("decimal", _, TypeId.Decimal) when IsIntegerFormat():
                        return p => new ASTNativeCall(name, p, BinaryInteger.ReadDecimal);
                }

            if (name == WebFunctions.Fill && args is [TypeId.String, var inserted] && types.GetTypeDef(inserted) is DictionaryTypeDef
                && types.GetTypeDef(result) is TagTypeDef { Tags: [{ Name: "html", ContentType: TypeId.String } html] })
                return Binary((text, values) => WebFunctions.FillHtml(text, values, html, result));

            if (name == ASTRecordToDictionary.Name && args is [var record] 
                && types.GetTypeDef(result) is DictionaryTypeDef { Parameters: [TypeId.String, _] })
                return p => new ASTRecordToDictionary(p[0], record, result);

            if (name == ASTJson.Format && args is [var written] && result == TypeId.String)
                return p => new ASTJson(p[0], isParsing: false, written, result, types);
            if (name == ASTJson.Parse && args is [TypeId.String] && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: true } read)
                return p => new ASTJson(p[0], isParsing: true, read.ValueType, result, types);

            if (name == "pathInside" && args is [var names, TypeId.String] && types.GetTypeDef(names) is ListTypeDef { ElementType: TypeId.String }
                && types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false, ValueType: TypeId.String } inside)
                return Binary((parts, folder) => Value.FromObject(TextFile.FindInside(StringTypeDef.GetValue(folder), 
                    [.. ListValue.Of(parts).Items.Select(StringTypeDef.GetValue)]) is string path 
                        ? new TagValue(inside.Ok, Value.FromString(path)) : new TagValue(inside.Missing, Value.Void), result));

            if (args is [var xs, ..] && types.GetTypeDef(xs) is ListTypeDef list)
            {
                var element = list.ElementType;
                switch (name, args, result)
                {
                    case ("count", [_], TypeId.Int):
                        return Unary(value => Value.FromInt(ListValue.Of(value).Items.Count));
                    case ("at", [_, TypeId.Int], _) when types.GetTypeDef(result) is OutcomeTypeDef { CanFail: false } optional
                        && optional.ValueType == element:
                        return Binary((value, i) => ListValue.At(value, i.Data.Int, optional, result));
                    case ("combinePath", [_], TypeId.String) when element == TypeId.String:
                        return Unary(TextFile.CombinePath);
                }

                if (result == xs && name == "++" && args is [_, var other] && other == xs)
                    return Binary(ListValue.Concat);
                if (result == xs && name == "slice" && args is [_, TypeId.Int, TypeId.Int])
                    return p => new ASTTernaryIntrinsic(name, p, ListValue.Slice);
            }

            if (types.GetTypeDef(result) is OutcomeTypeDef { CanFail: true, Optional: false } outcome)
            {
                var value = outcome.ValueType;
                if (name == "readText" && args is [TypeId.String] && value == TypeId.String)
                    return Unary(path => TextFile.ReadText(path, outcome, result));
                if (name == "readBytes" && args is [TypeId.String] && value == TypeId.Bytes)
                    return Unary(path => TextFile.ReadBytes(path, outcome, result));
                if (name == "writeBytes" && args is [TypeId.Bytes, TypeId.String] && value == TypeId.Void)
                    return Binary((bytes, path) => TextFile.WriteBytes(bytes, path, outcome, result));
                if (name == WebFunctions.Serve && args is [var answer, TypeId.Int] && value == TypeId.Void && types.GetTypeDef(answer) is FunctionTypeDef { Parameters.Length: 1 } responder)
                    return WebFunctions.Bind(types, responder.Parameters[0], outcome, result);
                if (name == WebFunctions.Serve && args is [var start, var next, TypeId.Int] && value == TypeId.Void 
                    && types.GetTypeDef(next) is FunctionTypeDef { Parameters: [var given, var request] } && given == start)
                    return WebFunctions.Bind(types, request, outcome, result);
                if (name == "writeText" && args is [TypeId.String, TypeId.String] && value == TypeId.Void)
                    return Binary((text, path) => TextFile.WriteText(text, path, outcome, result));
            }

            throw new CompileException($"No native implementation for {function}.", function.Position);

            bool IsChoice(TypeId type, params string[] names)
                => types.GetTypeDef(type) is TagTypeDef { Others: [] } choice && choice.Tags.All(t => !t.HasContent)
                    && choice.Tags.Select(t => t.Name).ToHashSet().SetEquals(names);

            bool IsIntegerFormat() => args is [_, TypeId.Int, var sign, var order] 
                && IsChoice(sign, "signed", "unsigned") && IsChoice(order, "little", "big");

            Func<ASTNode[], ASTNode> Unary(Func<Value, Value> apply)
            {
                var op = new UnaryIntrinsic(name, args[0], apply, result);
                return p => new ASTUnaryIntrinsic(p[0], op);
            }

            Func<ASTNode[], ASTNode> Binary(Func<Value, Value, Value> apply)
            {
                var op = new BinaryIntrinsic(name, args[0], args[1], apply, result);
                return p => new ASTBinaryIntrinsic(p[0], p[1], op);
            }
        }
    }
}

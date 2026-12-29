using Append.AST;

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
            bool IsStrings(TypeId id) => types.GetTypeDef(id) is ListTypeDef { ElementType: TypeId.String };

            if (result == TypeId.None)
                throw new CompileException($"Declare the return type of the native function '{name}'.", function.Position);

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
                    case ("has", [_, var item], TypeId.Bool) when item == element:
                        return Binary(ListValue.Has);
                    case ("combinePath", [_], TypeId.String) when element == TypeId.String:
                        return Unary(TextFile.CombinePath);
                }

                if (result == xs)
                    switch (name, args)
                    {
                        case ("without", [_, var item]) when item == element: return Binary(ListValue.Without);
                        case ("++", [_, var other]) when other == xs: return Binary(ListValue.Concat);
                        case ("dropAt", [_, TypeId.Int]): return Binary(ListValue.DropAt);
                        case ("take", [_, TypeId.Int]): return Binary(ListValue.Take);
                        case ("skip", [_, TypeId.Int]): return Binary(ListValue.Skip);
                        case ("takeLast", [_, TypeId.Int]): return Binary(ListValue.TakeLast);
                        case ("skipLast", [_, TypeId.Int]): return Binary(ListValue.SkipLast);
                    }
            }

            if (types.GetTypeDef(result) is OutcomeTypeDef { CanFail: true, Optional: false } outcome)
            {
                var value = outcome.ValueType;
                if (name == "readText" && args is [TypeId.String] && value == TypeId.String)
                    return Unary(path => TextFile.ReadText(path, outcome, result));
                if (name == "readLines" && args is [TypeId.String] && IsStrings(value))
                    return Unary(path => TextFile.ReadLines(path, outcome, result));
                if (name == "writeText" && args is [TypeId.String, TypeId.String] && value == TypeId.Void)
                    return Binary((text, path) => TextFile.WriteText(text, path, outcome, result));
                if (name == "writeLines" && args is [var lines, TypeId.String] && IsStrings(lines) && value == TypeId.Void)
                    return Binary((text, path) => TextFile.WriteLines(text, path, outcome, result));
            }

            throw new CompileException($"No native implementation for {function}.", function.Position);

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

using Append.AST;

namespace Append.Types
{
    /// <summary>
    /// Type of a function used as a value: "(type; type => type)", "(() => type)"
    /// </summary>
    public class FunctionTypeDef(string name, TypeId[] parameters, TypeId returnType) : TypeDef(name, parameters)
    {
        public TypeId ReturnType { get; } = returnType;

        public static string NameFor(IReadOnlyCollection<string> parameterNames, string returnTypeName)
            => $"({(parameterNames.Count == 0 ? VoidTypeDef.VoidLitteral : string.Join("; ", parameterNames))} => {returnTypeName})";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }

    /// <summary>
    /// Function with the values of the variables it uses outside of it, as they were when it was created.
    /// There is one array for each enclosing function, starting from the main program.
    /// </summary>
    public class FunctionValue(ASTFunction function, Value[][] frames)
    {
        public ASTFunction Function { get; } = function;
        internal Value[][] Frames { get; } = frames;

        internal static FunctionValue Of(Value value) => (FunctionValue)value.Object!;
    }

    /// <summary>
    /// Calculation of a field, having the record as a parameter
    /// </summary>
    internal class PropertyValue(ASTFunction function, Value[][] frames) : FunctionValue(function, frames)
    {
        public override string ToString() => "...";
    }
}

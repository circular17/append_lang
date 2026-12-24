using Append.AST;

namespace Append.Types
{
    /// <summary>
    /// Type of a function used as a value: "(type; type -> type)", "(() -> type)"
    /// </summary>
    public class FunctionTypeDef(string name, TypeId[] parameters, TypeId returnType) : TypeDef(name, parameters)
    {
        public TypeId ReturnType { get; } = returnType;

        public static string NameFor(IReadOnlyCollection<string> parameterNames, string returnTypeName)
            => $"({(parameterNames.Count == 0 ? VoidTypeDef.VoidLitteral : string.Join("; ", parameterNames))} -> {returnTypeName})";

        /// <summary>
        /// Gets the names of the types from a name given by <see cref="NameFor"/>
        /// </summary>
        internal static (string[] ParameterNames, string ReturnTypeName) Split(string name)
        {
            List<string> names = [];
            int depth = 0, start = 1;
            for (int i = 1; i < name.Length - 1; i++)
            {
                if (name[i] is '(' or '[')
                    depth++;
                else if (name[i] is ')' or ']')
                    depth--;
                else if (depth == 0 && (name[i] == ';' || name[i] == '-'))
                {
                    names.Add(name[start..i].Trim());
                    start = i + (name[i] == ';' ? 1 : 2);
                }
            }
            return (names is [VoidTypeDef.VoidLitteral] ? [] : [.. names], name[start..^1].Trim());
        }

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
}

namespace Append.AST
{
    /// <summary>
    /// Name given to a type or to a choice between several ones: "type name = type | type"
    /// </summary>
    public class ASTTypeDef(string Name, string[] TypeNames) : ASTNodeWithoutSubNodes
    {
        public string Name { get; } = Name;
        public string[] TypeNames { get; } = TypeNames;

        /// <summary>
        /// Names of the types to choose, for a generic type: "type T-name = ..."
        /// </summary>
        public string[] FreeNames { get; init; } = [];

        /// <summary>
        /// Functions of the calculated fields: "type name = {. name: type, name -> type => calculation }"
        /// </summary>
        internal ASTFunction[] Calculations { get; init; } = [];

        /// <summary>
        /// Functions giving the default values of the fields: "type name = {. name: type = value }"
        /// </summary>
        internal ASTFunction[] Defaults { get; init; } = [];

        /// <summary>
        /// Whether it is different from the other types with the same data, instead of being just a name
        /// </summary>
        internal bool IsDistinct => Calculations.Length + Defaults.Length > 0 || IsRecursive;

        /// <summary>
        /// Whether it is a record containing itself. It is then identified by its name, as its content cannot be written entirely.
        /// </summary>
        internal bool IsRecursive { get; set; }

        /// <summary>
        /// For a type made from a generic one, definition of the latter and types that are chosen
        /// </summary>
        internal (ASTTypeDef Generic, Dictionary<string, Types.TypeId> Choice)? Origin { get; init; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"type {string.Concat(FreeNames.Select(n => n + "-"))}{Name} = " + (!IsDistinct ? string.Join(" | ", TypeNames)
                : $"{{. {string.Join(", ", [.. Types.TypeName.SplitFields(TypeNames[0]).Select(f => FieldToString(f.Name, f.TypeName)), 
                    .. Calculations.Select(c => c.ToCalculation())])} }}");

        private string FieldToString(string name, string typeName)
            => $"{Parsing.Tokenizer.ToName(name)}: {Types.TypeName.RemoveBrackets(typeName)}"
                + (Defaults.FirstOrDefault(d => d.Name == name) is ASTFunction function 
                    ? $" = {function.Body!.ToString(Parsing.Operations.Priorty(Parsing.Operations.Case))}" : "");
    }
}

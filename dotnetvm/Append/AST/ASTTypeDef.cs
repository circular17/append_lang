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
        /// For a type made from a generic one, definition of the latter and types that are chosen
        /// </summary>
        internal (ASTTypeDef Generic, Dictionary<string, Types.TypeId> Choice)? Origin { get; init; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority)
            => $"type {string.Concat(FreeNames.Select(n => n + "-"))}{Name} = " + (Calculations.Length == 0 ? string.Join(" | ", TypeNames)
                : string.Join(", ", [TypeNames[0][..^2], .. Calculations.Select(c => c.ToCalculation())]) + " }");
    }
}

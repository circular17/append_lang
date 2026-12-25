namespace Append.AST
{
    /// <summary>
    /// Type that is chosen when calling a generic function: "any T" or "any T like type"
    /// </summary>
    /// <param name="Like">Type for which the function must work, or null if it must work for all of them</param>
    public record FreeType(string Name, string? Like)
    {
        public override string ToString() 
            => Name + (Like == null ? "" : $" like {Types.TypeName.RemoveChoiceBrackets(Like)}");
    }

    /// <summary>
    /// What makes a function generic. The function itself is only a model: a new one is made for each choice of types.
    /// </summary>
    internal class GenericHeader(FreeType[] freeTypes, Func<IReadOnlyDictionary<string, string>, ASTFunction> instantiate)
    {
        public FreeType[] FreeTypes { get; } = freeTypes;

        /// <summary>
        /// Makes a new function, from the names of the types that replace the free ones
        /// </summary>
        public Func<IReadOnlyDictionary<string, string>, ASTFunction> Instantiate { get; } = instantiate;

        /// <summary>
        /// Functions that are already made, by the types that have been chosen
        /// </summary>
        public Dictionary<string, ASTFunction> Instances { get; } = [];

        /// <summary>
        /// What is visible from the function, or null until its definition is reached
        /// </summary>
        public Scope? Scope { get; set; }

        /// <summary>
        /// Functions to check when the definition is reached, with the position of the call
        /// </summary>
        public List<(ASTFunction Function, Dictionary<string, Types.TypeId> Choice, int Position)> Pending { get; } = [];
    }
}

namespace Append.AST
{
    /// <summary>
    /// Parameter of a function: "name: type", or a pattern to directly name the values it contains, 
    /// like "#point (@x: int, @y: int)"
    /// </summary>
    /// <param name="Name">Empty if there is a pattern</param>
    /// <param name="TypeName">Empty if it is to be deduced, which is only possible for a lambda</param>
    public record Parameter(string Name, string TypeName, Pattern? Pattern = null)
    {
        /// <summary>
        /// Text of the parameter of a lambda
        /// </summary>
        internal string ToLambdaString()
        {
            if (Pattern is null or AnyPattern or TypePattern)
                return (Pattern == null ? "@" + Parsing.Tokenizer.ToName(Name) : "_") + (TypeName == "" ? "" : $": {Types.TypeName.RemoveChoiceBrackets(TypeName)}");
            // "#tag @x => x" would be a tag containing a lambda
            var content = Pattern;
            while (content is TagPattern tag)
                content = tag.Content;
            return content is TuplePattern or RecordPattern ? Pattern.ToString()! : $"({Pattern})";
        }
    }
}

namespace Append.Types
{
    /// <summary>
    /// Text of the types that are made of other ones
    /// </summary>
    internal static class TypeName
    {
        /// <summary>
        /// Name of the type followed by a suffix. "#tag int?" would be a tag containing "int?".
        /// </summary>
        public static string WithSuffix(string name, string suffix)
            => (name.StartsWith('#') ? $"({name})" : name) + suffix;

        /// <summary>
        /// Splits the content of brackets: types separated by ",", ";" or "|", and what is after "->" if there is one
        /// </summary>
        public static (string[] Parts, char Separator, string? Result) Split(string name)
        {
            List<string> parts = [];
            var separator = '\0';
            int depth = 0, start = 1;
            for (int i = 1; i < name.Length - 1; i++)
            {
                if (name[i] is '(' or '[')
                    depth++;
                else if (name[i] is ')' or ']')
                    depth--;
                else if (depth == 0 && (name[i] is ';' or ',' or '|' or '-'))
                {
                    parts.Add(name[start..i].Trim());
                    if (name[i] == '-')
                        return (parts is [VoidTypeDef.VoidLitteral] ? [] : [.. parts], ';', name[(i + 2)..^1].Trim());
                    separator = name[i];
                    start = i + 1;
                }
            }
            parts.Add(name[start..^1].Trim());
            return ([.. parts], separator, null);
        }

        /// <summary>
        /// Names of the types that are used, without the tags
        /// </summary>
        public static IEnumerable<string> FindNames(string name)
            => System.Text.RegularExpressions.Regex.Matches(name, @"(?<![#\w])\w+").Select(m => m.Value);
    }
}

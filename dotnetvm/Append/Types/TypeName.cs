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
        /// Splits the content of brackets: "type, type" then "type; type => type" then "type | type".
        /// The result is what is after "=>" if there is one.
        /// </summary>
        public static (string[] Parts, char Separator, string? Result) Split(string name)
        {
            var content = name[1..^1];
            var parts = SplitContent(content, ',');
            if (parts.Length > 1)
                return ([.. parts.Select(AddBrackets)], ',', null);
            parts = SplitContent(content, '=');
            if (parts.Length > 1)
            {
                var parameters = parts[0] == VoidTypeDef.VoidLitteral ? [] : SplitContent(parts[0], ';');
                return (parameters, ';', content[(content.IndexOf(parts[0]) + parts[0].Length)..].TrimStart()[2..].Trim());
            }
            parts = SplitContent(content, '|');
            return (parts, parts.Length > 1 ? '|' : '\0', null);
        }

        /// <summary>
        /// Adds brackets around a function type or a choice that is alone between other delimiters
        /// </summary>
        public static string AddBrackets(string name)
            => SplitContent(name, '=').Length > 1 || SplitContent(name, '|').Length > 1 ? $"({name})" : name;

        /// <summary>
        /// Removes the brackets around a function type or a choice, as they are not needed between other delimiters.
        /// </summary>
        /// <param name="keepParameters">Keep them for a function with several parameters</param>
        public static string RemoveBrackets(string name, bool keepParameters = true)
        {
            if (!name.StartsWith('(') || !name.EndsWith(')'))
                return name;
            var content = name[1..^1];
            return SplitContent(content, ',').Length > 1 || AddBrackets(content) == content
                || keepParameters && SplitContent(content, ';').Length > 1 ? name : content;
        }

        /// <summary>
        /// Splits with a separator that is not inside brackets
        /// </summary>
        private static string[] SplitContent(string content, char separator)
        {
            List<string> parts = [];
            int depth = 0, start = 0;
            for (int i = 0; i < content.Length; i++)
            {
                if (content[i] is '(' or '[')
                    depth++;
                else if (content[i] is ')' or ']')
                    depth--;
                else if (depth == 0 && content[i] == separator)
                {
                    parts.Add(content[start..i].Trim());
                    start = i + 1;
                }
            }
            parts.Add(content[start..].Trim());
            return [.. parts];
        }

        /// <summary>
        /// Names of the types that are used, without the tags
        /// </summary>
        public static IEnumerable<string> FindNames(string name)
            => System.Text.RegularExpressions.Regex.Matches(name, @"(?<![#\w])\w+").Select(m => m.Value);
    }
}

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
        /// Splits the content of brackets: "type, type", "type | type" or "type; type => type".
        /// The result is what is after "=>" if there is one.
        /// </summary>
        public static (string[] Parts, char Separator, string? Result) Split(string name)
        {
            var content = name[1..^1];
            var parts = SplitContent(content, ',');
            if (parts.Length > 1)
                return ([.. parts.Select(AddBrackets)], ',', null);
            var parameters = SplitContent(content, '=')[0];
            if (parameters != content.Trim())
                return (parameters == VoidTypeDef.VoidLitteral ? [] : SplitContent(parameters, ';'), ';', 
                    content[(content.IndexOf(parameters) + parameters.Length)..].TrimStart()[2..].Trim());
            parts = SplitContent(content, '|');
            return (parts, parts.Length > 1 ? '|' : '\0', null);
        }

        /// <summary>
        /// Splits the fields of a record: "{. name: type, name: type .}"
        /// </summary>
        public static (string Name, string TypeName)[] SplitFields(string name)
            => [.. SplitContent(name[2..^2], ',').Select(field => 
                (field[..field.IndexOf(':')], AddBrackets(field[(field.IndexOf(':') + 1)..].Trim())))];

        /// <summary>
        /// Adds brackets around a function type or a choice that is alone between other delimiters
        /// </summary>
        public static string AddBrackets(string name)
            => IsFunction(name) || IsChoice(name) ? $"({name})" : name;

        /// <summary>
        /// Removes the brackets around a function type or a choice, as they are not needed between other delimiters
        /// </summary>
        public static string RemoveBrackets(string name)
            => name.StartsWith('(') && name.EndsWith(')') && SplitContent(name[1..^1], ',').Length == 1 
                && AddBrackets(name[1..^1]) == name ? name[1..^1] : name;

        /// <summary>
        /// Removes the brackets around a choice only, where a function type needs them
        /// </summary>
        public static string RemoveChoiceBrackets(string name)
            => IsFunction(RemoveBrackets(name)) ? name : RemoveBrackets(name);

        private static bool IsChoice(string content) => SplitContent(content, '|').Length > 1;
        private static bool IsFunction(string content) => SplitContent(content, '=').Length > 1;

        /// <summary>
        /// Splits with a separator that is not inside brackets
        /// </summary>
        private static string[] SplitContent(string content, char separator)
        {
            List<string> parts = [];
            int depth = 0, start = 0;
            for (int i = 0; i < content.Length; i++)
            {
                if (content[i] is '(' or '[' or '{')
                    depth++;
                else if (content[i] is ')' or ']' or '}')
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
        /// Names of the types that are used, without the tags and the fields
        /// </summary>
        public static IEnumerable<string> FindNames(string name)
            => System.Text.RegularExpressions.Regex.Matches(name, @"(?<![#\w])\w+\b(?!:)").Select(m => m.Value);
    }
}

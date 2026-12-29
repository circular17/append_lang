using System.Text.RegularExpressions;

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
        /// Splits the type of a dictionary: "[type -> type]"
        /// </summary>
        /// <returns>False if it is a list</returns>
        public static bool TrySplitDictionary(string name, out string key, out string value)
        {
            var parts = SplitContent(name[1..^1].Replace("->", "\0"), '\0');
            (key, value) = parts.Length == 2 ? (parts[0].Replace("\0", "->"), parts[1].Replace("\0", "->")) : ("", "");
            return parts.Length == 2;
        }

        /// <summary>
        /// Splits the fields of a record: "{. name: type, name => type }"
        /// </summary>
        public static (string Name, string TypeName, bool IsCalculated)[] SplitFields(string name)
            => [.. SplitContent(name[2..^1], ',').Select(field =>
            {
                var end = field.IndexOfAny([':', '=']);
                var isCalculated = field[end] == '=';
                return (field[..end].Trim(), AddBrackets(field[(end + (isCalculated ? 2 : 1))..].Trim()), isCalculated);
            })];

        /// <summary>
        /// Whether what is at this position is the name of a calculated field: "{. name => type }". 
        /// Otherwise it can be the parameter of a function: "(type => type)".
        /// </summary>
        private static bool IsCalculatedField(string name, Match match)
        {
            if (!name.AsSpan(match.Index + match.Length).StartsWith(" =>"))
                return false;
            var before = name.AsSpan(0, match.Index).TrimEnd();
            if (before.EndsWith("{."))
                return true;
            if (!before.EndsWith(","))
                return false;
            var depth = 0;
            for (int i = before.Length - 1; i >= 0; i--)
                if (before[i] is ')' or ']' or '}')
                    depth++;
                else if (before[i] is '(' or '[' or '{' && depth-- == 0)
                    return before[i] == '{';
            return false;
        }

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
        /// Splits "type-type-name" for a generic type
        /// </summary>
        public static string[] SplitGeneric(string name) => name.StartsWith('#') ? [name] : SplitContent(name, '-');

        /// <summary>
        /// Name to write before the dash of a generic type, or in place of a free type
        /// </summary>
        public static string ToArgument(string name) => name.StartsWith('#') ? $"({name})" : name;

        /// <summary>
        /// Replaces the names of the free types
        /// </summary>
        public static string Replace(string name, IReadOnlyDictionary<string, string> choice)
            => Regex.Replace(name, UsedName, m => IsCalculatedField(name, m) ? m.Value : choice.GetValueOrDefault(m.Value, m.Value));

        /// <summary>
        /// Free types that are mentioned in the name of a type, inside a generic definition
        /// </summary>
        public static string[] FindFreeNames(string name)
            => [.. Regex.Matches(name, FreeTypeName).Select(m => m.Groups[1].Value).Distinct()];

        /// <summary>
        /// Replaces the free types that are mentioned in the name of a type
        /// </summary>
        public static string ReplaceFree(string name, Func<string, string> choose)
            => Regex.Replace(name, FreeTypeName, m => choose(m.Groups[1].Value));

        private const string FreeTypeName = @"(?<!#)\bany (\w+)";
        private const string UsedName = @"(?<![#\w])\w+\b(?!:)";

        /// <summary>
        /// Names of the types that are used, without the tags and the fields
        /// </summary>
        public static IEnumerable<string> FindNames(string name)
            => Regex.Matches(name, UsedName).Where(m => !IsCalculatedField(name, m)).Select(m => m.Value);
    }
}

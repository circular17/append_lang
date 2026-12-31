using Append.Parsing;

namespace Append
{
    /// <summary>
    /// File containing a program or a module, with the names that it shares with other files
    /// </summary>
    internal class SourceFile
    {
        /// <summary>
        /// Path to show, from the folder of the program. It is null for the program itself.
        /// </summary>
        public string? Name { get; init; }

        /// <summary>
        /// Full path, or null if it is not known
        /// </summary>
        public string? FullPath { get; init; }

        /// <summary>
        /// Folder from which the paths after "use" start
        /// </summary>
        public string Folder { get; init; } = "";

        /// <summary>
        /// What makes the names of its types different from the ones of the other files. It is empty for the program.
        /// </summary>
        public string Prefix { get; init; } = "";

        /// <summary>
        /// Whether it is written progressively in the console
        /// </summary>
        public bool IsConsole { get; init; }

        /// <summary>
        /// Names that the other files can use, or null if it is not a module
        /// </summary>
        public HashSet<string>? Exports { get; set; }

        /// <summary>
        /// Files that are used, the last ones first
        /// </summary>
        public List<Use> Uses { get; } = [];

        /// <summary>
        /// Names of the types that are defined in the file, as they are written in it
        /// </summary>
        public HashSet<string> Types { get; } = [];

        /// <summary>
        /// What is defined in the file, once it is checked
        /// </summary>
        public Scope? Scope { get; set; }

        /// <summary>
        /// Module that is used: 'use "path"' or 'use alias = "path"'
        /// </summary>
        public record Use(string Path, string? Alias, SourceFile? File)
        {
            public int Position { get; init; } = -1;

            public override string ToString() => $"use {(Alias == null ? "" : Tokenizer.ToName(Alias) + " = ")}\"{Path}\"";
        }

        /// <summary>
        /// Name of a type for the whole program, or null if it is not defined in a file, like "int"
        /// </summary>
        public string? FindType(string name)
        {
            var (alias, simpleName) = ModuleName.Split(name);
            if (alias == null && Types.Contains(name))
                return Prefix == "" ? Tokenizer.ToName(name) : Prefix + ModuleName.HiddenSeparator + name;
            return Uses.FirstOrDefault(u => u.Alias == alias && u.File?.ExportsType(simpleName) == true)?.File!.FindType(simpleName);
        }

        public bool ExportsType(string name) => Exports?.Contains(name) == true && Types.Contains(name);
    }

    /// <summary>
    /// Names that belong to a module
    /// </summary>
    internal static class ModuleName
    {
        /// <summary>
        /// What is between the name given to a module and the one that is inside: "shape::house"
        /// </summary>
        public const string Separator = "::";

        /// <summary>
        /// It replaces the separator in the names of the types for the whole program. For .NET, it is a letter,
        /// so the type still has one name when it is inside another one. It is not shown.
        /// </summary>
        public const char HiddenSeparator = '\u02D0';

        /// <summary>
        /// Splits "alias::name". The alias is null if there is only a name.
        /// </summary>
        public static (string? Alias, string Name) Split(string name)
        {
            var index = name.IndexOf(Separator, StringComparison.Ordinal);
            return index <= 0 ? (null, name) : (name[..index], name[(index + Separator.Length)..]);
        }

        public static bool IsQualified(string name) => Split(name).Alias != null;

        /// <summary>
        /// Replaces the names of the types for the whole program
        /// </summary>
        /// <param name="describe">Gives the text from the prefix of the file and the name of the type in it</param>
        public static string Describe(string text, Func<string, string, string> describe)
            => !text.Contains(HiddenSeparator) ? text
                : System.Text.RegularExpressions.Regex.Replace(text, $@"([^\W{HiddenSeparator}]+){HiddenSeparator}(\w+)", 
                    m => describe(m.Groups[1].Value, m.Groups[2].Value));

        /// <summary>
        /// Keeps only the names of the types as they are written where they are defined
        /// </summary>
        public static string RemovePrefixes(string text) => Describe(text, (_, name) => name);
    }
}

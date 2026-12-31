using Append.AST;
using Append.Parsing;

namespace Append
{
    /// <summary>
    /// Text of the program and of the modules that it uses. Positions are relative to all of it, 
    /// so that each one tells in which file it is.
    /// </summary>
    internal class SourceFiles(Func<string, string> readFile)
    {
        public const string Extension = ".ap";

        private record Part(int Start, int ImpliedLength, string Text, SourceFile File);

        private readonly List<Part> _parts = [];
        private readonly List<SourceFile> _loading = [];
        private readonly Dictionary<string, SourceFile> _modules = new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        private readonly HashSet<string> _prefixes = [];
        private List<ASTMain> _loaded = [];

        public string Text { get; private set; } = "";

        /// <summary>
        /// Parses a program, or a part of it in the console, and all the modules that it needs
        /// </summary>
        /// <param name="implied">What is added before the text</param>
        public ASTMain Parse(string text, SourceFile file, string implied = "")
        {
            _loaded = [];
            _loading.Clear();
            var main = ParseFile(text, file, implied);
            main.Modules = [.. _loaded];
            return main;
        }

        private ASTMain ParseFile(string text, SourceFile file, string implied = "")
        {
            if (Text != "")
                Text += "\n";
            var start = Text.Length;
            _parts.Add(new(start, implied.Length, text, file));
            Text += implied + text;
            _loading.Add(file);
            var program = new Parser(Text) { File = file, Files = this }.Parse(start);
            program.File = file;
            _loading.Remove(file);
            return program;
        }

        /// <summary>
        /// Finds a module, that is parsed the first time
        /// </summary>
        /// <param name="path">Path without extension, from the folder of the file that uses it</param>
        /// <param name="position">Position of the path in the text</param>
        public SourceFile Load(string path, SourceFile user, int position)
        {
            if (path.Contains('\\'))
                throw new ParsingException($"Folders are separated by '/': \"{path.Replace('\\', '/')}\".", position);
            if (path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                throw new ParsingException($"The path is written without '{Extension}': \"{path[..^Extension.Length]}\".", position);
            if (path.Trim() == "" || path.StartsWith('/') || path.Contains(':') || path.EndsWith('/'))
                throw new ParsingException("Expecting the path of a file from the folder of this one, for example \"graphics/shape\".", position);

            var fullPath = Path.GetFullPath(Path.Combine(user.Folder, path + Extension));
            var comparer = _modules.Comparer;
            var cycle = _loading.FindIndex(f => comparer.Equals(f.FullPath, fullPath));
            if (cycle >= 0)
                throw new ParsingException("The files need each other: " + string.Join(" -> ", _loading.Skip(cycle).Append(_loading[cycle]).Select(NameOf))
                    + ". Put what they share in another file, that both can use.", position);
            if (_modules.TryGetValue(fullPath, out var known))
                return known;

            string text;
            try
            {
                text = readFile(fullPath);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                throw new ParsingException($"There is no file '{fullPath}'.", position);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new ParsingException(e.Message, position);
            }

            var file = new SourceFile { Name = Path.GetRelativePath(_parts[0].File.Folder, fullPath).Replace('\\', '/'), FullPath = fullPath, 
                Folder = Path.GetDirectoryName(fullPath)!, Prefix = MakePrefix(Path.GetFileNameWithoutExtension(fullPath)) };
            var program = ParseFile(text, file);
            if (file.Exports == null)
                throw new ParsingException($"\"{path}\" is not a module, as it does not begin with what it exports. "
                    + "Write for example 'export house, draw' at its beginning, or 'export ()' if there is nothing to use.", position);
            _modules.Add(fullPath, file);
            _loaded.Add(program);
            return file;
        }

        private static string NameOf(SourceFile file)
            => Path.GetFileName(file.FullPath)!;

        private string MakePrefix(string name)
        {
            name = string.Concat(name.Select(c => char.IsLetterOrDigit(c) && c != ModuleName.HiddenSeparator ? c : '_'));
            var prefix = name;
            for (int i = 2; !_prefixes.Add(prefix); i++)
                prefix = $"{name}_{i}";
            return prefix;
        }

        /// <summary>
        /// Forgets the modules that have just been loaded, after an error in the console
        /// </summary>
        public void ForgetLoaded()
        {
            foreach (var program in _loaded)
                _modules.Remove(program.File!.FullPath!);
        }

        /// <summary>
        /// Finds the file containing a position, the position in it and the text of the file
        /// </summary>
        private (SourceFile File, int Position, string Text) Find(int position)
        {
            var part = _parts.FindLast(p => p.Start <= position) ?? _parts[0];
            return (part.File, position < 0 ? position : Math.Max(0, position - part.Start - part.ImpliedLength), part.Text);
        }

        /// <summary>
        /// Tells in which file the error is, with the names that are used there
        /// </summary>
        /// <returns>Text of the file, or of the part in the console</returns>
        public string Locate(AppendException e)
        {
            var (file, position, text) = Find(e.Position < 0 ? _parts.FindLast(p => p.File.Name == null)!.Start : e.Position);
            e.SetFile(e.Position < 0 ? -1 : position, file.Name, text, Describe(e.Message, file));
            return text;
        }

        public CompileWarning Locate(CompileWarning warning)
        {
            var (file, position, text) = Find(warning.Position);
            return new CompileWarning(Describe(warning.Message, file), position) { FileName = file.Name, FileText = text };
        }

        /// <summary>
        /// Writes the types as they are named in the file
        /// </summary>
        public static string Describe(string message, SourceFile file)
            => ModuleName.Describe(message, (prefix, name) =>
            {
                if (prefix == file.Prefix)
                    return name;
                var use = file.Uses.FirstOrDefault(u => u.File?.Prefix == prefix && u.File.ExportsType(name));
                return (use == null ? prefix + ModuleName.Separator : use.Alias == null ? "" : use.Alias + ModuleName.Separator) + name;
            });
    }
}

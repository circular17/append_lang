using Append.AST;
using Append.Parsing;

namespace Append
{
    internal static class StandardLibrary
    {
        // Only the source is shared. Type checking specializes functions for each program.
        private static readonly string[] Sources = ReadSources();

        private static string[] ReadSources()
        {
            var assembly = typeof(StandardLibrary).Assembly;
            return assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith("stdlib.", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal).Select(name =>
                {
                    using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                    return reader.ReadToEnd();
                }).ToArray();
        }

        public static ASTMain Parse()
            => new([.. Sources.SelectMany(source => new Parser(source).Parse().Instructions)]);
    }
}

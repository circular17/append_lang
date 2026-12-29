using Append.AST;
using Append.Parsing;

namespace Append
{
    internal static class StandardLibrary
    {
        // Only the tokens are shared. Type checking specializes functions for each program.
        private static readonly Func<ASTMain>[] Programs = ReadSources();

        private static Func<ASTMain>[] ReadSources()
        {
            var assembly = typeof(StandardLibrary).Assembly;
            return assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith("stdlib.", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal).Select(name =>
                {
                    using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                    return Parser.PrepareProgram(reader.ReadToEnd());
                }).ToArray();
        }

        // Library offsets do not refer to the user's source. The VM will report
        // runtime errors at the calling expression, as it does for primitives.
        internal static void ClearPositions(ASTNode node)
        {
            node.Position = -1;
            for (int i = 0; i < node.SubNodeCount; i++)
                ClearPositions(node.GetSubNode(i));
        }

        public static ASTMain Parse()
            => new([.. Programs.SelectMany(parse => parse().Instructions)]);
    }
}

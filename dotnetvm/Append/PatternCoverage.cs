using Append.AST;
using Append.Types;

namespace Append
{
    /// <summary>
    /// Finds values that are not handled by patterns. Tags, tuples, records, booleans, the length of lists and the types of a choice can be enumerated, 
    /// other types are only entirely handled by patterns accepting everything.
    /// </summary>
    internal class PatternCoverage(TypeManager Types, TypeId Type)
    {
        private readonly List<Pattern[]> _handled = [];

        internal bool Remains(Tag[] tags, TypeId[] others)
            => FindUnhandled(_handled, [new TypePattern(null, "") { Tags = tags, Others = others }], [Type]) != null;

        /// <summary>
        /// Adds a pattern
        /// </summary>
        /// <returns>False if the previous ones already handle all its values</returns>
        public bool Add(Pattern pattern)
        {
            var useful = FindUnhandled(_handled, [pattern], [Type]) != null;
            _handled.Add([pattern]);
            return useful;
        }

        /// <summary>
        /// Example of value that is not handled, or null if there is none
        /// </summary>
        public string? FindUnhandled()
            => FindUnhandled(_handled, [new AnyPattern()], [Type])?[0];

        /// <summary>
        /// Looks for values accepted by the searched patterns but by none of the rows. 
        /// There is one pattern for each type.
        /// </summary>
        private string[]? FindUnhandled(List<Pattern[]> rows, Pattern[] searched, TypeId[] types)
        {
            if (types.Length == 0)
                return rows.Count == 0 ? [] : null;

            // the lists that are longer than all the patterns are accepted by the same ones
            var maxCount = rows.Append(searched).Select(r => r[0]).OfType<ListPattern>()
                .Select(l => l.Items.Length).DefaultIfEmpty().Max() + 1;
            var searchedNames = NamesOf(searched[0], types[0], maxCount);
            if (searchedNames != null || searched[0].IsAny && rows.Any(r => NamesOf(r[0], types[0], maxCount) != null))
            {
                foreach (var (name, fields) in GetPossibilities(types[0], maxCount))
                {
                    if (searchedNames != null && !searchedNames.Contains(name))
                        continue;
                    var unhandled = FindUnhandled(
                        [.. rows.Select(r => Expand(r, name, fields.Length, types[0], maxCount)).OfType<Pattern[]>()],
                        Expand(searched, name, fields.Length, types[0], maxCount)!,
                        [.. fields, .. types[1..]]);
                    if (unhandled != null)
                    {
                        var values = unhandled[..fields.Length];
                        var text = name.StartsWith(':') ? values[0] == "_" ? "_" + name : values[0]
                            : name == TupleName ? $"({string.Join(", ", values)})"
                            : name.StartsWith('[') ? $"[{string.Join(", ", values)}]"
                            : name == RecordName ? DescribeFields(types[0], values)
                            : string.Join(" ", [name, .. values.Select(v => v.StartsWith('#') && v.Contains(' ') ? $"({v})" : v)]);
                        return [text, .. unhandled[fields.Length..]];
                    }
                }
                return null;
            }

            var others = FindUnhandled([.. rows.Where(r => r[0].IsAny).Select(r => r[1..])], searched[1..], types[1..]);
            return others == null ? null : ["_", .. others];
        }

        private const string TupleName = "()";
        private const string RecordName = "{.}";

        private string DescribeFields(TypeId type, string[] values)
        {
            var names = ((RecordTypeDef)Types.GetTypeDef(type)).FieldNames;
            var fields = names.Zip(values).Where(f => f.Second != "_").Select(f => $"{f.First} = {f.Second}").ToArray();
            return fields.Length == 0 ? "_" : $"{{. {string.Join(", ", fields)} }}";
        }

        private (string Name, TypeId[] Fields)[] GetPossibilities(TypeId type, int maxCount)
        {
            if (Types.GetTypeDef(type) is ListTypeDef list)
                return [.. Enumerable.Range(0, maxCount + 1).Select(count => (NameForCount(count), Enumerable.Repeat(list.ElementType, count).ToArray()))];
            if (Types.GetTypeDef(type) is TagTypeDef tagType)
                return [.. tagType.Tags.Select(t => ("#" + t.Name, t.HasContent ? new[] { t.ContentType } : [])),
                    .. tagType.Others.Select(t => (NameOf(t), new[] { t }))];
            else if (Types.GetTypeDef(type) is TupleTypeDef tuple)
                return [(TupleName, tuple.ElementTypes)];
            else if (Types.GetTypeDef(type) is RecordTypeDef record)
                return [(RecordName, record.FieldTypes)];
            else
                return [.. BoolTypeDef.BoolLitterals.Select(b => (b, Array.Empty<TypeId>()))];
        }

        /// <summary>
        /// Name of the possibility for a list with this number of elements
        /// </summary>
        private static string NameForCount(int count) => $"[{count}]";

        /// <summary>
        /// Name of the possibility for a type of a choice
        /// </summary>
        private string NameOf(TypeId type) => ": " + Types.GetTypeDef(type).Name;

        /// <summary>
        /// Names of the possibilities accepted by the pattern, or null if it is not limited to specific ones
        /// </summary>
        private string[]? NamesOf(Pattern pattern, TypeId type, int maxCount)
        {
            if (pattern.ChosenType != TypeId.None)
                return [NameOf(pattern.ChosenType)];
            return pattern switch
            {
                TypePattern { IsAny: false } wanted => [.. wanted.Tags.Select(t => "#" + t.Name), .. wanted.Others.Select(NameOf)],
                TagPattern tag => ["#" + tag.TagName],
                TuplePattern => [TupleName],
                RecordPattern => [RecordName],
                ListPattern list when Types.GetTypeDef(type) is ListTypeDef => list.HasRest 
                    ? [.. Enumerable.Range(list.Items.Length, maxCount + 1 - list.Items.Length).Select(NameForCount)] : [NameForCount(list.Items.Length)],
                ComparisonPattern { OperatorName: "=", Value: ASTConst { Value.TypeId: TypeId.Bool } constant }
                    => [constant.Value.ToString()],
                _ => null
            };
        }

        /// <summary>
        /// Replaces the first pattern by the patterns of the values it contains, 
        /// or returns null if it does not accept this possibility
        /// </summary>
        private Pattern[]? Expand(Pattern[] row, string name, int fieldCount, TypeId type, int maxCount)
        {
            if (row[0].IsAny)
                return [.. Enumerable.Repeat(new AnyPattern(), fieldCount), .. row[1..]];
            if (NamesOf(row[0], type, maxCount)?.Contains(name) != true)
                return null;
            if (row[0] is TypePattern)
                return [.. Enumerable.Repeat(new AnyPattern(), fieldCount), .. row[1..]];
            if (row[0].ChosenType != TypeId.None)
                return [row[0].WithoutChoice(), .. row[1..]];
            return row[0] switch
            {
                TagPattern { Content: Pattern content } => [content, .. row[1..]],
                TuplePattern tuple => [.. tuple.Items, .. row[1..]],
                ListPattern { HasRest: true } list => [.. list.Items[..list.RestIndex], 
                    .. Enumerable.Repeat(new AnyPattern(), fieldCount - list.Items.Length), .. list.Items[list.RestIndex..], .. row[1..]],
                ListPattern list => [.. list.Items, .. row[1..]],
                RecordPattern record => [.. ((RecordTypeDef)Types.GetTypeDef(type)).FieldNames.Select(record.FindField), .. row[1..]],
                _ => row[1..]
            };
        }
    }
}

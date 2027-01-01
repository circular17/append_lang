using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// What a value is compared to in a case
    /// </summary>
    public abstract class Pattern
    {
        /// <summary>
        /// Index in the source code, or -1 if unknown
        /// </summary>
        public int Position { get; internal set; } = -1;

        /// <summary>
        /// Whether it accepts everything
        /// </summary>
        public virtual bool IsAny => false;

        /// <summary>
        /// Type to which the pattern applies among the ones of a choice, or None if there is no choice
        /// </summary>
        internal TypeId ChosenType { get; set; }

        /// <summary>
        /// Same pattern applied to a value which type is already chosen
        /// </summary>
        internal Pattern WithoutChoice()
        {
            var copy = (Pattern)MemberwiseClone();
            copy.ChosenType = TypeId.None;
            return copy;
        }

        /// <summary>
        /// Patterns of the values it contains
        /// </summary>
        internal virtual IEnumerable<Pattern> Items => [];

        /// <summary>
        /// Names that are given to values, inside this pattern or by itself
        /// </summary>
        internal IEnumerable<string> CapturedNames => new[] { OwnName }.OfType<string>().Concat(Items.SelectMany(i => i.CapturedNames));
        private protected virtual string? OwnName => null;

        /// <summary>
        /// Name of the type of the values, or null if the pattern does not tell it
        /// </summary>
        internal virtual string? FindTypeName() => null;

        /// <summary>
        /// Text of the pattern inside a tag
        /// </summary>
        internal virtual string ToNestedString() => ToString()!;
    }

    /// <summary>
    /// Any value: "_"
    /// </summary>
    public class AnyPattern : Pattern
    {
        public override bool IsAny => true;
        public override string ToString() => "_";
    }

    /// <summary>
    /// Any value, stored in a variable: "@name"
    /// </summary>
    public class CapturePattern(string name) : Pattern
    {
        public string Name { get; } = name;
        private protected override string? OwnName => Name;
        public override bool IsAny => true;
        public override string ToString() => "@" + Name;
    }

    /// <summary>
    /// Any value of a type: "@name: type" or "_: type"
    /// </summary>
    public class TypePattern(string? name, string typeName) : Pattern
    {
        public string? Name { get; } = name;
        private protected override string? OwnName => Name;
        public string TypeName { get; } = typeName;

        /// <summary>
        /// Whether all the values are of this type
        /// </summary>
        internal bool IsAlwaysTrue { get; set; }
        internal Tag[] Tags { get; set; } = [];
        internal TypeId[] Others { get; set; } = [];

        public override bool IsAny => IsAlwaysTrue;
        internal override string FindTypeName() => TypeName;
        public override string ToString() => (Name == null ? "_" : "@" + Name) + ": " + TypeName;
        internal override string ToNestedString() => $"({this})";
    }

    /// <summary>
    /// Value with a tag: "#tag" or "#tag pattern"
    /// </summary>
    public class TagPattern(string tagName, Pattern? content) : Pattern
    {
        public string TagName { get; } = tagName;
        public Pattern? Content { get; } = content;

        internal override IEnumerable<Pattern> Items => Content == null ? [] : [Content];
        internal override string? FindTypeName()
            => Content == null ? TagTypeDef.NameFor(TagName, null) 
                : Content.FindTypeName() is string type ? TagTypeDef.NameFor(TagName, type) : null;

        public override string ToString()
            => $"#{TagName} {Content?.ToNestedString()}".TrimEnd();

        internal override string ToNestedString()
            => Content != null ? $"({this})" : ToString();
    }

    /// <summary>
    /// Tuple: "(pattern, pattern)"
    /// </summary>
    public class TuplePattern(Pattern[] items) : Pattern
    {
        internal override Pattern[] Items { get; } = items;
        internal override string? FindTypeName()
        {
            var types = Items.Select(i => i.FindTypeName()).ToArray();
            return types.Contains(null) ? null : TupleTypeDef.NameFor(types!);
        }
        public override string ToString() => $"({string.Join<Pattern>(", ", Items)})";
    }

    /// <summary>
    /// Key and value of a dictionary in a loop: "@key -> @value". Only the way to write it differs from a tuple.
    /// </summary>
    public class PairPattern(Pattern key, Pattern value) : TuplePattern([key, value])
    {
        public override string ToString() => $"{Items[0]} -> {Items[1]}";
    }

    /// <summary>
    /// List, with the elements at the start and at the end: "[pattern, pattern]", "[pattern, ...@rest]", "[..., pattern]"
    /// </summary>
    public class ListPattern(Pattern[] items, int restIndex, string? restName) : Pattern
    {
        internal override Pattern[] Items { get; } = items;

        /// <summary>
        /// Position of the other elements, or -1 if there cannot be other ones
        /// </summary>
        public int RestIndex { get; } = restIndex;

        /// <summary>
        /// Name of the list of the other elements, or null if they are not used
        /// </summary>
        public string? RestName { get; } = restName;
        private protected override string? OwnName => RestName;
        public bool HasRest => RestIndex >= 0;

        public override string ToString()
        {
            var texts = Items.Select(i => i.ToString()!).ToList();
            if (HasRest)
                texts.Insert(RestIndex, "..." + (RestName == null ? "" : "@" + RestName));
            return $"[{string.Join(", ", texts)}]";
        }
    }

    /// <summary>
    /// Record, only with the fields that matter: "{. name = pattern, name > value }". The pattern "name = @name" can be written "@name".
    /// </summary>
    public class RecordPattern((string Name, Pattern Pattern)[] fields) : Pattern
    {
        public (string Name, Pattern Pattern)[] Fields { get; } = fields;

        internal override IEnumerable<Pattern> Items => Fields.Select(f => f.Pattern);
        internal override string? FindTypeName()
        {
            var types = Fields.Select(f => (f.Name, Type: f.Pattern.FindTypeName())).ToArray();
            return types.Any(f => f.Type == null) ? null : RecordTypeDef.NameFor(types!);
        }

        /// <summary>
        /// Pattern for a field, accepting everything if it is not mentioned
        /// </summary>
        internal Pattern FindField(string name)
            => Fields.FirstOrDefault(f => f.Name == name).Pattern ?? new AnyPattern();

        public override string ToString() 
            => "{. " + string.Join(", ", Fields.Select(f => IsNamedAs(f.Pattern, f.Name) ? f.Pattern.ToString() 
                : Tokenizer.ToName(f.Name) + (f.Pattern is ComparisonPattern { OperatorName: not "=" } ? " " : " = ") + f.Pattern)) + " }";

        private static bool IsNamedAs(Pattern pattern, string name)
            => pattern is CapturePattern capture && capture.Name == name || pattern is TypePattern typed && typed.Name == name;
    }

    /// <summary>
    /// Comparison with a value: "0", "&lt; 0"
    /// </summary>
    public class ComparisonPattern(string operatorName, ASTNode value) : Pattern
    {
        public string OperatorName { get; } = operatorName;
        public ASTNode Value { get; } = value;

        private string ToString(string surroundingOperation)
            => (OperatorName == "=" ? "" : OperatorName + " ") 
                + Value.ToString(Operations.Priorty(surroundingOperation));

        public override string ToString() => ToString("=");
        internal override string ToNestedString() => ToString(Operations.FunctionCall);
    }
}

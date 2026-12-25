using Append.Parsing;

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
        public override bool IsAny => true;
        public override string ToString() => "@" + Name;
    }

    /// <summary>
    /// Value with a tag: "#tag" or "#tag pattern"
    /// </summary>
    public class TagPattern(string tagName, Pattern? content) : Pattern
    {
        public string TagName { get; } = tagName;
        public Pattern? Content { get; } = content;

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
        public Pattern[] Items { get; } = items;
        public override string ToString() => $"({string.Join<Pattern>(", ", Items)})";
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

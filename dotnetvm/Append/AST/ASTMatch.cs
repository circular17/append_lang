using Append.Parsing;

namespace Append.AST
{
    /// <summary>
    /// Case of a match: "| pattern, pattern -> body"
    /// </summary>
    public class MatchCase(Pattern[] patterns, ASTNode body)
    {
        public Pattern[] Patterns { get; } = patterns;
        public ASTNode Body { get; } = body;
    }

    /// <summary>
    /// Runs the first case that accepts the value. The type checker translates it into simple conditions.
    /// </summary>
    public class ASTMatch(ASTNode Subject, MatchCase[] Cases, bool IsFunctionBody = false) : ASTNode
    {
        public MatchCase[] Cases { get; } = Cases;

        /// <summary>
        /// Whether the cases directly follow the header of a function, 
        /// the value being then its first parameter
        /// </summary>
        public bool IsFunctionBody { get; } = IsFunctionBody;

        /// <summary>
        /// Whether the cases apply to each value of a loop
        /// </summary>
        public bool IsLoopBody { get; init; }

        /// <summary>
        /// Equivalent program made of conditions
        /// </summary>
        internal ASTNode? Translation { get; set; }

        internal override int SubNodeCount => 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            return Subject;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index != 0)
                throw new IndexOutOfRangeException(nameof(index));
            Subject = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Translation == null)
                throw new Exceptions.MissingNodeException();
            return (ASTSignal.Jump, Translation);
        }

        internal override string ToString(int surroundingPriority)
        {
            var myPriority = Operations.Priorty(Operations.Case);
            var cases = string.Join(Environment.NewLine, Cases.Select(c =>
                $"| {string.Join<Pattern>(", ", c.Patterns)} -> {c.Body.ToString(myPriority)}"));
            if (IsFunctionBody || IsLoopBody)
                return cases;
            // cases after "else" need brackets
            var subjectPriority = Subject is ASTIfElse ? Operations.Priorty(Operations.Ternary) : myPriority;
            return Operations.Brackets(Subject.ToString(subjectPriority) + Environment.NewLine + cases,
                myPriority, surroundingPriority);
        }
    }
}

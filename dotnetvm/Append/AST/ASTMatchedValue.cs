using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Value being matched, or a value inside of it. The path has the index of the value to take at each level,
    /// a tag containing only one value.
    /// </summary>
    internal class ASTMatchedValue : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly int[] _path;

        public ASTMatchedValue(Variable variable, int[] path, TypeId type)
        {
            _variable = variable;
            _path = path;
            Type = type;
        }

        internal static Value Read(VMThread context, Variable variable, int[] path)
        {
            var value = context.ReadVariable(variable, 0);
            foreach (var index in path)
                value = value.Object is TupleValue tuple ? tuple.Items[index] : ((TagValue)value.Object!).Content;
            return value;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = Read(context, _variable, _path).Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => "<matched value>";
    }

    /// <summary>
    /// Checks the tag of a value being matched
    /// </summary>
    internal class ASTTagTest : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly int[] _path;
        private readonly Tag _tag;

        public ASTTagTest(Variable variable, int[] path, Tag tag)
        {
            _variable = variable;
            _path = path;
            _tag = tag;
            Type = TypeId.Bool;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            var value = ASTMatchedValue.Read(context, _variable, _path);
            context.Value = Value.FromBool((value.Object as TagValue)?.Tag == _tag);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => $"<is #{_tag.Name}>";
    }

    /// <summary>
    /// Checks whether a value being matched is of one of the types of a choice
    /// </summary>
    internal class ASTTypeTest : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly int[] _path;
        private readonly Tag[] _tags;
        private readonly TypeId[] _others;

        public ASTTypeTest(Variable variable, int[] path, Tag[] tags, TypeId[] others)
        {
            _variable = variable;
            _path = path;
            _tags = tags;
            _others = others;
            Type = TypeId.Bool;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            var value = ASTMatchedValue.Read(context, _variable, _path);
            context.Value = Value.FromBool(value.Object is TagValue tag 
                ? Array.IndexOf(_tags, tag.Tag) >= 0 : Array.IndexOf(_others, value.TypeId) >= 0);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => "<is of type>";
    }

    /// <summary>
    /// After the last case. It is never reached, as all values are handled.
    /// </summary>
    internal class ASTNoCase : ASTNodeWithoutSubNodes
    {
        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new InvalidOperationException("No case for the value.");

        internal override string ToString(int surroundingPriority) => "<no case>";
    }
}

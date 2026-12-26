using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Where to go inside a value: the index of what to take, counting from the end if it is negative. 
    /// When there is an end, it is the list of the elements between both.
    /// </summary>
    internal readonly record struct PathStep(int Index, int? End = null)
    {
        public static implicit operator PathStep(int index) => new(index);

        public Value Follow(Value value)
        {
            if (value.Object is not ListValue list)
                return value.Object is TupleValue tuple ? tuple.Items[Index] : ((TagValue)value.Object!).Content;
            if (End == null)
                return list.Items[Index < 0 ? list.Items.Count + Index : Index];
            var items = list.Items.GetRange(Index, list.Items.Count + End.Value - Index);
            foreach (var item in items)
                item.Share();
            return Value.FromObject(new ListValue(items), value.TypeId);
        }
    }

    /// <summary>
    /// Value being matched, or a value inside of it. The path has the index of the value to take at each level,
    /// a tag containing only one value.
    /// </summary>
    internal class ASTMatchedValue : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly PathStep[] _path;

        public ASTMatchedValue(Variable variable, PathStep[] path, TypeId type)
        {
            _variable = variable;
            _path = path;
            Type = type;
        }

        internal static Value Read(VMThread context, Variable variable, PathStep[] path)
        {
            var value = context.ReadVariable(variable, 0);
            foreach (var step in path)
                value = step.Follow(value);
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
        private readonly PathStep[] _path;
        private readonly Tag _tag;

        public ASTTagTest(Variable variable, PathStep[] path, Tag tag)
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
    /// Checks the number of elements of a list being matched
    /// </summary>
    internal class ASTCountTest : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly PathStep[] _path;
        private readonly int _count;
        private readonly bool _canHaveMore;

        public ASTCountTest(Variable variable, PathStep[] path, int count, bool canHaveMore)
        {
            _variable = variable;
            _path = path;
            _count = count;
            _canHaveMore = canHaveMore;
            Type = TypeId.Bool;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            var count = ListValue.Of(ASTMatchedValue.Read(context, _variable, _path)).Items.Count;
            context.Value = Value.FromBool(count == _count || _canHaveMore && count > _count);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => $"<has {_count} elements{(_canHaveMore ? " or more" : "")}>";
    }

    /// <summary>
    /// Checks whether a value being matched is of one of the types of a choice
    /// </summary>
    internal class ASTTypeTest : ASTNodeWithoutSubNodes
    {
        private readonly Variable _variable;
        private readonly PathStep[] _path;
        private readonly Tag[] _tags;
        private readonly TypeId[] _others;

        public ASTTypeTest(Variable variable, PathStep[] path, Tag[] tags, TypeId[] others)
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

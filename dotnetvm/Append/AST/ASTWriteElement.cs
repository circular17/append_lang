using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Where to go inside a value: the index of an element or the name of a field
    /// </summary>
    internal class ElementAccess(string? FieldName, ASTNode? Index)
    {
        public string? FieldName { get; } = FieldName;
        public ASTNode? Index { get; set; } = Index;

        /// <summary>
        /// Position of the field in the record
        /// </summary>
        public int FieldIndex { get; set; }

        /// <summary>
        /// Variable containing the index of the element, so that it is evaluated only once
        /// </summary>
        public Variable? IndexVariable { get; set; }

        /// <summary>
        /// Whether the whole slice is changed: "a[1 ..< 3] := b"
        /// </summary>
        public bool IsSlice => Index is ASTSliceBounds;

        public override string ToString() => FieldName != null ? "." + FieldName : $"[{Index}]";
    }

    /// <summary>
    /// Bounds of the slice that is changed, which are evaluated only once. They can be ints or #end ints.
    /// </summary>
    internal class ASTSliceBounds(string op, ASTNode start, ASTNode end) : ASTNode
    {
        private readonly ASTNode[] _bounds = [start, end];

        public bool IsEndIncluded => op == RangeValue.Included;

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index) => _bounds[index];
        internal override void SetSubNode(int index, ASTNode node) => _bounds[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step < 2)
            {
                if (step == 1)
                    context.PushValue();
                return (ASTSignal.Enter, _bounds[step++]);
            }
            var end = context.Value;
            context.PopValue();
            context.Value = Value.FromObject(new TupleValue([context.Value, end]), Type);
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) 
            => Parsing.Operations.CallToString(op, _bounds, surroundingPriority);
    }

    /// <summary>
    /// Changes an element or a slice of a list or of bytes, a field of a record or the value of a key in a dictionary: 
    /// "a[index] := value", "a.name[index] += value"
    /// </summary>
    internal class ASTWriteElement(string VarName, ElementAccess[] Path, string Assignment, ASTNode NewValue) : ASTNode
    {
        private readonly ElementAccess[] _indexes = [.. Path.Where(p => p.Index != null)];

        public string VarName { get; } = VarName;
        public ElementAccess[] Path { get; } = Path;

        /// <summary>
        /// ":=" or an operation followed by "="
        /// </summary>
        public string Assignment { get; } = Assignment;
        /// <summary>
        /// What to do for the operation if the key is missing in a dictionary: "a[key] default 0 += 1", "a[key] require += 1".
        /// The first subnode is the element.
        /// </summary>
        public ASTNode? Reading { get; init; }

        /// <summary>
        /// Where the current element is used in the new value: "a[index] \= f"
        /// </summary>
        public ASTPipeStart? PipeStart
        {
            get => _pipeStart;
            init
            {
                _pipeStart = value;
                if (value != null)
                    value.Change = this;
            }
        }
        private readonly ASTPipeStart? _pipeStart;

        /// <summary>
        /// Type of what is read in the dictionary, which is optional
        /// </summary>
        internal OutcomeTypeDef? Outcome { get; set; }

        public Variable? Variable { get; set; }
        internal int ParentHops { get; set; }

        /// <summary>
        /// Result of the operation with the current element, or null if it is only an assignment
        /// </summary>
        internal ASTNode? Combined { get; set; }

        /// <summary>
        /// The indexes, followed by the new value
        /// </summary>
        internal override int SubNodeCount => _indexes.Length + 1;
        internal override ASTNode GetSubNode(int index)
        {
            return index < _indexes.Length ? _indexes[index].Index! : NewValue;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < _indexes.Length)
                _indexes[index].Index = node;
            else
                NewValue = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Variable == null)
                throw new Exceptions.UnresolvedVariableException();
            if (step > 0 && step <= _indexes.Length)
                context.WriteVariable(_indexes[step - 1].IndexVariable!, 0, context.Value);
            if (step <= _indexes.Length)
            {
                var nextNode = step < _indexes.Length ? _indexes[step].Index : Combined ?? NewValue;
                step++;
                return (ASTSignal.Enter, nextNode);
            }

            var newValue = context.Value;
            context.WriteVariable(Variable, ParentHops, 
                Modify(context, context.ReadVariable(Variable, ParentHops), 0, newValue));
            context.Value = Value.Void;
            return (ASTSignal.Done, null);
        }

        /// <summary>
        /// Changes what is inside the value, copying only what may be used somewhere else
        /// </summary>
        private Value Modify(VMThread context, Value value, int pathIndex, Value newValue)
        {
            if (pathIndex == Path.Length)
                return newValue;
            var access = Path[pathIndex];
            if (access.FieldName == null && value.Object is DictionaryValue dictionary)
            {
                dictionary = dictionary.ToModifiable();
                dictionary.Set(context.ReadVariable(access.IndexVariable!, 0), newValue);
                return Value.FromObject(dictionary, value.TypeId);
            }
            if (access.FieldName == null)
            {
                var place = context.ReadVariable(access.IndexVariable!, 0);
                if (access.Index is ASTSliceBounds slice)
                {
                    var bounds = ((TupleValue)place.Object!).Items;
                    return Indexing.WriteSlice(value, bounds[0], bounds[1], slice.IsEndIncluded, newValue);
                }
                if (value.Object is BytesValue)
                    return Indexing.WriteByte(value, place, newValue);
                var list = ListValue.Of(value).ToModifiable();
                var index = list.CheckIndex(place, Position);
                list.SetItem(index, Modify(context, list.Items[index], pathIndex + 1, newValue));
                return Value.FromObject(list, value.TypeId);
            }
            if (value.Object is TagValue tagged)
            {
                tagged = tagged.ToModifiable();
                tagged.Content = Modify(context, tagged.Content, pathIndex, newValue);
                return Value.FromObject(tagged, value.TypeId);
            }
            var record = RecordValue.Of(value).ToModifiable();
            record.Items[access.FieldIndex] = Modify(context, record.Items[access.FieldIndex], pathIndex + 1, newValue);
            return Value.FromObject(record, value.TypeId);
        }

        /// <summary>
        /// Current value of what is about to be changed. It is optional in a dictionary.
        /// </summary>
        internal Value ReadElement(VMThread context, TypeId type)
        {
            var value = context.ReadVariable(Variable!, ParentHops);
            foreach (var access in Path)
                if (access.FieldName != null)
                    value = RecordValue.Of(value).Items[access.FieldIndex];
                else if (value.Object is DictionaryValue dictionary)
                    return Value.FromObject(dictionary.TryGet(context.ReadVariable(access.IndexVariable!, 0), out var found)
                        ? new TagValue(Outcome!.Ok, found.Share()) : new TagValue(Outcome!.Missing, Value.Void), type);
                else
                {
                    var place = context.ReadVariable(access.IndexVariable!, 0);
                    if (access.Index is ASTSliceBounds slice)
                    {
                        var bounds = ((TupleValue)place.Object!).Items;
                        return Indexing.Slice(value, bounds[0], bounds[1], slice.IsEndIncluded);
                    }
                    if (value.Object is BytesValue)
                        return Indexing.Byte(value, place);
                    var list = ListValue.Of(value);
                    value = list.Items[list.CheckIndex(place, Position)];
                }
            return value;
        }

        /// <summary>
        /// Text of what is changed: "a[index].name"
        /// </summary>
        internal string TargetToString() => Parsing.Tokenizer.ToName(VarName) + string.Concat<ElementAccess>(Path);

        internal override string ToString(int surroundingPriority)
            => PipeStart != null ? $"{TargetToString()} := {NewValue.ToString(surroundingPriority)}"
                : (Reading?.ToString() ?? TargetToString()) + $" {Assignment} {NewValue.ToString(surroundingPriority)}";
    }

    /// <summary>
    /// Element or field that is about to be changed by <see cref="ASTWriteElement"/>
    /// </summary>
    internal class ASTCurrentElement : ASTNodeWithoutSubNodes
    {
        private readonly ASTWriteElement _change;

        public ASTCurrentElement(ASTWriteElement change, TypeId type)
        {
            _change = change;
            Type = type;
            Position = change.Position;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            context.Value = _change.ReadElement(context, Type).Share();
            return (ASTSignal.Done, null);
        }

        internal override string ToString(int surroundingPriority) => _change.TargetToString();
    }

    /// <summary>
    /// What is before the pipe in "a[index] \= f". It is replaced by the current element when checking the types.
    /// </summary>
    internal class ASTPipeStart : ASTNodeWithoutSubNodes
    {
        internal ASTWriteElement? Change { get; set; }

        /// <summary>
        /// Current element, or what to use when the key is missing
        /// </summary>
        internal ASTNode? Current { get; set; }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
            => throw new InvalidOperationException("The current element is not known.");

        internal override string ToString(int surroundingPriority) 
            => Change?.Reading?.ToString(surroundingPriority) ?? Change?.TargetToString() ?? "";
    }
}

using Append.Parsing;
using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Operation on a list calling a function: "a map f", "a where f", "a sort f", "a reduce initial; f"
    /// </summary>
    internal class ASTListOperation(string Name, ASTNode[] Parameters, Variable State) : ASTNode
    {
        /// <summary>
        /// Type of the values that are given to the function
        /// </summary>
        internal TypeId ItemType { get; init; }

        public const string Map = "map";
        public const string Where = "where";
        public const string Sort = "sort";
        public const string Reduce = "reduce";

        /// <summary>
        /// Operation in progress. The steps give the parameters of each call.
        /// </summary>
        private class Progress(FunctionValue function)
        {
            public FunctionValue Function { get; } = function;
            public IEnumerator<Value[]>? Steps;
            /// <summary>
            /// What the last call returned
            /// </summary>
            public Value Returned;
            public Value Result;
        }

        /// <summary>
        /// Number of parameters of an operation, or 0 if the name is something else
        /// </summary>
        public static int ParameterCountOf(string name)
            => name switch
            {
                Map or Where or Sort => 2,
                Reduce => 3,
                _ => 0
            };

        internal override string? CalledFunctionName => Name;

        internal override int SubNodeCount => Parameters.Length;
        internal override ASTNode GetSubNode(int index)
        {
            return Parameters[index];
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            Parameters[index] = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            Progress progress;
            if (step <= Parameters.Length)
            {
                if (step > 0)
                    context.PushValue(); // push previous parameter
                if (step < Parameters.Length)
                {
                    var nextNode = Parameters[step];
                    step++;
                    return (ASTSignal.Enter, nextNode);
                }
                step++;
                progress = Start(context);
                context.WriteVariable(State, 0, new Value(TypeId.Void, default, progress));
            }
            else
            {
                context.ExitFunctionValue(this);
                progress = (Progress)context.ReadVariable(State, 0).Object!;
                progress.Returned = context.Value;
            }

            if (progress.Steps!.MoveNext())
            {
                foreach (var parameter in progress.Steps.Current)
                {
                    context.Value = parameter;
                    context.PushValue();
                }
                context.EnterFunctionValue(this, progress.Function, returnStep: step);
                return (ASTSignal.Enter, progress.Function.Function);
            }
            context.WriteVariable(State, 0, Value.Void); // the values are not needed anymore
            context.Value = progress.Result;
            return (ASTSignal.Done, null);
        }

        private Progress Start(VMThread context)
        {
            var values = new Value[Parameters.Length];
            for (int i = values.Length - 1; i >= 0; i--)
            {
                context.PopValue();
                values[i] = context.Value;
            }
            var progress = new Progress(FunctionValue.Of(values[^1]));
            var items = GetItems(values[0]);
            progress.Steps = Name switch
            {
                Map => RunMap(progress, items),
                Where => RunWhere(progress, items, isDictionary: values[0].Object is DictionaryValue),
                Sort => RunSort(progress, items),
                Reduce => RunReduce(progress, items, values[1]),
                _ => throw new NotSupportedException(Name)
            };
            return progress;
        }

        private IEnumerable<Value> GetItems(Value source)
        {
            if (source.Object is RangeValue range)
            {
                if (range.End == Number.Infinity)
                    throw new RunException($"'{Name}' would never end, as the range {range} has no end." 
                        + (Name is Map or Where ? $" To calculate only the values that are needed, write '\\ flow' before '\\ {Name}'." : ""));
                for (long i = 0; i < range.Count; i++)
                    yield return Value.FromInt(range.Start + i);
            }
            else if (source.Object is DictionaryValue dictionary)
            {
                for (int i = 0; i < dictionary.Count; i++)
                    yield return dictionary.GetPair(i, ItemType);
            }
            else
                foreach (var item in ListValue.Of(source).Items)
                    yield return item.Share();
        }

        private IEnumerator<Value[]> RunMap(Progress progress, IEnumerable<Value> items)
        {
            List<Value> result = [];
            foreach (var item in items)
            {
                yield return [item];
                result.Add(progress.Returned);
            }
            progress.Result = Value.FromObject(new ListValue([.. result]), Type);
        }

        private IEnumerator<Value[]> RunWhere(Progress progress, IEnumerable<Value> items, bool isDictionary)
        {
            List<Value> result = [];
            foreach (var item in items)
            {
                yield return [item];
                if (progress.Returned.Data.Bool)
                    result.Add(item);
            }
            if (isDictionary)
            {
                var dictionary = new DictionaryValue();
                foreach (var pair in result)
                    dictionary.Set(((TupleValue)pair.Object!).Items[0], ((TupleValue)pair.Object).Items[1]);
                progress.Result = Value.FromObject(dictionary, Type);
                yield break;
            }
            progress.Result = Value.FromObject(new ListValue([.. result]), Type);
        }

        private static IEnumerator<Value[]> RunReduce(Progress progress, IEnumerable<Value> items, Value initial)
        {
            progress.Result = initial;
            foreach (var item in items)
            {
                yield return [progress.Result, item];
                progress.Result = progress.Returned;
            }
        }

        /// <summary>
        /// Merge sort. Items that are equal stay in the same order.
        /// </summary>
        private IEnumerator<Value[]> RunSort(Progress progress, IEnumerable<Value> items)
        {
            // undef cannot be compared, so it is put at the end
            var all = items.ToArray();
            var source = all.Where(i => !Number.IsUndefined(i)).ToArray();
            var target = new Value[source.Length];
            for (long width = 1; width < source.Length; width *= 2)
            {
                for (long start = 0; start < source.Length; start += 2 * width)
                {
                    var left = start;
                    var middle = Math.Min(start + width, source.Length);
                    var right = middle;
                    var end = Math.Min(start + 2 * width, source.Length);
                    for (long i = start; i < end; i++)
                    {
                        var takeRight = left == middle;
                        if (!takeRight && right < end)
                        {
                            yield return [source[right], source[left]];
                            takeRight = progress.Returned.Data.Bool;
                        }
                        target[i] = takeRight ? source[right++] : source[left++];
                    }
                }
                (source, target) = (target, source);
            }
            progress.Result = Value.FromObject(new ListValue([.. source, .. all.Where(Number.IsUndefined)]), Type);
        }

        internal override string ToString(int surroundingPriority)
            => Operations.CallToString(Name, Parameters, surroundingPriority);
    }
}

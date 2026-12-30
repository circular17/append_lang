namespace Append.Memory
{
    public class GenericStack
    {
        private readonly List<Value> _stack = [];

        public int Count => _stack.Count;

        public void Push(Value value)
            => _stack.Add(value);

        public Value Pop()
        {
            if (_stack.Count == 0)
                throw new Exception("Stack is empty");
            var index = _stack.Count - 1;
            var result = _stack[index];
            _stack.RemoveAt(index);
            return result;
        }

        internal ReadOnlySpan<Value> Slice(int start, int count)
            => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_stack).Slice(start, count);

        public Value Peek(int index) => _stack[index];

        public void Poke(int index, Value value) => _stack[index] = value;

        /// <summary>
        /// Removes the last values, so that there remains the specified count
        /// </summary>
        public void Truncate(int count)
        {
            if (count < _stack.Count)
                _stack.RemoveRange(count, _stack.Count - count);
        }

        public void Clear()
        {
            _stack.Clear();
        }
    }
}

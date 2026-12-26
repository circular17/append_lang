using System.Diagnostics.CodeAnalysis;

namespace Append.Types
{
    /// <summary>
    /// Content of a dictionary: each key is there only once. They stay in the order in which they have been added.
    /// </summary>
    public class DictionaryValue : ContainerValue
    {
        private readonly List<Value> _keys = [];
        private readonly List<Value> _values = [];
        private readonly Dictionary<Value, int> _positions = new(new KeyComparer());

        public IReadOnlyList<Value> Keys => _keys;
        public IReadOnlyList<Value> Values => _values;
        public int Count => _keys.Count;

        internal static DictionaryValue Of(Value value) => (DictionaryValue)value.Object!;

        internal bool Contains(Value key) => _positions.ContainsKey(key);

        internal bool TryGet(Value key, out Value value)
        {
            var found = _positions.TryGetValue(key, out var position);
            value = found ? _values[position] : default;
            return found;
        }

        /// <summary>
        /// Adds a key or changes its value. The dictionary must be modifiable.
        /// </summary>
        internal void Set(Value key, Value value)
        {
            if (_positions.TryAdd(key, _keys.Count))
            {
                _keys.Add(key.Share());
                _values.Add(value);
            }
            else
                _values[_positions[key]] = value;
        }

        /// <summary>
        /// Adds what is in the other dictionary, that replaces the values of the keys that are in both
        /// </summary>
        internal void Append(DictionaryValue other)
        {
            for (int i = 0; i < other.Count; i++)
                Set(other._keys[i], other._values[i].Share());
        }

        /// <summary>
        /// This content if it can be modified, otherwise a copy
        /// </summary>
        internal DictionaryValue ToModifiable()
        {
            if (!IsShared)
                return this;
            var copy = new DictionaryValue();
            copy.Append(this);
            return copy;
        }

        internal static Value Concat(Value left, Value right)
        {
            var result = new DictionaryValue();
            result.Append(Of(left));
            result.Append(Of(right));
            return Value.FromObject(result, left.TypeId);
        }

        internal static Value Without(Value dictionary, Value key)
        {
            var source = Of(dictionary);
            if (!source.Contains(key))
                return dictionary;
            var result = new DictionaryValue();
            var removed = source._positions[key];
            for (int i = 0; i < source.Count; i++)
                if (i != removed)
                    result.Set(source._keys[i], source._values[i].Share());
            return Value.FromObject(result, dictionary.TypeId);
        }

        /// <summary>
        /// Key and value at this position, together in a tuple
        /// </summary>
        internal Value GetPair(int position, TypeId tupleType)
            => Value.FromObject(new TupleValue([_keys[position].Share(), _values[position].Share()]), tupleType);

        private class KeyComparer : IEqualityComparer<Value>
        {
            public bool Equals(Value a, Value b) => NestedValue.AreEqual(a, b);
            public int GetHashCode([DisallowNull] Value key) => NestedValue.GetHash(key);
        }
    }

    /// <summary>
    /// Values that are found with a key: "[type -> type]"
    /// </summary>
    public class DictionaryTypeDef(string keyTypeName, string valueTypeName, TypeId keyType, TypeId valueType) 
        : TypeDef(NameFor(keyTypeName, valueTypeName), [keyType, valueType])
    {
        public TypeId KeyType => Parameters[0];
        public TypeId ValueType => Parameters[1];

        public static string NameFor(string keyTypeName, string valueTypeName) 
            => $"[{TypeName.AddBrackets(keyTypeName)} -> {TypeName.AddBrackets(valueTypeName)}]";

        public override Value MakeValueFromLiteral(TypeId typeId, string text)
            => throw new NotSupportedException();

        public override string ToLiteral(Value value) => value.ToString();
    }
}

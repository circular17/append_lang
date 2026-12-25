namespace Append.Types
{
    public class TypeManager
    {
        private readonly List<TypeDef> _valueTypes = [];
        private readonly List<TypeDef> _refTypes = [];
        private readonly Dictionary<(string Name, TypeId ContentType), Tag> _tags = [];

        /// <summary>
        /// Gets the tag with this content, or None if there is nothing after it
        /// </summary>
        internal Tag FindTag(string name, TypeId contentType)
        {
            if (!_tags.TryGetValue((name, contentType), out var tag))
                _tags.Add((name, contentType), tag = new Tag(name, contentType));
            return tag;
        }

        public void AddValueType(TypeId typeId, TypeDef typeDef)
        {
            if (IsRefType(typeId))
                throw new Exception("Unexpected reference type");

            if (GetTypeIndex(typeId) != _valueTypes.Count)
                throw new Exception("Type id doesn't match index");

            _ = AddValueType(typeDef);
        }

        public TypeId AddValueType(TypeDef typeDef)
        {
            var index = _valueTypes.Count;
            _valueTypes.Add(typeDef);
            var typeId = (TypeId)(index + 1);
            return typeId;
        }

        public void AddRefType(TypeId typeId, TypeDef typeDef)
        {
            if (!IsRefType(typeId))
                throw new Exception("Unexpected value type");

            if (GetTypeIndex(typeId) != _refTypes.Count)
                throw new Exception("Type id doesn't match index");

            _ = AddRefType(typeDef);
        }

        public TypeId AddRefType(TypeDef typeDef)
        {
            var index = _refTypes.Count;
            _refTypes.Add(typeDef);
            var typeId = (TypeId)(index + 1) | TypeId.RefTypeFlag;
            return typeId;
        }

        public static bool IsRefType(TypeId typeId)
            => (typeId & TypeId.RefTypeFlag) != 0;

        public static int GetTypeIndex(TypeId typeId)
            => (int)(typeId & ~TypeId.RefTypeFlag) - 1;

        public TypeDef GetTypeDef(TypeId typeId)
        {
            if (IsRefType(typeId))
                return _refTypes[GetTypeIndex(typeId)];
            else
                return _valueTypes[GetTypeIndex(typeId)];
        }

        internal void Clear()
        {
            _refTypes.Clear();
            _valueTypes.Clear();
            _tags.Clear();
        }
    }
}

using System.Diagnostics.CodeAnalysis;

namespace Append
{
    internal class DualType
    {
        public Types.TypeId ValueTypeId { get; set; }
        public Types.TypeId RefTypeId { get; set; }

        public (Types.TypeId ValueTypeId, Types.TypeId RefTypeId) ToTuple()
            => (ValueTypeId, RefTypeId);
    }

    public record Scope(string Name, Scope? Parent)
    {

        private readonly Dictionary<string, DualType> _types = [];

        private readonly Dictionary<string, List<AST.ASTFunction>> _functions = [];

        private readonly Dictionary<string, List<AST.ASTFunction>> _genericFunctions = [];

        private Dictionary<string, AST.Variable> _variables = [];

        /// <summary>
        /// Whether the variables that are outside of it are not visible, contrary to the functions
        /// </summary>
        internal bool HidesVariables { get; init; }

        /// <summary>
        /// Whether the variable would be visible without <see cref="HidesVariables"/>
        /// </summary>
        internal bool IsHidden(string variableName)
        {
            var hides = false;
            for (var scope = this; scope != null; scope = scope.Parent)
            {
                if (scope._variables.ContainsKey(variableName))
                    return hides;
                hides |= scope.HidesVariables;
            }
            return false;
        }

        /// <summary>
        /// Innermost scope that hides the variables, if there is one
        /// </summary>
        internal Scope? FindHiding()
        {
            var scope = this;
            while (scope != null && !scope.HidesVariables)
                scope = scope.Parent;
            return scope;
        }

        /// <summary>
        /// Same scope, except that the variables defined afterwards will not be visible
        /// </summary>
        internal Scope WithCurrentVariables()
        {
            var copy = (Scope)MemberwiseClone();
            copy._variables = new(_variables);
            return copy;
        }

        public void AddType(Types.TypeId typeId, Types.TypeDef typeDef) => AddType(typeId, typeDef.Name);

        /// <summary>
        /// Gives a name to a type, which can have several ones
        /// </summary>
        public void AddType(Types.TypeId typeId, string name)
        {
            if (!_types.TryGetValue(name, out var dualType))
            {
                dualType = new DualType();
                _types.Add(name, dualType);
            }
            if (Types.TypeManager.IsRefType(typeId))
            {
                if (dualType.RefTypeId != Types.TypeId.None)
                    throw new Exception("Type already defined in scope");
                dualType.RefTypeId = typeId;
            }
            else
            {
                if (dualType.ValueTypeId != Types.TypeId.None)
                    throw new Exception("Type already defined in scope");
                dualType.ValueTypeId = typeId;
            }
        }

        public void AddFunction(AST.ASTFunction function)
        {
            var functions = function.Generic == null ? _functions : _genericFunctions;
            if (!functions.TryGetValue(function.Name, out var list))
            {
                list = [];
                functions.Add(function.Name, list);
            }
            if (list.Any(f => f.SameParameterTypes(function.Parameters.Select(p => p.TypeId))))
                throw new DuplicateSignatureException();
            list.Add(function);
        }

        /// <summary>
        /// Adds a variable, unless there is already one with this name in this very scope
        /// </summary>
        public bool TryAddVariable(AST.Variable variable)
            => _variables.TryAdd(variable.Name, variable);

        /// <summary>
        /// All visible functions with this name, from the innermost scope
        /// </summary>
        public IEnumerable<AST.ASTFunction> FindFunctions(string name)
        {
            for (var scope = this; scope != null; scope = scope.Parent)
                if (scope._functions.TryGetValue(name, out var list))
                    foreach (var function in list)
                        yield return function;
        }

        /// <summary>
        /// All visible generic functions with this name, from the innermost scope
        /// </summary>
        internal IEnumerable<AST.ASTFunction> FindGenericFunctions(string name)
        {
            for (var scope = this; scope != null; scope = scope.Parent)
                if (scope._genericFunctions.TryGetValue(name, out var list))
                    foreach (var function in list)
                        yield return function;
        }

        public bool TryFindType(string name, out (Types.TypeId ValueTypeId, Types.TypeId RefTypeId) type)
        {
            if (_types.TryGetValue(name, out var dualType))
            {
                type = dualType.ToTuple();
                return true;
            }
            else if (Parent != null)
                return Parent.TryFindType(name, out type);
            {
                type = (Types.TypeId.None, Types.TypeId.None);
                return false;
            }
        }

        public bool TryFindVariable(string variableName, [NotNullWhen(true)]out AST.Variable? variable)
        {
            if (!_variables.TryGetValue(variableName, out variable))
            {
                if (Parent != null && !HidesVariables)
                    return Parent.TryFindVariable(variableName, out variable);
                else
                    return false;
            }
            else
                return true;
        }

        /// <summary>
        /// Copies the types and functions, to be able to go back to them
        /// </summary>
        /// <returns>Action that cancels what has been added since then</returns>
        internal Action TakeSnapshot()
        {
            var types = _types.ToDictionary(t => t.Key, t => t.Value.ToTuple());
            var functions = _functions.ToDictionary(f => f.Key, f => f.Value.Count);
            var genericFunctions = _genericFunctions.ToDictionary(f => f.Key, f => f.Value.Count);
            return () =>
            {
                _types.Clear();
                foreach (var (name, (valueType, refType)) in types)
                    _types.Add(name, new DualType { ValueTypeId = valueType, RefTypeId = refType });
                Restore(_functions, functions);
                Restore(_genericFunctions, genericFunctions);
            };

            static void Restore(Dictionary<string, List<AST.ASTFunction>> all, Dictionary<string, int> counts)
            {
                foreach (var name in all.Keys.ToArray())
                    if (counts.TryGetValue(name, out var count))
                        all[name].RemoveRange(count, all[name].Count - count);
                    else
                        all.Remove(name);
            }
        }

        internal void Clear()
        {
            _functions.Clear();
            _genericFunctions.Clear();
            _types.Clear();
            _variables.Clear();
        }
    }
}

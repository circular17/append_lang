using Append.AST;
using Append.Types;

namespace Append
{
    /// <summary>
    /// Generic functions and types. There is a new function for each choice of types, and the same for types.
    /// </summary>
    internal partial class TypeChecker
    {
        /// <summary>
        /// Generic function that may be suitable for a call, with the types that are chosen so far
        /// </summary>
        private record GenericCall(ASTFunction Function)
        {
            public Dictionary<string, TypeId> Choice { get; } = [];
        }

        /// <summary>
        /// Generic types defined in the program
        /// </summary>
        private readonly Dictionary<string, ASTTypeDef> _genericDefinitions = [];

        /// <summary>
        /// How many generic functions or types are being made for the needs of another one
        /// </summary>
        private int _genericDepth;
        // A failed console entry must not leave partially checked specializations.
        private List<(GenericHeader Header, string Key)>? _newInstances;
        private const int MaxGenericDepth = 40;
        private const int MaxGenericNameLength = 10_000;

        /// <summary>
        /// Checks that the names of free types are not the ones of other types, and creates opaque types for them
        /// </summary>
        private void CheckFreeNames(IEnumerable<string> names, ASTNode node)
        {
            foreach (var name in names)
            {
                if (GlobalScope.TryFindType(name, out _) || _definitions.ContainsKey(name) || _genericDefinitions.ContainsKey(name))
                    throw new CompileException($"'{name}' is already the name of a type. Choose another name for the one that can be anything.", 
                        node.Position);
                if (names.Count(n => n == name) > 1)
                    throw new CompileException($"The type '{name}' is several times before the dash.", node.Position);
                if (GlobalScope.TryFindType(OpaqueTypeDef.NameFor(name), out _))
                    continue;
                var type = new OpaqueTypeDef(name);
                var id = Types.AddRefType(type);
                GlobalScope.AddType(id, type);
                NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            }
        }

        private void CheckFreeTypes(ASTFunction function)
        {
            var freeTypes = function.Generic!.FreeTypes;
            CheckFreeNames(freeTypes.Select(t => t.Name), function);
            foreach (var type in freeTypes)
                if (!function.Parameters.Select(p => p.TypeName).Append(function.ReturnTypeName).Any(t => TypeName.FindNames(t).Contains(type.Name)))
                    throw new CompileException($"The type '{type.Name}' must be in the parameters or in the declared result of '{function.Name}', "
                        + "as it is deduced from them.", function.Position);
        }

        /// <summary>
        /// Checks a generic function when reaching its definition, for the types that it must accept
        /// </summary>
        private void CheckGenericFunction(ASTFunction function, Scope scope)
        {
            if (_isLibraryVerified && function.Parent == _library && function.Generic!.Pending.Count == 0)
            {
                // the source is always the same, so only the functions that are made for a program need to be checked
                function.Generic.Scope = scope.WithCurrentVariables();
                return;
            }
            var generic = function.Generic!;
            var choice = generic.FreeTypes.ToDictionary(t => t.Name, 
                t => FindType(t.Like ?? OpaqueTypeDef.NameFor(t.Name), function));
            if (choice.ContainsValue(TypeId.Void))
                throw new CompileException("There is no value of type void.", function.Position);
            var model = MakeFunction(function, choice, function.Position);
            generic.Scope = scope.WithCurrentVariables();
            CheckFunction(model, generic.Scope);
            foreach (var (pending, pendingChoice, position) in generic.Pending)
                if (pending != model)
                    CheckMadeFunction(function, pending, pendingChoice, position);
            generic.Pending.Clear();
        }

        /// <summary>
        /// Function for a choice of types, made the first time
        /// </summary>
        /// <param name="position">Position of the call</param>
        private ASTFunction MakeFunction(ASTFunction function, Dictionary<string, TypeId> choice, int position)
        {
            var generic = function.Generic!;
            var key = string.Join(",", generic.FreeTypes.Select(t => choice[t.Name]));
            if (generic.Instances.TryGetValue(key, out var made))
                return made;
            made = generic.Instantiate(choice.ToDictionary(c => c.Key, c => TypeName.ToArgument(NameOf(c.Value))));
            made.Depth = function.Depth;
            made.Parent = function.Parent;
            if (_library != null && made.Parent == _library)
                StandardLibrary.ClearPositions(made);
            generic.Instances.Add(key, made);
            _newInstances?.Add((generic, key));
            FindSignature(made);
            if (generic.Scope == null)
                generic.Pending.Add((made, choice, position));
            else
                CheckMadeFunction(function, made, choice, position);
            return made;
        }

        private void CheckMadeFunction(ASTFunction function, ASTFunction made, Dictionary<string, TypeId> choice, int position)
        {
            if (function.Parent == _library && function.Name is "sum" or "average" or "min" or "max" && function.ParameterCount == 1
                && choice.Values.FirstOrDefault(t => Types.GetTypeDef(t) is not OpaqueTypeDef && !AcceptsSpecialNumber(t)) is var other and not TypeId.None)
                throw new CompileException($"'{function.Name}' applies to numbers but the elements are of type {NameOf(other)}."
                    + (function.Name is "min" or "max" ? $" To find the {(function.Name == "min" ? "first" : "last")} one in order, write for example: a "
                        + (FindFlowItemType(function.Variables[0].TypeId) != TypeId.None ? "\\ list \\ " : "") + $"{(function.Name == "min" ? "first" : "last")} '<'." : ""), position);
            if (_genericDepth == MaxGenericDepth)
                throw new CompileException($"The function '{function.Name}' always needs to call itself with other types.", position);
            _genericDepth++;
            var warningCount = Warnings.Count; // they are already given for the definition
            try
            {
                CheckFunction(made, function.Generic!.Scope!);
            }
            catch (CompileException e) when (_genericDepth < MaxGenericDepth)
            {
                throw new CompileException($"'{function.Name}' cannot be used with "
                    + string.Join(", ", choice.Select(c => $"{c.Key} = {NameOf(c.Value)}")) + $": {e.Message}", position);
            }
            Warnings.RemoveRange(warningCount, Warnings.Count - warningCount);
            _genericDepth--;
        }

        // Only direct arguments can be promoted. A list of int, for instance,
        // cannot be passed as a list of float without converting its contents.
        private bool UnifyArgument(GenericCall call, int index, TypeId given)
        {
            var parameter = call.Function.Variables[index].TypeId;
            if (Types.GetTypeDef(parameter) is OpaqueTypeDef free
                && call.Choice.TryGetValue(free.FreeName, out var chosen)
                && (chosen, given) is (TypeId.Int, TypeId.Float or TypeId.Decimal) or (TypeId.Float or TypeId.Decimal, TypeId.Int)
                && call.Function.Parameters.Count(p => p.TypeId == parameter) > 1)
            {
                call.Choice[free.FreeName] = chosen == TypeId.Int ? given : chosen;
                return true;
            }
            return Unify(parameter, given, call.Choice);
        }

        private static ASTNode PromoteInt(ASTNode node, TypeId type)
            => new ASTUnaryIntrinsic(node, type == TypeId.Decimal ? UnaryIntrinsic.IntToDecimal : UnaryIntrinsic.IntToFloat)
                { Type = type, Position = node.Position };

        /// <summary>
        /// Chooses between generic functions, the most specific one being preferred
        /// </summary>
        /// <returns>The function made for these types, or null if there is none</returns>
        private ASTFunction? ChooseGeneric(List<GenericCall> calls, TypeId[] types, string name, int position, ASTCall? call = null)
        {
            if (calls.Count == 0)
                return null;
            var chosen = calls.FirstOrDefault(c => calls.All(other => other == c || IsMoreSpecific(c.Function, other.Function)))
                ?? throw new CompileException($"There are several functions '{name}' for ({string.Join(", ", types.Select(NameOf))}): "
                    + string.Join(" or ", calls.Select(c => Signature(c.Function))) + ".", position);
            var unknown = chosen.Function.Generic!.FreeTypes.FirstOrDefault(t => !chosen.Choice.ContainsKey(t.Name));
            if (unknown != null && name == ASTRecordToDictionary.Name && IsBuiltIn(chosen.Function) && Types.GetTypeDef(types[0]) is not OpaqueTypeDef)
            {
                chosen.Choice[unknown.Name] = FindCommonFieldType(types[0], position);
                unknown = null;
            }
            if (unknown != null && IsOnlyInResult(chosen.Function, unknown.Name))
                throw new CompileException($"The result of '{name}' has the type that is expected, which is not known here. "
                    + "Store it in a variable with a type, for example: let x: type" 
                    + (FindOutcome(chosen.Function.ReturnType) is { } outcome ? outcome.CanFail ? " | err" : "?" : "") + " = ...", position);
            if (unknown != null)
                throw new CompileException($"The type '{unknown.Name}' of the function '{name}' cannot be deduced here. "
                    + "Store the value in a variable with a type.", position);
            var made = MakeFunction(chosen.Function, chosen.Choice, position);
            if (call != null)
                for (int i = 0; i < types.Length; i++)
                {
                    var target = made.Variables[i].TypeId;
                    if (types[i] == TypeId.Int && target is TypeId.Float or TypeId.Decimal
                        && Types.GetTypeDef(chosen.Function.Variables[i].TypeId) is OpaqueTypeDef)
                        call.Parameters[i] = PromoteInt(call.Parameters[i], types[i] = target);
                }
            return AreAccepted(types, ParameterTypes(made)) ? made : null;
        }

        private static bool IsOnlyInResult(ASTFunction function, string freeName)
            => !function.Parameters.Any(p => TypeName.FindNames(p.TypeName).Contains(freeName));

        /// <summary>
        /// Generic function called by the node whose result depends on the type that is expected, or null
        /// </summary>
        private static ASTFunction? FindDependingOnExpected(ASTNode node, Scope scope)
            => node is not ASTCall call ? null : scope.FindGenericFunctions(call.FunctionName).FirstOrDefault(f => f.ParameterCount == call.Parameters.Length
                && f.Generic!.FreeTypes.Any(t => IsOnlyInResult(f, t.Name)));

        /// <summary>
        /// Type to expect from the node when its value is taken out of "T?" or "T | err", if this is useful to know its type
        /// </summary>
        private TypeId[]? ExpectOutcome(ASTNode node, Scope scope, IReadOnlyCollection<TypeId>? expected)
            => expected?.Distinct().ToArray() is [var type] && type is not (TypeId.None or TypeId.Void)
                && FindDependingOnExpected(node, scope) is { } function && FindOutcome(function.ReturnType) is { } outcome
                ? [FindOutcomeType(type, outcome.CanFail)] : null;

        /// <summary>
        /// Chooses the free types that are only in the result, according to the type that is expected
        /// </summary>
        private void UnifyResult(GenericCall call, IReadOnlyCollection<TypeId>? expected)
        {
            if (call.Function.ReturnType == TypeId.None || expected?.Distinct().ToArray() is not [var type] || type is TypeId.None or TypeId.Void
                || call.Function.Generic!.FreeTypes.All(t => !IsOnlyInResult(call.Function, t.Name)))
                return;
            // the alternatives of a choice are mixed with the error
            if (FindOutcome(call.Function.ReturnType) is { CanFail: true, Optional: false } declared && FindOutcome(type) is { CanFail: true } wanted)
                Unify(declared.ValueType, FindValueType(wanted), call.Choice);
            else if (FindOutcome(call.Function.ReturnType) is { CanFail: true, Optional: false } fallible)
                Unify(fallible.ValueType, type, call.Choice); // then the message tells to handle the error
            else
                Unify(call.Function.ReturnType, type, call.Choice);
        }

        /// <summary>
        /// Type without the error, which can be optional
        /// </summary>
        private TypeId FindValueType(OutcomeTypeDef outcome)
            => outcome is { CanFail: true, Optional: true } ? FindOutcomeType(outcome.ValueType, canFail: false) : outcome.ValueType;

        private bool IsMoreSpecific(ASTFunction function, ASTFunction other)
        {
            Dictionary<string, TypeId> choice = [];
            return ParameterTypes(other).Zip(ParameterTypes(function)).All(p => Unify(p.First, p.Second, choice));
        }

        /// <summary>
        /// Type that a parameter of the call should have, or None if it is not known
        /// </summary>
        private TypeId FindExpectedType(GenericCall generic, int index, ASTCall call, Scope scope)
        {
            var parameter = generic.Function.Variables[index].TypeId;
            var type = ApplyChoice(parameter, generic.Choice, call.Position);
            if (type != TypeId.None)
                return type;
            var choice = generic.Choice.ToDictionary();
            Guess(parameter, call.Parameters[index], choice, scope);
            return ApplyChoice(parameter, choice, call.Position);
        }

        /// <summary>
        /// Looks for the free types in what is written, before checking it. For example "#node (#empty, 5, #empty)" 
        /// tells that T is int, and so what #empty is.
        /// </summary>
        private void Guess(TypeId parameter, ASTNode node, Dictionary<string, TypeId> choice, Scope scope)
        {
            switch (node, Types.GetTypeDef(parameter))
            {
                case (ASTConst constant, _):
                    Unify(parameter, constant.Value.TypeId, choice);
                    break;
                case (ASTInterpolation, _):
                    Unify(parameter, TypeId.String, choice);
                    break;
                case (ASTReadVar read, _):
                    if (scope.TryFindVariable(read.VarName, out var variable))
                        Unify(parameter, variable.TypeId, choice);
                    break;
                case (ASTTag { SubNodeCount: > 0 } tag, TagTypeDef type):
                    if (type.FindTag(tag.TagName) is Tag { HasContent: true } found)
                        Guess(found.ContentType, tag.GetSubNode(0), choice, scope);
                    break;
                case (ASTTuple tuple, TupleTypeDef type) when tuple.SubNodeCount == type.ElementTypes.Length:
                    for (int i = 0; i < tuple.SubNodeCount; i++)
                        Guess(type.ElementTypes[i], tuple.GetSubNode(i), choice, scope);
                    break;
                case (ASTDictionary dictionary, DictionaryTypeDef type):
                    for (int i = 0; i < dictionary.SubNodeCount; i++)
                        Guess(type.Parameters[i % 2], dictionary.GetSubNode(i), choice, scope);
                    break;
                case (ASTList list, ListTypeDef type):
                    for (int i = 0; i < list.SubNodeCount; i++)
                        Guess(type.ElementType, list.GetSubNode(i), choice, scope);
                    break;
                case (ASTRecord record, RecordTypeDef type):
                    for (int i = 0; i < record.SubNodeCount; i++)
                        if (Array.IndexOf(type.FieldNames, record.FieldNames[i]) is >= 0 and int index)
                            Guess(type.FieldTypes[index], record.GetSubNode(i), choice, scope);
                    break;
            }
        }

        /// <summary>
        /// Checks a lambda or a function between quotes when only its parameters are known: with "(T => U)", 
        /// the function gives the type U
        /// </summary>
        private bool TryCheckFunctionForGeneric(ASTCall call, int index, List<GenericCall> generic, Scope scope, Context context)
        {
            if (call.Parameters[index] is not (ASTLambda or ASTFunctionRef))
                return false;
            foreach (var (function, choice) in generic.Select(c => (c.Function, c.Choice)))
            {
                if (Types.GetTypeDef(function.Variables[index].TypeId) is not FunctionTypeDef type)
                    continue;
                TypeId[] parameters = [.. type.Parameters.Select(p => ApplyChoice(p, choice, call.Position))];
                if (parameters.Contains(TypeId.None))
                    continue;
                CheckFunctionValue(call, index, scope, context, parameters, TypeId.None);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Replaces the free types by the chosen ones
        /// </summary>
        /// <returns>None if one of them is not chosen yet</returns>
        private TypeId ApplyChoice(TypeId type, Dictionary<string, TypeId> choice, int position)
        {
            var name = NameOf(type);
            var free = TypeName.FindFreeNames(name);
            if (free.Length == 0)
                return type;
            if (!free.All(choice.ContainsKey))
                return TypeId.None;
            return FindType(TypeName.ReplaceFree(name, n => TypeName.ToArgument(NameOf(choice[n]))), 
                new ASTConst(Value.Void) { Position = position });
        }

        /// <summary>
        /// Chooses the free types of the parameter so that it accepts the given type
        /// </summary>
        /// <returns>False if it is not possible</returns>
        private bool Unify(TypeId parameter, TypeId given, Dictionary<string, TypeId> choice, 
            HashSet<(TypeId, TypeId)>? known = null)
        {
            if (given is TypeId.None or TypeId.Void)
                return parameter == given;
            if (TypeName.FindFreeNames(NameOf(parameter)).Length == 0)
                return parameter == given || IsConvertible(given, parameter);
            known ??= [];
            if (!known.Add((parameter, given)))
                return true; // recursive type

            switch (Types.GetTypeDef(parameter), Types.GetTypeDef(given))
            {
                case (OpaqueTypeDef free, _):
                    if (!choice.TryGetValue(free.FreeName, out var chosen) || IsConvertible(chosen, given))
                        choice[free.FreeName] = given;
                    else if (chosen != given && !IsConvertible(given, chosen))
                        return false;
                    return true;

                case (ListTypeDef a, ListTypeDef b):
                    return Unify(a.ElementType, b.ElementType, choice, known);

                case (DictionaryTypeDef a, DictionaryTypeDef b):
                    return UnifyAll(a.Parameters, b.Parameters);

                case (TupleTypeDef a, TupleTypeDef b):
                    return UnifyAll(a.ElementTypes, b.ElementTypes);

                case (RecordTypeDef a, RecordTypeDef b):
                    return a.Definition != null && b.Definition != null
                        ? a.Definition.Origin is var (origin, wanted) && b.Definition.Origin is var (otherOrigin, chosenTypes) && origin == otherOrigin
                            && UnifyAll([.. wanted.Values], [.. chosenTypes.Values])
                        : a.FieldNames.SequenceEqual(b.FieldNames) && UnifyAll(a.FieldTypes, b.FieldTypes);

                case (FunctionTypeDef a, FunctionTypeDef b):
                    return UnifyAll(a.Parameters, b.Parameters) && Unify(a.ReturnType, b.ReturnType, choice, known);

                case (TagTypeDef a, var b):
                    var (tags, others) = b is TagTypeDef given_ ? (given_.Tags, given_.Others) : ([], [given]);
                    foreach (var tag in tags)
                        if (a.FindTag(tag.Name) is not Tag same || same.HasContent != tag.HasContent
                            || same.HasContent && !Unify(same.ContentType, tag.ContentType, choice, known))
                            return false;
                    return others.Except(a.Others).All(other => a.Others.Any(o => Unify(o, other, choice, known)));

                default:
                    return false;
            }

            bool UnifyAll(TypeId[] parameters, TypeId[] types)
                => parameters.Length == types.Length && parameters.Zip(types).All(p => Unify(p.First, p.Second, choice, known));
        }

        /// <summary>
        /// Finds the type "type-type-name". Each generic type takes the types that it needs just before it.
        /// </summary>
        private TypeId FindGenericType(string[] parts, ASTNode node)
        {
            var known = new Stack<TypeId>();
            foreach (var part in parts)
            {
                var name = part.TrimEnd('?');
                if (!_genericDefinitions.TryGetValue(name, out var definition))
                {
                    known.Push(FindType(part, node));
                    continue;
                }
                var count = definition.FreeNames.Length;
                if (known.Count < count)
                    throw new CompileException($"The type '{name}' needs {(count == 1 ? "a type" : $"{count} types")} before it: '"
                        + string.Concat(definition.FreeNames.Select(n => n + "-")) + $"{name}'.", node.Position);
                var type = MakeType(definition, [.. Enumerable.Range(0, count).Select(_ => known.Pop()).Reverse()], node);
                if (part != name)
                    type = FindOutcomeType(type, canFail: false);
                known.Push(type);
            }
            if (known.Count > 1)
                throw new CompileException(_genericDefinitions.ContainsKey(parts[^1].TrimEnd('?'))
                    ? $"There are too many types in '{string.Join("-", parts)}'."
                    : $"The type '{parts[^1]}' does not apply to other types.", node.Position);
            return known.Pop();
        }

        private TypeId MakeType(ASTTypeDef generic, TypeId[] types, ASTNode node)
        {
            if (types.Contains(TypeId.Void))
                throw new CompileException("There is no value of type void.", node.Position);
            var arguments = types.Select(t => TypeName.ToArgument(NameOf(t))).ToArray();
            var name = string.Join("-", [.. arguments, generic.Name]);
            if (GlobalScope.TryFindType(name, out _) || _definitions.ContainsKey(name))
                return FindType(name, node);

            // the names become longer and longer when a type needs itself with other types
            if (_genericDepth == MaxGenericDepth || name.Split('-').Count(n => n == generic.Name) > MaxGenericDepth
                || name.Length > MaxGenericNameLength || TypeName.CountLevels(name) > MaxGenericDepth)
                throw new CompileException($"The type '{generic.Name}' always needs itself with other types.", generic.Position);
            var choice = generic.FreeNames.Zip(arguments).ToDictionary(p => p.First, p => p.Second);
            var definition = new ASTTypeDef(name, [.. generic.TypeNames.Select(t => TypeName.Replace(t, choice))]) 
            { 
                Position = generic.Position, 
                Calculations = generic.Calculations, 
                Defaults = generic.Defaults, 
                Origin = (generic, generic.FreeNames.Zip(types).ToDictionary(p => p.First, p => p.Second)) 
            };
            _definitions.Add(name, definition);
            _genericDepth++;
            if (IsCreatedFirst(generic))
            {
                CreateIncomplete(definition);
                CompleteAll();
            }
            var type = FindType(name, node);
            _genericDepth--;
            return type;
        }
    }
}

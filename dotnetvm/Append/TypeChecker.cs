using System.Numerics;
using System.Globalization;
using Append.AST;
using Append.Parsing;
using Append.Drawings;
using Append.Types;
using Append.Web;

namespace Append
{
    /// <summary>
    /// Resolves variables and functions, and verifies types. It goes through the program once:
    /// - a variable is visible after its definition, until the end of its block
    /// - a function is visible in its whole block if its return type is declared,
    ///   otherwise only after its definition, once its return type has been inferred
    /// </summary>
    internal partial class TypeChecker(Scope GlobalScope, TypeManager Types)
    {
        /// <summary>
        /// Function (or main program) being checked
        /// </summary>
        private class Context(ASTVarContainer container)
        {
            public ASTVarContainer Container { get; } = container;
            public Stack<LoopContext> Loops { get; } = [];
            public int ProtectedDepth { get; set; }
            /// <summary>
            /// Type of the values returned so far, when it needs to be inferred
            /// </summary>
            public TypeId InferredType { get; set; } = TypeId.None;
        }

        private class LoopContext
        {
            public bool HasBreak { get; set; }
        }

        /// <summary>
        /// Types defined in the standard library or in the program, and the type of errors that is defined in the same way
        /// </summary>
        private readonly Dictionary<string, ASTTypeDef> _definitions = new()
        {
            ["err"] = new ASTTypeDef("err", ["#err string"])
        };

        /// <summary>
        /// Definitions that are being followed, to find the real type
        /// </summary>
        private readonly HashSet<ASTTypeDef> _followed = [];

        /// <summary>
        /// Types that accept only one tag
        /// </summary>
        private readonly Dictionary<Tag, TypeId> _singleTagTypes = [];

        /// <summary>
        /// Types that accept several tags, except the optional values and errors
        /// </summary>
        private readonly List<(TypeId Id, TagTypeDef Definition)> _choices = [];

        /// <summary>
        /// Types that are created but which tags are not known yet
        /// </summary>
        private readonly Dictionary<TagTypeDef, (ASTTypeDef Definition, TypeId Id)> _incomplete = [];

        /// <summary>
        /// Same for the records containing themselves
        /// </summary>
        private readonly Queue<(ASTTypeDef Definition, RecordTypeDef Type)> _incompleteRecords = [];

        /// <summary>
        /// Tags of the types defined in the program
        /// </summary>
        private readonly HashSet<Tag> _definedTags = [];

        private readonly List<ASTMakeFunction> _functionValues = [];

        /// <summary>
        /// Functions of the calculated fields that have been checked
        /// </summary>
        private readonly List<ASTFunction> _calculations = [];

        /// <summary>
        /// What is probably a mistake, although the program can run
        /// </summary>
        public List<CompileWarning> Warnings { get; } = [];

        internal bool UseNativeOptimizations { get; init; }
        private ASTMain? _library;

        private bool IsBuiltIn(ASTFunction function)
            => function.IsIntrinsic || _library != null && function.Parent == _library;

        internal void LoadStandardLibrary(ASTMain library)
        {
            foreach (var instruction in library.Instructions)
                if (instruction is not (ASTFunction or ASTTypeDef))
                    throw new CompileException("Only function and type declarations are supported in the standard library.", instruction.Position);
            _library = library;
            StandardLibrary.ClearPositions(library);
            Check(library, library, GlobalScope);
            _isLibraryVerified = true;
            _libraryTypes.UnionWith([.. GlobalScope.TypeNames, .. _definitions.Keys, .. _genericDefinitions.Keys]);
        }

        /// <summary>
        /// Names of the types that exist in any file
        /// </summary>
        private readonly HashSet<string> _libraryTypes = [];

        /// <summary>
        /// Whether the generic functions of the standard library have already been checked for any type, by any type checker
        /// </summary>
        private static volatile bool _isLibraryVerified;

        public void Check(ASTMain main)
        {
            main.Depth = 0;
            CheckModules(main, main);
            var imported = Import(main, GlobalScope);
            Check(main, main, new Scope("main", imported) { Imported = imported == GlobalScope ? null : imported });
        }

        /// <summary>
        /// Checks the modules that a program or a part of it needs. Their variables are in the frame of the program.
        /// </summary>
        private void CheckModules(ASTMain main, ASTMain program)
        {
            foreach (var module in program.Modules)
            {
                var imported = Import(module, GlobalScope);
                module.File!.Scope = new Scope("module", imported) { Imported = imported == GlobalScope ? null : imported };
                Check(main, module, module.File.Scope, used: false);
            }
        }

        /// <summary>
        /// Makes a scope with what is exported by the modules that are used
        /// </summary>
        private Scope Import(ASTMain program, Scope parent)
        {
            if (program.Uses.Length == 0)
                return parent;
            var scope = new Scope("use", parent);
            for (int i = 0; i < program.Uses.Length; i++)
            {
                var (path, alias, file) = program.Uses[i];
                if (file?.Scope == null)
                    continue;
                foreach (var name in file.Exports!)
                    if (!scope.TryImport(file.Scope, name, alias == null ? name : alias + ModuleName.Separator + name, out var conflict))
                    {
                        var other = program.Uses.Take(i).First(u => u.Alias == null && (conflict == null ? u.File!.Exports!.Contains(name) && u.File.Scope!.HasVariable(name) 
                            : u.File!.Exports!.Contains(name) && u.File.Scope!.HasSame(conflict)));
                        throw new CompileException((conflict == null ? $"'{name}'" : $"The function '{name}' for {Signature(conflict)}") 
                            + $" is defined in \"{other.Path}\" and in \"{path}\". {Parser.DescribeAlias(path)}", program.Uses[i].Position);
                    }
            }
            return scope;
        }

        /// <summary>
        /// Error when something that comes from a module is defined again
        /// </summary>
        private static CompileException AlreadyInModule(string description, string name, int position)
            => new($"{description} is already defined in a module that is used here. Choose another name, or give a name to the module: "
                + $"'use name = \"path\"', and then write 'name::{name}'.", position);

        /// <summary>
        /// Checks what is added to a program that is already running. In case of an error, the types are as before.
        /// </summary>
        /// <param name="main">Program having the variables</param>
        /// <param name="known">Scope of what is already defined, which can be defined again</param>
        /// <returns>Scope containing also the new names</returns>
        internal Scope CheckNext(ASTMain main, ASTMain next, Scope known)
        {
            Warnings.Clear();
            var restore = TakeSnapshot();
            _newInstances = [];
            try
            {
                CheckModules(main, next);
                var scope = new Scope("next", Import(next, known));
                Check(main, next, scope);
                return scope;
            }
            catch
            {
                foreach (var (header, key) in _newInstances)
                    header.Instances.Remove(key);
                _genericDepth = 0;
                restore();
                throw;
            }
            finally
            {
                _newInstances = null;
            }
        }

        private Action TakeSnapshot()
        {
            var restoreScope = GlobalScope.TakeSnapshot();
            var restoreAll = new[] { Copy(_definitions), Copy(_genericDefinitions), Copy(_singleTagTypes), 
                Copy(_fieldOrders), Copy(_choices), Copy(_definedTags) };
            return () =>
            {
                restoreScope();
                foreach (var restore in restoreAll)
                    restore();
                _followed.Clear();
                _incomplete.Clear();
                _incompleteRecords.Clear();
                _comparedTypes.Clear();
                _isCompleting = false;
            };

            static Action Copy<T>(ICollection<T> items)
            {
                T[] copy = [.. items];
                return () =>
                {
                    items.Clear();
                    foreach (var item in copy)
                        items.Add(item);
                };
            }
        }

        private void Check(ASTMain main, ASTMain instructions, Scope scope, bool used = true)
        {
            _functionValues.Clear();
            _calculations.Clear();
            ASTTypeDef[] definitions = [.. instructions.Instructions.OfType<ASTTypeDef>()];
            DefineTypes(definitions, main);
            try
            {
                CheckInstructions(instructions, scope, new Context(main), used, tail: false);
                foreach (var function in _functionValues)
                    function.Captured = FindCapturedVariables(function.Function, function.IsLambda ? "A lambda" : null, function.Position);
                foreach (var function in _calculations)
                {
                    FindCapturedVariables(function, function.IsDefault ? "A default value" : "A calculated field", function.Position);
                    if (function.IsDefault)
                        CheckDefaultEnds(function);
                }
                for (int i = 0; i < Warnings.Count; i++)
                    if (Warnings[i].Message.Contains("{."))
                        Warnings[i] = new CompileWarning(UseNamesOfRecords(Warnings[i].Message, [.. _definitions.Values]), Warnings[i].Position);
            }
            catch (CompileException e)
            {
                throw new CompileException(UseNamesOfRecords(e.Message, [.. _definitions.Values]), e.Position);
            }
        }

        /// <summary>
        /// Writes "person" instead of "{. name: string, age: int }" when the program gives a name to this record
        /// </summary>
        private string UseNamesOfRecords(string message, ASTTypeDef[] definitions)
        {
            var records = definitions.Where(d => d.FreeNames.Length == 0)
                .Select(d => (d.Name, Content: NameOf(FindType(d.Name, d))))
                .Where(r => r.Content.StartsWith("{."))
                .OrderByDescending(r => r.Content.Length); // a record can contain another one
            foreach (var (name, content) in records)
                message = message.Replace(content, name);
            return message;
        }

        /// <summary>
        /// Checks a node and its subnodes
        /// </summary>
        /// <param name="used">Whether the value matters, or only the effects</param>
        /// <param name="tail">Whether it is the last action of a function</param>
        /// <param name="expected">Types that would be suitable, in case the node alone does not tell its type</param>
        /// <returns>The node or its replacement</returns>
        private ASTNode Check(ASTNode node, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected = null)
        {
            node = CheckNode(node, scope, context, used, tail, expected);
            if (!used && FindTagType(node.Type)?.FindTag("err") is { ContentType: TypeId.String })
                throw new CompileException($"This can be an error, which is ignored: use '{ASTRequire.Name}' or cases.", 
                    node.Position);
            if (!used && node.Type is not (TypeId.None or TypeId.Void) && HasNoEffect(node))
                Warnings.Add(new CompileWarning(DescribeNoEffect(node), node.Position));
            if (tail && context.Container is ASTFunction function
                && FindOutcome(function.ReturnType) is { Optional: true } outcome
                && Convert(node, outcome.ValueType) is ASTNode returned && returned.Type == outcome.ValueType)
                return new ASTImplicitOk(returned, function.ReturnType, outcome.Ok);
            return used && expected is { Count: 1 } ? Convert(node, expected.First()) : node;
        }

        private ASTNode CheckNode(ASTNode node, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected)
        {
            if (node is not (ASTMatchedValue or ASTCurrentElement))
                node.Type = TypeId.Void;
            if (FindFunctionTypes(expected) is [var wanted, ..])
                node = ToFunction(node, wanted.Parameters.Length, scope);
            if (node is ASTList or ASTDictionary or ASTTuple or ASTRecord or ASTLambda or ASTFunctionRef)
                expected = WithPossibilities(expected);
            switch (node)
            {
                case ASTConst when IsCodepointLiteral(node, out var codepoint) && IsCodepointExpected(expected):
                    return new ASTConst(codepoint) { Type = TypeId.Codepoint, Position = node.Position };

                case ASTConst when IsIntLiteral(node) && IsFloatExpected(expected) || IsLargeLiteral(node) && IsFloatExpected(expected, TypeId.Decimal):
                    return ToFloatLiteral((ASTConst)node);

                case ASTConst when IsNumberLiteral(node) && IsDecimalExpected(((ASTConst)node).Value.TypeId, expected):
                    return ToDecimalLiteral((ASTConst)node);

                case ASTCall fraction when IsFraction(node) && IsDecimalExpected(TypeId.Float, expected)
                    && !scope.FindFunctions(Operations.Division).Any(f => f.Intrinsic == null && f.SameParameterTypes([TypeId.Int, TypeId.Int])):
                    return Check(new ASTCall(Operations.Division, [.. fraction.Parameters.Select(p => ToDecimalLiteral((ASTConst)p))]) 
                        { Position = node.Position }, scope, context, used, tail, expected);

                case ASTConst constant:
                    node.Type = constant.Value.TypeId;
                    break;

                case ASTSpecialNumber number:
                    var numberType = FindNumberType(number, expected);
                    return new ASTConst(Number.FromName(number.Name, numberType)) { Type = numberType, Position = node.Position };

                case ASTTypeDef typeDefinition:
                    // like the functions, they can use what is defined before, or after with a declared type
                    foreach (var calculation in typeDefinition.Calculations.Concat(typeDefinition.Defaults))
                        if (calculation.Generic != null)
                            CheckGenericFunction(calculation, scope);
                        else
                            CheckFunction(calculation, scope);
                    break;

                case ASTMatchedValue:
                case ASTCurrentElement:
                    break;

                case ASTPipeStart start:
                    return Check(start.Current!, scope, context, used, tail: false);

                case ASTLambda lambda:
                    var lambdaTypes = FindFunctionTypes(expected, lambda.Parameters.Length);
                    var sameParameters = lambdaTypes.Length > 0 && lambdaTypes.All(t => t.Parameters.SequenceEqual(lambdaTypes[0].Parameters));
                    var sameResult = sameParameters && lambdaTypes.All(t => t.ReturnType == lambdaTypes[0].ReturnType);
                    return CheckLambda(lambda, scope, context, sameParameters ? lambdaTypes[0].Parameters : null,
                        sameResult ? lambdaTypes[0].ReturnType : TypeId.None);

                case ASTFunctionRef reference:
                    return ResolveFunctionRef(reference, scope, context, 
                        expected == null ? null : [.. FindFunctionTypes(expected).Select(t => (t.Parameters, t.ReturnType))]);

                case ASTList { SubNodeCount: 0 } when (expected ?? []).Any(t => FindDictionary(t) != null) 
                    && !expected!.Any(t => FindList(t) != null):
                    return Check(new ASTDictionary([]) { Position = node.Position }, scope, context, used, tail, expected);

                case ASTDictionary dictionary:
                    CheckDictionary(dictionary, scope, context, expected);
                    break;

                case ASTList list:
                    CheckList(list, scope, context, expected);
                    break;

                case ASTTuple tuple:
                    CheckTuple(tuple, scope, context, expected);
                    break;

                case ASTRecord record:
                    return CheckRecord(record, scope, context, tail && context.Container is ASTFunction { ReturnType: var returned } 
                        && FindOutcome(returned) is { Optional: true } optional ? [optional.ValueType] : expected);

                case ASTWith changed:
                    CheckWith(changed, scope, context, expected);
                    break;

                case ASTField field:
                    var recordType = CheckSubNode(node, 0, scope, context, used: true, tail: false);
                    (node.Type, field.FieldIndex, var calculated) = FindField(recordType, field.FieldName, node.Position, node.GetSubNode(0), scope);
                    if (calculated != null)
                        return CallCalculation(calculated, node.GetSubNode(0), context, node.Position, isOwn: false);
                    Borrow(node.GetSubNode(0));
                    break;

                case ASTIndex indexNode:
                    var indexedType = CheckSubNode(node, 0, scope, context, used: true, tail: false);
                    if (FindDictionary(indexedType) is DictionaryTypeDef indexed)
                    {
                        node.Type = FindOutcomeType(indexed.ValueType, canFail: false);
                        indexNode.Outcome = FindOutcome(node.Type);
                        CheckValue(node, 1, scope, context, indexed.KeyType, "key");
                    }
                    else
                    {
                        node.Type = indexedType == TypeId.String ? TypeId.Codepoint : indexedType == TypeId.Bytes ? TypeId.Int : ElementTypeOf(indexedType, node.Position);
                        // Dictionary keys above keep their ordinary meaning, including ranges.
                        if (node.GetSubNode(1) is ASTCall { FunctionName: RangeValue.Included or RangeValue.Excluded,
                            Parameters.Length: 2, IsQuoted: false } range)
                        {
                            CheckIndexArgument(range, 0, scope, context);
                            CheckIndexArgument(range, 1, scope, context);
                            return new ASTIndexSlice(node.GetSubNode(0), range.FunctionName, range.Parameters)
                                { Type = indexedType, Position = node.Position };
                        }
                        CheckIndexArgument(node, 1, scope, context);
                    }
                    if (IsPure(node.GetSubNode(1)))
                        Borrow(node.GetSubNode(0));
                    break;

                case ASTWriteElement writeElement:
                    CheckWriteElement(writeElement, scope, context);
                    break;

                case ASTTag tag:
                    CheckTag(tag, scope, context, expected);
                    break;

                case ASTMatch match:
                    CheckMatch(match, scope, context, used, tail, expected);
                    break;

                case ASTInterpolation:
                    node.Type = TypeId.String;
                    for (int i = 0; i < node.SubNodeCount; i++)
                    {
                        var type = CheckSubNode(node, i, scope, context, used: true, tail: false);
                        if (type is TypeId.None or TypeId.Void)
                            throw new CompileException("There is no value to write in the string.",
                                PositionOf(node.GetSubNode(i), node));
                        node.SetSubNode(i, UseOwnText(node.GetSubNode(i), scope, context));
                    }
                    break;

                case ASTReadVar { VarName: AppName } when !scope.TryFindVariable(AppName, out _):
                    return MakeApp(node.Position);

                case ASTReadVar read when !scope.TryFindVariable(read.VarName, out _) && FindFunctionTypes(expected, 1) is { Length: > 0 } readers
                    && readers.FirstOrDefault(r => HasField(r.Parameters[0], read.VarName)) != null:
                    throw new CompileException($"'{read.VarName}' is a field: write '@.{read.VarName}' for a function that reads it.", node.Position);

                case ASTReadVar read:
                    read.Variable = FindVariable(read.VarName, node, scope);
                    if (read.Variable.FieldOf is var (owner, ownIndex))
                    {
                        if (read.Variable.TypeId == TypeId.None)
                            throw new CompileException($"The field '{read.VarName}' is not calculated yet. "
                                + "A calculation can use the fields that have a value, and the calculated ones that are written before it.", node.Position);
                        UseVariable(owner, context);
                        var ownRecord = new ASTReadVar("") { Variable = owner, Type = owner.TypeId, Position = node.Position,
                            ParentHops = context.Container.Depth - owner.Container.Depth };
                        if (read.Variable.Calculation is ASTFunction ownCalculation)
                            return CallCalculation(ownCalculation, ownRecord, context, node.Position, isOwn: true);
                        ownRecord.IsBorrowed = true;
                        return new ASTOwnField(ownRecord, read.VarName) 
                            { FieldIndex = ownIndex, Type = read.Variable.TypeId, Position = node.Position };
                    }
                    read.ParentHops = context.Container.Depth - read.Variable.Container.Depth;
                    node.Type = read.Variable.TypeId;
                    UseVariable(read.Variable, context);
                    break;

                case ASTWriteVar write:
                    write.Variable = FindVariable(write.VarName, node, scope);
                    write.ParentHops = context.Container.Depth - write.Variable.Container.Depth;
                    ChangeVariable(write.Variable, context, node.Position);
                    CheckValue(node, 0, scope, context, write.Variable.TypeId, 
                        $"variable '{write.VarName}'");
                    if ((FindList(write.Variable.TypeId) != null || FindDictionary(write.Variable.TypeId) != null)
                        && write.GetSubNode(0) is ASTBinaryIntrinsic { Operation.Name: Operations.Concat } concat
                        && concat.GetSubNode(0) is ASTReadVar concatenated && concatenated.Variable == write.Variable)
                        return new ASTAppendToVar(write, concat.GetSubNode(1)) { Type = TypeId.Void, Position = node.Position };
                    break;

                case ASTDefineVar definition:
                    CheckDefinition(definition, scope, context);
                    break;

                case ASTPlay play:
                    for (int i = 0; i < play.SubNodeCount; i++)
                        CheckSubNode(play, i, scope, context, used: true, tail: false);
                    play.Type = play.GetSubNode(0).Type;
                    break;

                case ASTServe serve:
                    for (int i = 0; i < serve.SubNodeCount; i++)
                        CheckSubNode(serve, i, scope, context, used: true, tail: false);
                    serve.Type = serve.ResultType;
                    break;

                case ASTDefinePattern definition:
                    CheckDefinition(definition, scope, context);
                    break;

                case ASTFunction { Generic: GenericHeader } function:
                    CheckGenericFunction(function, scope);
                    break;

                case ASTFunction function:
                    CheckFunction(function, scope);
                    break;

                case ASTProtect protection:
                    CheckProtection(protection, scope, context, used, tail, expected);
                    break;

                case ASTBlock:
                    CheckInstructions(node, new Scope("block", scope), context, used, tail, expected);
                    break;

                case ASTLogical logical:
                    CheckValue(node, 0, scope, context, TypeId.Bool, $"operand of '{logical.OperatorName}'");
                    CheckValue(node, 1, scope, context, TypeId.Bool, $"operand of '{logical.OperatorName}'");
                    node.Type = TypeId.Bool;
                    break;

                case ASTIf:
                    CheckValue(node, 0, scope, context, TypeId.Bool, "condition");
                    CheckSubNode(node, 1, scope, context, used: false, tail: false);
                    break;

                case ASTIfElse:
                    CheckIfElse(node, scope, context, used, tail, expected);
                    break;

                case ASTLoop astLoop:
                    if (node.GetSubNode(0) is ASTIfElse choice)
                        choice.IsLooped = true;
                    var sourceType = CheckSubNode(node, 0, scope, context, used: true, tail: false);
                    if (sourceType != TypeId.Bool)
                        return CheckEachLoop(astLoop, sourceType, scope, context);
                    if (astLoop.Capture != null || astLoop.IndexCapture != null || astLoop.Pattern != null || astLoop.HasCases || astLoop.Function != null)
                        throw new CompileException("There is no value to use, as the loop repeats while a condition is true."
                            + (astLoop.Function != null ? " Instructions are written between braces." : "") + astLoop.LambdaHint, 
                            node.Position);
                    var loop = new LoopContext();
                    context.Loops.Push(loop);
                    CheckSubNode(node, 1, scope, context, used: false, tail: false);
                    context.Loops.Pop();
                    var forever = node.GetSubNode(0) is ASTConst { Value.Data.Bool: true };
                    if (forever && !loop.HasBreak)
                        node.Type = TypeId.None;
                    break;

                case ASTBreak:
                case ASTNext:
                    var hidden = scope.TryFindVariable(node.ToString(), out _) ? Tokenizer.DescribeHiddenName(node.ToString()) : "";
                    if (context.Loops.Count == 0)
                        throw new CompileException($"'{node}' is outside of a loop.{hidden}", node.Position);
                    if (hidden != "")
                        Warnings.Add(new CompileWarning($"'{node}' is an instruction for the loop.{hidden}", node.Position));
                    if (node is ASTBreak)
                        context.Loops.Peek().HasBreak = true;
                    node.Type = TypeId.None;
                    break;

                case ASTRequire require:
                    CheckRequire(require, scope, context, expected);
                    break;

                case ASTReturn:
                    CheckReturn(node, scope, context);
                    break;

                case ASTCallValue callValue:
                    CheckCallValue(callValue, scope, context);
                    break;

                case ASTCall call:
                    var resolved = ResolveCall(call, scope, context, tail, expected);
                    // The operands may have effects even when the comparison result is discarded.
                    if (!used && resolved.Type == TypeId.Bool && call.Parameters.Length == 2
                        && Operations.ComparisonOperators.Contains(call.FunctionName))
                    {
                        var hint = call.FunctionName == "=" && call.Parameters[0] is ASTReadVar or ASTIndex or ASTField
                            ? " Use ':=' to change a value." : "";
                        throw new CompileException($"The result of the comparison '{call.FunctionName}' is not used.{hint}", call.Position);
                    }
                    return resolved;

                default:
                    throw new NotSupportedException(node.GetType().Name);
            }
            return node;
        }

        private static bool AcceptsSpecialNumber(TypeId type) => IsNumber(type) || type is TypeId.Percent or TypeId.Angle;

        private static bool IsNumber(TypeId type) => type is TypeId.Int or TypeId.Float or TypeId.Decimal;

        /// <summary>
        /// Whether it is a string literal with only one code point, like "a", which can be a string or a codepoint
        /// </summary>
        private static bool IsCodepointLiteral(ASTNode node, out Value codepoint)
        {
            codepoint = default;
            return node is ASTConst { Value.TypeId: TypeId.String } text 
                && CodepointTypeDef.TryParse(StringTypeDef.GetValue(text.Value), out codepoint);
        }

        private bool IsCodepointExpected(IReadOnlyCollection<TypeId>? expected)
            => (expected ?? []).Any(t => t == TypeId.Codepoint || FindOutcome(t)?.ValueType == TypeId.Codepoint
                || FindTagType(t) is { } choice && choice.Others.Contains(TypeId.Codepoint) && !choice.Others.Contains(TypeId.String));

        /// <summary>
        /// Whether it is an integer written in the program, like 5 or -5, which can also be a float
        /// </summary>
        private static bool IsIntLiteral(ASTNode node) => node is ASTConst { Value.TypeId: TypeId.Int };

        /// <summary>
        /// Whether it is an integer written in the program that is too large to be an int. It is a decimal, and it can also be a float.
        /// </summary>
        private static bool IsLargeLiteral(ASTNode node) => node is ASTConst { Value.TypeId: TypeId.Decimal, Literal: not null };

        /// <summary>
        /// Whether it is a number written in the program. With decimals, it is preferably a float, and it can also be a decimal.
        /// </summary>
        private static bool IsNumberLiteral(ASTNode node) => node is ASTConst { Value.TypeId: TypeId.Int or TypeId.Float };

        /// <summary>
        /// Whether it is a division of two integers written in the program, like 3 / 4. It is a way to write a number,
        /// so it can also be a decimal.
        /// </summary>
        private static bool IsFraction(ASTNode node) 
            => node is ASTCall { FunctionName: Operations.Division, Parameters: [var a, var b] } && IsIntLiteral(a) && IsIntLiteral(b);

        /// <summary>
        /// Whether a decimal is suitable, and neither a float nor the type that the literal has by itself
        /// </summary>
        private bool IsDecimalExpected(TypeId literalType, IReadOnlyCollection<TypeId>? expected)
            => (expected ?? []).Any(t => Accepts(t, TypeId.Decimal)) 
                && !expected!.Any(t => Accepts(t, TypeId.Float) || Accepts(t, literalType));

        /// <summary>
        /// Whether a float is suitable, and the type that the literal has by itself is not
        /// </summary>
        private bool IsFloatExpected(IReadOnlyCollection<TypeId>? expected, TypeId literalType = TypeId.Int)
            => (expected ?? []).Any(t => Accepts(t, TypeId.Float)) && !expected!.Any(t => Accepts(t, literalType));

        private bool Accepts(TypeId type, TypeId simple)
            => type == simple || FindOutcome(type)?.ValueType == simple || FindTagType(type)?.Others.Contains(simple) == true;

        private static ASTConst ToFloatLiteral(ASTConst literal)
        {
            var number = BigInteger.Parse(literal.Literal ?? literal.Value.ToString(), CultureInfo.InvariantCulture);
            if ((BigInteger)(double)number != number)
                throw new CompileException($"The number {number} cannot be exactly a float. "
                    + $"To use the nearest one, write '{number}.0'.", literal.Position);
            return new ASTConst(Value.FromFloat((double)number)) { Type = TypeId.Float, Position = literal.Position };
        }

        private static ASTConst ToDecimalLiteral(ASTConst literal)
        {
            var text = literal.Literal ?? literal.Value.ToString();
            var number = DecimalNumber.FromLiteral(text) ?? throw new CompileException(
                $"The number {text} cannot be exactly a decimal, which has up to 28 digits.", literal.Position);
            return new ASTConst(number) { Type = TypeId.Decimal, Position = literal.Position };
        }

        /// <summary>
        /// When one of the types is a number that can contain the other one, gives it. Otherwise the result is None.
        /// </summary>
        private static TypeId FindWidestNumber(TypeId a, TypeId b)
            => a == b || !IsNumber(a) || !IsNumber(b) ? TypeId.None
                : a == TypeId.Decimal || b == TypeId.Decimal ? TypeId.Decimal : TypeId.Float;

        /// <summary>
        /// Makes a float or a decimal of a value already checked as another number, if it is written in the program
        /// </summary>
        /// <returns>The same node if it is not possible</returns>
        private static ASTNode MakeNumber(ASTNode node, TypeId type)
        {
            if (FindWidestNumber(node.Type, type) != type || type == TypeId.None)
                return node;
            if (IsNumberLiteral(node))
                return type == TypeId.Decimal ? ToDecimalLiteral((ASTConst)node) : ToFloatLiteral((ASTConst)node);
            if (node is ASTBinaryIntrinsic { Operation: { Name: Operations.Division, LeftType: TypeId.Int } }
                && IsIntLiteral(node.GetSubNode(0)) && IsIntLiteral(node.GetSubNode(1)))
                return new ASTBinaryIntrinsic(ToDecimalLiteral((ASTConst)node.GetSubNode(0)), ToDecimalLiteral((ASTConst)node.GetSubNode(1)),
                    BinaryIntrinsic.BinaryIntrinsics.First(o => o.Name == Operations.Division && o.LeftType == TypeId.Decimal)) 
                    { Type = TypeId.Decimal, Position = node.Position };
            int[] results = node switch
            {
                ASTBlock { SubNodeCount: > 0 } => [node.SubNodeCount - 1],
                ASTIfElse => [1, 2],
                _ => []
            };
            var changed = results.Select(i => MakeNumber(node.GetSubNode(i), type)).ToArray();
            if (changed.Length == 0 || changed.Any(c => c.Type != type && c.Type != TypeId.None))
                return node;
            for (int i = 0; i < changed.Length; i++)
                node.SetSubNode(results[i], changed[i]);
            node.Type = type;
            return node;
        }

        /// <summary>
        /// Tells how much the type of the value depends on what is around. It is 0 if it does not, 
        /// 1 for an integer too large to be an int, 2 for a number like 2.5 which is preferably a float, 3 for an integer,
        /// and more for inf, "a" and [].
        /// </summary>
        private static int Flexibility(ASTNode node)
            => node switch
            {
                ASTSpecialNumber => 4,
                ASTList { SubNodeCount: 0 } => 5,
                ASTRecord => 2, // it can take a type with calculated fields
                ASTList list => Enumerable.Range(0, list.SubNodeCount).Min(i => Flexibility(list.GetSubNode(i))),
                _ => IsCodepointLiteral(node, out _) ? 4 : IsIntLiteral(node) ? 3 : IsNumberLiteral(node) || IsFraction(node) ? 2 : IsLargeLiteral(node) ? 1 : 0
            };

        /// <summary>
        /// Whether there is a function in what is written, which parameters may depend on the values before it
        /// </summary>
        private static bool HasFunction(ASTNode node)
            => node is ASTLambda or ASTFunctionRef
                || node is ASTRecord or ASTTuple or ASTList or ASTTag && Enumerable.Range(0, node.SubNodeCount).Any(i => HasFunction(node.GetSubNode(i)));

        /// <summary>
        /// Inside of a list or a dictionary, "a" is a string if both are possible
        /// </summary>
        private static TypeId[] PreferString(IEnumerable<TypeId> types)
        {
            var distinct = types.Distinct().ToArray();
            return distinct.Contains(TypeId.String) ? [.. distinct.Where(t => t != TypeId.Codepoint)] : distinct;
        }

        /// <summary>
        /// Finds the numeric type of a special value, preferring a plain number when possible.
        /// </summary>
        private TypeId FindNumberType(ASTSpecialNumber number, IReadOnlyCollection<TypeId>? expected)
        {
            // it is not necessary to look into choices when a number is directly possible
            foreach (var types in new[] { expected, WithPossibilities(expected) })
            {
                var possible = (types ?? []).Where(AcceptsSpecialNumber).Distinct().ToArray();
                if (possible is [var type])
                    return type;
                if (possible.Where(IsNumber).ToArray() is [var plain])
                    return plain;
            }
            if (expected is { Count: 1 } && expected.First() is var other && other != TypeId.None && !WithPossibilities(expected)!.Any(AcceptsSpecialNumber))
                throw new CompileException($"{number} is a number but a value of type {NameOf(other)} is needed.", number.Position);
            throw new CompileException($"The type of {number} is ambiguous: write for example '{number} float', "
                + "or store it in a variable with a type.", number.Position);
        }

        /// <summary>
        /// Types of two numbers, each one being an int or a float
        /// </summary>
        private TypeId[] FindPairTypes()
        {
            TypeId[] numbers = [TypeId.Int, TypeId.Float];
            return [.. numbers.SelectMany(x => numbers.Select(y => FindTupleType([x, y])))];
        }

        /// <summary>
        /// Functions that need either an angle or a float in radians
        /// </summary>
        private static bool UsesRadians(string functionName) => functionName is "sin" or "cos" or "tan" or "angle";

        /// <summary>
        /// Creates the types that are needed for a native function to exist
        /// </summary>
        private void CreateTypesFor(string functionName)
        {
            if (functionName == NativeTypes.Finite)
                foreach (var type in new[] { TypeId.Int, TypeId.Float, TypeId.Decimal, TypeId.Percent, TypeId.Angle })
                    FindOutcomeType(type, canFail: false);
            else if (functionName == NativeTypes.Direction)
            {
                if (!GlobalScope.FindFunctions(functionName).Any(f => f.Intrinsic != null))
                    NativeTypes.AddDirection(Types, GlobalScope, FindPairTypes());
            }
            else if (functionName is "at" or "codepoint")
                FindOutcomeType(TypeId.Codepoint, canFail: false);
            else if (functionName == "codes")
                FindListType(TypeId.Codepoint);
            else if (functionName == "parseInt")
                FindOutcomeType(TypeId.Int, canFail: false);
            else if (functionName == "parseFloat")
                FindOutcomeType(TypeId.Float, canFail: false);
            else if (functionName == "parseDecimal")
                FindOutcomeType(TypeId.Decimal, canFail: false);
            else if (functionName is "chars" or "join" or "split")
                FindListType(TypeId.String);
            else if (functionName == "ask")
                FindOutcomeType(TypeId.String, canFail: false);
        }

        private TypeId CheckSubNode(ASTNode parent, int index, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected = null)
        {
            var node = Check(parent.GetSubNode(index), scope, context, used, tail, expected);
            parent.SetSubNode(index, node);
            return node.Type;
        }

        /// <summary>
        /// Checks a subnode that must have the expected type
        /// </summary>
        private void CheckValue(ASTNode parent, int index, Scope scope, Context context,
            TypeId expected, string target)
        {
            var type = CheckSubNode(parent, index, scope, context, used: true, tail: false, [expected]);
            if (type != expected)
                throw new CompileException(
                    $"The {target} is of type {NameOf(expected)} but the value is of type {NameOf(type)}."
                        + (expected == TypeId.Codepoint && parent.GetSubNode(index) is ASTConst { Value.TypeId: TypeId.String } text
                            ? $" It contains {TextFunctions.Count(text.Value)} code points." : "")
                        + DescribeDivision(expected, parent.GetSubNode(index))
                        + (expected == TypeId.Decimal && type == TypeId.Float ? " Write 'decimal' after the first number to calculate exactly." : "")
                        + (FindOutcome(expected)?.ValueType == type && type != TypeId.Void 
                            ? $" Write #{OutcomeTypeDef.OkTag} before the value." : DescribeTagDifference(expected, type)),
                    PositionOf(parent.GetSubNode(index), parent));
        }

        private void CheckInstructions(ASTNode block, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected = null)
        {
            for (int i = 0; i < block.SubNodeCount; i++)
                if (block.GetSubNode(i) is ASTFunction function)
                    DeclareFunction(function, scope, context);

            block.Type = TypeId.Void;
            var ends = false;
            for (int i = 0; i < block.SubNodeCount; i++)
            {
                var last = i == block.SubNodeCount - 1;
                block.Type = CheckSubNode(block, i, scope, context, used && last, tail && last,
                    last ? expected : null);
                ends |= block.Type == TypeId.None;
            }
            if (ends)
                block.Type = TypeId.None;
        }

        private void CheckDefinition(ASTDefineVar definition, Scope scope, Context context)
        {
            // the initial value cannot refer to the variable itself
            TypeId type;
            if (definition.TypeName != "")
            {
                type = FindType(definition.TypeName, definition);
                if (definition.InitialValue != null)
                    CheckValue(definition, 0, scope, context, type, $"variable '{definition.Name}'");
            }
            else if (definition.InitialValue != null)
                type = CheckSubNode(definition, 0, scope, context, used: true, tail: false);
            else
                throw new CompileException($"The type of '{definition.Name}' is not specified.", definition.Position);
            if (type is TypeId.None or TypeId.Void)
                throw new CompileException($"The variable '{definition.Name}' has no value.", definition.Position);
            definition.IsList = FindList(type) != null;
            definition.IsDictionary = FindDictionary(type) != null;
            if (definition.InitialValue == null && Types.GetTypeDef(type) is TagTypeDef or TupleTypeDef or RecordTypeDef or FunctionTypeDef or CodepointTypeDef)
                throw new CompileException($"The variable '{definition.Name}' needs an initial value, "
                    + $"as there is no default value for {NameOf(type)}.", definition.Position);

            definition.Variable = context.Container.AddLocalVariable(definition.Name, definition.TypeName, type);
            if (definition.IsConstant)
            {
                definition.Variable.Kind = VariableKind.Constant;
                definition.Variable.Text = definition.InitialValue is ASTConst { Value.TypeId: TypeId.String } text ? StringTypeDef.GetValue(text.Value) : null;
            }
            if (!scope.TryAddVariable(definition.Variable))
                throw new CompileException(
                    $"The variable '{definition.Name}' is already defined in this block.", definition.Position);
            if (scope.Imported?.HasVariable(definition.Name) == true)
                throw AlreadyInModule($"'{definition.Name}'", definition.Name, definition.Position);
        }

        /// <summary>
        /// Translates "let pattern = value" into { subject := value; captures }
        /// </summary>
        private void CheckDefinition(ASTDefinePattern definition, Scope scope, Context context)
        {
            var typeName = definition.Pattern.FindTypeName();
            var type = CheckSubNode(definition, 0, scope, context, used: true, tail: false,
                typeName == null ? null : [FindType(typeName, definition)]);
            if (type is TypeId.None or TypeId.Void)
                throw new CompileException("There is no value here.", PositionOf(definition.GetSubNode(0), definition));
            var subject = context.Container.AddLocalVariable("", "", type);
            var captures = Destructure(definition.Pattern, subject, type, scope, new Scope("let", scope), context);
            foreach (var captured in captures.Select(c => c.Variable!))
                if (!scope.TryAddVariable(captured))
                    throw new CompileException($"The variable '{captured.Name}' is already defined in this block.", definition.Position);
                else if (scope.Imported?.HasVariable(captured.Name) == true)
                    throw AlreadyInModule($"'{captured.Name}'", captured.Name, definition.Position);
            definition.Translation = new ASTBlock([new ASTWriteVar("", definition.GetSubNode(0)) { Variable = subject }, 
                .. captures, new ASTConst(Value.Void)]) { Type = TypeId.Void };
        }

        /// <summary>
        /// Finds the captures of a pattern outside of a case, which must then accept all the values
        /// </summary>
        private ASTWriteVar[] Destructure(Pattern pattern, Variable variable, TypeId type, Scope scope, Scope captureScope, 
            Context context)
        {
            List<ASTNode> captures = [];
            CheckPattern(pattern, variable, [], type, scope, captureScope, context, captures);
            var coverage = new PatternCoverage(Types, type);
            coverage.Add(pattern);
            var unhandled = coverage.FindUnhandled();
            if (unhandled != null)
                throw new CompileException("All the values must be accepted here" 
                    + (unhandled.Trim('(', ')', '_', ',', ' ') == "" ? "" : $", but {unhandled} is not") + ". Use cases to distinguish them.", pattern.Position);
            return [.. captures.Cast<ASTWriteVar>()];
        }

        private ListTypeDef? FindList(TypeId type)
            => type == TypeId.None ? null : Types.GetTypeDef(type) as ListTypeDef;

        private DictionaryTypeDef? FindDictionary(TypeId type)
            => type == TypeId.None ? null : Types.GetTypeDef(type) as DictionaryTypeDef;

        /// <summary>
        /// Type of the values on which a loop or an operation like "map" applies, or None if it is not possible
        /// </summary>
        private TypeId FindItemType(TypeId sourceType)
            => sourceType == TypeId.Range ? TypeId.Int 
                : FindDictionary(sourceType) is DictionaryTypeDef dictionary ? FindTupleType(dictionary.Parameters)
                : FindList(sourceType)?.ElementType ?? TypeId.None;

        /// <summary>
        /// Type of the values of a flow, which is defined in stdlib as "#flow (() => (T, T-flow)?)", or None if it is something else
        /// </summary>
        private TypeId FindFlowItemType(TypeId sourceType)
            => sourceType != TypeId.None && Types.GetTypeDef(sourceType) is TagTypeDef { Others: [], Tags: [{ Name: "flow", HasContent: true } tag] }
                && Types.GetTypeDef(tag.ContentType) is FunctionTypeDef { Parameters: [] } pull
                && Types.GetTypeDef(pull.ReturnType) is OutcomeTypeDef { CanFail: false } next
                && Types.GetTypeDef(next.ValueType) is TupleTypeDef { ElementTypes: [var item, var rest] } && rest == sourceType
                ? item : TypeId.None;

        /// <summary>
        /// Checks a dictionary with keys and values. The first ones tell the types if they are not known.
        /// </summary>
        private void CheckDictionary(ASTDictionary node, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            var suitable = (expected ?? []).Distinct().Select(FindDictionary).OfType<DictionaryTypeDef>().ToArray();
            if (suitable.Length > 1 && node.SubNodeCount == 0)
                throw new CompileException("The type of [] is not known here: store it in a variable with a type.", node.Position);
            var isKnown = suitable.Length == 1 && (expected!.Distinct().Count() == 1 || node.SubNodeCount == 0);
            TypeId[] types = isKnown ? suitable[0].Parameters : [TypeId.None, TypeId.None];
            string[] names = ["key", "value of a key"];
            for (int i = 0; i < 2 && !isKnown; i++)
            {
                // inf can have several types
                var first = Enumerable.Range(0, node.SubNodeCount / 2).Select(n => n * 2 + i).MinBy(n => Flexibility(node.GetSubNode(n)));
                types[i] = CheckSubNode(node, first, scope, context, used: true, tail: false, PreferString(suitable.Select(d => d.Parameters[i])));
                if (types[i] is TypeId.None or TypeId.Void)
                    throw new CompileException($"There is no {(i == 0 ? "key" : "value")} to put in the dictionary.", PositionOf(node.GetSubNode(first), node));
                for (int j = i; j < node.SubNodeCount; j += 2)
                    if (j != first)
                        CheckValue(node, j, scope, context, types[i], names[i]);
            }
            for (int i = 0; i < node.SubNodeCount && isKnown; i++)
                CheckValue(node, i, scope, context, types[i % 2], names[i % 2]);
            node.Type = FindDictionaryType(types[0], types[1], node);

            HashSet<string> known = [];
            for (int i = 0; i < node.SubNodeCount; i += 2)
                if (node.GetSubNode(i) is ASTConst key && !known.Add(key.ToString()))
                    throw new CompileException($"The key {key} is several times in the dictionary.", PositionOf(key, node));
        }

        /// <summary>
        /// Simple value of the type for an example in a message
        /// </summary>
        private string ExampleOf(TypeId type)
            => type switch
            {
                TypeId.Int => "0",
                TypeId.Float => "0.0",
                TypeId.Decimal => "0",
                TypeId.Percent => "0%",
                TypeId.Angle => "0°",
                TypeId.Bool => "no",
                TypeId.String => "\"\"",
                TypeId.Bytes => "(\"\" bytes)",
                _ => FindList(type) != null || FindDictionary(type) != null ? "[]" : "(...)"
            };

        private TypeId ElementTypeOf(TypeId type, int position)
            => FindList(type)?.ElementType ?? throw new CompileException(
                $"An index applies to a list, a string, bytes or a dictionary but the value is of type {NameOf(type)}.", position);

        private TypeId CheckIndexArgument(ASTNode parent, int index, Scope scope, Context context)
        {
            var end = FindSingleTagType(Types.FindTag("end", TypeId.Int));
            var type = CheckSubNode(parent, index, scope, context, used: true, tail: false, [TypeId.Int, end]);
            if (type != TypeId.Int && type != end)
                throw new CompileException(type == TypeId.Range
                    ? "Use 'xs slice r' for a range or write the bounds directly, for example xs[1 ..< 3]."
                    : $"An index must be an int or #end int. This value is of type {NameOf(type)}.",
                    PositionOf(parent.GetSubNode(index), parent));
            return type;
        }

        private void CheckList(ASTList list, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            var expectedLists = (expected ?? []).Distinct().Where(t => FindList(t) != null).ToArray();
            // when other types are possible, a list with elements tells its own type
            if (expectedLists.Length == 1 && (expected!.Distinct().Count() == 1 || list.SubNodeCount == 0))
            {
                list.Type = expectedLists[0];
                for (int i = 0; i < list.SubNodeCount; i++)
                    CheckValue(list, i, scope, context, FindList(list.Type)!.ElementType, "element of the list");
                return;
            }

            if (list.SubNodeCount == 0)
                throw new CompileException("The type of [] is not known here: store it in a variable with a type.", 
                    list.Position);
            // the first element tells the type, except inf which can have several ones
            var first = Enumerable.Range(0, list.SubNodeCount).MinBy(i => Flexibility(list.GetSubNode(i)));
            var elementType = CheckSubNode(list, first, scope, context, used: true, tail: false, 
                PreferString(expectedLists.Select(t => FindList(t)!.ElementType)));
            if (elementType is TypeId.None or TypeId.Void)
                throw new CompileException("There is no value to put in the list.", PositionOf(list.GetSubNode(first), list));
            for (int i = 0; i < list.SubNodeCount; i++)
                if (i != first)
                    CheckValue(list, i, scope, context, elementType, "element of the list");
            list.Type = FindListType(elementType);
        }

        /// <summary>
        /// Finds a field of a record, which can be after a tag if it is the only possibility
        /// </summary>
        /// <returns>The function if the field is calculated, otherwise its index</returns>
        private (TypeId Type, int Index, ASTFunction? Calculation) FindField(TypeId type, string name, int position, ASTNode record, Scope scope)
        {
            if (FindRecord(type) is not RecordTypeDef recordType)
                throw new CompileException($"There is no field '{name}' as the value is of type {NameOf(type)}."
                    + (DescribeFunctionInstead(type, name, record, scope) is { Length: > 0 } hint ? hint 
                        : FindTagType(type) is { IsChoice: true } ? " Use cases to know what it contains." : ""), position);
            var index = Array.IndexOf(recordType.FieldNames, name);
            if (index >= 0)
                return (recordType.FieldTypes[index], index, null);
            if (FindCalculation(recordType, name, position) is ASTFunction calculation)
                return (calculation.ReturnType, -1, calculation);
            var calculatedIn = _definitions.Values.FirstOrDefault(d => d.Origin == null && d.Calculations.Any(c => c.Name == name) 
                && IsConvertible(type, FindType(d.Name, d)))?.Name;
            throw new CompileException($"There is no field '{name}' in {NameOf(type)}." + (calculatedIn != null
                ? $" It is calculated for the type {calculatedIn}: declare this type, for example 'let a: {calculatedIn} = ...'."
                : DescribeFunctionInstead(type, name, record, scope)), position);
        }

        /// <summary>
        /// Type of record whose fields can be read, which can be after a tag if it is the only possibility
        /// </summary>
        private RecordTypeDef? FindRecord(TypeId type)
        {
            var recordType = FindTagType(type) is { IsChoice: false } tagType ? tagType.Tags[0].ContentType : type;
            return recordType == TypeId.None ? null : Types.GetTypeDef(recordType) as RecordTypeDef;
        }

        private bool HasField(TypeId type, string name) 
            => FindRecord(type) is RecordTypeDef record && (record.FieldNames.Contains(name) || IsCalculated(record, name));

        private static bool IsCalculated(RecordTypeDef record, string name) => record.Definition?.Calculations.Any(c => c.Name == name) == true;

        /// <summary>
        /// Function of a calculated field, or null if there is none with this name
        /// </summary>
        private ASTFunction? FindCalculation(RecordTypeDef record, string name, int position)
            => FindForChoice(record.Definition?.Calculations, record, name, position);

        /// <summary>
        /// Function giving the default value of a field, or null if there is none
        /// </summary>
        private ASTFunction? FindDefault(RecordTypeDef record, string name, int position)
            => FindForChoice(record.Definition?.Defaults, record, name, position);

        private ASTFunction? FindForChoice(ASTFunction[]? functions, RecordTypeDef record, string name, int position)
        {
            var function = functions?.FirstOrDefault(c => c.Name == name);
            return function?.Generic == null ? function : MakeFunction(function, record.Definition!.Origin!.Value.Choice, position);
        }

        private static ASTCalculatedField CallCalculation(ASTFunction function, ASTNode record, Context context, int position, bool isOwn)
        {
            context.Container.UsedFunctions.Add(function);
            return new ASTCalculatedField(function, record, context.Container.Depth - function.Depth + 1, isOwn) 
                { Type = function.ReturnType, Position = position };
        }

        /// <summary>
        /// Checks that a type can be read or written in JSON, and finds the default values that may be needed
        /// </summary>
        /// <param name="container">Function where the text is read or written</param>
        /// <returns>Whether there are default values</returns>
        private bool PrepareJson(ASTJson json, ASTVarContainer container, int position)
        {
            if (json.IsParsing)
                json.ValueType = FindValueType(FindOutcome(json.ResultType)!);
            HashSet<TypeId> known = [];
            Visit(json.ValueType);
            // the variables of the main program are found from the function
            foreach (var (_, _, value) in json.Defaults)
                container.UsedFunctions.Add(((ASTResolvedCall)value).Function);
            return json.Defaults.Count > 0;

            void Visit(TypeId type)
            {
                if (!known.Add(type))
                    return;
                var definition = type is TypeId.None or TypeId.Void ? null : Types.GetTypeDef(type);
                switch (definition)
                {
                    case OpaqueTypeDef: // it is checked for each type that is used
                        break;
                    case OutcomeTypeDef { CanFail: false } optional:
                        if (Types.GetTypeDef(optional.ValueType) is TagTypeDef)
                            throw new CompileException($"The type {NameOf(type)} cannot be used with JSON, as 'null' could have several meanings.", position);
                        Visit(optional.ValueType);
                        break;
                    case TagTypeDef choice:
                        var tag = choice.Tags.FirstOrDefault(t => t != JsonText.FindNull(choice));
                        if (tag != null)
                            throw new CompileException($"JSON has no equivalent for the tag '#{tag.Name}'. Convert the value to another type, for example to 'json'.", position);
                        foreach (var other in choice.Others)
                            Visit(other);
                        if (choice.Others.GroupBy(o => JsonText.KindOf(o, Types)).FirstOrDefault(g => g.Count() > 1) is { } same)
                            throw new CompileException($"In JSON, nothing distinguishes {string.Join(" and ", same.Select(NameOf))}. Use only one of these types.", position);
                        break;
                    case RecordTypeDef record:
                        foreach (var (name, fieldType) in record.FieldNames.Zip(record.FieldTypes))
                        {
                            Visit(fieldType);
                            if (json.IsParsing && FindDefault(record, name, position) is { } function)
                                json.Defaults.Add((type, name, new ASTResolvedCall(function, [], container.Depth - function.Depth + 1) 
                                    { Type = function.ReturnType, Position = position }));
                        }
                        break;
                    case not null when JsonText.KindOf(type, Types) != null:
                        foreach (var parameter in definition is TupleTypeDef tuple ? tuple.ElementTypes : definition.Parameters)
                            Visit(parameter);
                        break;
                    default:
                        throw new CompileException($"JSON has no equivalent for the type {NameOf(type)}." 
                            + (definition is DictionaryTypeDef ? " The keys must be of type string." : ""), position);
                }
            }
        }

        /// <summary>
        /// Type of the values of a dictionary having all the fields of the record
        /// </summary>
        private TypeId FindCommonFieldType(TypeId type, int position)
        {
            var record = FindRecordToConvert(type, position);
            if (record.FieldTypes.Length == 0)
                throw new CompileException("This record has no field to put in a dictionary.", position);
            string[] names = [.. record.FieldTypes.Distinct().Select(NameOf)];
            return names.Length == 1 ? record.FieldTypes[0] 
                : FindChoiceType(FindPossibilities(names, "the dictionary", new ASTConst(Value.Void) { Position = position }), null);
        }

        private RecordTypeDef FindRecordToConvert(TypeId type, int position)
            => Types.GetTypeDef(type) as RecordTypeDef 
                ?? throw new CompileException($"'{ASTRecordToDictionary.Name}' applies to a record but the value is of type {NameOf(type)}.", position);

        /// <summary>
        /// Checks that the fields of a record can be put in the dictionary
        /// </summary>
        /// <returns>Always false, as no function of the program is needed</returns>
        private bool PrepareDictionary(ASTRecordToDictionary conversion, int position)
        {
            if (Types.GetTypeDef(conversion.RecordType) is OpaqueTypeDef)
                return false; // it is checked for each type that is used
            var types = FindRecordToConvert(conversion.RecordType, position).FieldTypes;
            var valueType = Types.GetTypeDef(conversion.ResultType).Parameters[1];
            CheckFields(conversion.RecordType, valueType, "a dictionary of type " + NameOf(conversion.ResultType), position);
            conversion.Convert = (i, value) => ChangeType(value, types[i], valueType);
            return false;
        }

        private void CheckFields(TypeId type, TypeId valueType, string target, int position)
        {
            var record = (RecordTypeDef)Types.GetTypeDef(type);
            foreach (var (name, fieldType) in record.FieldNames.Zip(record.FieldTypes))
                if (fieldType != valueType && !IsConvertible(fieldType, valueType))
                    throw new CompileException($"The field '{name}' is of type {NameOf(fieldType)}, which is not possible in {target}.", position);
        }

        /// <summary>
        /// Checks that each name in braces has a field, and the other way round, if the HTML is written in the program
        /// </summary>
        private void CheckFillHtml(ASTCall call, TypeId type, TypeId dictionaryType)
        {
            if (type == TypeId.None || Types.GetTypeDef(type) is OpaqueTypeDef)
                return;
            if (Types.GetTypeDef(type) is not RecordTypeDef record)
                throw new CompileException($"'{WebFunctions.Fill}' needs a record or a dictionary of type {NameOf(dictionaryType)}, "
                    + $"but the value is of type {NameOf(type)}.", call.Position);
            CheckFields(type, Types.GetTypeDef(dictionaryType).Parameters[1], "HTML", call.Position);

            var html = call.Parameters[0];
            var text = html switch
            {
                ASTConst { Value.TypeId: TypeId.String } constant => StringTypeDef.GetValue(constant.Value),
                ASTReadVar { Variable.Text: string constant } => constant,
                ASTInterpolation interpolation => interpolation.WrittenText,
                _ => null
            };
            if (text == null)
                return;
            string[] places = WebFunctions.FindPlaces(text);
            if (places.Except(record.FieldNames).FirstOrDefault() is string missing)
                throw new CompileException(WebFunctions.DescribeMissing(missing) + $" Write for example: {{. {missing} = \"...\" }}", call.Position);
            // what is inserted in the text could also contain names, except if it is the same value
            if (record.FieldNames.Except(places).FirstOrDefault(name => html is not ASTInterpolation 
                || Enumerable.Range(0, html.SubNodeCount).Any(i => html.GetSubNode(i) is ASTReadVar read && read.VarName == name)) is string unused)
                throw new CompileException(WebFunctions.DescribeUnused(unused, html is ASTInterpolation), call.Position);
        }

        /// <summary>
        /// Finds the functions of the calculated fields that a value of this type can contain, to be able to show them
        /// </summary>
        /// <param name="container">Function where the value is shown</param>
        /// <returns>Whether there are some</returns>
        internal bool PrepareDetails(TypeId type, ASTVarContainer container)
        {
            var found = false;
            HashSet<TypeId> known = [TypeId.None];
            List<TypeId> current = [type];
            // calculated fields can give new types without end
            for (int depth = 0; depth <= ValueWriter.MaxDepth; depth++)
            {
                List<TypeId> calculated = [];
                var remaining = new Stack<TypeId>(current);
                while (remaining.TryPop(out var id))
                {
                    if (!known.Add(id))
                        continue;
                    var definition = Types.GetTypeDef(id);
                    foreach (var content in definition is TagTypeDef tagType ? tagType.Others.Concat(tagType.Tags.Select(t => t.ContentType))
                        : definition is FunctionTypeDef ? [] : definition.Parameters)
                        remaining.Push(content);
                    if (definition is not RecordTypeDef { Definition: ASTTypeDef source } record)
                        continue;
                    record.Calculations = [.. source.Calculations.Select(c => FindCalculation(record, c.Name, source.Position)!)];
                    container.UsedFunctions.UnionWith(record.Calculations);
                    calculated.AddRange(record.Calculations.Select(c => c.ReturnType));
                    found = true;
                }
                current = calculated;
            }
            return found;
        }

        /// <summary>
        /// Tells how to call the function if "value.name" was written instead of "value name"
        /// </summary>
        private string DescribeFunctionInstead(TypeId type, string name, ASTNode value, Scope scope)
        {
            if (type is TypeId.None or TypeId.Void)
                return "";
            CreateTypesFor(name);
            int[] counts = [.. scope.FindFunctions(name).Where(f => f.ParameterCount > 0 && AreAccepted([type], [f.Variables[0].TypeId]))
                .Concat(scope.FindGenericFunctions(name).Where(f => f.ParameterCount > 0 && Unify(f.Variables[0].TypeId, type, [])))
                .Select(f => f.ParameterCount)];
            if (counts.Length == 0 && ASTListOperation.ParameterCountOf(name) > 0 && FindItemType(type) != TypeId.None)
                counts = [ASTListOperation.ParameterCountOf(name)];
            if (counts.Length == 0)
                return "";
            var parameters = counts.Contains(1) ? "" : " ...";
            var text = value.ToString();
            return $" '{name}' is a function: write " + (text == ASTLambda.FieldOwner && parameters == "" ? $"'{name}' without '@.'."
                : text.StartsWith(ASTLambda.FieldOwner) ? $"'@p => p{text[1..]} {name}{parameters}'."
                : $"'{(value is ASTReadVar or ASTField or ASTIndex ? text : "a")} {name}{parameters}'.");
        }

        /// <summary>
        /// Tells that a function has the name of a field, as "a.name" and "a name" would be easily confused
        /// </summary>
        private void WarnIfNameOfField(ASTFunction function)
        {
            if (function.ParameterCount > 0 && HasField(function.Variables[0].TypeId, function.Name))
                Warnings.Add(new CompileWarning($"The function '{function.Name}' has the name of a field of {NameOf(function.Variables[0].TypeId)}. "
                    + $"As 'a {function.Name}' and 'a.{function.Name}' can be confused, rename one of them.", function.Position));
        }

        private void CheckWriteElement(ASTWriteElement write, Scope scope, Context context)
        {
            write.Variable = FindVariable(write.VarName, write, scope);
            write.ParentHops = context.Container.Depth - write.Variable.Container.Depth;
            var type = write.Variable.TypeId;
            ChangeVariable(write.Variable, context, write.Position);
            var indexCount = 0;
            var isKey = false;
            foreach (var access in write.Path)
                if (access.FieldName != null)
                {
                    (type, access.FieldIndex, var calculation) = FindField(type, access.FieldName, write.Position, new ASTReadVar(
                        write.VarName + string.Concat(write.Path.TakeWhile(p => p != access))), scope);
                    if (calculation != null)
                        throw IsCalculatedField(access.FieldName, write.Position);
                }
                else if (FindDictionary(type) is DictionaryTypeDef dictionary)
                {
                    CheckValue(write, indexCount++, scope, context, dictionary.KeyType, "key");
                    access.IndexVariable = context.Container.AddLocalVariable("", "", dictionary.KeyType);
                    type = dictionary.ValueType;
                    isKey = true;
                    var element = write.VarName + string.Concat<ElementAccess>(write.Path.TakeWhile(p => p != access).Append(access));
                    if (access != write.Path[^1])
                        throw new CompileException($"There may be no value for this key, so what it contains cannot be directly changed. "
                            + $"Take the value of {element} first, and then store the new one.", write.Position);
                    if (write.Assignment != ":=" && write.Reading == null)
                        throw new CompileException($"There may be no value for this key. Tell what to use in this case, for example: "
                            + $"{element} default {ExampleOf(type)} {write.Assignment} {(write.PipeStart != null ? "..." : write.GetSubNode(indexCount))}", write.Position);
                }
                else
                {
                    if (type == TypeId.String)
                        throw new CompileException("A string cannot be modified by index.", write.Position);
                    var elementType = type == TypeId.Bytes ? TypeId.Int : ElementTypeOf(type, write.Position);
                    if (access.Index is ASTCall { FunctionName: RangeValue.Included or RangeValue.Excluded, Parameters.Length: 2, IsQuoted: false } range)
                    {
                        if (access != write.Path[^1])
                            throw new CompileException("Only a whole slice can be changed. To change one element, write its index directly.", write.Position);
                        var bounds = new ASTSliceBounds(range.FunctionName, range.Parameters[0], range.Parameters[1]) { Position = range.Position };
                        write.SetSubNode(indexCount++, bounds);
                        bounds.Type = FindTupleType([CheckIndexArgument(bounds, 0, scope, context), CheckIndexArgument(bounds, 1, scope, context)]);
                        access.IndexVariable = context.Container.AddLocalVariable("", "", bounds.Type);
                        continue;
                    }
                    type = elementType;
                    var indexType = CheckIndexArgument(write, indexCount++, scope, context);
                    access.IndexVariable = context.Container.AddLocalVariable("", "", indexType);
                }

            var target = write.Path[^1].FieldName is string fieldName ? $"field '{fieldName}'" 
                : $"{(write.Path[^1].IsSlice ? "slice" : "element")} of '{write.VarName}'";
            if (write.Assignment == ":=")
            {
                CheckValue(write, indexCount, scope, context, type, target);
                return;
            }
            ASTNode current = new ASTCurrentElement(write, type);
            if (write.Reading != null)
            {
                if (!isKey)
                    throw new CompileException($"'{write.Reading.CalledFunctionName}' is only useful here for a key that can be missing in a dictionary.", write.Position);
                var optional = FindOutcomeType(type, canFail: false);
                write.Outcome = FindOutcome(optional);
                write.Reading.SetSubNode(0, new ASTCurrentElement(write, optional));
                current = write.Reading;
            }
            var newValue = write.GetSubNode(indexCount);
            var operation = write.Assignment[..^1];
            if (write.PipeStart != null)
                write.PipeStart.Current = current;
            write.Combined = CheckOperation(operation, write.PipeStart != null ? null : current, newValue, type, target, scope, context, write.Position);
        }

        /// <summary>
        /// Checks an operation between what is in a field or a list and another value, which must give the same type
        /// </summary>
        /// <param name="current">What is there, or null if the new value already uses it</param>
        private ASTNode CheckOperation(string operation, ASTNode? current, ASTNode newValue, TypeId type, string target, 
            Scope scope, Context context, int position)
        {
            var combined = current == null ? newValue
                : operation == Operations.BitAnd ? new ASTLogical(current, newValue, IsAnd: true) 
                : new ASTCall(operation, [current, newValue]);
            combined.Position = position;
            combined = Check(combined, scope, context, used: true, tail: false);
            if (combined.Type != type)
                throw new CompileException($"The {target} is of type {NameOf(type)} "
                    + $"but the value is of type {NameOf(combined.Type)}.", position);
            return combined;
        }

        /// <summary>
        /// Loop on each value of a list or range
        /// </summary>
        private ASTEachLoop CheckEachLoop(ASTLoop loop, TypeId sourceType, Scope scope, Context context)
        {
            var itemType = FindItemType(sourceType);
            if (itemType == TypeId.None)
                itemType = FindFlowItemType(sourceType);
            if (itemType == TypeId.None)
                throw new CompileException("'loop' applies to a condition, a list, a range, a dictionary or a flow "
                    + $"but the value is of type {NameOf(sourceType)}.{loop.LambdaHint}"
                    + (sourceType != TypeId.Void || loop.IsAfterLambda ? "" : loop.GetSubNode(0) is ASTIfElse ? ASTLoop.BracesAfterElse : ASTLoop.Forever), 
                    PositionOf(loop.GetSubNode(0), loop));
            var item = context.Container.AddLocalVariable(loop.Capture ?? "", "", itemType);
            item.Kind = VariableKind.Capture;
            var source = context.Container.AddLocalVariable("", "", sourceType);
            var index = context.Container.AddLocalVariable("", "", TypeId.Int);
            var loopScope = new Scope("loop", scope);
            if (loop.Capture != null)
                loopScope.TryAddVariable(item);
            if (loop.HasCases)
                loop.GetSubNode(1).SetSubNode(0, new ASTMatchedValue(item, [], itemType) { Position = loop.GetSubNode(1).Position });

            (ASTNode, Variable)? function = null;
            if (loop.Function != null)
            {
                if (loop.Function is ASTLambda { Parameters.Length: 2 } withIndex)
                    throw new CompileException("A function after 'loop' only receives the element. "
                        + "To have the index as well, write the instructions between braces: a loop @x; @i { ... }", withIndex.Position);
                CreateTypesForNames(loop.Function);
                loop.Function = ToFunction(loop.Function, 1, scope);
                var position = loop.Function.Position;
                ASTNode[] parameters = [new ASTMatchedValue(item, [], itemType) { Position = position }];
                if (loop.Function is ASTFunctionRef reference)
                    loop.SetSubNode(1, new ASTCall(reference.FunctionName, parameters) { IsQuoted = true, Position = position });
                else
                {
                    var call = new ASTCall("loop", [loop.GetSubNode(0), loop.Function]) { Position = loop.Position };
                    var functionType = CheckFunctionValue(call, 1, scope, context, [itemType], TypeId.None);
                    // the name is a reserved word, so it cannot be the one of another variable
                    var variable = context.Container.AddLocalVariable("loop", "", 
                        FindFunctionType(functionType.Parameters, functionType.ReturnType));
                    loopScope.TryAddVariable(variable);
                    function = (call.Parameters[1], variable);
                    loop.SetSubNode(1, new ASTCall("loop", parameters) { Position = position });
                }
            }

            if (loop.Pattern is PairPattern && FindDictionary(sourceType) == null)
                throw new CompileException("'@key -> @value' is for a dictionary but the value is of type " 
                    + $"{NameOf(sourceType)}." + (Types.GetTypeDef(itemType) is TupleTypeDef ? " Write a tuple: '(@a, @b)'." : ""), loop.Pattern.Position);
            var captures = loop.Pattern == null ? [] : Destructure(loop.Pattern, item, itemType, scope, loopScope, context);
            Variable? indexVariable = null;
            if (loop.IndexCapture != null)
            {
                indexVariable = context.Container.AddLocalVariable(loop.IndexCapture, "", TypeId.Int);
                indexVariable.Kind = VariableKind.Capture;
                if (!loopScope.TryAddVariable(indexVariable))
                    throw new CompileException($"The name '{loop.IndexCapture}' is used for the element and for its index.", loop.Position);
            }
            context.Loops.Push(new LoopContext());
            CheckSubNode(loop, 1, loopScope, context, used: false, tail: false);
            context.Loops.Pop();
            var entry = captures.Length == 0 ? null : new ASTBlock([.. captures, loop.GetSubNode(1)]);
            return new ASTEachLoop(loop, item, source, index) { Function = function, Entry = entry, IndexVariable = indexVariable, Type = TypeId.Void, Position = loop.Position };
        }

        /// <summary>
        /// Whether evaluating the node cannot modify any variable
        /// </summary>
        private static bool IsPure(ASTNode node)
            => node is ASTConst or ASTNativeValue or ASTReadVar or ASTMatchedValue or ASTCurrentElement or ASTMakeFunction
                || node is ASTCallValue or ASTListOperation // functions used as values do not modify variables
                    or ASTUnaryIntrinsic or ASTBinaryIntrinsic or ASTTernaryIntrinsic or ASTNativeCall or ASTFallback or ASTLogical or ASTIndex or ASTField or ASTCalculatedField
                    or ASTInterpolation or ASTList or ASTDictionary or ASTTuple or ASTRecord or ASTTag or ASTConvert
                && Enumerable.Range(0, node.SubNodeCount).All(i => IsPure(node.GetSubNode(i)));

        /// <summary>
        /// Whether the node only gives a value. Calling a function, even in a variable, may have an effect.
        /// </summary>
        private bool HasNoEffect(ASTNode node)
            => node is ASTConst or ASTNativeValue or ASTReadVar or ASTMatchedValue or ASTCurrentElement or ASTMakeFunction
                || (node is ASTResolvedCall call && IsBuiltIn(call.Function) && FindOutcome(call.Type)?.CanFail != true
                    || node is ASTUnaryIntrinsic { Operation.Name: not "ask" } or ASTBinaryIntrinsic or ASTTernaryIntrinsic or ASTNativeCall or ASTFallback or ASTLogical or ASTIndex or ASTField or ASTCalculatedField or ASTJson { IsParsing: false } or ASTRecordToDictionary
                    or ASTInterpolation or ASTList or ASTDictionary or ASTTuple or ASTRecord or ASTWith or ASTTag or ASTConvert)
                && Enumerable.Range(0, node.SubNodeCount).All(i => HasNoEffect(node.GetSubNode(i)));

        private static string DescribeNoEffect(ASTNode node)
            => "This has no effect, as its value is not used." + node switch
            {
                ASTMakeFunction { IsLambda: true } => " A lambda does nothing until it is called.",
                ASTMakeFunction make => $" To call the function, write '() {make.Function.Name}' or 'value {make.Function.Name}'.",
                _ => ""
            };

        /// <summary>
        /// Tells that the value of the node is only looked at, so that a list does not have to be copied
        /// </summary>
        private static void Borrow(ASTNode node)
        {
            if (node is ASTReadVar read)
                read.IsBorrowed = true;
            else if (node is ASTIndex index)
                index.IsBorrowed = true;
            else if (node is ASTField field)
                field.IsBorrowed = true;
        }

        private void DeclareFunction(ASTFunction function, Scope scope, Context context)
        {
            if (function.IsNativeDeclaration && scope != GlobalScope)
                throw new CompileException("Only the standard library can declare a native function.", function.Position);
            function.Depth = context.Container.Depth + 1;
            function.Parent = context.Container;
            if (function.Generic != null)
                CheckFreeTypes(function);
            FindSignature(function);
            if (function.ParameterCount == 1 && function.Name is ASTDetails.Details or ASTDetails.Inspect)
                throw new CompileException($"'{function.Name}' shows what a value really contains, so it cannot be defined again. "
                    + "To choose the text of a value, define 'string'.", function.Position);
            WarnIfNameOfField(function);
            try
            {
                scope.AddFunction(function);
            }
            catch (DuplicateSignatureException)
            {
                throw new CompileException(
                    $"The function '{function.Name}' is already defined for {Signature(function)}.", function.Position);
            }
            if (scope.Imported?.HasSame(function) == true)
                throw AlreadyInModule($"The function '{function.Name}' for {Signature(function)}", function.Name, function.Position);
        }

        /// <summary>
        /// Finds the types that are written in the header of a function
        /// </summary>
        private void FindSignature(ASTFunction function)
        {
            // the free types of a generic function are opaque
            var free = function.Generic?.FreeTypes.ToDictionary(t => t.Name, t => OpaqueTypeDef.NameFor(t.Name)) ?? [];
            foreach (var parameter in function.Parameters)
            {
                parameter.TypeId = FindType(TypeName.Replace(parameter.TypeName, free), function);
                if (parameter.TypeId == TypeId.Void)
                    throw new CompileException(
                        parameter.Pattern != null ? "A parameter cannot be void." 
                            : $"The parameter '{parameter.Name}' cannot be void.", function.Position);
            }
            if (function.ReturnTypeName != "")
                function.ReturnType = FindType(TypeName.Replace(function.ReturnTypeName, free), function);
            if (function.IsNativeDeclaration)
                function.Intrinsic = NativeBindings.Bind(function, Types);
            if (function.IsCalculation && function.ReturnType == TypeId.Void)
                throw new CompileException($"There is no value to put in the field '{function.Name}'.", function.Position);
        }

        private void CheckFunction(ASTFunction function, Scope parentScope)
        {
            if (function.IsNativeDeclaration)
                return;
            if (function.IsCalculation)
            {
                parentScope = function.IsDefault ? new Scope(DefaultValue, parentScope) { HidesVariables = true } : MakeFieldScope(function, parentScope);
                _calculations.Add(function);
            }
            var scope = new Scope("func " + function.Name, parentScope);
            // the first parameter without name can still have cases
            foreach (var parameter in function.Parameters)
                if (!scope.TryAddVariable(parameter) && parameter.Pattern == null)
                    throw new CompileException(
                        $"There are several parameters named '{parameter.Name}'.", function.Position);

            var context = new Context(function);
            var captures = function.Parameters.Where(p => p.Pattern != null).ToArray()
                .SelectMany(p => Destructure(p.Pattern!, p, p.TypeId, parentScope, scope, context)).ToArray();
            var type = CheckSubNode(function, 0, scope, context,
                used: function.ReturnType != TypeId.Void, tail: !function.IsDefault, ExpectedReturnType(function, context));
            // when the end of the body is not reached, there are only explicit returns
            if (type != TypeId.None && function.ReturnType != TypeId.Void)
                AddReturnedType(function, context, type, PositionOf(function.Body!, function), function.Body);
            if (function.ReturnType == TypeId.None)
                function.ReturnType = context.InferredType == TypeId.None ? TypeId.Void : context.InferredType;
            if (captures.Length > 0)
                function.Entry = new ASTBlock([.. captures, function.Body!]) { Type = function.Body!.Type };

            // Keep overload selection, type checking and function identity independent of the backend.
            if (UseNativeOptimizations && _library != null && function.Parent == _library && captures.Length == 0)
                function.Optimization = NativeOptimizations.Find(function, Types);
        }

        /// <summary>
        /// Scope of a calculation: the fields can be used as variables, but not the variables of the program
        /// </summary>
        private Scope MakeFieldScope(ASTFunction function, Scope parentScope)
        {
            var scope = new Scope("record", parentScope) { HidesVariables = true };
            var owner = function.Variables[0];
            var record = (RecordTypeDef)Types.GetTypeDef(owner.TypeId);
            for (int i = 0; i < record.FieldNames.Length; i++)
                AddField(record.FieldNames[i], record.FieldTypes[i], i, null);
            var isBefore = true;
            foreach (var name in record.Definition!.Calculations.Select(c => c.Name))
            {
                isBefore &= name != function.Name;
                // what is after cannot be used, so there is no endless calculation
                var calculation = isBefore ? FindCalculation(record, name, function.Position) : null;
                AddField(name, calculation?.ReturnType ?? TypeId.None, -1, calculation);
            }
            return scope;

            void AddField(string name, TypeId type, int index, ASTFunction? calculation)
                => scope.TryAddVariable(new Variable(name, "", function, index)
                {
                    TypeId = type,
                    Kind = VariableKind.Field,
                    FieldOf = (owner, index),
                    Calculation = calculation
                });
        }

        private void CheckReturn(ASTNode node, Scope scope, Context context)
        {
            if (context.Container is not ASTFunction function)
                throw new CompileException("'return' is outside of a function.", node.Position);
            var type = CheckSubNode(node, 0, scope, context, used: true, tail: true,
                ExpectedReturnType(function, context));
            if (type == TypeId.None)
                throw new CompileException("There is no value to return.", node.Position);
            AddReturnedType(function, context, type, node.Position, node.GetSubNode(0));
            node.Type = TypeId.None;
        }

        private void CheckProtection(ASTProtect node, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected)
        {
            // Even an explicit return inside the protected block must keep the frame
            // until the call succeeds, since the handler can use the current locals.
            context.ProtectedDepth++;
            var type = CheckSubNode(node, 0, scope, context, node.IsCatch || used, tail && !node.IsCatch, node.IsCatch ? null : expected);
            context.ProtectedDepth--;
            if (node.IsCatch)
            {
                node.Error = Types.FindTag("err", TypeId.String);
                if (type == TypeId.None)
                    node.Type = FindSingleTagType(node.Error);
                else
                {
                    if (FindTagType(type)?.FindTag(OutcomeTypeDef.ErrorTag) is Tag tag && tag != node.Error)
                        throw new CompileException("The tag #err already has a different content.", node.Position);
                    node.Type = FindOutcomeType(type, canFail: true);
                    if (type == TypeId.Void)
                        node.Done = Types.FindTag("done", TypeId.None);
                    else
                        node.SetSubNode(0, Convert(node.GetSubNode(0), node.Type));
                }
                return;
            }

            var handlerScope = new Scope("except", scope);
            if (node.Capture != null)
            {
                node.Message = context.Container.AddLocalVariable(node.Capture, "", TypeId.String);
                node.Message.Kind = VariableKind.Capture;
                handlerScope.TryAddVariable(node.Message);
            }
            var other = CheckSubNode(node, 1, handlerScope, context, used, tail, expected ?? HintFrom(type));
            node.Type = MergeTypes(type, other, used, node.Position);
            if (used)
                for (int i = 0; i < 2; i++)
                    node.SetSubNode(i, Convert(node.GetSubNode(i), node.Type));
        }

        private void CheckRequire(ASTRequire require, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            var hasMessage = require.SubNodeCount > 1;
            var type = CheckSubNode(require, 0, scope, context, used: true, tail: false, ExpectOutcome(require.GetSubNode(0), scope, expected));
            var outcome = FindOutcome(type) ?? throw new CompileException(
                $"'{ASTRequire.Name}' applies to a type with '?' or 'err' but the value is of type {NameOf(type)}.",
                require.Position);
            if (hasMessage)
            {
                if (outcome.CanFail && !outcome.Optional)
                    throw new CompileException(
                        $"The message would replace the one of the error, write '{ASTRequire.Name}' alone.", 
                        PositionOf(require.GetSubNode(1), require));
                CheckValue(require, 1, scope, context, TypeId.String, $"message of '{ASTRequire.Name}'");
            }
            require.MessageTag = Types.FindTag("err", TypeId.String);
            require.Definition = outcome;
            require.Type = outcome.ValueType;
            if (context.Container is not ASTFunction function)
                return;
            var exit = FindTagType(function.ReturnType);
            var fails = outcome.CanFail || hasMessage;
            var needsError = fails && exit?.FindTag("err") != Types.FindTag("err", TypeId.String);
            var needsNone = outcome.Optional && !hasMessage && exit?.FindTag("none") != Types.FindTag("none", TypeId.None);
            if (needsError || needsNone)
                throw new CompileException($"'{ASTRequire.Name}' can leave the {(function.Name == "" ? "lambda" : $"function '{function.Name}'")} "
                    + (needsError ? "with an error" : "without value") + ", so its return type must be declared with '"
                    + (needsError ? "err" : "?") + "'.", require.Position);
            require.Exit = function.ReturnType;
        }

        private OutcomeTypeDef? FindOutcome(TypeId type)
            => type == TypeId.None ? null : Types.GetTypeDef(type) as OutcomeTypeDef;

        private static TypeId[]? ExpectedReturnType(ASTFunction function, Context context)
        {
            var type = function.ReturnType != TypeId.None ? function.ReturnType : context.InferredType;
            return type == TypeId.None ? null : [type];
        }

        /// <summary>
        /// Tells how to have an int when the value comes from a division of integers
        /// </summary>
        private string DescribeDivision(TypeId expected, ASTNode? node)
        {
            while (node is ASTBlock { SubNodeCount: > 0 } or ASTIfElse)
                node = node.GetSubNode(node.SubNodeCount - 1);
            return (expected == TypeId.Int || FindOutcome(expected)?.ValueType == TypeId.Int) && node is ASTBinaryIntrinsic { Operation: { Name: Operations.Division, LeftType: TypeId.Int } } 
                ? $" Use '{Operations.IntDivision}' for a division without decimals." : "";
        }

        private void AddReturnedType(ASTFunction function, Context context, TypeId type, int position, ASTNode? node = null)
        {
            var expected = function.ReturnType != TypeId.None ? function.ReturnType : context.InferredType;
            if (expected == TypeId.None)
                context.InferredType = type;
            else if (type != expected)
                throw new CompileException(
                    (function.IsCalculation ? $"The field '{function.Name}' is of type" : function.Name == "" ? "The lambda returns" : $"The function '{function.Name}' returns")
                        + $" {NameOf(expected)} but the value is of type {NameOf(type)}."
                        + DescribeDivision(expected, node)
                        + (function.IsDefault && FindOutcome(expected)?.ValueType == type ? $" Write #{OutcomeTypeDef.OkTag} before the value." : ""),
                    position);
        }

        private void CheckIfElse(ASTNode node, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected)
        {
            CheckValue(node, 0, scope, context, TypeId.Bool, "condition");
            var isLooped = node is ASTIfElse { IsLooped: true };
            if (isLooped && node.GetSubNode(2) is ASTIfElse next)
                next.IsLooped = true;
            // the first value gives an indication for the other one, except inf which can have several types
            var (first, second) = Flexibility(node.GetSubNode(1)) > Flexibility(node.GetSubNode(2)) ? (2, 1) : (1, 2);
            var firstType = CheckSubNode(node, first, scope, context, used, tail, expected);
            CheckSubNode(node, second, scope, context, used, tail, expected ?? HintFrom(firstType));
            if (used && FindWidestNumber(node.GetSubNode(1).Type, node.GetSubNode(2).Type) is var number && number != TypeId.None)
                for (int i = 1; i <= 2; i++)
                    node.SetSubNode(i, MakeNumber(node.GetSubNode(i), number));
            var (yesType, noType) = (node.GetSubNode(1).Type, node.GetSubNode(2).Type);
            node.Type = MergeTypes(yesType, noType, used, node.Position, 
                DescribeDivision(yesType, node.GetSubNode(2)) + DescribeDivision(noType, node.GetSubNode(1)) + (isLooped && (yesType == TypeId.Void || noType == TypeId.Void) ? ASTLoop.BracesAfterElse : ""));
            if (used)
                for (int i = 1; i <= 2; i++)
                    node.SetSubNode(i, Convert(node.GetSubNode(i), node.Type));
        }

        private static TypeId[]? HintFrom(TypeId type)
            => type == TypeId.None ? null : [type];

        /// <summary>
        /// Type of a value coming from one branch or another
        /// </summary>
        private TypeId MergeTypes(TypeId first, TypeId second, bool used, int position, string hint = "")
        {
            if (first == TypeId.None)
                return second;
            else if (second == TypeId.None || second == first)
                return first;
            else if (used && IsConvertible(second, first) && !(IsDistinctRecord(second) && IsConvertible(first, second)))
                return first;
            else if (used && IsConvertible(first, second))
                return second;
            else if (used)
                throw new CompileException(
                    $"The value is of type {NameOf(first)} or {NameOf(second)} depending on the condition.{hint}", position);
            else
                return TypeId.Void;
        }

        private bool IsDistinctRecord(TypeId type) => Types.GetTypeDef(type) is RecordTypeDef { Definition: not null };

        private void DefineTypes(ASTTypeDef[] definitions, ASTMain main)
        {
            foreach (var definition in definitions)
                if (_libraryTypes.Contains(ModuleName.RemovePrefixes(definition.Name)) || GlobalScope.TryFindType(definition.Name, out _) || _definitions.ContainsKey(definition.Name) 
                    || !(definition.FreeNames.Length == 0 ? _definitions : _genericDefinitions).TryAdd(definition.Name, definition)
                    || definition.FreeNames.Length == 0 && _genericDefinitions.ContainsKey(definition.Name))
                    throw new CompileException($"The type '{definition.Name}' is already defined.", definition.Position);
            var genericDefinitions = definitions.Where(d => d.FreeNames.Length > 0).ToArray();
            definitions = [.. definitions.Where(d => d.FreeNames.Length == 0)];
            foreach (var definition in genericDefinitions)
                CheckFreeNames(definition.FreeNames, definition);

            // The ones that can contain themselves are created first, without their content.
            // The other ones are just names, given to a type when it is known.
            var createdFirst = definitions.Where(IsCreatedFirst).ToArray();
            foreach (var definition in createdFirst)
                CreateIncomplete(definition);
            CompleteAll();
            foreach (var definition in createdFirst)
                CheckValueExists(FindType(definition.Name, definition), definition);
            foreach (var definition in main == _library ? [] : definitions)
                _definedTags.UnionWith(FindTagType(FindType(definition.Name, definition))?.Tags ?? []);
            foreach (var definition in genericDefinitions)
                CheckValueExists(FindType(string.Join("-", [.. definition.FreeNames.Select(OpaqueTypeDef.NameFor), definition.Name]), definition), definition);

            // the types of the calculated fields are found at the end, as they can refer to the type itself
            foreach (var function in definitions.Concat(genericDefinitions).SelectMany(d => d.Calculations.Concat(d.Defaults)))
            {
                function.Depth = main.Depth + 1;
                function.Parent = main;
                FindSignature(function);
            }
        }

        private bool IsCreatedFirst(ASTTypeDef definition)
            => (IsChoice(definition) || IsTag(definition) || IsRecord(definition)) && ContainsItself(definition);

        private void CreateIncomplete(ASTTypeDef definition)
        {
            if (IsRecord(definition))
            {
                definition.IsRecursive = true;
                var fieldNames = FindFieldOrder([.. TypeName.SplitFields(definition.TypeNames[0]).Select(f => f.Name)]);
                _incompleteRecords.Enqueue((definition, AddDistinctRecord(definition, fieldNames, new TypeId[fieldNames.Length])));
                return;
            }
            var type = new TagTypeDef(definition.Name);
            var id = Types.AddRefType(type);
            GlobalScope.AddType(id, type);
            _incomplete.Add(type, (definition, id));
        }

        private bool _isCompleting;

        /// <summary>
        /// Completes the types that are created. It can create other ones, that are then completed at the end.
        /// </summary>
        private void CompleteAll()
        {
            if (_isCompleting)
                return;
            _isCompleting = true;
            while (true)
                if (_incomplete.Count > 0)
                    Complete(_incomplete.Keys.First());
                else if (_incompleteRecords.TryDequeue(out var record))
                    ((RecordTypeDef)Types.GetTypeDef(FindType(record.Definition.TypeNames[0], record.Definition))).FieldTypes.CopyTo(record.Type.FieldTypes, 0);
                else
                    break;
            _isCompleting = false;
        }

        private RecordTypeDef AddDistinctRecord(ASTTypeDef definition, string[] fieldNames, TypeId[] fieldTypes)
        {
            var record = new RecordTypeDef(definition.Name, fieldNames, fieldTypes) { Definition = definition };
            var id = Types.AddRefType(record);
            GlobalScope.AddType(id, record);
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            return record;
        }

        /// <summary>
        /// Checks that a type containing itself can end, for example with an empty list
        /// </summary>
        private void CheckValueExists(TypeId type, ASTTypeDef definition)
        {
            HashSet<TypeId> existing = [], current = [];
            if (Exists(type))
                return;
            var hint = "";
            if (Types.GetTypeDef(type) is RecordTypeDef record && Array.FindIndex(record.FieldTypes, t => !Exists(t)) is >= 0 and var index)
                hint = $" The field '{record.FieldNames[index]}' could be of type {TypeName.WithSuffix(NameOf(record.FieldTypes[index]), OutcomeTypeDef.OptionalSuffix)}.";
            throw new CompileException($"The type '{definition.Name}' always needs itself, so it can have no value.{hint}", definition.Position);

            bool Exists(TypeId id)
            {
                if (id == TypeId.None || existing.Contains(id))
                    return true;
                if (!current.Add(id))
                    return false;
                var exists = Types.GetTypeDef(id) switch
                {
                    TagTypeDef choice => choice.Tags.Any(t => Exists(t.ContentType)) || choice.Others.Any(Exists),
                    TupleTypeDef or RecordTypeDef => Types.GetTypeDef(id).Parameters.All(Exists),
                    _ => true
                };
                current.Remove(id);
                if (exists)
                    existing.Add(id);
                return exists;
            }
        }

        private static bool IsChoice(ASTTypeDef definition) => definition.TypeNames.Length > 1;
        private static bool IsTag(ASTTypeDef definition) => !IsChoice(definition) && definition.TypeNames[0].StartsWith('#');
        private static bool IsRecord(ASTTypeDef definition) => !IsChoice(definition) && definition.TypeNames[0].StartsWith("{.");

        /// <summary>
        /// Whether a type refers to itself. When it is just a tag, going through a choice 
        /// does not count, as the choice is itself created first. Same for a record going through a choice or a tag.
        /// </summary>
        private bool ContainsItself(ASTTypeDef definition)
        {
            HashSet<string> known = [];
            var remaining = new Stack<ASTTypeDef>([definition]);
            while (remaining.TryPop(out var current))
                foreach (var name in current.TypeNames.SelectMany(TypeName.FindNames))
                    if (name == definition.Name)
                        return true;
                    else if ((_definitions.TryGetValue(name, out var used) || _genericDefinitions.TryGetValue(name, out used)) 
                        && (IsChoice(definition) || !IsChoice(used) && !(IsRecord(definition) && IsTag(used))) && known.Add(name))
                        remaining.Push(used);
            return false;
        }

        /// <summary>
        /// Finds the tags of a type that has been created before knowing them
        /// </summary>
        private void Complete(TagTypeDef type)
        {
            if (!_incomplete.TryGetValue(type, out var incomplete))
                return;
            var (definition, id) = incomplete;
            if (!_followed.Add(definition))
                throw ContainsItselfWithoutTag(definition);
            (type.Tags, type.Others) = FindPossibilities(definition.TypeNames, $"'{definition.Name}'", definition);
            _incomplete.Remove(type);
            if (!type.IsChoice)
                _singleTagTypes.TryAdd(type.Tags[0], id);
            else
                _choices.Add((id, type));
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
        }

        private static CompileException ContainsItselfWithoutTag(ASTTypeDef definition)
            => new($"The type '{definition.Name}' cannot contain itself without a record or a tag.", definition.Position);

        /// <summary>
        /// Finds all what is accepted by one of the types: tags and other types
        /// </summary>
        private (Tag[] Tags, TypeId[] Others) FindPossibilities(string[] typeNames, string target, ASTNode node)
        {
            List<Tag> tags = [];
            List<TypeId> others = [];
            for (int i = 0; i < typeNames.Length; i++)
            {
                var (newTags, newOthers) = FindPossibilities(typeNames[i], node);
                if (typeNames[..i].Contains(typeNames[i]) && !(newOthers.Length == 0
                    && newTags is [{ Name: OutcomeTypeDef.ErrorTag, ContentType: TypeId.String }]))
                    throw new CompileException((typeNames[i].StartsWith('#') ? "The tag " : "The type ") 
                        + $"{typeNames[i]} is several times in {target}.", node.Position);
                foreach (var tag in newTags)
                {
                    var other = tags.FirstOrDefault(t => t.Name == tag.Name);
                    if (other == null)
                        tags.Add(tag);
                    else if (other != tag)
                        throw new CompileException($"The tag #{tag.Name} is several times in {target}, with different contents.", node.Position);
                }
                others.AddRange(newOthers.Except(others));
            }
            return ([.. tags], [.. others]);
        }

        private (Tag[] Tags, TypeId[] Others) FindPossibilities(string typeName, ASTNode node)
        {
            if (typeName.StartsWith('#'))
                return ([FindTag(typeName, node)], []);
            var id = FindType(typeName, node);
            if (id == TypeId.Void)
                throw new CompileException("There is no value of type void to have in a choice.", node.Position);
            if (FindTagType(id) is not TagTypeDef type)
                return ([], [id]);
            Complete(type);
            return (type.Tags, type.Others);
        }

        /// <summary>
        /// Finds a tag from its name in a type: "#tag" or "#tag type"
        /// </summary>
        private Tag FindTag(string typeName, ASTNode node)
        {
            var space = typeName.IndexOf(' ');
            if (space < 0)
                return Types.FindTag(typeName[1..], TypeId.None);
            var name = typeName[1..space];
            var contentType = FindType(typeName[(space + 1)..], node);
            if (contentType == TypeId.Void)
                throw new CompileException($"The content of #{name} cannot be void.", node.Position);
            return Types.FindTag(name, contentType);
        }

        /// <summary>
        /// Type accepting these tags and other types, created the first time. The order does not matter.
        /// </summary>
        /// <param name="name">Name if it is created</param>
        private TypeId FindChoiceType((Tag[] Tags, TypeId[] Others) possibilities, string? name)
        {
            var (tags, others) = possibilities;
            if (tags.Length + others.Length == 1)
                return tags.Length == 1 ? FindSingleTagType(tags[0]) : others[0];
            var error = Types.FindTag(OutcomeTypeDef.ErrorTag, TypeId.String);
            if (tags.Contains(error))
            {
                var success = FindChoiceType(([.. tags.Where(t => t != error)], others), null);
                return FindOutcomeType(success, canFail: true);
            }
            if (tags.Length == 2 && others.Length == 0 && tags.Contains(Types.FindTag(OutcomeTypeDef.NoneTag, TypeId.None))
                && tags.FirstOrDefault(t => t.Name == OutcomeTypeDef.OkTag && t.HasContent) is Tag ok)
                return FindOutcomeType(ok.ContentType, canFail: false);
            foreach (var (existing, definition) in _choices)
                if (definition.Tags.Length == tags.Length && tags.All(definition.Tags.Contains)
                    && definition.Others.Length == others.Length && others.All(definition.Others.Contains))
                    return existing;
            var type = new TagTypeDef(name ?? TagTypeDef.NameForChoice([.. others.Select(NameOf), .. tags.Select(NameOf)]))
                { Tags = tags, Others = others };
            var id = Types.AddRefType(type);
            _choices.Add((id, type));
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            return id;
        }

        private string NameOf(Tag tag) => TagTypeDef.NameFor(tag.Name, tag.HasContent ? NameOf(tag.ContentType) : null);

        /// <summary>
        /// Type "#tag" or "#tag type", created the first time
        /// </summary>
        private TypeId FindSingleTagType(Tag tag)
        {
            if (_singleTagTypes.TryGetValue(tag, out var id))
                return id;
            var type = new TagTypeDef(NameOf(tag)) { Tags = [tag] };
            id = Types.AddRefType(type);
            _singleTagTypes.Add(tag, id);
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            return id;
        }

        private void CheckTag(ASTTag node, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            (TypeId Id, Tag Tag)[] suitable = [.. (expected ?? []).Distinct().Where(id => FindTagType(id)?.FindTag(node.TagName) != null)
                .Select(id => (id, FindTagType(id)!.FindTag(node.TagName)!))];
            var contentType = TypeId.None;
            if (node.SubNodeCount > 0)
            {
                // the types of the program give an indication, in particular for "[]" and lambdas
                var tags = suitable.Length > 0 ? suitable.Select(t => t.Tag) : _definedTags.Where(t => t.Name == node.TagName);
                TypeId[] contentTypes = [.. tags.Where(t => t.HasContent).Select(t => t.ContentType).Distinct()];
                var content = node.GetSubNode(0);
                CreateTypesForNames(content);
                if (content is ASTReadVar read && IsFunctionName(read, scope) && !contentTypes.Any(t => Types.GetTypeDef(t) is FunctionTypeDef))
                    throw new CompileException($"What follows a tag is its content. To apply '{read.VarName}' to #{node.TagName}, "
                        + $"write '#{node.TagName} \\ {read.VarName}'. To use it as a value, write it between quotes.", read.Position);
                contentType = CheckSubNode(node, 0, scope, context, used: true, tail: false, contentTypes);
                if (contentType is TypeId.None or TypeId.Void)
                    throw new CompileException($"There is no value to put in #{node.TagName}.", PositionOf(node.GetSubNode(0), node));
            }
            // without a precise expectation, the type is the tag itself, that can be converted afterwards
            node.Tag = Types.FindTag(node.TagName, contentType);
            suitable = [.. suitable.Where(t => t.Tag == node.Tag)];
            node.Type = suitable.Length == 1 ? suitable[0].Id : FindSingleTagType(node.Tag);
        }

        private TagTypeDef? FindTagType(TypeId type)
            => type == TypeId.None ? null : Types.GetTypeDef(type) as TagTypeDef;

        /// <summary>
        /// Whether a value of the first type can be given where the second one is needed: the latter accepts 
        /// all its tags. It also applies to what lists and tuples contain, as they are copied, and to functions.
        /// A record can take a type with calculated fields or lose it, but not go from one to another.
        /// </summary>
        private bool IsConvertible(TypeId from, TypeId to)
        {
            if (from == to || from == TypeId.None || to == TypeId.None)
                return false;
            if (FindTagType(to) is TagTypeDef choice)
            {
                if (!_comparedTypes.Add((from, to)))
                    return true; // both contain themselves, so it depends on the rest
                var accepted = FindTagType(from) is TagTypeDef original 
                    ? original.Tags.All(choice.Tags.Contains) && original.Others.All(t => FindChosenType(t, choice) != TypeId.None)
                    : FindChosenType(from, choice) != TypeId.None;
                _comparedTypes.Remove((from, to));
                return accepted;
            }
            return (Types.GetTypeDef(from), Types.GetTypeDef(to)) switch
            {
                (ListTypeDef a, ListTypeDef b) => AreContentsAccepted([a.ElementType], [b.ElementType]),
                (DictionaryTypeDef a, DictionaryTypeDef b) => AreContentsAccepted(a.Parameters, b.Parameters),
                (TupleTypeDef a, TupleTypeDef b) => AreContentsAccepted(a.ElementTypes, b.ElementTypes),
                (RecordTypeDef a, RecordTypeDef b) => (a.Definition == null || b.Definition == null) && a.FieldNames == b.FieldNames 
                    && AreContentsAccepted(a.FieldTypes, b.FieldTypes),
                (FunctionTypeDef a, FunctionTypeDef b) => AreContentsAccepted(b.Parameters, a.Parameters) && AreContentsAccepted([a.ReturnType], [b.ReturnType]),
                _ => false
            };
        }

        /// <summary>
        /// Types that are being compared with a choice
        /// </summary>
        private readonly HashSet<(TypeId From, TypeId To)> _comparedTypes = [];

        /// <summary>
        /// Type among the ones without tag of a choice that a value of the given type will have, or None
        /// </summary>
        private TypeId FindChosenType(TypeId type, TagTypeDef choice)
        {
            if (choice.Others.Contains(type))
                return type;
            var suitable = choice.Others.Where(other => IsConvertible(type, other)).ToArray();
            // a record could take several types with calculated fields
            return suitable.Length > 1 && suitable.Count(IsDistinctRecord) > 1 ? TypeId.None : suitable.FirstOrDefault();
        }

        /// <summary>
        /// Whether each type is accepted, without having to change the values. This is the case of what is
        /// inside a list or a tuple, which must thus already have the exact type to be recognized in a choice.
        /// </summary>
        private bool AreContentsAccepted(IReadOnlyList<TypeId> from, IReadOnlyList<TypeId> to)
            => AreAccepted(from, to) && Enumerable.Range(0, from.Count).All(i => from[i] == to[i]
                || FindTagType(to[i]) is not TagTypeDef choice
                || (FindTagType(from[i]) is TagTypeDef other ? other.Others.All(choice.Others.Contains) 
                    : choice.Others.Contains(from[i]) && IsPrecise(from[i])));

        /// <summary>
        /// Whether no other type can be converted to this one, so that the values always have exactly this type
        /// </summary>
        private bool IsPrecise(TypeId type)
        {
            HashSet<TypeId> known = [];
            return Visit(type);

            bool Visit(TypeId id) => !known.Add(id) || Types.GetTypeDef(id) switch
            {
                TagTypeDef => false,
                FunctionTypeDef function => function.Parameters.Append(function.ReturnType).All(Visit),
                TypeDef other => other.Parameters.All(Visit)
            };
        }

        /// <summary>
        /// Adds the types that are possible in a choice
        /// </summary>
        private TypeId[]? WithPossibilities(IReadOnlyCollection<TypeId>? expected)
            => expected == null ? null : [.. expected.Concat(expected.SelectMany(t => FindTagType(t)?.Others ?? [])).Distinct()];

        /// <summary>
        /// Whether each type is the wanted one or can be converted to it
        /// </summary>
        private bool AreAccepted(IReadOnlyList<TypeId> from, IReadOnlyList<TypeId> to)
            => from.Count == to.Count && Enumerable.Range(0, from.Count).All(i => from[i] == to[i] || IsConvertible(from[i], to[i]));

        private static TypeId[] ParameterTypes(ASTFunction function) => [.. function.Parameters.Select(p => p.TypeId)];

        /// <summary>
        /// Makes the node of the wanted type, if it can be converted to it
        /// </summary>
        private ASTNode Convert(ASTNode node, TypeId type)
        {
            if (!IsConvertible(node.Type, type))
                return node;
            if (MustChangeContent(node.Type, type))
            {
                var from = node.Type;
                return new ASTConvert(node, type, type, [], value => ChangeType(value, from, type));
            }
            Dictionary<TypeId, TypeId> changes = [];
            if (FindTagType(type) is not TagTypeDef choice)
                return new ASTConvert(node, type, type, changes);
            if (FindTagType(node.Type) is not TagTypeDef original)
                return new ASTConvert(node, type, FindChosenType(node.Type, choice), changes);
            foreach (var other in original.Others)
                changes.Add(other, FindChosenType(other, choice));
            return new ASTConvert(node, type, type, changes);
        }

        /// <summary>
        /// Whether the conversion concerns records with their own definition that are inside the value. As a choice recognizes a value 
        /// by the type that it keeps, this type must then be changed.
        /// </summary>
        private bool MustChangeContent(TypeId from, TypeId to)
        {
            if (from == to)
                return false;
            if (FindTagType(to) is TagTypeDef choice)
                return (FindTagType(from)?.Others ?? [from]).Any(t => FindChosenType(t, choice) is var chosen && chosen != TypeId.None 
                    && MustChangeContent(t, chosen));
            if (FindTagType(from) != null || Types.GetTypeDef(from) is FunctionTypeDef)
                return false;
            return Types.GetTypeDef(from).Parameters.Zip(Types.GetTypeDef(to).Parameters)
                .Any(p => p.First != p.Second && (ContainsDistinctRecord(p.First) || ContainsDistinctRecord(p.Second)));
        }

        private bool ContainsDistinctRecord(TypeId type)
        {
            HashSet<TypeId> known = [];
            var remaining = new Stack<TypeId>([type]);
            while (remaining.TryPop(out var id))
            {
                if (!known.Add(id))
                    continue;
                if (IsDistinctRecord(id))
                    return true;
                var definition = Types.GetTypeDef(id);
                foreach (var content in definition is TagTypeDef choice ? choice.Others : definition is FunctionTypeDef ? [] : definition.Parameters)
                    remaining.Push(content);
            }
            return false;
        }

        /// <summary>
        /// Changes the type of a value and of what it contains, except after a tag. The nesting is limited by the one of the types.
        /// </summary>
        private Value ChangeType(Value value, TypeId from, TypeId to)
        {
            if (from == to)
                return value.Share();
            if (FindTagType(to) is TagTypeDef choice)
            {
                if (value.Object is TagValue)
                    return new Value(to, value.Data, value.Share().Object);
                if (FindTagType(from) != null)
                    from = value.TypeId;
                return ChangeType(value, from, FindChosenType(from, choice));
            }
            var (old, wanted) = (Types.GetTypeDef(from).Parameters, Types.GetTypeDef(to).Parameters);
            object? content = value.Object switch
            {
                RecordValue record => new RecordValue(record.FieldNames, ChangeItems(record.Items)),
                TupleValue tuple => new TupleValue(ChangeItems(tuple.Items)),
                ListValue list => new ListValue([.. list.Items.Select(item => ChangeType(item, old[0], wanted[0]))]),
                DictionaryValue dictionary => ChangeDictionary(dictionary),
                _ => value.Object
            };
            return new Value(to, value.Data, content);

            Value[] ChangeItems(Value[] items) => [.. items.Select((item, i) => ChangeType(item, old[i], wanted[i]))];

            DictionaryValue ChangeDictionary(DictionaryValue dictionary)
            {
                var changed = new DictionaryValue();
                for (int i = 0; i < dictionary.Count; i++)
                    changed.Set(ChangeType(dictionary.Keys[i], old[0], wanted[0]), ChangeType(dictionary.Values[i], old[1], wanted[1]));
                return changed;
            }
        }

        /// <summary>
        /// Checks the tuple, each value having its own type
        /// </summary>
        private void CheckTuple(ASTTuple tuple, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            TupleTypeDef[] tuples = [.. (expected ?? []).Distinct().Where(t => t != TypeId.None).Select(Types.GetTypeDef)
                .OfType<TupleTypeDef>().Where(t => t.ElementTypes.Length == tuple.SubNodeCount)];
            var types = new TypeId[tuple.SubNodeCount];
            for (int i = 0; i < types.Length; i++)
            {
                types[i] = CheckSubNode(tuple, i, scope, context, used: true, tail: false, 
                    [.. tuples.Select(t => t.ElementTypes[i]).Distinct()]);
                if (types[i] is TypeId.None or TypeId.Void)
                    throw new CompileException("There is no value to put in the tuple.", PositionOf(tuple.GetSubNode(i), tuple));
            }
            tuple.Type = FindTupleType(types);
        }

        /// <summary>
        /// Type "(type, type)", created the first time
        /// </summary>
        private TypeId FindTupleType(TypeId[] elementTypes)
        {
            var tuple = new TupleTypeDef(TupleTypeDef.NameFor(elementTypes.Select(NameOf)), elementTypes);
            if (GlobalScope.TryFindType(tuple.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(tuple);
            GlobalScope.AddType(id, tuple);
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            return id;
        }

        /// <summary>
        /// Checks a record, each field having its own type. The fields that are not written take their default value, 
        /// if there is one in the expected type.
        /// </summary>
        /// <returns>The node or its conversion</returns>
        private ASTNode CheckRecord(ASTRecord node, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            TypeId[] recordTypes = [.. (WithPossibilities(expected) ?? []).Distinct().Where(t => t != TypeId.None && Types.GetTypeDef(t) is RecordTypeDef)];
            RecordTypeDef[] records = [.. recordTypes.Select(t => (RecordTypeDef)Types.GetTypeDef(t))];
            var fields = new (string Name, TypeId Type)[node.SubNodeCount];
            node.OrderedNames = FindFieldOrder(node.FieldNames);
            for (int i = 0; i < fields.Length; i++)
            {
                var name = node.FieldNames[i];
                TypeId[] suitable = [.. records.Select(r => (Record: r, Index: Array.IndexOf(r.FieldNames, name)))
                    .Where(r => r.Index >= 0).Select(r => r.Record.FieldTypes[r.Index]).Distinct()];
                var type = CheckSubNode(node, i, scope, context, used: true, tail: false, suitable);
                if (type is TypeId.None or TypeId.Void)
                    throw new CompileException($"There is no value to put in the field '{name}'.", PositionOf(node.GetSubNode(i), node));
                fields[i] = (name, type);
            }
            var completed = FindCompletedType(node, recordTypes, fields);
            if (completed == TypeId.None)
            {
                if (fields.Length == 0)
                    throw new CompileException("An empty record needs a type where every field has a default value." 
                        + (records is [var record] ? DescribeFieldDifference(record, []) : ""), node.Position);
                node.Type = FindRecordType(fields);
                return node;
            }

            var target = (RecordTypeDef)Types.GetTypeDef(completed);
            for (int i = 0; i < fields.Length; i++)
                node.SetSubNode(i, Convert(node.GetSubNode(i), target.FieldTypes[Array.IndexOf(target.FieldNames, fields[i].Name)]));
            string[] missing = [.. target.FieldNames.Except(node.FieldNames)];
            node.AddDefaults(missing, [.. missing.Select(name =>
            {
                var function = FindDefault(target, name, node.Position)!;
                context.Container.UsedFunctions.Add(function);
                return new ASTResolvedCall(function, [], context.Container.Depth - function.Depth + 1) { Type = function.ReturnType, Position = node.Position };
            })]);
            node.OrderedNames = target.FieldNames;
            node.Type = FindRecordType([.. target.FieldNames.Zip(target.FieldTypes)]);
            return Convert(node, completed);
        }

        /// <summary>
        /// Checks the copy of a record with some changes, which has the same type
        /// </summary>
        private void CheckWith(ASTWith node, Scope scope, Context context, IReadOnlyCollection<TypeId>? expected)
        {
            node.Type = CheckSubNode(node, 0, scope, context, used: true, tail: false, expected);
            if (node.Type is TypeId.None or TypeId.Void)
                throw new CompileException("There is no record before 'with'.", node.Position);
            node.Indexes = new int[node.Paths.Length][];
            for (int i = 0; i < node.Paths.Length; i++)
            {
                var type = node.Type;
                var record = node.GetSubNode(0);
                List<int> indexes = [];
                foreach (var name in node.Paths[i])
                {
                    (type, var index, var calculation) = FindField(type, name, node.Position, record, scope);
                    if (calculation != null)
                        throw IsCalculatedField(name, node.Position);
                    indexes.Add(index);
                    record = new ASTField(record, name);
                }
                node.Indexes[i] = [.. indexes];
                var target = $"field '{node.Paths[i][^1]}'";
                if (node.Operators[i] == "")
                {
                    CheckValue(node, i + 1, scope, context, type, target);
                    continue;
                }
                node.Original ??= context.Container.AddLocalVariable("", "", node.Type);
                ASTNode current = new ASTMatchedValue(node.Original, [], node.Type);
                foreach (var name in node.Paths[i])
                    current = new ASTField(current, name) { Position = node.Position };
                node.Combined[i] = CheckOperation(node.Operators[i], current, node.GetSubNode(i + 1), type, target, scope, context, node.Position);
            }
        }

        private static CompileException IsCalculatedField(string name, int position)
            => new($"The field '{name}' cannot be modified, as it is calculated from the other ones.", position);

        /// <summary>
        /// Type among the expected ones that gives a default value to all the fields that are not written, or None
        /// </summary>
        private TypeId FindCompletedType(ASTRecord node, TypeId[] expected, (string Name, TypeId Type)[] fields)
        {
            List<TypeId> suitable = [];
            foreach (var type in expected)
            {
                var record = (RecordTypeDef)Types.GetTypeDef(type);
                if (node.FieldNames.Except(record.FieldNames).Any())
                    continue;
                Dictionary<string, TypeId> choice = [];
                if (!fields.All(f => Unify(record.FieldTypes[Array.IndexOf(record.FieldNames, f.Name)], f.Type, choice)))
                    continue;
                var missing = record.FieldNames.Except(node.FieldNames).ToArray();
                if (missing.Length == 0)
                    return TypeId.None; // nothing to add
                if (missing.All(name => record.Definition?.Defaults.Any(d => d.Name == name) == true))
                    suitable.Add(ApplyChoice(type, choice, node.Position) is var chosen && chosen != TypeId.None ? chosen : type);
            }
            if (suitable.Distinct().Count() > 1)
                throw new CompileException($"The record could be of several types: {string.Join(" or ", suitable.Distinct().Select(NameOf))}. "
                    + "Store it in a variable with a type to choose.", node.Position);
            return suitable.FirstOrDefault();
        }

        private const string DefaultValue = "default value";

        /// <summary>
        /// Checks that a default value does not need itself, by creating other records
        /// </summary>
        private static void CheckDefaultEnds(ASTFunction function)
        {
            HashSet<ASTFunction> known = [];
            var remaining = new Stack<ASTFunction>([function]);
            while (remaining.TryPop(out var current))
                foreach (var used in current.UsedFunctions.Where(f => f.IsDefault))
                    if (used == function)
                        throw new CompileException($"The default value of '{function.Name}' always needs itself.", function.Position);
                    else if (known.Add(used))
                        remaining.Push(used);
        }

        /// <summary>
        /// Order of the fields, for each set of names in alphabetical order
        /// </summary>
        private readonly Dictionary<string, string[]> _fieldOrders = [];

        /// <summary>
        /// Order of these fields in a value, which is the one of the first record having them
        /// </summary>
        private string[] FindFieldOrder(string[] fieldNames)
        {
            var names = string.Join(' ', fieldNames.Order(StringComparer.Ordinal));
            if (!_fieldOrders.TryGetValue(names, out var order))
                _fieldOrders.Add(names, order = fieldNames);
            return order;
        }

        /// <summary>
        /// Type "{. name: type }", created the first time. The order does not matter.
        /// </summary>
        private TypeId FindRecordType((string Name, TypeId Type)[] fields)
        {
            var order = FindFieldOrder([.. fields.Select(f => f.Name)]);
            var ordered = order.Select(name => fields.First(f => f.Name == name)).ToArray();
            var record = new RecordTypeDef(RecordTypeDef.NameFor(ordered.Select(f => (f.Name, NameOf(f.Type)))), 
                order, [.. ordered.Select(f => f.Type)]);
            if (GlobalScope.TryFindType(record.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(record);
            GlobalScope.AddType(id, record);
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            return id;
        }

        /// <summary>
        /// Explains the difference between two records
        /// </summary>
        private string DescribeFieldDifference(RecordTypeDef expected, RecordTypeDef actual)
        {
            var description = DescribeFieldDifference(expected, actual.FieldNames);
            if (description != "")
                return description;
            for (int i = 0; i < expected.FieldTypes.Length; i++)
                if (expected.FieldTypes[i] != actual.FieldTypes[i] && !IsConvertible(actual.FieldTypes[i], expected.FieldTypes[i]))
                    return $" The field '{expected.FieldNames[i]}' is of type {NameOf(expected.FieldTypes[i])}.";
            if (expected.Definition != null && actual.Definition != null)
                return expected.Definition.IsRecursive || actual.Definition.IsRecursive ? " A type containing itself is different from the other ones."
                    : " They have the same data, but not the same " + (expected.Definition.Calculations.Length + actual.Definition.Calculations.Length > 0 
                    ? "calculated fields." : "default values.");
            return "";
        }

        private static string DescribeFieldDifference(RecordTypeDef expected, string[] actualNames)
        {
            var absent = expected.FieldNames.Except(actualNames).ToArray();
            var missing = absent.FirstOrDefault(name => expected.Definition?.Defaults.Any(d => d.Name == name) != true);
            var added = actualNames.Except(expected.FieldNames).FirstOrDefault();
            if (added != null && IsCalculated(expected, added))
                return $" The field '{added}' is calculated, so its value is not given.";
            if (added != null)
                return $" There is no field '{added}'" + (missing != null ? $", but '{missing}' is missing." : ".");
            if (missing != null)
                return $" The field '{missing}' is missing.";
            if (absent.Length > 0)
                return $" The field '{absent[0]}' is missing. A default value is only used where the record is written.";
            return "";
        }

        /// <summary>
        /// Tells for which types a function exists, when it cannot be called
        /// </summary>
        /// <param name="types">Types of the given values, or none if it is not known</param>
        private string DescribeSignatures(ASTFunction[] functions, TypeId[] types)
            => functions.Length == 0 ? ""
                : $" It exists for {string.Join(" or ", functions.Take(MaxSignatures).Select(Signature))}"
                    + (functions.Length > MaxSignatures ? " or other types." : ".") + DescribeFields(functions, types);

        /// <summary>
        /// Tells which value to convert, if it is enough to have a function that is suitable
        /// </summary>
        private string DescribeIntToFloat(ASTCall call, TypeId[] types, ASTFunction[] functions)
        {
            foreach (var function in functions.Where(f => f.ParameterCount == types.Length))
            {
                var ints = new List<ASTNode>();
                if (Enumerable.Range(0, types.Length).All(i => FindInts(call.Parameters[i], types[i], function.Variables[i].TypeId, ints)) && ints.Count > 0)
                    return " To convert the int, write 'float' after it" 
                        + (ints[0] is ASTReadVar { Type: TypeId.Int } read ? $": '{read.VarName} float'." : ".");
            }
            return "";

            // false if the types have another difference
            bool FindInts(ASTNode node, TypeId type, TypeId wanted, List<ASTNode> ints)
            {
                if (type == wanted || IsConvertible(type, wanted))
                    return true;
                if (type == TypeId.Int && wanted == TypeId.Float)
                {
                    ints.Add(node);
                    return true;
                }
                return node is ASTTuple && Types.GetTypeDef(type) is TupleTypeDef given && Types.GetTypeDef(wanted) is TupleTypeDef tuple
                    && given.ElementTypes.Length == tuple.ElementTypes.Length
                    && Enumerable.Range(0, tuple.ElementTypes.Length).All(i => 
                        FindInts(node.GetSubNode(i), given.ElementTypes[i], tuple.ElementTypes[i], ints));
            }
        }

        /// <summary>
        /// Tells which field of a record is not suitable, if the functions only accept one type of record. 
        /// The type of its fields can be free.
        /// </summary>
        private string DescribeFields(ASTFunction[] functions, TypeId[] types)
        {
            functions = [.. functions.Where(f => f.ParameterCount == types.Length && f.Variables.Take(types.Length).Zip(types)
                .All(p => IsRecord(p.First.TypeId) == IsRecord(p.Second)))];
            if (functions.Length == 0 || functions.Any(f => !functions[0].Variables.Take(types.Length).Zip(f.Variables)
                .All(p => !IsRecord(p.First.TypeId) || p.First.TypeId == p.Second.TypeId)))
                return "";
            var function = functions[0];
            var choice = new Dictionary<string, TypeId>();
            for (int i = 0; i < types.Length; i++)
            {
                if (Types.GetTypeDef(function.Variables[i].TypeId) is not RecordTypeDef expected || Types.GetTypeDef(types[i]) is not RecordTypeDef actual)
                {
                    Unify(function.Variables[i].TypeId, types[i], choice);
                    continue;
                }
                var description = DescribeFieldDifference(expected, [.. actual.FieldNames, .. expected.Definition?.Defaults.Select(d => d.Name) ?? []]);
                if (description != "")
                    return description;
                foreach (var (name, type) in expected.FieldNames.Zip(expected.FieldTypes))
                    if (Array.IndexOf(actual.FieldNames, name) is >= 0 and var index && !Unify(type, actual.FieldTypes[index], choice))
                        return $" The field '{name}' is of type {NameOf(type)}.";
            }
            return "";

            bool IsRecord(TypeId type) => type != TypeId.None && Types.GetTypeDef(type) is RecordTypeDef;
        }

        /// <summary>
        /// Explains the difference when both types are records or have the same tag
        /// </summary>
        private string DescribeTagDifference(TypeId expected, TypeId actual)
        {
            if (expected != TypeId.None && actual != TypeId.None 
                && Types.GetTypeDef(expected) is RecordTypeDef expectedRecord && Types.GetTypeDef(actual) is RecordTypeDef actualRecord)
                return DescribeFieldDifference(expectedRecord, actualRecord);
            if (FindTagType(expected) is TagTypeDef choice && choice.Others.Where(t => IsConvertible(actual, t)).ToArray() is { Length: > 1 } possible)
                return $" It could be of several types: {string.Join(" or ", possible.Select(NameOf))}. Store the value in a variable with a type to choose.";
            if (FindTagType(actual) is not { Tags: [Tag tag], IsChoice: false } || FindTagType(expected)?.FindTag(tag.Name) is not Tag other)
                return "";
            if (tag.HasContent && other.HasContent && Types.GetTypeDef(tag.ContentType) is RecordTypeDef 
                && Types.GetTypeDef(other.ContentType) is RecordTypeDef)
                return DescribeTagDifference(other.ContentType, tag.ContentType);
            return $" It accepts #{tag.Name} " + (other.HasContent ? $"with a value of type {NameOf(other.ContentType)}." : "without value.");
        }

        /// <summary>
        /// Checks a match and translates it into:
        /// { subject := value; condition ? { captures; body } else condition ? ... }
        /// </summary>
        private void CheckMatch(ASTMatch match, Scope scope, Context context, bool used, bool tail,
            IReadOnlyCollection<TypeId>? expected)
        {
            var subjectType = CheckSubNode(match, 0, scope, context, used: true, tail: false);
            var subject = match.GetSubNode(0);
            if (subjectType is TypeId.None or TypeId.Void)
                throw new CompileException("There is no value to compare.", PositionOf(subject, match));
            var variable = context.Container.AddLocalVariable("", "", subjectType);

            var coverage = new PatternCoverage(Types, subjectType);
            List<(ASTNode? Condition, ASTNode Body)> cases = [];
            foreach (var matchCase in match.Cases)
            {
                var caseScope = new Scope("case", scope);
                List<ASTNode> instructions = [];
                ASTNode? condition = null;
                var always = false;
                foreach (var pattern in matchCase.Patterns)
                {
                    var captureCount = instructions.Count;
                    var matchedType = subjectType;
                    if (pattern is CapturePattern && cases.Count > 0 && FindTagType(subjectType) is { IsChoice: true } choice)
                    {
                        var tags = choice.Tags.Where(t => coverage.Remains([t], [])).ToArray();
                        var others = choice.Others.Where(t => coverage.Remains([], [t])).ToArray();
                        if (tags.Length + others.Length > 0)
                            matchedType = FindChoiceType((tags, others), null);
                    }
                    var patternCondition = CheckPattern(pattern, variable, [], matchedType,
                        scope, caseScope, context, instructions);
                    if (matchCase.Patterns.Length > 1 && instructions.Count > captureCount)
                        throw new CompileException("There cannot be a capture when there are several patterns.", 
                            pattern.Position);
                    if (!coverage.Add(pattern))
                        throw new CompileException("This case is never reached, previous ones already handle it.", 
                            pattern.Position);
                    if (patternCondition == null)
                        always = true;
                    else
                        condition = condition == null ? patternCondition : Combine(condition, patternCondition, isAnd: false);
                }

                var body = Check(matchCase.Body, caseScope, context, used, tail, 
                    expected ?? (cases.Count == 0 ? null : HintFrom(match.Type)));
                if (used && cases.Count > 0 && FindWidestNumber(match.Type, body.Type) is var number && number != TypeId.None)
                {
                    body = MakeNumber(body, number);
                    cases = [.. cases.Select(c => (c.Condition, MakeNumber(c.Body, number)))];
                    if (cases.All(c => c.Body.Type == number || c.Body.Type == TypeId.None))
                        match.Type = number;
                }
                match.Type = cases.Count == 0 ? body.Type 
                    : MergeTypes(match.Type, body.Type, used, PositionOf(body, match), DescribeDivision(match.Type, body));
                instructions.Add(body);
                cases.Add((always ? null : condition, new ASTBlock([.. instructions]) { Type = body.Type }));
            }

            // the success of an action has nothing to tell, so it can be left out if no value is expected
            var isDoneOmitted = FindOutcome(subjectType) is { CanFail: true, ValueType: TypeId.Void } && (!used || match.Type == TypeId.Void)
                && coverage.Add(new TagPattern(OutcomeTypeDef.DoneTag, null));
            if (isDoneOmitted)
                match.Type = TypeId.Void;

            var unhandled = coverage.FindUnhandled();
            if (unhandled != null)
                throw new CompileException(unhandled == "_" ? "Some values are not handled, add a case '| _ -> ...'."
                    : $"The value {unhandled} is not handled.", PositionOf(subject, match));

            if (used)
                cases = [.. cases.Select(c => (c.Condition, Convert(c.Body, match.Type)))];
            ASTNode translation = isDoneOmitted ? new ASTConst(Value.Void) { Type = TypeId.Void } : new ASTNoCase();
            for (int i = cases.Count - 1; i >= 0; i--)
                translation = cases[i].Condition == null ? cases[i].Body 
                    : new ASTIfElse(cases[i].Condition!, cases[i].Body, translation);
            match.Translation = new ASTBlock([new ASTWriteVar("", subject) { Variable = variable }, translation]);
        }

        /// <summary>
        /// Checks a pattern, adding the definition of its captures
        /// </summary>
        /// <param name="variable">Variable containing the value to compare</param>
        /// <param name="path">Where to find the value for this pattern inside the variable</param>
        /// <returns>Condition to fulfill, or null if everything is accepted</returns>
        private ASTNode? CheckPattern(Pattern pattern, Variable variable, PathStep[] path, TypeId type,
            Scope scope, Scope caseScope, Context context, List<ASTNode> captures)
        {
            // the pattern can apply to one of the types of a choice
            if (FindTagType(type) is { Others.Length: > 0 } choice)
            {
                pattern.ChosenType = pattern switch
                {
                    TuplePattern tuple => choice.Others.FirstOrDefault(t => 
                        Types.GetTypeDef(t) is TupleTypeDef other && other.ElementTypes.Length == tuple.Items.Length),
                    RecordPattern record => FindRecordWith(record, choice),
                    ListPattern list => FindListWith(list, choice),
                    ComparisonPattern { OperatorName: not "!=", Value: ASTSpecialNumber }
                        when choice.Others.Where(AcceptsSpecialNumber).ToArray() is [var number] => number,
                    ComparisonPattern { OperatorName: not "!=", Value: ASTConst constant } 
                        when choice.Others.Contains(constant.Value.TypeId) => constant.Value.TypeId,
                    ComparisonPattern { OperatorName: not "!=" } comparison when choice.Others.Contains(TypeId.Float)
                        && IsIntLiteral(comparison.Value) => TypeId.Float,
                    ComparisonPattern { OperatorName: not "!=" } comparison when choice.Others.Contains(TypeId.Decimal)
                        && IsNumberLiteral(comparison.Value) => TypeId.Decimal,
                    ComparisonPattern { OperatorName: not "!=" } comparison when choice.Others.Contains(TypeId.Codepoint)
                        && IsCodepointLiteral(comparison.Value, out _) => TypeId.Codepoint,
                    _ => TypeId.None
                };
                if (pattern.ChosenType != TypeId.None)
                {
                    var typeTest = new ASTTypeTest(variable, path, [], [pattern.ChosenType]);
                    var chosenCondition = CheckPattern(pattern.WithoutChoice(), variable, path, pattern.ChosenType, 
                        scope, caseScope, context, captures);
                    return chosenCondition == null ? typeTest : Combine(typeTest, chosenCondition, isAnd: true);
                }
            }

            switch (pattern)
            {
                case AnyPattern:
                    return null;

                case TypePattern typePattern:
                    var wanted = FindType(typePattern.TypeName, new ASTConst(Value.Void) { Position = pattern.Position });
                    typePattern.IsAlwaysTrue = wanted == type;
                    (typePattern.Tags, typePattern.Others) = FindTagType(wanted) is TagTypeDef wantedTags
                        ? (wantedTags.Tags, wantedTags.Others) : ([], [wanted]);
                    if (wanted != type && (FindTagType(type) is not TagTypeDef possible 
                        || !typePattern.Tags.All(possible.Tags.Contains) || !typePattern.Others.All(possible.Others.Contains)))
                        throw new CompileException($"The value is of type {NameOf(type)}, so it cannot be of type {NameOf(wanted)}.", pattern.Position);
                    if (typePattern.Name != null)
                        AddCapture(typePattern.Name, wanted);
                    return typePattern.IsAlwaysTrue ? null : new ASTTypeTest(variable, path, typePattern.Tags, typePattern.Others);

                case CapturePattern capture:
                    AddCapture(capture.Name, type);
                    return null;

                case TagPattern tagPattern:
                    var tag = FindTagType(type)?.FindTag(tagPattern.TagName)
                        ?? throw new CompileException(
                            $"There is no tag #{tagPattern.TagName} in the type {NameOf(type)}.", tagPattern.Position);
                    if (tag.HasContent != (tagPattern.Content != null))
                        throw new CompileException($"The tag #{tag.Name} contains " + (tag.HasContent 
                            ? $"a value of type {NameOf(tag.ContentType)}, write for example '#{tag.Name} _'." : "no value."), tagPattern.Position);
                    ASTNode tagCondition = new ASTTagTest(variable, path, tag);
                    var contentCondition = tagPattern.Content == null ? null : CheckPattern(tagPattern.Content, variable, 
                        [.. path, 0], tag.ContentType, scope, caseScope, context, captures);
                    return contentCondition == null ? tagCondition : Combine(tagCondition, contentCondition, isAnd: true);

                case TuplePattern tuplePattern:
                    if (Types.GetTypeDef(type) is not TupleTypeDef tuple || tuple.ElementTypes.Length != tuplePattern.Items.Length)
                        throw new CompileException($"The value is of type {NameOf(type)} "
                            + $"but the pattern is a tuple of {tuplePattern.Items.Length} values.", tuplePattern.Position);
                    ASTNode? condition = null;
                    for (int i = 0; i < tuple.ElementTypes.Length; i++)
                    {
                        var itemCondition = CheckPattern(tuplePattern.Items[i], variable, [.. path, i], 
                            tuple.ElementTypes[i], scope, caseScope, context, captures);
                        if (itemCondition != null)
                            condition = condition == null ? itemCondition : Combine(condition, itemCondition, isAnd: true);
                    }
                    return condition;

                case ListPattern { Items.Length: 0, HasRest: false } when FindDictionary(type) != null:
                    return CheckPattern(new ComparisonPattern("=", new ASTList([]) { Position = pattern.Position }) { Position = pattern.Position }, 
                        variable, path, type, scope, caseScope, context, captures);

                case ListPattern listPattern:
                    var elementType = FindList(type)?.ElementType 
                        ?? throw new CompileException($"The value is of type {NameOf(type)} but the pattern is a list.", listPattern.Position);
                    var count = listPattern.Items.Length;
                    ASTNode? listCondition = listPattern.HasRest && count == 0 ? null : new ASTCountTest(variable, path, count, listPattern.HasRest);
                    for (int i = 0; i < count; i++)
                    {
                        // after the rest, the elements are counted from the end
                        var index = listPattern.HasRest && i >= listPattern.RestIndex ? i - count : i;
                        var itemCondition = CheckPattern(listPattern.Items[i], variable, [.. path, index],
                            elementType, scope, caseScope, context, captures);
                        if (itemCondition != null)
                            listCondition = Combine(listCondition!, itemCondition, isAnd: true);
                    }
                    if (listPattern.RestName != null)
                        AddCapture(listPattern.RestName, type, [.. path, new PathStep(listPattern.RestIndex, listPattern.RestIndex - count)]);
                    return listCondition;

                case RecordPattern recordPattern:
                    if (Types.GetTypeDef(type) is not RecordTypeDef recordType)
                        throw new CompileException($"The value is of type {NameOf(type)} but the pattern is a record."
                            + (FindTagType(type)?.Tags.FirstOrDefault(t => t.HasContent && Types.GetTypeDef(t.ContentType) is RecordTypeDef) is Tag missing 
                                ? $" Write a tag before it, for example '#{missing.Name} {{. ... }}'." : ""), recordPattern.Position);
                    ASTNode? fieldsCondition = null;
                    foreach (var (name, fieldPattern) in recordPattern.Fields)
                    {
                        var index = Array.IndexOf(recordType.FieldNames, name);
                        if (index < 0 && IsCalculated(recordType, name))
                            throw new CompileException($"The field '{name}' is calculated, so it cannot be in a pattern. Read it with '.{name}'.", recordPattern.Position);
                        if (index < 0)
                            throw new CompileException($"There is no field '{name}' in {NameOf(type)}.", recordPattern.Position);
                        var fieldCondition = CheckPattern(fieldPattern, variable, [.. path, index],
                            recordType.FieldTypes[index], scope, caseScope, context, captures);
                        if (fieldCondition != null)
                            fieldsCondition = fieldsCondition == null ? fieldCondition : Combine(fieldsCondition, fieldCondition, isAnd: true);
                    }
                    return fieldsCondition;

                case ComparisonPattern comparison:
                    var call = new ASTCall(comparison.OperatorName, 
                        [new ASTMatchedValue(variable, path, type), comparison.Value]) { Position = comparison.Position };
                    var result = Check(call, scope, context, used: true, tail: false);
                    if (result.Type != TypeId.Bool)
                        throw new CompileException(
                            $"The operator '{comparison.OperatorName}' does not give a bool here.", comparison.Position);
                    return result;

                default:
                    throw new NotSupportedException(pattern.GetType().Name);
            }

            void AddCapture(string name, TypeId capturedType, PathStep[]? capturedPath = null)
            {
                var captured = context.Container.AddLocalVariable(name, "", capturedType);
                captured.Kind = VariableKind.Capture;
                if (!caseScope.TryAddVariable(captured))
                    throw new CompileException($"There are several captures named '@{name}'.", pattern.Position);
                captures.Add(new ASTWriteVar(name, new ASTMatchedValue(variable, capturedPath ?? path, capturedType)) { Variable = captured });
            }
        }

        /// <summary>
        /// Finds the type of list of a choice, or the one of dictionary for "[]" if there is no list. The result is None if there is none.
        /// </summary>
        private TypeId FindListWith(ListPattern pattern, TagTypeDef choice)
        {
            var suitable = choice.Others.Where(t => FindList(t) != null).ToArray();
            if (suitable.Length == 0 && pattern.Items.Length == 0 && !pattern.HasRest)
                suitable = [.. choice.Others.Where(t => FindDictionary(t) != null)];
            if (suitable.Length > 1)
                throw new CompileException($"Several types are possible for this list: {string.Join(" and ", suitable.Select(NameOf))}. "
                    + "Write '@name: type' first.", pattern.Position);
            return suitable.FirstOrDefault();
        }

        /// <summary>
        /// Finds the record of a choice having the fields of the pattern, or None
        /// </summary>
        private TypeId FindRecordWith(RecordPattern pattern, TagTypeDef choice)
        {
            var suitable = choice.Others.Where(t => Types.GetTypeDef(t) is RecordTypeDef record
                && pattern.Fields.All(f => record.FieldNames.Contains(f.Name))).ToArray();
            var exact = suitable.Where(t => ((RecordTypeDef)Types.GetTypeDef(t)).FieldNames.Length == pattern.Fields.Length).ToArray();
            if (exact.Length == 1)
                return exact[0];
            if (suitable.Length > 1)
                throw new CompileException($"Several types have these fields: {string.Join(" and ", suitable.Select(NameOf))}. "
                    + "Mention the other fields, or write '@name: type'.", pattern.Position);
            return suitable.FirstOrDefault();
        }

        private static ASTLogical Combine(ASTNode left, ASTNode right, bool isAnd)
            => new(left, right, isAnd) { Type = TypeId.Bool };

        private static void UseVariable(Variable variable, Context context)
        {
            if (variable.Container != context.Container)
                context.Container.OuterVariables.Add(variable);
        }

        private static void ChangeVariable(Variable variable, Context context, int position)
        {
            if (variable.Kind != VariableKind.Variable)
                throw new CompileException(variable.Kind switch
                    {
                        VariableKind.Constant => $"'{variable.Name}' cannot be modified, as it is defined with 'let'.",
                        VariableKind.Field => $"The field '{variable.Name}' cannot be modified in the calculation of another one.",
                        VariableKind.Parameter => $"The parameter '{variable.Name}' cannot be modified.",
                        _ => $"'@{variable.Name}' cannot be modified."
                    } + (variable.Kind is VariableKind.Constant or VariableKind.Field ? "" 
                        : $" Copy it to a variable if needed: 'var copy = {variable.Name}'."), position);
            UseVariable(variable, context);
            if (variable.Container != context.Container)
                context.Container.OuterChanges.Add((variable, position));
        }

        /// <summary>
        /// Finds what a function used as a value needs to keep, once everything is checked 
        /// because it can call functions defined afterwards
        /// </summary>
        /// <param name="kind">What the function is, or null for one that has a name</param>
        private static Variable[] FindCapturedVariables(ASTFunction node, string? kind, int position)
        {
            HashSet<ASTVarContainer> enclosing = [];
            for (var container = node.Parent; container != null; container = container.Parent)
                enclosing.Add(container);

            HashSet<Variable> captured = [];
            HashSet<ASTFunction> known = [node];
            var remaining = new Stack<ASTFunction>(known);
            while (remaining.TryPop(out var function))
            {
                foreach (var (variable, changePosition) in function.OuterChanges.Where(c => enclosing.Contains(c.Variable.Container)))
                    throw function == node && kind != null
                        ? new CompileException($"{kind} cannot modify '{variable.Name}', which is defined outside of it.", changePosition)
                        : new CompileException((kind != null ? $"{kind} cannot call '{function.Name}'" 
                            : $"The function '{node.Name}' cannot be used as a value")
                            + $", because it modifies '{variable.Name}', which is defined outside of it.", position);
                captured.UnionWith(function.OuterVariables.Where(v => enclosing.Contains(v.Container)));
                foreach (var used in function.UsedFunctions)
                    if (known.Add(used))
                        remaining.Push(used);
            }
            return [.. captured];
        }

        private FunctionTypeDef[] FindFunctionTypes(IReadOnlyCollection<TypeId>? expected, int parameterCount = -1)
            => [.. (expected ?? []).Distinct().Where(t => t != TypeId.None).Select(Types.GetTypeDef).OfType<FunctionTypeDef>()
                .Where(t => parameterCount == -1 || t.Parameters.Length == parameterCount)];

        /// <summary>
        /// Checks a lambda
        /// </summary>
        /// <param name="parameters">Expected types of parameters, or null if not known</param>
        /// <param name="returnType">Expected result, or None if it is to be inferred</param>
        private ASTMakeFunction CheckLambda(ASTLambda lambda, Scope scope, Context context, 
            TypeId[]? parameters, TypeId returnType, ASTFunctionRef? reference = null)
        {
            var function = new ASTFunction("", lambda.Parameters, lambda.Body)
            {
                Position = lambda.Position,
                Depth = context.Container.Depth + 1,
                Parent = context.Container,
                ReturnType = returnType
            };
            for (int i = 0; i < lambda.Parameters.Length; i++)
            {
                var (name, typeName, pattern) = lambda.Parameters[i];
                function.Variables[i].TypeId = typeName != "" ? FindType(typeName, lambda) : parameters?[i]
                    ?? throw new CompileException(name == ASTLambda.FieldOwner 
                        ? $"The type of the value is not known here, write it: '@p: type => p{lambda.ToString()[1..]}'."
                        : pattern == null ? $"The type of '@{name}' is not known here, write it: '@{name}: type'."
                        : $"The type of '{pattern}' is not known here, write the type of each value: '@name: type'.", lambda.Position);
                if (function.Variables[i].TypeId == TypeId.Void)
                    throw new CompileException(pattern != null ? "A parameter cannot be void." 
                        : $"The parameter '{name}' cannot be void.", lambda.Position);
            }
            CheckFunction(function, scope);
            // Preserve a named reference when a lambda only adapts its call.
            // Printing that lambda as source would introduce a new definition.
            return MakeFunctionValue(reference is null ? lambda : reference, function, context);
        }

        private ASTMakeFunction MakeFunctionValue(ASTNode source, ASTFunction function, Context context)
        {
            var type = FindFunctionType([.. function.Parameters.Select(p => p.TypeId)], function.ReturnType);
            var node = new ASTMakeFunction(source, function, context.Container, type);
            context.Container.UsedFunctions.Add(function);
            _functionValues.Add(node);
            return node;
        }

        /// <summary>
        /// Where a function is needed, "name" is the function if there is no variable with this name,
        /// and "!name" gives the opposite of its result
        /// </summary>
        private static ASTNode ToFunction(ASTNode node, int parameterCount, Scope scope)
        {
            if (node is ASTReadVar read && IsFunctionName(read, scope))
                return new ASTFunctionRef(read.VarName) { Position = node.Position };
            if (node is ASTCall { FunctionName: Operations.BitNegationStrong, Parameters: [ASTReadVar or ASTFunctionRef] } negation)
            {
                var name = negation.Parameters[0] is ASTFunctionRef reference ? reference.FunctionName : ((ASTReadVar)negation.Parameters[0]).VarName;
                // the function can itself be in a variable, which must not be hidden
                var prefix = name.StartsWith("value") ? "item" : "value";
                string[] parameters = [.. Enumerable.Range(1, parameterCount).Select(i => $"{prefix}{i}")];
                var call = new ASTCall(name, [.. parameters.Select(p => new ASTReadVar(p) { Position = node.Position })])
                    { Position = negation.Parameters[0].Position, IsQuoted = negation.Parameters[0] is ASTFunctionRef, IsNegatedReference = true };
                return new ASTLambda([.. parameters.Select(p => new Parameter(p, ""))], 
                    new ASTCall(Operations.BitNegationStrong, [call]) { Position = node.Position }) { Position = node.Position };
            }
            return node;
        }

        /// <summary>
        /// Whether it is the name of a function and not of a variable
        /// </summary>
        private static bool IsFunctionName(ASTReadVar read, Scope scope)
            => !scope.TryFindVariable(read.VarName, out _) 
                && (scope.FindFunctions(read.VarName).Any() || scope.FindGenericFunctions(read.VarName).Any());

        /// <summary>
        /// Whether it is the native "default" or "recover", which evaluates its second parameter only if it is needed
        /// </summary>
        private static bool IsNativeFallback(ASTFunction function)
            => function.Intrinsic != null && function.Name is ASTFallback.Default or ASTFallback.Recover;

        private CompileException FallbackAsValue(string name, int position, (TypeId[] Parameters, TypeId ReturnType)? expected, bool negated = false)
        {
            var message = $"'{name}' cannot be used as a value, because it evaluates its second parameter only if it is needed.";
            if (expected is var (parameters, result) && parameters is [var first, ..] && FindOutcome(first) is { } outcome
                && outcome.CanFail == (name == ASTFallback.Recover) && outcome.ValueType != TypeId.Void
                && (result == TypeId.None || result == outcome.ValueType))
            {
                string Body(string other) => negated ? $"!(x {name} {other})" : $"x {name} {other}";
                if (parameters.Length == 2 && parameters[1] == outcome.ValueType)
                    message += $" Write '@x; @y => {Body("y")}'. Both arguments are evaluated before the lambda runs.";
                else if (parameters.Length == 1 && ExampleOf(outcome.ValueType) is var example && example != "(...)")
                    message += $" Write a lambda, for example: @x => {Body(example)}";
            }
            return new CompileException(message, position);
        }

        /// <summary>
        /// Finds the function to use as a value
        /// </summary>
        /// <param name="expected">Types that would be suitable, with None as a result if any is suitable. 
        /// It is null if nothing is known.</param>
        private ASTMakeFunction ResolveFunctionRef(ASTFunctionRef reference, Scope scope, Context context,
            (TypeId[] Parameters, TypeId ReturnType)[]? expected)
        {
            CreateTypesFor(reference.FunctionName);
            var functions = scope.FindFunctions(reference.FunctionName).Where(f => !IsNativeFallback(f)).ToArray();
            var generic = scope.FindGenericFunctions(reference.FunctionName).ToArray();
            var suitable = expected == null || expected.Length == 0 ? functions 
                : [.. functions.Where(f => expected.Any(e => f.SameParameterTypes(e.Parameters)
                    && (e.ReturnType == TypeId.None || f.ReturnType == TypeId.None || f.ReturnType == e.ReturnType)))];
            if (suitable.Length == 0)
                suitable = [.. (expected ?? []).Select(e => FindAccepting(e.Parameters, e.ReturnType)).OfType<ASTFunction>().Distinct()];

            // a function accepting more than what is needed
            ASTFunction? FindAccepting(TypeId[] parameters, TypeId returnType)
            {
                var accepting = functions.Where(f => AreAccepted(parameters, ParameterTypes(f))
                    && (returnType == TypeId.None || f.ReturnType == TypeId.None || AreAccepted([f.ReturnType], [returnType]))).ToArray();
                return FindMostSpecific([.. accepting.Where(f => !IsBuiltIn(f))], parameters)
                    ?? FindMostSpecific(accepting, parameters);
            }
            if (suitable.Length == 0 && generic.Length > 0)
            {
                if (expected == null || expected.Length == 0)
                    throw new CompileException($"The function '{reference.FunctionName}' applies to several types: "
                        + "store it in a variable with a type to choose.", reference.Position);
                foreach (var (wanted, wantedResult) in expected)
                {
                    var calls = generic.Where(g => g.ParameterCount == wanted.Length).Select(g => new GenericCall(g)).ToList();
                    for (int i = 0; i < wanted.Length; i++)
                        calls.RemoveAll(c => !Unify(c.Function.Variables[i].TypeId, wanted[i], c.Choice));
                    foreach (var genericCall in calls)
                        UnifyResult(genericCall, wantedResult == TypeId.None ? null : [wantedResult]);
                    if (ChooseGeneric(calls, wanted, reference.FunctionName, reference.Position) is ASTFunction made 
                        && (wantedResult == TypeId.None || made.ReturnType == TypeId.None || AreAccepted([made.ReturnType], [wantedResult])))
                    {
                        suitable = [made];
                        break;
                    }
                }
            }
            if (suitable.Length == 0 && reference.FunctionName is ASTFallback.Default or ASTFallback.Recover)
                throw FallbackAsValue(reference.FunctionName, reference.Position, expected is [var wantedType] ? wantedType : null);
            if (functions.Length == 0 && generic.Length == 0)
                throw new CompileException($"There is no function '{reference.FunctionName}'.", reference.Position);
            if (suitable.Length == 0)
                throw new CompileException($"There is no function '{reference.FunctionName}' of type "
                    + string.Join(" or ", expected!.Select(e => FunctionTypeName(e.Parameters, e.ReturnType))) + ".", reference.Position);
            // the one of the program replaces the built-in ones
            if (expected is not { Length: 1 } && suitable.Where(f => !IsBuiltIn(f)).ToArray() is [var own])
                suitable = [own];
            if (expected is not { Length: 1 } && suitable.Length > 1)
                throw new CompileException($"There are several functions '{reference.FunctionName}': "
                    + "store it in a variable with a type to choose.", reference.Position);

            var function = suitable[0]; // the innermost
            if (IsNativePrint(function) && FindOwnText(function.Variables[0].TypeId, scope, context, reference.Position) is { } formatter)
            {
                var printer = CheckLambda(new ASTLambda([new Parameter("value", "")],
                    new ASTCall(function.Name, [new ASTReadVar("value") { Position = reference.Position }])
                    { IsQuoted = true, Position = reference.Position }) { Position = reference.Position }, scope, context,
                    [function.Variables[0].TypeId], TypeId.Void, reference);
                printer.Function.WrappedIntrinsic = (function, formatter);
                return printer;
            }
            if (function.ReturnType == TypeId.None)
                throw new CompileException($"The return type of '{function.Name}' must be declared (-> type), "
                    + "because it is used before the end of its definition.", reference.Position);
            return MakeFunctionValue(reference, function.Intrinsic == null ? function : WrapIntrinsic(function, context, reference.Position), context);
        }

        /// <summary>
        /// Makes a normal function calling a native one
        /// </summary>
        private ASTFunction WrapIntrinsic(ASTFunction intrinsic, Context context, int position)
        {
            var function = new ASTFunction(intrinsic.Name, [.. intrinsic.Parameters.Select(p => (p.Name, p.TypeName))])
                { ReturnType = intrinsic.ReturnType, WrappedIntrinsic = (intrinsic, null) };
            for (int i = 0; i < function.ParameterCount; i++)
                function.Variables[i].TypeId = intrinsic.Variables[i].TypeId;
            function.Body = intrinsic.Intrinsic!([.. function.Parameters.Select(p => 
                new ASTReadVar(p.Name) { Variable = p, Type = p.TypeId })]);
            function.Body.Type = function.ReturnType;
            if (IsNativeDetails(intrinsic) && PrepareDetails(function.Variables[0].TypeId, function)
                || function.Body is ASTRecordToDictionary conversion && PrepareDictionary(conversion, position)
                || function.Body is ASTJson json && PrepareJson(json, function, position))
            {
                // the calculated fields and default values can use functions reading variables of the main program
                var main = context.Container;
                while (main.Parent != null)
                    main = main.Parent;
                function.Parent = main;
                function.Depth = main.Depth + 1;
            }
            return function;
        }

        private string FunctionTypeName(TypeId[] parameters, TypeId returnType)
            => FunctionTypeDef.NameFor([.. parameters.Select(NameOf)], returnType == TypeId.None ? "..." : NameOf(returnType));

        /// <summary>
        /// Type "(type -> type)", created the first time
        /// </summary>
        private TypeId FindFunctionType(TypeId[] parameters, TypeId returnType)
        {
            var function = new FunctionTypeDef(FunctionTypeName(parameters, returnType), parameters, returnType);
            if (GlobalScope.TryFindType(function.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(function);
            GlobalScope.AddType(id, function);
            NativeTypes.AddEquality(Types, GlobalScope, id);
            NativeTypes.AddDetails(Types, GlobalScope, id);
            return id;
        }

        /// <summary>
        /// Call of a function contained in a variable
        /// </summary>
        private void CheckCallValue(ASTCallValue call, Scope scope, Context context)
        {
            call.Function = Check(call.Function, scope, context, used: true, tail: false);
            Borrow(call.Function);
            if (call.Function.Type == TypeId.None || Types.GetTypeDef(call.Function.Type) is not FunctionTypeDef type)
                throw new CompileException($"'{call.CalledFunctionName}' is not a function, as it is of type {NameOf(call.Function.Type)}.", call.Position);
            if (call.SubNodeCount == type.Parameters.Length + 1 && call.GetSubNode(call.SubNodeCount - 1) is ASTReadVar next && IsFunctionName(next, scope))
                throw new CompileException(Parser.DescribeMissingPipe(call.CalledFunctionName!, next.VarName), next.Position);
            if (call.SubNodeCount != type.Parameters.Length)
                throw new CompileException($"The function '{call.CalledFunctionName}' is of type {type.Name} "
                    + $"but the number of parameters here is {call.SubNodeCount}.", call.Position);
            for (int i = 0; i < call.SubNodeCount; i++)
                CheckValue(call, i, scope, context, type.Parameters[i], $"parameter {i + 1} of '{call.CalledFunctionName}'");
            call.Type = type.ReturnType;
        }

        /// <summary>
        /// Operation on a list calling a function. The list is already checked.
        /// </summary>
        private ASTListOperation CheckListOperation(ASTCall call, TypeId sourceType, Scope scope, Context context)
        {
            var itemType = FindItemType(sourceType);
            TypeId resultType;
            switch (call.FunctionName)
            {
                case ASTListOperation.Map:
                    var type = CheckFunctionValue(call, 1, scope, context, [itemType], TypeId.None);
                    if (type.ReturnType == TypeId.Void)
                        throw new CompileException("There is no value to put in the list, use 'loop' instead of 'map'.", call.Position);
                    resultType = FindListType(type.ReturnType);
                    break;

                case ASTListOperation.Reduce:
                    resultType = CheckSubNode(call, 1, scope, context, used: true, tail: false, 
                        call.Parameters[1] is ASTSpecialNumber || itemType is TypeId.Float or TypeId.Decimal && (IsNumberLiteral(call.Parameters[1]) || IsFraction(call.Parameters[1]))
                            && !StartsWithInt(call.Parameters[2], itemType, scope)
                            ? [itemType] : null);
                    if (resultType is TypeId.None or TypeId.Void)
                        throw new CompileException("There is no initial value for 'reduce'.", call.Position);
                    CheckFunctionValue(call, 2, scope, context, [resultType, itemType], resultType);
                    break;

                default:
                    CheckFunctionValue(call, 1, scope, context, 
                        call.FunctionName == ASTListOperation.Sort ? [itemType, itemType] : [itemType], TypeId.Bool);
                    resultType = call.FunctionName == ASTListOperation.Where && FindDictionary(sourceType) != null ? sourceType 
                        : FindListType(itemType);
                    break;
            }
            if (call.Parameters.Skip(1).All(IsPure))
                Borrow(call.Parameters[0]);
            return new ASTListOperation(call.FunctionName, call.Parameters, 
                context.Container.AddLocalVariable("", "", TypeId.Void)) { ItemType = itemType, Type = resultType, Position = call.Position };
        }

        /// <summary>
        /// Whether the function clearly needs an int with an item of this type
        /// </summary>
        private static bool StartsWithInt(ASTNode function, TypeId itemType, Scope scope)
        {
            var name = function is ASTFunctionRef reference ? reference.FunctionName 
                : function is ASTReadVar read && IsFunctionName(read, scope) ? read.VarName : null;
            return function is ASTLambda { Parameters: [{ TypeName: "int" }, ..] }
                || name != null && scope.FindFunctions(name).Any(f => f.SameParameterTypes([TypeId.Int, itemType]));
        }

        /// <summary>
        /// Checks a parameter that must be a function
        /// </summary>
        /// <param name="returnType">None if any result is suitable</param>
        private FunctionTypeDef CheckFunctionValue(ASTCall call, int index, Scope scope, Context context,
            TypeId[] parameters, TypeId returnType)
        {
            CreateTypesForNames(call.Parameters[index]);
            var fieldName = call.Parameters[index] switch
            {
                ASTFunctionRef quoted => quoted.FunctionName,
                ASTReadVar name when !scope.TryFindVariable(name.VarName, out _) => name.VarName,
                _ => null
            };
            if (fieldName != null && parameters.Length == 1 && HasField(parameters[0], fieldName)
                && !scope.FindFunctions(fieldName).Any(f => f.ParameterCount == 1 && AreAccepted(parameters, ParameterTypes(f)))
                && !scope.FindGenericFunctions(fieldName).Any(f => f.ParameterCount == 1))
                throw new CompileException($"'{fieldName}' is a field: write '{NameIn(call)} {call.FunctionName} "
                    + (index == 1 && call.Parameters.Length == 2 ? "" : "... ") + $"@.{fieldName}' to read it.", call.Parameters[index].Position);
            var node = ToFunction(call.Parameters[index], parameters.Length, scope);
            if (node is ASTLambda lambda && lambda.Parameters.Length == parameters.Length)
                node = CheckLambda(lambda, scope, context, parameters, returnType);
            else if (node is ASTFunctionRef reference)
                node = ResolveFunctionRef(reference, scope, context, [(parameters, returnType)]);
            else if (node is ASTLambda)
                throw new CompileException($"'{call.FunctionName}' needs a function of type "
                    + $"{FunctionTypeName(parameters, returnType)}.", node.Position);
            else
                node = Check(node, scope, context, used: true, tail: false, 
                    returnType == TypeId.None ? null : [FindFunctionType(parameters, returnType)]);
            call.Parameters[index] = node;
            if (node.Type == TypeId.None || Types.GetTypeDef(node.Type) is not FunctionTypeDef type 
                || !AreAccepted(parameters, type.Parameters) || returnType != TypeId.None && !AreAccepted([type.ReturnType], [returnType]))
                throw new CompileException($"'{call.FunctionName}' needs a function of type "
                    + $"{FunctionTypeName(parameters, returnType)} but the value is of type {NameOf(node.Type)}."
                    + (call.FunctionName == "loop" ? " Instructions are written between braces." : ""), 
                    PositionOf(node, call));
            return type;
        }

        /// <summary>
        /// Whether a value can be of this type, according to how it is written. When it is not known, the answer is yes.
        /// </summary>
        private bool CanBe(ASTNode node, TypeId type)
        {
            var isSimple = type is TypeId.Int or TypeId.Float or TypeId.Decimal or TypeId.Percent or TypeId.Angle or TypeId.Bool or TypeId.String or TypeId.Codepoint or TypeId.Bytes;
            return node switch
            {
                ASTConst constant when type == TypeId.Codepoint => constant.Value.TypeId == type || IsCodepointLiteral(node, out _),
                ASTConst constant => constant.Value.TypeId == type || IsConvertible(constant.Value.TypeId, type)
                    || IsIntLiteral(node) && IsFloatExpected([type]) || IsLargeLiteral(node) && IsFloatExpected([type], TypeId.Decimal)
                    || IsNumberLiteral(node) && IsDecimalExpected(constant.Value.TypeId, [type]),
                ASTList { SubNodeCount: > 0 } => FindList(type) is ListTypeDef list 
                    ? Enumerable.Range(0, node.SubNodeCount).All(i => CanBe(node.GetSubNode(i), list.ElementType))
                    : !isSimple && FindDictionary(type) == null,
                ASTTuple or ASTRecord or ASTDictionary => !isSimple && FindList(type) == null,
                _ => true
            };
        }

        /// <summary>
        /// Number of possibilities shown when there is no function for the given types
        /// </summary>
        private const int MaxSignatures = 4;

        /// <summary>
        /// Whether a parameter can be a function
        /// </summary>
        private bool ExpectsFunction(ASTCall call, int index, Scope scope)
            => index > 0 && (ASTListOperation.ParameterCountOf(call.FunctionName) == call.Parameters.Length && index == call.Parameters.Length - 1
                || FindParameterCount(call, index, scope) != null);

        /// <summary>
        /// Number of parameters of the function that is needed, or null if no function of the program needs one
        /// </summary>
        private int? FindParameterCount(ASTCall call, int index, Scope scope)
            => scope.FindFunctions(call.FunctionName).Concat(scope.FindGenericFunctions(call.FunctionName))
                .Where(f => f.ParameterCount == call.Parameters.Length && f.Variables[index].TypeId != TypeId.None)
                .Select(f => Types.GetTypeDef(f.Variables[index].TypeId)).OfType<FunctionTypeDef>().FirstOrDefault()?.Parameters.Length;

        private void CreateTypesForNames(ASTNode node)
        {
            if (node is ASTReadVar read)
                CreateTypesFor(read.VarName);
        }

        private ASTNode ResolveCall(ASTCall call, Scope scope, Context context, bool tail, IReadOnlyCollection<TypeId>? expected)
        {
            // a function in a variable hides the other ones with the same name
            if (!call.IsQuoted && scope.TryFindVariable(call.FunctionName, out var functionVariable) 
                && functionVariable.TypeId != TypeId.None && Types.GetTypeDef(functionVariable.TypeId) is FunctionTypeDef)
            {
                var callValue = new ASTCallValue(new ASTReadVar(call.FunctionName) { Position = call.Position }, call.Parameters) { Position = call.Position };
                CheckCallValue(callValue, scope, context);
                return callValue;
            }

            CreateTypesFor(call.FunctionName);

            // "a f g" passes g to f. A nested call now has explicit brackets.
            var argument = call.Parameters is [_, var second] && !Operations.IsOperator(call.FunctionName) ? second : null;
            var expectsFunction = ExpectsFunction(call, call.Parameters.Length - 1, scope);
            string? applied = null;
            while (argument is ASTCall { Parameters.Length: > 0 } inner && !Operations.IsOperator(inner.FunctionName))
                (argument, applied) = (inner.Parameters[0], inner.FunctionName);
            if (argument is ASTReadVar next && IsFunctionName(next, scope))
            {
                if (!expectsFunction)
                    throw new CompileException(Parser.DescribeMissingPipe(call.FunctionName, next.VarName)
                        + " To use it as a value, write it between quotes.", next.Position);
                else if (applied != null)
                    throw new CompileException(Parser.DescribeMissingPipe(next.VarName, applied), next.Position);
            }
            for (int i = 1; i < call.Parameters.Length; i++)
                if (ExpectsFunction(call, i, scope) && FindParameterCount(call, i, scope) is int count)
                    call.Parameters[i] = ToFunction(call.Parameters[i], count, scope);

            // the number is directly a decimal, without being rounded to a float
            if (call is { FunctionName: "decimal", Parameters: [var literal] } && (IsNumberLiteral(literal) || IsLargeLiteral(literal) || IsFraction(literal) || literal is ASTSpecialNumber)
                && scope.FindFunctions("decimal").All(f => f.Intrinsic != null))
                return new ASTUnaryIntrinsic(Check(literal, scope, context, used: true, tail: false, [TypeId.Decimal]), 
                    UnaryIntrinsic.DecimalLiteral) { Type = TypeId.Decimal, Position = call.Position };

            // the conversion keeps the value, whereas "20 percent" looks like 20%
            if (call is { FunctionName: "percent", Parameters: [ASTConst { Value: { TypeId: TypeId.Int } number }] }
                && scope.FindFunctions("percent").All(f => f.Intrinsic != null))
                throw new CompileException($"Write '{number}%' for a percentage.", call.Position);

            // "90 sin" was probably written without thinking of radians
            if (UsesRadians(call.FunctionName) && call.Parameters is [ASTConst { Value: { TypeId: TypeId.Int } integer }]
                && scope.FindFunctions(call.FunctionName).All(f => f.Intrinsic != null))
                throw new CompileException($"An integer can be confused with degrees: write '{integer}°' for degrees or '{integer}.0' for radians.", call.Position);

            if (call.FunctionName == "list")
                FindListType(TypeId.Int); // for the conversion of a range
            var types = new TypeId[call.Parameters.Length];

            // checking a parameter can create types, and thus new functions
            ASTFunction[] FindCandidates() 
            {
                ASTFunction[] accepted = [.. scope.FindFunctions(call.FunctionName).Where(f => f.ParameterCount == types.Length
                    && Enumerable.Range(0, types.Length).All(i => types[i] == TypeId.None || f.Variables[i].TypeId == types[i]
                        || IsConvertible(types[i], f.Variables[i].TypeId)))];
                // a type having both an int and a float does not change how they are compared
                var precise = PreferPrecise(accepted, types);
                return precise.Length > 0 || !types.Contains(TypeId.None) ? precise : accepted;
            }

            var generic = scope.FindGenericFunctions(call.FunctionName).Where(f => f.ParameterCount == types.Length)
                .Select(f => new GenericCall(f)).ToList();
            foreach (var genericCall in generic)
                UnifyResult(genericCall, expected);

            ASTFunction[] FindDescribed()
                => [.. scope.FindFunctions(call.FunctionName)
                    // the types "json" and "request" of the library contain dictionaries that have not been asked by the program
                    .Where(f => !IsBuiltIn(f) || (types.Any(MentionsJson) || !f.Parameters.Any(p => MentionsJson(p.TypeId)))
                        && (types.Any(IsDictionary) || !f.Parameters.Any(p => IsDictionary(p.TypeId))))
                    .Where(f => !f.Parameters.Any(p => TypeName.FindFreeNames(NameOf(p.TypeId)).Length > 0))
                    .Concat(scope.FindGenericFunctions(call.FunctionName))];

            bool MentionsJson(TypeId type) => type != TypeId.None && TypeName.FindNames(NameOf(type)).Contains("json");
            bool IsDictionary(TypeId type) => type != TypeId.None && Types.GetTypeDef(type) is DictionaryTypeDef;

            // in "inf - x", the second value tells the type
            IEnumerable<int> order = [.. Enumerable.Range(0, types.Length)];
            var equality = call.FunctionName is "=" or "!=" && types.Length == 2;
            if (equality && call.Parameters[0] is ASTFunctionRef or ASTLambda && call.Parameters[1] is ASTReadVar)
                order = [1, 0]; // the variable can tell which overload or lambda type is wanted
            else if (ASTListOperation.ParameterCountOf(call.FunctionName) != types.Length && !call.Parameters.Any(HasFunction))
                order = [.. order.OrderBy(i => Flexibility(call.Parameters[i]))];
            foreach (var i in order)
            {
                if (i == 1 && call is { FunctionName: "first" or "last", Parameters: [_, ASTLambda { Parameters.Length: 1 } condition] } && FindList(types[0]) != null
                    && scope.FindFunctions(call.FunctionName).Concat(scope.FindGenericFunctions(call.FunctionName)).All(IsBuiltIn))
                    throw new CompileException($"The function after '{call.FunctionName}' compares two elements, like '<'. "
                        + $"To find the {call.FunctionName} one for which a condition is true, write for example: a where @x => ... \\ {call.FunctionName}", condition.Position);
                // the type of a lambda cannot be found if no function accepts the values that are before
                if (i > 0 && call.Parameters[i] is ASTLambda && types[0] != TypeId.None && generic.Count == 0 && FindCandidates().Length == 0)
                    throw new CompileException($"There is no function '{call.FunctionName}' for ("
                        + $"{string.Join(", ", types.TakeWhile(t => t != TypeId.None).Select(NameOf))}, ...)."
                        + DescribeSignatures(FindDescribed(), types), call.Position);

                // a list written in the call is not a flow, so the versions for flows do not hide the expected type
                if (call.Parameters[i] is ASTList)
                    generic.RemoveAll(c => IsBuiltIn(c.Function) && FindFlowItemType(c.Function.Variables[i].TypeId) != TypeId.None);

                // a dictionary written in the call is the one that is declared, rather than anything
                if ((call.Parameters[i] is ASTDictionary or ASTList { SubNodeCount: 0 } || FindDependingOnExpected(call.Parameters[i], scope) != null)
                    && FindCandidates().Any(f => Types.GetTypeDef(f.Variables[i].TypeId) is DictionaryTypeDef))
                    generic.RemoveAll(c => IsBuiltIn(c.Function) && Types.GetTypeDef(c.Function.Variables[i].TypeId) is OpaqueTypeDef);

                TypeId[] suitable = [.. FindCandidates().Select(f => f.Variables[i].TypeId)
                    .Concat(generic.Select(c => FindExpectedType(c, i, call, scope))).Distinct()];
                // Previously encountered function types must not constrain the
                // first operand. The other operand can then use its exact type.
                if (equality && types[1 - i] == TypeId.None)
                    suitable = [.. suitable.Where(t => t == TypeId.None || Types.GetTypeDef(t) is not FunctionTypeDef)];
                // [] does not tell its type, so it is the one of the function of the program
                if (suitable.Contains(TypeId.None) && call.Parameters[i] is ASTList { SubNodeCount: 0 }
                    && FindCandidates().Where(f => !IsBuiltIn(f)).Select(f => f.Variables[i].TypeId).Distinct().ToArray() is { Length: > 0 } own)
                    suitable = own;
                // the value can be of another type than the ones that are known
                suitable = suitable.Contains(TypeId.None) && call.Parameters[i] is not (ASTLambda or ASTFunctionRef) 
                    ? [] : [.. suitable.Where(t => t != TypeId.None)];
                // "a" is preferably a codepoint, if the other values are then suitable
                if (suitable.Contains(TypeId.String) && !FindCandidates().Any(f => f.Variables[i].TypeId == TypeId.Codepoint
                    && Enumerable.Range(0, types.Length).All(j => types[j] != TypeId.None || CanBe(call.Parameters[j], f.Variables[j].TypeId))))
                    suitable = [.. suitable.Where(t => t != TypeId.Codepoint)];
                // "inf float" and "inf int" do not need to tell what inf is before
                if (call.Parameters[i] is ASTSpecialNumber && suitable.Count(IsNumber) > 1)
                    suitable = [.. suitable.Where(t => t != TypeId.Decimal)];
                // 5 is preferably an int and 2.5 a float, if the other values are then suitable
                if (generic.Count == 0 && (IsNumberLiteral(call.Parameters[i]) || IsFraction(call.Parameters[i])) && suitable.Where(IsNumber).Any(IsPossibleWith))
                    suitable = [.. suitable.Where(t => !IsNumber(t) || IsPossibleWith(t))];
                bool IsPossibleWith(TypeId type)
                    => FindCandidates().Any(f => f.Variables[i].TypeId == type
                        && Enumerable.Range(0, types.Length).All(j => types[j] != TypeId.None || CanBe(call.Parameters[j], f.Variables[j].TypeId)));
                // The types already inspected (including library lambdas) say
                // nothing about the type of the next value to inspect.
                if (call.FunctionName is ASTDetails.Inspect or ASTDetails.Details && types.Length == 1)
                    suitable = [];
                // the functions of a type of list only exist once it has been used
                if (generic.Count == 0 && FindCandidates().Any(f => f.Intrinsic != null) && !suitable.Any(t => CanBe(call.Parameters[i], t)))
                    suitable = [];
                if (i == 0 && call.FunctionName is ASTFallback.Default or ASTFallback.Recover && ExpectOutcome(call.Parameters[0], scope, expected) is { } outcome)
                    suitable = outcome;
                if (suitable.Length > 0 || !TryCheckFunctionForGeneric(call, i, generic, scope, context))
                    CheckSubNode(call, i, scope, context, used: true, tail: false, suitable);
                types[i] = call.Parameters[i].Type;
                if (types[i] == TypeId.None)
                    throw new CompileException(
                        $"There is no value to give to '{call.FunctionName}'.", call.Position);
                generic.RemoveAll(c => !UnifyArgument(c, i, types[i]));

                if (i == 0 && ASTListOperation.ParameterCountOf(call.FunctionName) == types.Length && FindCandidates().Length == 0
                    && generic.Count == 0)
                {
                    if (FindItemType(types[0]) == TypeId.None)
                        throw new CompileException($"'{call.FunctionName}' applies to a list, a range or a dictionary "
                            + $"but the value is of type {NameOf(types[0])}."
                            + (FindFlowItemType(types[0]) == TypeId.None ? "" : " To use it, write '\\ list' first."), call.Position);
                    return CheckListOperation(call, types[0], scope, context);
                }
            }

            // when calculating with an int and another number, the int takes the type of the other one
            if (types is [TypeId.Decimal or TypeId.Float, TypeId.Int] or [TypeId.Int, TypeId.Decimal or TypeId.Float] 
                && Operations.IsOperator(call.FunctionName)
                && FindCandidates().Length == 0 && generic.Count == 0)
            {
                var index = Array.IndexOf(types, TypeId.Int);
                var other = types[1 - index];
                if (scope.FindFunctions(call.FunctionName).Any(f => IsBuiltIn(f) && f.SameParameterTypes([other, other])))
                    call.Parameters[index] = PromoteInt(call.Parameters[index], types[index] = other);
            }

            if (call.FunctionName == WebFunctions.Fill && types.Length == 2 && generic.Any(c => IsBuiltIn(c.Function)) && FindCandidates().Length == 0
                && scope.FindFunctions(WebFunctions.Fill).FirstOrDefault(IsBuiltIn) is { } fill)
                CheckFillHtml(call, types[1], fill.Variables[1].TypeId);

            var function = ChooseFunction(FindCandidates(), types, call)
                ?? ChooseGeneric(generic, types, call.FunctionName, call.Position, call);
            if (call.IsNegatedReference && function != null && IsNativeFallback(function))
                throw FallbackAsValue(function.Name, call.Position, (types, TypeId.Bool), negated: true);
            if (function == null)
            {
                var functions = FindDescribed();
                var message = $"There is no function '{call.FunctionName}' for ({string.Join(", ", types.Select(NameOf))}).";
                if (types.SelectMany(t => TypeName.FindFreeNames(NameOf(t))).FirstOrDefault() is string freeName)
                    message += $" As {freeName} can be anything, write for example 'any {freeName} like int' to use what an int can do.";
                else if (types.Length == 1 && HasField(types[0], call.FunctionName))
                    message += $" '{call.FunctionName}' is a field: write '{new ASTField(call.Parameters[0], call.FunctionName)}'.";
                else if (call.FunctionName == "default" && types.Length > 0 && FindOutcome(types[0]) is { CanFail: true, Optional: false, ValueType: not TypeId.Void })
                    message += " Use 'recover' to replace an error.";
                else if (call.FunctionName == "recover" && types.Length > 0 && FindOutcome(types[0]) is { ValueType: TypeId.Void })
                    message += " An action has no value to replace. Use 'require' or cases.";
                else if (call.FunctionName == "recover" && types.Length > 0 && FindOutcome(types[0]) is { CanFail: false })
                    message += " Use 'default' to replace a missing value.";
                else if (ASTListOperation.ParameterCountOf(call.FunctionName) > 0)
                    message += call.FunctionName switch
                    {
                        ASTListOperation.Sort => " Write for example: a sort '<'.",
                        ASTListOperation.Reduce => " Write for example: a reduce 0; '+'.",
                        _ => $" Write for example: a {call.FunctionName} @x => ..."
                    };
                else if (call.FunctionName == "percent" && types is [TypeId.Int])
                    message += " If it is the number before the sign, divide it by 100: '(n / 100) percent'.";
                else if (call.FunctionName is "print" or "string" && types is [var given] && Types.GetTypeDef(given) is FunctionTypeDef)
                    message = "A function has no text. To show its result, call it first. To show its type, use 'inspect'.";
                else if (UsesRadians(call.FunctionName) && types is [TypeId.Int])
                    message += $" To convert the int, write '{NameIn(call)} * 1°' if it is in degrees or '{NameIn(call)} float' if it is in radians.";
                else if (call.FunctionName is "float" or "decimal" && types is [TypeId.Angle])
                    message += $" Write '{NameIn(call)} / 1°' for degrees or '{NameIn(call)} radians'.";
                else if (call.FunctionName is "+" or "-" && types.Length == 2 && types.Contains(TypeId.Percent) && types.Any(IsNumber))
                    message += DescribePercentAddition(call);
                else if (types.Length == 2 && types.Contains(TypeId.Int) && types.Contains(TypeId.Float)
                    && functions.Any(f => f.SameParameterTypes([TypeId.Float, TypeId.Float])))
                    message += $" To convert the int, write 'float' after it"
                        + (call.Parameters.First(p => p.Type == TypeId.Int) is ASTReadVar read ? $": '{read.VarName} float'." : ".");
                else if (types is [TypeId.Decimal, TypeId.Float] or [TypeId.Float, TypeId.Decimal]
                    && functions.Any(f => f.SameParameterTypes([TypeId.Decimal, TypeId.Decimal])))
                    message += " A float is not exact: to mix them, convert one of them with 'decimal' or 'float'.";
                else if (types is [TypeId.Int] && functions.Any(f => f.SameParameterTypes([TypeId.Range])))
                    message += $" To apply it to a range, write for example '1..=6 \\ {call.FunctionName}'.";
                else
                    message += DescribeSignatures(functions, types) + DescribeIntToFloat(call, types, functions);
                throw new CompileException(message, call.Position);
            }
            if (function.ReturnType == TypeId.None)
                throw new CompileException($"The return type of '{function.Name}' must be declared (-> type), "
                    + "because it is called before the end of its definition.", call.Position);

            for (int i = 0; i < types.Length; i++)
                call.Parameters[i] = Convert(call.Parameters[i], function.Variables[i].TypeId);
            if (function.Intrinsic == null)
                context.Container.UsedFunctions.Add(function);
            ASTNode resolved;
            if (IsNativePrint(function) && UseOwnText(call.Parameters[0], scope, context) is var text && text != call.Parameters[0])
                resolved = new ASTUnaryIntrinsic(text, UnaryIntrinsic.PrintText);
            else if (function.Intrinsic != null)
            {
                if (IsNativeDetails(function))
                    PrepareDetails(types[0], context.Container);
                if (function.ReturnType == TypeId.Bytes && call.Parameters is [ASTConst { Value.TypeId: TypeId.String } written])
                    CheckBytes(written);
                resolved = function.Intrinsic(call.Parameters);
                if (resolved is ASTRecordToDictionary conversion)
                    PrepareDictionary(conversion, call.Position);
                if (resolved is ASTJson json)
                    PrepareJson(json, context.Container, call.Position);
                if (function.Name == Operations.Exponentiation && types is [TypeId.Int, TypeId.Int] 
                    && call.Parameters[1] is ASTConst { Value.Data.Int: < 0 })
                    return new ASTBinaryIntrinsic(call.Parameters[0], call.Parameters[1], BinaryIntrinsic.InversePower) 
                        { Type = TypeId.Float, Position = call.Position };
                // these ones give back the parameter
                if (function.Name is not (ASTFallback.Default or ASTFallback.Recover or ASTDetails.Inspect) && call.Parameters.All(IsPure))
                    foreach (var parameter in call.Parameters)
                        Borrow(parameter);
            }
            else if (tail && context.ProtectedDepth == 0 && function == context.Container)
                resolved = new ASTResolvedTailCall(function, call.Parameters);
            else
                resolved = new ASTResolvedCall(function, call.Parameters,
                    context.Container.Depth - function.Depth + 1);
            resolved.Type = function.ReturnType;
            resolved.Position = call.Position;
            return resolved;
        }

        /// <summary>
        /// Bytes written in the program must be right, even if they are not used
        /// </summary>
        private static void CheckBytes(ASTConst text)
        {
            try
            {
                BytesValue.Parse(text.Value);
            }
            catch (RunException e)
            {
                throw new CompileException(e.Message, text.Position);
            }
        }

        private static bool IsNativeDetails(ASTFunction function) 
            => function is { Intrinsic: not null, Name: ASTDetails.Details or ASTDetails.Inspect, ParameterCount: 1 };

        private static bool IsNativePrint(ASTFunction function) => function is { Intrinsic: not null, Name: "print", ParameterCount: 1 };

        /// <summary>
        /// Finds the function 'string' of the program for this type, or null if there is none.
        /// Inside of this function, the value is written as if it did not exist.
        /// </summary>
        private ASTFunction? FindOwnText(TypeId type, Scope scope, Context context, int position)
        {
            if (type is TypeId.None or TypeId.Void or TypeId.String)
                return null;
            const string Name = "string";
            TypeId[] types = [type];
            ASTFunction[] candidates = [.. scope.FindFunctions(Name).Where(f => f.ParameterCount == 1 && AreAccepted(types, ParameterTypes(f)))];
            var generic = scope.FindGenericFunctions(Name).Where(f => f.ParameterCount == 1).Select(f => new GenericCall(f)).ToList();
            generic.RemoveAll(c => !Unify(c.Function.Variables[0].TypeId, type, c.Choice));
            if (generic.Count == 0 && candidates.All(f => f.Intrinsic != null))
                return null;
            var function = ChooseFunction(candidates, types, new ASTCall(Name, []) { Position = position })
                ?? ChooseGeneric(generic, types, Name, position);
            if (function == null || function.Intrinsic != null)
                return null;
            for (var container = (ASTVarContainer?)context.Container; container != null; container = container.Parent)
                if (container == function)
                    return null;
            if (function.ReturnType == TypeId.None)
                throw new CompileException($"The return type of '{Name}' must be declared (-> string), "
                    + "because it is used before the end of its definition.", position);
            return function.ReturnType == TypeId.String ? function : null;
        }

        /// <summary>
        /// Applies the function 'string' of the program to a value that is going to be written. The value is already checked.
        /// </summary>
        /// <returns>The same node if there is no such function</returns>
        private ASTNode UseOwnText(ASTNode value, Scope scope, Context context)
        {
            if (FindOwnText(value.Type, scope, context, value.Position) is not ASTFunction function)
                return value;
            context.Container.UsedFunctions.Add(function);
            return new ASTResolvedCall(function, [Convert(value, function.Variables[0].TypeId)], context.Container.Depth - function.Depth + 1)
                { Type = TypeId.String, Position = value.Position };
        }

        /// <summary>
        /// "price + 20%" could be seen as an increase of the price, as on a calculator
        /// </summary>
        private static string NameIn(ASTCall call) => call.Parameters[0] is ASTReadVar read ? read.VarName : "a";

        private static string DescribePercentAddition(ASTCall call)
        {
            if (call.Parameters[1] is not ASTConst { Value: { TypeId: TypeId.Percent } percent })
                return " A percentage applies to a number with '*'.";
            var whole = PercentNumber.FromDecimal(Value.FromDecimal(100));
            return call.FunctionName == "+" ? $" To increase by {percent}, write '* {PercentNumber.Add(whole, percent)}'."
                : $" To decrease by {percent}, write '* {PercentNumber.Subtract(whole, percent)}'.";
        }

        /// <summary>
        /// Chooses between functions that accept these types, the innermost being first. 
        /// The ones of the program replace the built-in ones.
        /// </summary>
        private ASTFunction? ChooseFunction(ASTFunction[] candidates, TypeId[] types, ASTCall call)
        {
            // for precise types, a native function is not replaced by the one of a choice.
            if (types.All(IsPrecise) && candidates.FirstOrDefault(f => f.SameParameterTypes(types)) is ASTFunction precise)
                return precise;
            foreach (var builtIn in new[] { false, true })
            {
                var functions = candidates.Where(f => IsBuiltIn(f) == builtIn).ToArray();
                if (functions.Length == 0)
                    continue;
                return FindMostSpecific(functions, types) ?? throw new CompileException(
                    $"There are several functions '{call.FunctionName}' for ({string.Join(", ", types.Select(NameOf))}): "
                        + string.Join(" or ", functions.Select(Signature).Distinct())
                        + ". Store the value in a variable with a type to choose.", call.Position);
            }
            return null;
        }

        /// <summary>
        /// Comparing values of two different types is not a comparison of choices, so one of the types must be the one of the function
        /// </summary>
        /// <param name="types">None for the ones that are not known yet</param>
        private ASTFunction[] PreferPrecise(ASTFunction[] candidates, TypeId[] types)
            => types.Length < 2 || types.All(t => t == TypeId.None) ? candidates
                : [.. candidates.Where(f => !IsBuiltIn(f) || types.Where((t, i) => f.Variables[i].TypeId == t).Any())];

        /// <summary>
        /// Finds the function for exactly these types, otherwise the one which types are accepted by all the other ones
        /// </summary>
        private ASTFunction? FindMostSpecific(ASTFunction[] functions, TypeId[] types)
            => functions.FirstOrDefault(f => f.SameParameterTypes(types))
                ?? functions.FirstOrDefault(f => functions.All(other => AreAccepted(ParameterTypes(f), ParameterTypes(other))));

        private const string AppName = "app";
        internal const string AppProgramName = "name";

        /// <summary>
        /// What is known about the program that runs, given by the record "app". The values are string or string[].
        /// </summary>
        public (string Name, object Value)[] AppProperties { get; init; } = [];

        private ASTNativeValue MakeApp(int position)
        {
            var type = FindRecordType([.. AppProperties.Select(p => (p.Name, p.Value is string[] ? FindListType(TypeId.String) : TypeId.String))]);
            var names = ((RecordTypeDef)Types.GetTypeDef(type)).FieldNames;
            var record = new RecordValue(names, [.. names.Select(n => MakeProperty(AppProperties.First(p => p.Name == n).Value))]);
            return new ASTNativeValue(AppName, Value.FromObject(record, type)) { Type = type, Position = position };

            Value MakeProperty(object property)
                => property is string[] texts ? Value.FromObject(new ListValue([.. texts.Select(Value.FromString)]), FindListType(TypeId.String))
                    : Value.FromString((string)property);
        }

        private static Variable FindVariable(string name, ASTNode node, Scope scope)
        {
            if (scope.TryFindVariable(name, out var variable))
                return variable;
            if (name == AppName)
                throw new CompileException($"'{AppName}' describes the program that runs, so it cannot be modified.", node.Position);
            var hint = scope.FindFunctions(name).Any() ? $" To call the function, write '() {name}' or 'value {name}'."
                + $" To use it as a value, write it between quotes." : "";
            if (scope.FindHiding()?.Name == DefaultValue)
                hint = " A default value cannot depend on a variable or on another field.";
            else if (scope.IsHidden(name))
                hint = " A calculated field only depends on the other fields of the record.";
            throw new CompileException($"There is no variable '{name}' here.{hint}", node.Position);
        }

        private TypeId FindType(string name, ASTNode node)
        {
            var isTag = name.StartsWith('#');
            if (GlobalScope.TryFindType(name, out var found))
                // prefer value type
                return found.ValueTypeId != TypeId.None ? found.ValueTypeId : found.RefTypeId;
            else if (_definitions.TryGetValue(name, out var definition))
            {
                if (!_followed.Add(definition))
                    throw ContainsItselfWithoutTag(definition);
                if (definition.IsDistinct)
                {
                    var data = (RecordTypeDef)Types.GetTypeDef(FindType(definition.TypeNames[0], definition));
                    AddDistinctRecord(definition, data.FieldNames, data.FieldTypes);
                    return FindType(name, node);
                }
                var type = IsChoice(definition) ? FindChoiceType(FindPossibilities(definition.TypeNames, $"'{name}'", definition), name)
                    : FindType(definition.TypeNames[0], definition);
                GlobalScope.AddType(type, name);
                return type;
            }
            else if (isTag)
                return FindSingleTagType(FindTag(name, node));
            else if (_genericDefinitions.ContainsKey(name) || TypeName.SplitGeneric(name).Length > 1)
                return FindGenericType(TypeName.SplitGeneric(name), node);
            else if (name.EndsWith(OutcomeTypeDef.OptionalSuffix))
            {
                var valueType = FindType(name[..^1], node);
                if (valueType == TypeId.Void)
                    throw new CompileException($"The type '{name}' does not exist, as there is no value.", node.Position);
                return FindOutcomeType(valueType, canFail: false);
            }
            else if (name.StartsWith('{'))
            {
                var fields = TypeName.SplitFields(name).Select(f => (f.Name, Type: FindType(f.TypeName, node))).ToArray();
                return fields.Any(f => f.Type == TypeId.Void)
                    ? throw new CompileException($"The type '{name}' does not exist, as there is no value.", node.Position)
                    : FindRecordType(fields);
            }
            else if (name.StartsWith('('))
            {
                var (parameterNames, separator, returnTypeName) = TypeName.Split(name);
                if (separator == '|')
                    return FindChoiceType(FindPossibilities(parameterNames, name, node), null);
                var parameterTypes = parameterNames.Select(n => FindType(n, node)).ToArray();
                if (returnTypeName == null && parameterTypes.Length == 1)
                    return parameterTypes[0];
                if (returnTypeName == null)
                    return parameterTypes.Contains(TypeId.Void) 
                        ? throw new CompileException($"The type '{name}' does not exist, as there is no value.", node.Position)
                        : FindTupleType(parameterTypes);
                if (parameterTypes.Contains(TypeId.Void))
                    throw new CompileException("A parameter cannot be void, write (() => type) when there is none.", node.Position);
                return FindFunctionType(parameterTypes, FindType(returnTypeName, node));
            }
            else if (name.StartsWith('[') && TypeName.TrySplitDictionary(name, out var keyName, out var valueName))
                return FindDictionaryType(FindType(keyName, node), FindType(valueName, node), node);
            else if (name.StartsWith('['))
            {
                var elementType = FindType(TypeName.AddBrackets(name[1..^1]), node);
                if (elementType == TypeId.Void)
                    throw new CompileException($"The type '{name}' does not exist, as there is no value.", node.Position);
                return FindListType(elementType);
            }
            throw new CompileException($"Unknown type '{name}'.", node.Position);
        }

        /// <summary>
        /// Type "type?" or "type | err", created the first time
        /// </summary>
        private TypeId FindOutcomeType(TypeId valueType, bool canFail)
        {
            if (canFail && FindTagType(valueType) is TagTypeDef choice)
            {
                if (choice.FindTag("err") == Types.FindTag("err", TypeId.String))
                    return valueType;
                if (choice.Tags is [{ Name: "done", HasContent: false }] && choice.Others.Length == 0)
                    valueType = TypeId.Void;
            }
            if (valueType == TypeId.Void)
                FindListType(TypeId.String); // to write lines
            var outcome = new OutcomeTypeDef(Types, NameOf(valueType), valueType, canFail);
            if (GlobalScope.TryFindType(outcome.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(outcome);
            GlobalScope.AddType(id, outcome);
            NativeTypes.AddCommonFunctions(Types, GlobalScope, id);
            if (canFail && outcome.Optional)
            {
                var plainResult = FindOutcomeType(outcome.ValueType, canFail: true);
                NativeTypes.AddFallbacks(Types, GlobalScope, id, outcome, plainResult, valueType);
            }
            else
                NativeTypes.AddOutcomeFunctions(Types, GlobalScope, id, outcome);
            return id;
        }

        /// <summary>
        /// Type "[type -> type]", created the first time
        /// </summary>
        private TypeId FindDictionaryType(TypeId keyType, TypeId valueType, ASTNode node)
        {
            var dictionary = new DictionaryTypeDef(NameOf(keyType), NameOf(valueType), keyType, valueType);
            if (keyType == TypeId.Void || valueType == TypeId.Void)
                throw new CompileException($"The type '{dictionary.Name}' does not exist, as there is no value.", node.Position);
            if (GlobalScope.TryFindType(dictionary.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(dictionary);
            GlobalScope.AddType(id, dictionary);
            FindOutcomeType(valueType, canFail: false);
            NativeTypes.AddDictionaryFunctions(Types, GlobalScope, id, dictionary, FindListType(keyType), FindListType(valueType));
            return id;
        }

        /// <summary>
        /// Type "[type]", created the first time
        /// </summary>
        private TypeId FindListType(TypeId elementType)
        {
            if (elementType == TypeId.Codepoint)
                FindListType(TypeId.String); // ["a"] is a list of strings if nothing tells otherwise
            var list = new ListTypeDef(NameOf(elementType), elementType);
            if (GlobalScope.TryFindType(list.Name, out var found))
                return found.RefTypeId;
            var id = Types.AddRefType(list);
            GlobalScope.AddType(id, list);
            NativeTypes.AddListFunctions(Types, GlobalScope, id, elementType);
            return id;
        }

        /// <summary>
        /// Where the value of the node comes from
        /// </summary>
        private static int PositionOf(ASTNode node, ASTNode parent)
        {
            if (node is ASTBlock { Instructions.Length: > 0 } block)
                return PositionOf(block.Instructions[^1], block);
            return node.Position >= 0 ? node.Position : parent.Position;
        }

        private string NameOf(TypeId type)
            => type == TypeId.None ? "none" : Types.GetTypeDef(type).Name;

        private string Signature(ASTFunction function)
            => $"({string.Join(", ", function.Parameters.Select(p => NameOf(p.TypeId)))})";
    }
}

using Append.AST;
using Append.Types;

namespace Append
{
    /// <summary>
    /// Resolves variables and functions, and verifies types. It goes through the program once:
    /// - a variable is visible after its definition, until the end of its block
    /// - a function is visible in its whole block if its return type is declared,
    ///   otherwise only after its definition, once its return type has been inferred
    /// </summary>
    internal class TypeChecker(Scope GlobalScope, TypeManager Types)
    {
        /// <summary>
        /// Function (or main program) being checked
        /// </summary>
        private class Context(ASTVarContainer container)
        {
            public ASTVarContainer Container { get; } = container;
            public Stack<LoopContext> Loops { get; } = [];
            /// <summary>
            /// Type of the values returned so far, when it needs to be inferred
            /// </summary>
            public TypeId InferredType { get; set; } = TypeId.None;
        }

        private class LoopContext
        {
            public bool HasBreak { get; set; }
        }

        public void Check(ASTMain main)
        {
            main.Depth = 0;
            CheckInstructions(main, new Scope("main", GlobalScope), new Context(main), used: true, tail: false);
        }

        /// <summary>
        /// Checks a node and its subnodes
        /// </summary>
        /// <param name="used">Whether the value matters, or only the effects</param>
        /// <param name="tail">Whether it is the last action of a function</param>
        /// <returns>The node or its replacement</returns>
        private ASTNode Check(ASTNode node, Scope scope, Context context, bool used, bool tail)
        {
            node.Type = TypeId.Void;
            switch (node)
            {
                case ASTConst constant:
                    node.Type = constant.Value.TypeId;
                    break;

                case ASTInterpolation:
                    node.Type = TypeId.String;
                    for (int i = 0; i < node.SubNodeCount; i++)
                    {
                        var type = CheckSubNode(node, i, scope, context, used: true, tail: false);
                        if (type is TypeId.None or TypeId.Void)
                            throw new CompileException("There is no value to write in the string.",
                                PositionOf(node.GetSubNode(i), node));
                    }
                    break;

                case ASTReadVar read:
                    read.Variable = FindVariable(read.VarName, node, scope);
                    read.ParentHops = context.Container.Depth - read.Variable.Container.Depth;
                    node.Type = read.Variable.TypeId;
                    break;

                case ASTWriteVar write:
                    write.Variable = FindVariable(write.VarName, node, scope);
                    write.ParentHops = context.Container.Depth - write.Variable.Container.Depth;
                    CheckValue(node, 0, scope, context, write.Variable.TypeId, 
                        $"variable '{write.VarName}'");
                    break;

                case ASTDefineVar definition:
                    CheckDefinition(definition, scope, context);
                    break;

                case ASTFunction function:
                    CheckFunction(function, scope);
                    break;

                case ASTBlock:
                    CheckInstructions(node, new Scope("block", scope), context, used, tail);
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
                    CheckIfElse(node, scope, context, used, tail);
                    break;

                case ASTLoop:
                    CheckValue(node, 0, scope, context, TypeId.Bool, "condition");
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
                    if (context.Loops.Count == 0)
                        throw new CompileException($"'{node}' is outside of a loop.", node.Position);
                    if (node is ASTBreak)
                        context.Loops.Peek().HasBreak = true;
                    node.Type = TypeId.None;
                    break;

                case ASTReturn:
                    CheckReturn(node, scope, context);
                    break;

                case ASTCall call:
                    return ResolveCall(call, scope, context, tail);

                default:
                    throw new NotSupportedException(node.GetType().Name);
            }
            return node;
        }

        private TypeId CheckSubNode(ASTNode parent, int index, Scope scope, Context context, bool used, bool tail)
        {
            var node = Check(parent.GetSubNode(index), scope, context, used, tail);
            parent.SetSubNode(index, node);
            return node.Type;
        }

        /// <summary>
        /// Checks a subnode that must have the expected type
        /// </summary>
        private void CheckValue(ASTNode parent, int index, Scope scope, Context context,
            TypeId expected, string target)
        {
            var type = CheckSubNode(parent, index, scope, context, used: true, tail: false);
            if (type != expected)
                throw new CompileException(
                    $"The {target} is of type {NameOf(expected)} but the value is of type {NameOf(type)}.",
                    PositionOf(parent.GetSubNode(index), parent));
        }

        private void CheckInstructions(ASTNode block, Scope scope, Context context, bool used, bool tail)
        {
            for (int i = 0; i < block.SubNodeCount; i++)
                if (block.GetSubNode(i) is ASTFunction function)
                    DeclareFunction(function, scope, context);

            block.Type = TypeId.Void;
            var ends = false;
            for (int i = 0; i < block.SubNodeCount; i++)
            {
                var last = i == block.SubNodeCount - 1;
                block.Type = CheckSubNode(block, i, scope, context, used && last, tail && last);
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

            definition.Variable = context.Container.AddLocalVariable(definition.Name, definition.TypeName, type);
            if (!scope.TryAddVariable(definition.Variable))
                throw new CompileException(
                    $"The variable '{definition.Name}' is already defined in this block.", definition.Position);
        }

        private void DeclareFunction(ASTFunction function, Scope scope, Context context)
        {
            function.Depth = context.Container.Depth + 1;
            foreach (var parameter in function.Parameters)
            {
                parameter.TypeId = FindType(parameter.TypeName, function);
                if (parameter.TypeId == TypeId.Void)
                    throw new CompileException(
                        $"The parameter '{parameter.Name}' cannot be void.", function.Position);
            }
            if (function.ReturnTypeName != "")
                function.ReturnType = FindType(function.ReturnTypeName, function);
            try
            {
                scope.AddFunction(function);
            }
            catch (DuplicateSignatureException)
            {
                throw new CompileException(
                    $"The function '{function.Name}' is already defined for {Signature(function)}.", function.Position);
            }
        }

        private void CheckFunction(ASTFunction function, Scope parentScope)
        {
            var scope = new Scope("func " + function.Name, parentScope);
            foreach (var parameter in function.Parameters)
                if (!scope.TryAddVariable(parameter))
                    throw new CompileException(
                        $"There are several parameters named '{parameter.Name}'.", function.Position);

            var context = new Context(function);
            var type = CheckSubNode(function, 0, scope, context,
                used: function.ReturnType != TypeId.Void, tail: true);
            // when the end of the body is not reached, there are only explicit returns
            if (type != TypeId.None && function.ReturnType != TypeId.Void)
                AddReturnedType(function, context, type, PositionOf(function.Body!, function));
            if (function.ReturnType == TypeId.None)
                function.ReturnType = context.InferredType == TypeId.None ? TypeId.Void : context.InferredType;
        }

        private void CheckReturn(ASTNode node, Scope scope, Context context)
        {
            if (context.Container is not ASTFunction function)
                throw new CompileException("'return' is outside of a function.", node.Position);
            var type = CheckSubNode(node, 0, scope, context, used: true, tail: true);
            if (type == TypeId.None)
                throw new CompileException("There is no value to return.", node.Position);
            AddReturnedType(function, context, type, node.Position);
            node.Type = TypeId.None;
        }

        private void AddReturnedType(ASTFunction function, Context context, TypeId type, int position)
        {
            var expected = function.ReturnType != TypeId.None ? function.ReturnType : context.InferredType;
            if (expected == TypeId.None)
                context.InferredType = type;
            else if (type != expected)
                throw new CompileException(
                    $"The function '{function.Name}' returns {NameOf(expected)} but the value is of type {NameOf(type)}.",
                    position);
        }

        private void CheckIfElse(ASTNode node, Scope scope, Context context, bool used, bool tail)
        {
            CheckValue(node, 0, scope, context, TypeId.Bool, "condition");
            var yesType = CheckSubNode(node, 1, scope, context, used, tail);
            var noType = CheckSubNode(node, 2, scope, context, used, tail);
            if (yesType == TypeId.None)
                node.Type = noType;
            else if (noType == TypeId.None || noType == yesType)
                node.Type = yesType;
            else if (used)
                throw new CompileException(
                    $"The value is of type {NameOf(yesType)} or {NameOf(noType)} depending on the condition.",
                    node.Position);
        }

        private ASTNode ResolveCall(ASTCall call, Scope scope, Context context, bool tail)
        {
            var types = new TypeId[call.Parameters.Length];
            for (int i = 0; i < types.Length; i++)
            {
                types[i] = CheckSubNode(call, i, scope, context, used: true, tail: false);
                if (types[i] == TypeId.None)
                    throw new CompileException(
                        $"There is no value to give to '{call.FunctionName}'.", call.Position);
            }

            var functions = scope.FindFunctions(call.FunctionName).ToArray();
            var function = functions.FirstOrDefault(f => f.SameParameterTypes(types));
            if (function == null)
            {
                var message = $"There is no function '{call.FunctionName}' for ({string.Join(", ", types.Select(NameOf))}).";
                if (functions.Length > 0)
                    message += $" It exists for {string.Join(" or ", functions.Select(Signature))}.";
                throw new CompileException(message, call.Position);
            }
            if (function.ReturnType == TypeId.None)
                throw new CompileException($"The return type of '{function.Name}' must be declared (-> type), "
                    + "because it is called before the end of its definition.", call.Position);

            ASTNode resolved;
            if (function.Intrinsic != null)
                resolved = function.Intrinsic(call.Parameters);
            else if (tail && function == context.Container)
                resolved = new ASTResolvedTailCall(function, call.Parameters);
            else
                resolved = new ASTResolvedCall(function, call.Parameters,
                    context.Container.Depth - function.Depth + 1);
            resolved.Type = function.ReturnType;
            resolved.Position = call.Position;
            return resolved;
        }

        private static Variable FindVariable(string name, ASTNode node, Scope scope)
        {
            if (scope.TryFindVariable(name, out var variable))
                return variable;
            var hint = scope.FindFunctions(name).Any() ? $" To call the function, write '() {name}' or 'value {name}'." : "";
            throw new CompileException($"There is no variable '{name}' here.{hint}", node.Position);
        }

        private TypeId FindType(string name, ASTNode node)
        {
            if (!GlobalScope.TryFindType(name, out var found))
                throw new CompileException($"Unknown type '{name}'.", node.Position);
            // prefer value type
            return found.ValueTypeId != TypeId.None ? found.ValueTypeId : found.RefTypeId;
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

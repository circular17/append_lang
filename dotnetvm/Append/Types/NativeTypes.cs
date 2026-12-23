
using Append.AST;

namespace Append.Types
{
    internal class NativeTypes
    {
        public static void AddNativeTypes(TypeManager typeManager, Scope scope)
        {
            var voidType = new VoidTypeDef();
            var boolType = new BoolTypeDef();
            var intType = new IntTypeDef();
            var floatType = new FloatTypeDef();
            var stringType = new StringTypeDef();

            RegisterType(typeManager, scope, TypeId.Void, voidType);
            RegisterType(typeManager, scope, TypeId.Bool, boolType);
            RegisterType(typeManager, scope, TypeId.Int, intType);
            RegisterType(typeManager, scope, TypeId.Float, floatType);

            RegisterType(typeManager, scope, TypeId.BoxedBool, boolType);
            RegisterType(typeManager, scope, TypeId.BoxedInt, intType);
            RegisterType(typeManager, scope, TypeId.BoxedFloat, floatType);
            RegisterType(typeManager, scope, TypeId.String, stringType);

            foreach (var operation in BinaryIntrinsic.BinaryIntrinsics)
                AddIntrinsic(typeManager, scope, operation.Name, [operation.LeftType, operation.RightType],
                    operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));

            foreach (var operation in UnaryIntrinsic.UnaryIntrinsics)
                AddIntrinsic(typeManager, scope, operation.Name, [operation.OperandType],
                    operation.ResultType, p => new ASTUnaryIntrinsic(p[0], operation));
        }

        /// <summary>
        /// Adds the functions that are available for all types with tags
        /// </summary>
        public static void AddTagTypeFunctions(TypeManager typeManager, Scope scope, TypeId type)
        {
            foreach (var operation in new BinaryIntrinsic[] {
                new("=", type, type, (l, r) => Value.FromBool(TagValue.AreEqual(l, r)), TypeId.Bool),
                new("!=", type, type, (l, r) => Value.FromBool(!TagValue.AreEqual(l, r)), TypeId.Bool) })
                AddIntrinsic(typeManager, scope, operation.Name, [type, type],
                    operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));

            foreach (var operation in new UnaryIntrinsic[] {
                new("string", type, UnaryIntrinsic.ToText, TypeId.String),
                new("print", type, UnaryIntrinsic.Print, TypeId.Void) })
                AddIntrinsic(typeManager, scope, operation.Name, [type],
                    operation.ResultType, p => new ASTUnaryIntrinsic(p[0], operation));
        }

        /// <summary>
        /// Adds the function giving another value when there is none
        /// </summary>
        public static void AddOutcomeFunctions(TypeManager typeManager, Scope scope, TypeId type, OutcomeTypeDef definition)
        {
            if (definition.ValueType == TypeId.Void)
                return;
            var operation = new BinaryIntrinsic(definition.CanFail ? "recover" : "fill", type, definition.ValueType,
                (outcome, other) => OutcomeTypeDef.GetValue((TagValue)outcome.Object!) ?? other, definition.ValueType);
            AddIntrinsic(typeManager, scope, operation.Name, [type, definition.ValueType],
                operation.ResultType, p => new ASTBinaryIntrinsic(p[0], p[1], operation));
        }

        private static void AddIntrinsic(TypeManager typeManager, Scope scope, string name,
            TypeId[] parameterTypes, TypeId resultType, Func<ASTNode[], ASTNode> intrinsic)
        {
            var function = new ASTFunction(name, 
                [.. parameterTypes.Select((type, i) => ($"p{i}", typeManager.GetTypeDef(type).Name))],
                returnTypeName: typeManager.GetTypeDef(resultType).Name)
            {
                Intrinsic = intrinsic,
                ReturnType = resultType
            };
            for (int i = 0; i < parameterTypes.Length; i++)
                function.Variables[i].TypeId = parameterTypes[i];
            scope.AddFunction(function);
        }

        private static void RegisterType(TypeManager typeManager, Scope scope, TypeId typeId, TypeDef typeDef)
        {
            if (TypeManager.IsRefType(typeId))
                typeManager.AddRefType(typeId, typeDef);
            else
                typeManager.AddValueType(typeId, typeDef);

            scope.AddType(typeId, typeDef);
        }
    }
}

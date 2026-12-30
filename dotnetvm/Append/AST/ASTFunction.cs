using Append.Types;

namespace Append.AST
{
    public class ASTFunction : ASTVarContainer
    {
        public string Name { get; }
        public ASTNode? Body { get; set; }

        /// <summary>
        /// Declared return type, or an empty string if it is to be inferred
        /// </summary>
        public string ReturnTypeName { get; }

        /// <summary>
        /// Return type, None as long as it is not known
        /// </summary>
        public TypeId ReturnType { get; internal set; }

        /// <summary>
        /// Native operation, if the function is provided by the VM
        /// </summary>
        internal Func<ASTNode[], ASTNode>? Intrinsic { get; set; }
        internal NativeImplementation? Optimization { get; set; }
        internal bool IsNativeDeclaration { get; set; }
        public bool IsIntrinsic => Intrinsic != null;

        // Separate references to the same primitive use different call wrappers.
        // For print, a user-defined string conversion is part of the selected operation.
        internal (ASTFunction Primitive, ASTFunction? Formatter)? WrappedIntrinsic { get; set; }

        /// <summary>
        /// Body preceded by the definition of the captures, if there are patterns in the parameters
        /// </summary>
        internal ASTNode? Entry { get; set; }

        /// <summary>
        /// Whether it calculates a field of a type. The name is then the one of the field, and the parameter is the record.
        /// </summary>
        internal bool IsCalculation { get; init; }

        /// <summary>
        /// Whether it gives the default value of a field of a type, without parameter
        /// </summary>
        internal bool IsDefault { get; init; }

        /// <summary>
        /// Free types if the function is generic, otherwise null
        /// </summary>
        internal GenericHeader? Generic { get; set; }

        public ASTFunction(string name, 
            (string Name, string TypeName)[]? parameters = null,
            ASTNode? body = null, string returnTypeName = "")
            : this(name, [.. (parameters ?? []).Select(p => new Parameter(p.Name, p.TypeName))], body, returnTypeName) { }

        internal ASTFunction(string name, Parameter[] parameters, ASTNode? body = null, string returnTypeName = "")
        {
            Name = name;
            Body = body;
            ReturnTypeName = returnTypeName;
            foreach (var param in parameters)
                AddParameter(param);
        }

        internal IEnumerable<Variable> Parameters => Variables.Take(ParameterCount);

        internal override int SubNodeCount => Body == null ? 0 : 1;
        internal override ASTNode GetSubNode(int index)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            return Body!;
        }
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index < 0 || index >= SubNodeCount)
                throw new IndexOutOfRangeException(nameof(index));
            Body = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (Optimization != null)
            {
                context.Value = Optimization(context.Arguments(ParameterCount));
                return (ASTSignal.Done, null);
            }
            if (Body == null)
                throw new Exceptions.AbstractFunctionException();
            return (ASTSignal.Jump, Entry ?? Body);
        }

        internal bool SameParameterTypes(IEnumerable<TypeId> parameterTypeIds)
            => Parameters.Select(p => p.TypeId).SequenceEqual(parameterTypeIds);

        internal override string ToString(int surroundingPriority)
        {
            var function = ToStringWithoutFreeTypes();
            if (Generic == null)
                return function;
            var free = "any " + string.Join<FreeType>(", ", Generic.FreeTypes);
            return free + (free.Length + 1 + function.Split(Environment.NewLine)[0].Length > 79 ? Environment.NewLine : " ") + function;
        }

        /// <summary>
        /// Calculation as it is written in the type: "name -> type => body"
        /// </summary>
        internal string ToCalculation()
            => $"{Parsing.Tokenizer.ToName(Name)} -> {Types.TypeName.RemoveChoiceBrackets(ReturnTypeName)} => " 
                + ((Body as ASTImplicitOk)?.Returned ?? Body!).ToString(Parsing.Operations.Priorty(Parsing.Operations.Case));

        private string ToStringWithoutFreeTypes()
        {
            var parameters = Parameters.ToArray();
            string header;
            if (parameters.Length == 0)
                header = $"func () '{Parsing.Operations.FunctionToString(Name)}'";
            else if (parameters.Length == 1)
                header = $"func {parameters[0]} '{Parsing.Operations.FunctionToString(Name)}'";
            else
                header = $"func {parameters[0]} '{Parsing.Operations.FunctionToString(Name)}' {string.Join("; ", parameters.Skip(1))}";
            if (ReturnTypeName != "")
                header += $" -> {Types.TypeName.RemoveChoiceBrackets(ReturnTypeName)}";

            if (IsNativeDeclaration)
                return header + " native";
            var body = Body?.ToString() ?? VoidTypeDef.VoidLitteral;
            var written = Body is ASTImplicitOk ok ? ok.Returned : Body;
            if (written is ASTBlock)
                return $"{header} {body}";
            else if (written is ASTMatch { IsFunctionBody: true })
                return header + Environment.NewLine + Parsing.Formatting.Indent(body);
            else if (header.Length + 4 + body.Length > 79)
                return header + Environment.NewLine + Parsing.Formatting.Indent("=> " + body);
            else
                return $"{header} => {body}";
        }
    }
}

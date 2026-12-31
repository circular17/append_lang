namespace Append.Parsing
{
    internal class Operations
    {
        public const string Indexing = "[ ]";   
        public const string Mutation = "mut";
        public const string Exponentiation = "^";
        public const string Composition = ">>";
        public const string BitNegationStrong = "!";
        public const string FunctionCall = "( )";
        public const string Multiplication = "* / div mod";
        public const string Addition = "+ -";
        public const string Range = Types.RangeValue.Included + " " + Types.RangeValue.Excluded;
        public const string Concat = "++";
        public const string Coalescing = "??";
        public const string Comparison = "< <= = != >= >";
        internal static readonly string[] ComparisonOperators = Comparison.Split(' ');
        public const string BitAnd = "&";
        public const string Xor = "xor";
        public const string Or = "or";
        public const string BitXorOr = Xor + " " + Or;
        public const string BitNegationWeak = "not";
        public const string Division = "/";
        public const string IntDivision = "div";
        public const string Modulo = "mod";
        public const string Percent = "%";
        public const string Degree = "°";
        public const string Ternary = "? else";
        public const string Case = "|";
        public const string Piping = "\\";
        public const string Assignment = ":= += -= *= /= ^= &= ++= \\=";

        public static bool IsOperatorChar(char c)
        {
            return c < '0' || c > '9' && c < 'A'
                || c > 'Z' && c < 'a'
                || c > 'z' && c <= '~' || c == Degree[0];
        }

        public static bool IsOperator(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;

            name = ModuleName.Split(name).Name;
            if (IsOperatorChar(name[0]))
                return true;

            return name == "xor" || name == "or" || name == BitNegationWeak
                || name == Mutation || name == "else" || name == IntDivision || name == Modulo;
        }

        public static string[] AllOperations =
        [
            Indexing,
            Mutation,
            Exponentiation,
            Composition,
            BitNegationStrong,
            FunctionCall,
            Multiplication,
            Addition,
            Range,
            Concat,
            Coalescing,
            Comparison,
            BitAnd,
            BitXorOr,
            BitNegationWeak,
            Piping,
            Ternary,
            Case,
            Assignment,
        ];

        private static readonly int _functionCallPriority = 
            AllOperations.Length - Array.IndexOf(AllOperations, FunctionCall);

        public static int Priorty(string operation)
        {
            operation = ModuleName.Split(operation).Name;
            if (IsOperator(operation))
            {
                var operationSpace = operation + " ";
                var spaceOperation = " " + operation;
                var spaceOperationSpace = " " + operationSpace;
                for (int i = 0; i < AllOperations.Length; i++)
                {
                    if (AllOperations[i] == operation || AllOperations[i].StartsWith(operationSpace)
                        || AllOperations[i].EndsWith(spaceOperation) || AllOperations[i].Contains(spaceOperationSpace))
                        return AllOperations.Length - i;
                }
                return 0;
            }
            else
                return _functionCallPriority;
        }

        /// <summary>
        /// Formats a call: "() f", "a f", "a f b; c", "a + b", "-a" or "a !f"
        /// </summary>
        internal static string CallToString(string name, AST.ASTNode[] parameters, int surroundingPriority)
        {
            if (parameters.Length == 1 && name == BitNegationWeak)
            {
                var notPriority = Priorty(name);
                return Brackets($"{name} {parameters[0].ToString(notPriority)}", notPriority, surroundingPriority);
            }

            if (name == BitNegationStrong && parameters.Length == 1
                && parameters[0].CalledFunctionName is string negated && !IsOperator(negated))
            {
                var negatedParameters = Enumerable.Range(0, parameters[0].SubNodeCount)
                    .Select(parameters[0].GetSubNode).ToArray();
                return NamedCallToString(name + FunctionToString(negated), negatedParameters, _functionCallPriority, surroundingPriority);
            }

            if (parameters.Length == 1 && IsOperator(name))
            {
                var unaryPriority = Priorty(BitNegationStrong);
                return Brackets(name + parameters[0].ToString(unaryPriority), unaryPriority, surroundingPriority);
            }

            return NamedCallToString(name, parameters, Priorty(name), surroundingPriority);
        }

        /// <summary>
        /// Name of a function, between backticks if it is a keyword but not an operator
        /// </summary>
        internal static string FunctionToString(string name) => IsOperator(name) || name == AST.ASTRequire.Name ? name : Tokenizer.ToName(name);

        private static string NamedCallToString(string name, AST.ASTNode[] parameters, int myPriority, int surroundingPriority)
        {
            string span;
            name = FunctionToString(name);
            if (parameters.Length == 0)
                span = $"() {name}";
            else if (parameters.Length == 1)
                span = $"{parameters[0].ToString(myPriority)} {name}";
            else if (name is Types.RangeValue.Included or Types.RangeValue.Excluded)
                span = parameters[0].ToString(myPriority) + name + parameters[1].ToString(myPriority);
            else if (name == Exponentiation && parameters[0].ToString(myPriority) is var number && number.StartsWith('-'))
                span = $"({number}) {name} {ArgumentToString(parameters[1], myPriority)}";
            else
                span = $"{parameters[0].ToString(myPriority)} {name} "
                    + string.Join("; ", parameters.Skip(1).Select(p => ArgumentToString(p, myPriority)));
            return Brackets(span, myPriority, surroundingPriority);
        }

        /// <summary>
        /// Formats a value with a tag: "#tag" or "#tag a"
        /// </summary>
        internal static string TagToString(string tagName, AST.ASTNode? content, int surroundingPriority)
        {
            var text = content == null ? "" : ArgumentToString(content, _functionCallPriority);
            // even without content, "#tag f" would be taken as a tag containing something
            return Brackets($"#{tagName} {text}".TrimEnd(), _functionCallPriority, surroundingPriority);
        }

        private static string ArgumentToString(AST.ASTNode argument, int priority)
        {
            if (argument is AST.ASTTag { SubNodeCount: 0 })
                return argument.ToString();
            var text = argument.ToString(priority);
            // "a f -1" would be a subtraction
            return text.StartsWith('-') ? $"({text})" : text;
        }

        internal static string Brackets(string span, string operation, int surroundingPriority)
        {
            return Brackets(span, Priorty(operation), surroundingPriority);
        }
        internal static string Brackets(string span, int priority, int surroundingPriority)
        {
            if (priority > surroundingPriority)
                return span;
            else
                return $"({span})";
        }
    }
}

using Append.AST;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Append.Parsing
{
    public class Parser(string text)
    {
        public string Text { get; } = text;
        /// <summary>
        /// Tokens of the program, comments excluded
        /// </summary>
        public List<Token> Tokens { get; private set; } = [];
        private int _index;

        public ASTMain Parse()
        {
            _index = 0;
            Tokens = [.. Tokenizer.Tokenize(Text).Where(t => t.Kind != TokenKind.Comment)];
            try
            {
                return ParseProgram();
            }
            catch (ParsingException e) when (e.Position < 0)
            {
                e.Position = CurrentPosition;
                throw;
            }
        }

        private int CurrentPosition => Finished ? Text.Length : Tokens[_index].Start;

        private static T At<T>(int position, T node) where T : ASTNode
        {
            node.Position = position;
            return node;
        }

        private ASTMain ParseProgram()
        {
            List<ASTNode> instructions = [];
            SkipEOL();
            while (!Finished)
            {
                if (!TryInstructionOrDefinition(out var instruction))
                    throw UnexpectedToken();
                instructions.Add(instruction);
                if (!Finished && !IsToken(TokenKind.EndOfLine))
                    throw UnexpectedToken();
                SkipEOL();
            }
            return new ASTMain([.. instructions]);
        }

        private Exception UnexpectedToken()
        {
            if (Finished)
                return new UnexpectedEndOfFileException();
            else
                return new UnexpectedTokenException(Tokens[_index]);
        }

        bool Finished => _index == Tokens.Count;

        private bool IsToken(TokenKind kind)
            => _index < Tokens.Count && Tokens[_index].Kind == kind;

        private void SkipEOL()
        {
            while (_index < Tokens.Count && Tokens[_index].Kind == TokenKind.EndOfLine)
                _index++;
        }

        private bool TryInstructionOrDefinition([NotNullWhen(true)] out ASTNode? instruction)
        {
            if (TryFunction(out ASTFunction? function))
            {
                instruction = function;
                return true;
            }
            else if (TryVarDef(out ASTDefineVar? def))
            {
                instruction = def;
                return true;
            }
            else
                return TryInstruction(out instruction);
        }

        private bool TryInstruction([NotNullWhen(true)] out ASTNode? instruction)
        {
            var position = CurrentPosition;
            if (TryKeyword("return"))
            {
                if (!TryExpression(out var result))
                    result = At(position, new ASTConst(Value.Void));
                instruction = At(position, new ASTReturn(result));
                return true;
            }
            else if (TryKeyword("break"))
            {
                instruction = At(position, new ASTBreak());
                return true;
            }
            else if (TryKeyword("next"))
            {
                instruction = At(position, new ASTNext());
                return true;
            }
            else if (TryKeyword("loop"))
            {
                instruction = At(position, new ASTLoop(new ASTConst(Value.FromBool(true)), ParseLoopBody()));
                return true;
            }
            else if (TryExpression(out ASTNode? expr))
            {
                if (TryKeyword("loop"))
                    instruction = At(position, new ASTLoop(expr, ParseLoopBody()));
                else
                    instruction = expr;
                return true;
            }

            instruction = null;
            return false;
        }

        private ASTNode ParseLoopBody()
        {
            SkipEOL();
            if (!TryBlockOrInstruction(out var body))
                throw new InstructionExpectedException();
            return body;
        }

        private bool TryBlockOrInstruction([NotNullWhen(true)] out ASTNode? instruction)
        {
            if (TryBlock(out var block))
            {
                instruction = block;
                return true;
            }
            else
                return TryInstruction(out instruction);
        }

        private bool TryVarDef([NotNullWhen(true)] out ASTDefineVar? def)
        {
            var position = CurrentPosition;
            if (!TryKeyword("var"))
            {
                def = null;
                return false;
            }

            if (!TryIdentifier(out var varName))
                throw new ExpectedTokenException(TokenKind.Identifier);
            string? typeName = "";
            if (TryToken(TokenKind.Colon) && !TryIdentifier(out typeName))
                throw new MissingTypeException();
            def = At(position, new ASTDefineVar(varName, typeName));
            if (TryToken(TokenKind.Operator, "="))
            {
                SkipEOL();
                if (!TryExpression(out ASTNode? expr))
                    throw new ExpressionExpectedException();
                def.InitialValue = expr;
            }
            else if (typeName == "")
                throw new MissingTypeException();
            return true;
        }

        private bool TryFunction([NotNullWhen(true)] out ASTFunction? function)
        {
            var position = CurrentPosition;
            if (!TryKeyword("func"))
            {
                function = null;
                return false;
            }

            List<(string Name, string TypeName)> parameters = [];
            var withoutParameters = TryToken(TokenKind.Void);
            if (!withoutParameters && TryVariableAndType(out var firstParam))
                parameters.Add(firstParam);

            if (!TryToken(TokenKind.SingleQuote))
                throw new FunctionNameExpected();
            if (!TryIdentifier(out var funcName) &&
                !TryOperator(out funcName, _definableOperators))
                throw new FunctionNameExpected();
            ExpectToken(TokenKind.SingleQuote);

            if (parameters.Count > 0 && TryVariableAndType(out var nextParam))
            {
                parameters.Add(nextParam);
                while (TryToken(TokenKind.Semicolon))
                {
                    if (!TryVariableAndType(out nextParam))
                        throw new ExpectedTokenException(TokenKind.Identifier);
                    parameters.Add(nextParam);
                }
            }

            string? returnTypeName = "";
            if (TryToken(TokenKind.SingleArrow) && !TryIdentifier(out returnTypeName))
                throw new MissingTypeException();

            function = At(position, new ASTFunction(funcName, [.. parameters], returnTypeName: returnTypeName));
            SkipEOL();
            if (TryToken(TokenKind.DoubleArrow))
            {
                SkipEOL();
                if (!TryInstruction(out var body))
                    throw new InstructionExpectedException();
                function.Body = body;
            }
            else
            {
                if (!TryBlock(out var body))
                    throw new FunctionBodyExpected();
                function.Body = body;
            }
            return true;
        }

        private bool TryBlock([NotNullWhen(true)] out ASTBlock? block)
        {
            var position = CurrentPosition;
            if (!TryToken(TokenKind.OpenBrace))
            {
                block = null;
                return false;
            }
            SkipEOL();
            List<ASTNode> instructions = [];
            while (!TryToken(TokenKind.CloseBrace))
            {
                if (!TryInstructionOrDefinition(out var instruction))
                    throw UnexpectedToken();
                instructions.Add(instruction);
                if (!IsToken(TokenKind.EndOfLine) && !IsToken(TokenKind.CloseBrace))
                    throw UnexpectedToken();
                SkipEOL();
            }
            block = At(position, new ASTBlock([.. instructions]));
            return true;
        }

        private bool TryKeyword(string keyword)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == TokenKind.Keyword
                && Tokens[_index].ToString() == keyword)
            {
                _index++;
                return true;
            }
            else
                return false;
        }

        private bool TryVariableAndType(out (string Name, string TypeName) variable)
        {
            if (!TryIdentifier(out var varName))
            {
                variable = ("", "");
                return false;
            }
            if (!TryToken(TokenKind.Colon) || !TryIdentifier(out var varType))
                throw new MissingTypeException();
            variable = (varName, varType);
            return true;
        }

        private bool TryIdentifier([NotNullWhen(true)] out string? identifier)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == TokenKind.Identifier)
            {
                identifier = Tokens[_index].ToString();
                _index++;
                return true;
            }
            else
            {
                identifier = null;
                return false;
            }
        }

        private bool TryOperator([NotNullWhen(true)] out string? opName,
            string[]? possibilities = null)
        {
            if (_index < Tokens.Count &&
                Tokens[_index].Kind == TokenKind.Operator)
            {
                opName = Tokens[_index].ToString();
                if (possibilities == null ||
                    possibilities.Contains(opName))
                {
                    _index++;
                    return true;
                }
            }
            opName = null;
            return false;
        }

        private bool TryToken(TokenKind kind)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == kind)
            {
                _index++;
                return true;
            }
            else
                return false;
        }

        private bool TryToken(TokenKind kind, string tokenName)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == kind
                && Tokens[_index].ToString() == tokenName)
            {
                _index++;
                return true;
            }
            else
                return false;
        }

        private bool TryToken(TokenKind kind, out string tokenName)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == kind)
            {
                tokenName = Tokens[_index].ToString();
                _index++;
                return true;
            }
            else
            {
                tokenName = "";
                return false;
            }
        }

        private void ExpectToken(TokenKind kind)
        {
            if (_index < Tokens.Count && Tokens[_index].Kind == kind)
            {
                _index++;
                return;
            }
            else
                throw new ExpectedTokenException(kind);
        }

        private bool TryExpression([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryAssignment(out expr);
        }

        private bool TryAssignment([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryTernary(out expr))
                return false;
            if (!IsToken(TokenKind.Assignment))
                return true;

            if (expr is not ASTReadVar read)
                throw new LeftSideCannotBeAssignedException();
            var operatorPosition = CurrentPosition;
            var assignment = Tokens[_index].ToString();
            var operation = assignment[..^1]; // "+=" applies "+", ":=" just assigns
            if (operation != ":" && !_definableOperators.Contains(operation))
                throw UnexpectedToken();
            _index++;
            SkipEOL();
            if (!TryExpression(out var assignedValue))
                throw new ExpressionExpectedException();
            if (operation != ":")
                assignedValue = At(operatorPosition, new ASTCall(operation, [read, assignedValue]));
            expr = At(position, new ASTWriteVar(read.VarName, assignedValue));
            return true;
        }

        private bool TryTernary([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryPipe(out expr))
                return false;
            if (!TryToken(TokenKind.Operator, "?"))
                return true;

            var yesBody = ParseBranch();
            var beforeElse = _index;
            SkipEOL();
            if (TryKeyword("else"))
                expr = At(position, new ASTIfElse(expr, yesBody, ParseBranch()));
            else
            {
                _index = beforeElse; // the end of line separates instructions
                expr = At(position, new ASTIf(expr, yesBody));
            }
            return true;
        }

        private ASTNode ParseBranch()
        {
            SkipEOL();
            if (!TryBlockOrInstruction(out var branch))
                throw new InstructionExpectedException();
            return branch;
        }

        /// <summary>
        /// Pipe calls: "a \ f b" is "(a) f b". The pipe can start a new line.
        /// </summary>
        private bool TryPipe([NotNullWhen(true)] out ASTNode? expr)
        {
            if (!TryComparison(out expr))
                return false;
            while (true)
            {
                var beforePipe = _index;
                SkipEOL();
                if (!TryToken(TokenKind.Operator, Operations.Piping))
                {
                    _index = beforePipe;
                    return true;
                }
                SkipEOL();
                var position = CurrentPosition;
                if (!TryIdentifier(out var functionName))
                    throw new FunctionNameExpected();
                expr = At(position, new ASTCall(functionName, [expr, .. ParseArguments()]));
            }
        }

        delegate bool TryLevelHandler([NotNullWhen(true)] out ASTNode? expr);

        /// <summary>
        /// Operators that can be used in expressions and overloaded with functions
        /// </summary>
        private static readonly string[] _definableOperators = 
            [.. (Operations.Multiplication + " " + Operations.Addition + " " + Operations.Comparison).Split(' ')];

        private readonly string[] _comparisonOperators = Operations.Comparison.Split(' ');
        private bool TryComparison([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, _comparisonOperators, TryAddition);
        }

        private readonly string[] _additionOperators = Operations.Addition.Split(' ');
        private bool TryAddition([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, _additionOperators, TryMultiplication);
        }

        private readonly string[] _multiplicationOperators = Operations.Multiplication.Split(' ');
        private bool TryMultiplication([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, _multiplicationOperators, TryCall);
        }

        private bool TryBinaryOperator([NotNullWhen(true)] out ASTNode? expr,
            string[] operators, TryLevelHandler nextLevel)
        {
            if (!nextLevel(out ASTNode? leftOperand))
            {
                expr = null;
                return false;
            }
            var position = CurrentPosition;
            while (TryOperator(out var opName, operators))
            {
                SkipEOL();
                if (!nextLevel(out ASTNode? rightOperand))
                    throw new RightOperandExpectedException();
                leftOperand = At(position, new ASTCall(opName, [leftOperand, rightOperand]));
                position = CurrentPosition;
            }
            expr = leftOperand;
            return true;
        }

        /// <summary>
        /// Calls: "() f", "a f" or "a f b; c". An argument can itself be a call,
        /// so that "a f b g" is "a f (b g)".
        /// </summary>
        private bool TryCall([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (IsToken(TokenKind.Void) && _index + 1 < Tokens.Count
                && Tokens[_index + 1].Kind == TokenKind.Identifier)
            {
                _index++;
                position = CurrentPosition;
                TryIdentifier(out var name);
                if (ParseArguments().Length > 0)
                    throw new ParsingException($"'() {name}' is a call without parameters.", position);
                expr = At(position, new ASTCall(name!, []));
                return true;
            }

            if (!TryUnary(out expr))
                return false;
            position = CurrentPosition;
            if (TryIdentifier(out var functionName))
                expr = At(position, new ASTCall(functionName, [expr, .. ParseArguments()]));
            return true;
        }

        private ASTNode[] ParseArguments()
        {
            // "a f - b" is a subtraction, a negative argument needs brackets
            if (IsToken(TokenKind.Operator) || !TryCall(out var argument))
                return [];
            List<ASTNode> arguments = [argument];
            while (TryToken(TokenKind.Semicolon))
            {
                if (!TryCall(out argument))
                    throw new ExpressionExpectedException();
                arguments.Add(argument);
            }
            return [.. arguments];
        }

        private bool TryUnary([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryToken(TokenKind.Operator, "-"))
                return TryAtom(out expr);

            if (TryToken(TokenKind.Number, out string numberStr))
                expr = At(position, NumberConstant("-" + numberStr, position));
            else
            {
                if (!TryUnary(out var operand))
                    throw new RightOperandExpectedException();
                expr = At(position, new ASTCall("-", [operand]));
            }
            return true;
        }

        private static ASTConst NumberConstant(string text, int position)
        {
            if (text.AsSpan().IndexOfAny(".eE") >= 0)
            {
                if (double.TryParse(text, CultureInfo.InvariantCulture, out var floatValue) 
                    && double.IsFinite(floatValue))
                    return new ASTConst(Value.FromFloat(floatValue));
            }
            else if (long.TryParse(text, CultureInfo.InvariantCulture, out var intValue))
                return new ASTConst(Value.FromInt(intValue));
            throw new ParsingException($"Number out of range: {text}", position);
        }

        private bool TryAtom([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (TryToken(TokenKind.OpenBracket))
            {
                SkipEOL();
                if (!TryExpression(out expr))
                    throw new ExpressionExpectedException();
                SkipEOL();
                ExpectToken(TokenKind.CloseBracket);
                return true;
            }
            else if (TryToken(TokenKind.Number, out string numberStr))
                expr = NumberConstant(numberStr, position);
            else if (TryToken(TokenKind.String, out string literal))
                expr = new ASTConst(Value.FromString(ParseString(literal, position)));
            else if (TryToken(TokenKind.Identifier, out string varName))
                expr = new ASTReadVar(varName);
            else if (TryKeyword("yes"))
                expr = new ASTConst(Value.FromBool(true));
            else if (TryKeyword("no"))
                expr = new ASTConst(Value.FromBool(false));
            else if (TryToken(TokenKind.Void))
                expr = new ASTConst(Value.Void);
            else
            {
                expr = null;
                return false;
            }
            At(position, expr);
            return true;
        }

        private static string ParseString(string literal, int position)
        {
            for (int i = 1; i < literal.Length - 1; i++)
            {
                if (literal[i] == '{' || literal[i] == '}')
                {
                    if (literal[i + 1] != literal[i])
                        throw new ParsingException("Values inside strings are not supported yet, " +
                            "write {{ and }} for braces.", position + i);
                    i++;
                }
            }
            return Types.StringTypeDef.Unescape(literal);
        }
    }
}

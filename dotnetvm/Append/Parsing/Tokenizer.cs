namespace Append.Parsing
{
    internal class Tokenizer
    {
        private static bool IsWhitespace(char c)
            => c == ' ' || c == '\t';

        public static List<Token> Tokenize(string input, int start = 0)
        {
            var tokens = new List<Token>();
            int pos = start;
            while (pos < input.Length)
            {
                while (pos < input.Length && IsWhitespace(input[pos]))
                    pos++;
                if (pos == input.Length)
                    break;

                char c = input[pos];
                // the sign is not part of the number, otherwise "5-3" would not be a subtraction
                if (IsDigit(c) || c == '.' && IsDigitAt(input, pos + 1))
                {
                    tokens.Add(NumberToken(input, ref pos));
                    continue;
                }
                else if (c == '/' && pos + 1 < input.Length && 
                    (input[pos + 1] == '/' || input[pos + 1] == '*'))
                {
                    tokens.Add(CommentToken(input, ref pos));
                    continue;
                }
                else if (c == '"')
                {
                    tokens.Add(StringToken(input, ref pos));
                }
                else if (IsRawText(input, pos))
                {
                    tokens.Add(RawTextToken(input, ref pos));
                }
                else if (c is '«' or '»')
                    throw new ParsingException("Write a text between '<<' and '>>', or between '\"'.", pos);
                else if (c == '`' || c == '@' && pos + 1 < input.Length && input[pos + 1] == '`')
                {
                    tokens.Add(WithNameInModule(QuotedNameToken(input, ref pos), input, ref pos));
                }
                else if (c is '#' or '@' && pos + 1 < input.Length && IsIdentifierChar(input[pos + 1]))
                {
                    var startPos = pos;
                    pos++;
                    IdentifierToken(input, ref pos);
                    var kind = c == '@' ? TokenKind.Capture
                        : input[(startPos + 1)..pos].All(IsDigit) ? TokenKind.Codepoint : TokenKind.Tag;
                    tokens.Add(new Token(kind, startPos, pos - startPos, input));
                }
                else if (c == '@')
                {
                    tokens.Add(new Token(TokenKind.AtSign, pos, 1, input));
                    pos++;
                }
                else if (Operations.IsOperatorChar(c) && c != '_')
                {
                    tokens.Add(OperatorToken(input, ref pos));
                }
                else if (char.IsLetter(c) || c == '_')
                {
                    tokens.Add(WithNameInModule(IdentifierToken(input, ref pos), input, ref pos));
                }
                else
                {
                    pos++;
                    tokens.Add(new Token(TokenKind.Unknown, pos - 1, 1, input));
                }
            }
            return tokens;
        }

        private static bool IsDigit(char c)
            => c >= '0' && c <= '9';

        private static bool IsDigitAt(string input, int pos)
            => pos < input.Length && IsDigit(input[pos]);

        private static bool IsE(char c)
            => c == 'e' || c == 'E';

        private static bool IsSign(char c)
            => c == '+' || c == '-';

        public static Token NumberToken(string input, ref int pos)
        {
            int startPos = pos;
            while (pos < input.Length && IsDigit(input[pos])) pos++;
            // a range like "1..5" is not a decimal number
            if (pos < input.Length && input[pos] == '.' && IsDigitAt(input, pos + 1))
            {
                pos++;
                while (pos < input.Length && IsDigit(input[pos])) pos++;
            }
            if (pos < input.Length && IsE(input[pos]) &&
                (IsDigitAt(input, pos + 1) || 
                pos + 1 < input.Length && IsSign(input[pos + 1]) && IsDigitAt(input, pos + 2)))
            {
                pos++;
                if (pos < input.Length && IsSign(input[pos])) pos++;
                while (pos < input.Length && IsDigit(input[pos])) pos++;
            }
            return new Token(TokenKind.Number, startPos, pos - startPos, input);
        }

        private static Token StringToken(string input, ref int pos)
        {
            int startPos = pos;
            pos++;
            while (pos < input.Length && !IsLineEndingChar(input[pos]))
            {
                if (input[pos] == '"')
                {
                    pos++;
                    if (pos == input.Length || input[pos] != '"')
                        return new Token(TokenKind.String, startPos, pos - startPos, input);
                    pos++;
                }
                else if (input[pos] == '{')
                {
                    if (pos + 1 < input.Length && input[pos + 1] == '{')
                        pos += 2;
                    else if (!SkipStringValue(input, ref pos))
                        break;
                }
                else
                    pos++;
            }
            throw new ParsingException("Unterminated string.", startPos);
        }

        internal static bool IsRawText(string input, int pos)
            => input[pos] == '<' && pos + 1 < input.Length && input[pos + 1] == '<';

        /// <summary>
        /// Text that is taken as it is: "&lt;&lt;text>>". It can have several lines.
        /// </summary>
        private static Token RawTextToken(string input, ref int pos)
        {
            int startPos = pos;
            var end = input.IndexOf(">>", pos + 2, StringComparison.Ordinal);
            if (end < 0)
                throw new UnterminatedTextException(startPos);
            // the last signs are the end, so that "<<<b>a</b>>>" contains "<b>a</b>"
            while (end + 2 < input.Length && input[end + 2] == '>')
                end++;
            pos = end + 2;
            return new Token(TokenKind.String, startPos, pos - startPos, input);
        }

        /// <summary>
        /// Content of a text between "&lt;&lt;" and ">>", without the spaces around. The indentation that is common to all the lines 
        /// belongs to the program and not to the text. It does not count what is on the same line as the beginning.
        /// </summary>
        internal static string ReadRawText(string literal)
        {
            var lines = literal[2..^2].ReplaceLineEndings("\n").Split('\n');
            string? indentation = null;
            foreach (var line in lines.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)))
            {
                var count = 0;
                while (count < (indentation ?? line).Length && IsWhitespace(line[count]) && (indentation == null || line[count] == indentation[count]))
                    count++;
                indentation = line[..count];
            }
            var length = indentation?.Length ?? 0;
            return string.Join('\n', lines.Select((line, i) => i == 0 ? line : string.IsNullOrWhiteSpace(line) ? "" : line[length..])).Trim();
        }

        /// <summary>
        /// Skips a value inside a string, from its opening brace to after the closing one.
        /// It can itself contain strings and blocks.
        /// </summary>
        /// <returns>False if it is not closed</returns>
        internal static bool SkipStringValue(string input, ref int pos)
        {
            int depth = 0;
            while (pos < input.Length)
            {
                var c = input[pos];
                if (c == '"')
                {
                    StringToken(input, ref pos);
                    continue;
                }
                if (IsRawText(input, pos))
                {
                    RawTextToken(input, ref pos);
                    continue;
                }
                pos++;
                if (c == '{')
                    depth++;
                else if (c == '}' && --depth == 0)
                    return true;
            }
            return false;
        }

        private static bool IsLineEndingChar(char c)
        {
            return c == 10 || c == 13;
        }

        private static Token CommentToken(string input, ref int pos)
        {
            int startPos = pos;
            pos += 2;
            if (input[pos-1] == '/')
            {
                while (pos < input.Length && !IsLineEndingChar(input[pos]))
                    pos++;
            }
            else
            {
                while (pos + 1 < input.Length && 
                    (input[pos] != '*' || input[pos + 1] != '/'))
                    pos++;
                if (pos + 1 >= input.Length)
                    throw new ParsingException("Unterminated comment.", startPos);
                pos += 2;
            }
            return new Token(TokenKind.Comment, startPos, pos - startPos, input);
        }

        private static bool IsIdentifierChar(char c)
            => c == '_' || char.IsLetter(c) || char.IsDigit(c);

        public static readonly string[] Keywords = 
            ["export", "use", "type", "func", "var", "let", "loop", "else", "return", "break", "next", "yes", "no", Types.Number.InfinityName, Types.Number.UndefinedName, AST.ASTRequire.Name, "catch", "except", AST.ASTWith.Name,
            Operations.BitNegationWeak, Operations.Or, Operations.Xor, Operations.IntDivision, Operations.Modulo];

        private static bool IsKeyword(string word) => Keywords.Contains(word);

        /// <summary>
        /// Writes a name in the source code: "`next`" as it is a keyword, otherwise the name itself
        /// </summary>
        internal static string ToName(string name) => IsKeyword(name) ? $"`{name}`" : name;

        internal static string DescribeKeyword(string keyword)
            => $"'{keyword}' is a keyword. To use it as a name, write {ToName(keyword)}.";

        internal static string DescribeHiddenName(string keyword)
            => $" There is a value named '{keyword}' here: to use it, write {ToName(keyword)}.";

        /// <summary>
        /// Name between backticks, which can be a keyword: "`next`", "@`next`"
        /// </summary>
        private static Token QuotedNameToken(string input, ref int pos)
        {
            var startPos = pos;
            var kind = input[pos] == '@' ? TokenKind.Capture : TokenKind.Identifier;
            if (kind == TokenKind.Capture)
                pos++;
            var nameStart = ++pos;
            while (pos < input.Length && IsIdentifierChar(input[pos]))
                pos++;
            if (pos == input.Length || input[pos] != '`' || pos == nameStart || char.IsDigit(input[nameStart]) || input[nameStart..pos] == "_")
                throw new ParsingException("Expecting a name between backticks, for example `next`.", startPos);
            pos++;
            return new Token(kind, startPos, pos - startPos, input);
        }

        private static Token IdentifierToken(string input, ref int pos)
        {
            int startPos = pos;
            while (pos < input.Length && IsIdentifierChar(input[pos]))
                pos++;

            var word = input[startPos..pos];
            if (word == "_")
                return new Token(TokenKind.AnyValue, startPos, pos - startPos, input);
            else if (IsKeyword(word))
                return new Token(TokenKind.Keyword, startPos, pos - startPos, input);
            else
                return new Token(TokenKind.Identifier, startPos, pos - startPos, input);
        }

        /// <summary>
        /// Adds what is defined in a module to its name, without space: "shape::draw", "vector::+". It is then used as one name.
        /// </summary>
        private static Token WithNameInModule(Token module, string input, ref int pos)
        {
            if (module.Kind is not (TokenKind.Identifier or TokenKind.Keyword) || !input.AsSpan(pos).StartsWith(ModuleName.Separator))
                return module;
            if (module.Kind == TokenKind.Keyword)
                throw new ParsingException(DescribeKeyword(module.ToString()), module.Start);
            pos += ModuleName.Separator.Length;
            var next = pos == input.Length || IsWhitespace(input[pos]) ? null 
                : input[pos] == '`' ? QuotedNameToken(input, ref pos)
                : char.IsLetter(input[pos]) || input[pos] == '_' ? IdentifierToken(input, ref pos)
                : Operations.IsOperatorChar(input[pos]) ? OperatorToken(input, ref pos) : null;
            if (next?.Kind is not (TokenKind.Identifier or TokenKind.Keyword or TokenKind.Operator))
                throw new ParsingException($"Expecting the name of what is in the module just after '{module}::', for example '{module}::draw'.", module.Start);
            // there can only be a name here, so a keyword does not need backticks
            var kind = next.Kind == TokenKind.Keyword ? next.ToString() is Operations.IntDivision or Operations.Modulo ? TokenKind.Operator : TokenKind.Identifier : next.Kind;
            return new Token(kind, module.Start, pos - module.Start, input);
        }

        private static Token OperatorToken(string input, ref int pos)
        {
            var startPos = pos;
            var kind = FindOperatorTokenKind(input, ref pos);
            return new Token(kind, startPos, pos - startPos, input);
        }

        private static TokenKind FindOperatorTokenKind(string input, ref int pos)
        {
            var c = input[pos];
            pos++;
            char c2 = pos < input.Length ? input[pos] : '\0';
            if (c == '(')
            {
                if (c2 == ')')
                {
                    pos++;
                    return TokenKind.Void;
                }
                else
                    return TokenKind.OpenBracket;
            }
            else if (c == ')')
                return TokenKind.CloseBracket;
            else if (c == '|')
            {
                if (c2 == ']' || c2 == '}')
                {
                    pos++;
                    return TokenKind.CloseWideBracket;
                }
                else
                    return TokenKind.Pipe;

            }
            else if (c == '}')
            {
                return TokenKind.CloseBrace;
            }
            else if (c == '[' || c == '{')
            {
                if (c2 == '|')
                {
                    pos++;
                    return TokenKind.OpenWideBracket;
                }
                else if (c == '{' && c2 == '.' && !IsDigitAt(input, pos + 1) && (pos + 1 == input.Length || input[pos + 1] != '.'))
                {
                    pos++;
                    return TokenKind.OpenRecord;
                }
                else if (c == '{')
                    return TokenKind.OpenBrace;
                else
                    return TokenKind.OpenSquareBracket;
            }
            else if (c == ']')
                return TokenKind.CloseSquareBracket;
            else if (c == '=')
            {
                if (c2 == '>')
                {
                    pos++;
                    return TokenKind.DoubleArrow;
                }
                // equality "="
                else
                    return TokenKind.Operator;
            }
            else if (c == '+')
            {
                if (c2 == '+')
                {
                    // concatenation "++"
                    pos++;
                }
                if (pos < input.Length && input[pos] == '=')
                {
                    pos++;
                    return TokenKind.Assignment;
                }
                else
                    return TokenKind.Operator;
            }
            else if (c == '?') // ternary
            {
                if (c2 == '?')
                {
                    // coalescing "??"
                    pos++;
                }
                return TokenKind.Operator;
            }
            else if (c == '!') // bit negation
            {
                if (c2 == '=')
                {
                    // difference "!="
                    pos++;
                }
                return TokenKind.Operator;
            }
            else if (c == '>')
            {
                if (c2 == '>')
                    throw new ParsingException("'>>' is the end of a text that begins with '<<'.", pos - 1);
                if (c2 == '=')
                {
                    // greater than or equal ">="
                    pos++;
                }
                return TokenKind.Operator;
            }
            else if (c == '.')
            {
                if (c2 == '.')
                {
                    // range ".."
                    pos++;

                    if (pos < input.Length && input[pos] == '.') // splat "..."
                    {
                        pos++;
                        return TokenKind.ThreeDots;
                    }

                    if (pos < input.Length && input[pos] is '=' or '<') // end included "..=" or not "..<"
                        pos++;
                    return TokenKind.Operator;
                }
                else
                    return TokenKind.Dot;

            }
            else if (c == '-')
            {
                if (c2 == '>')
                {
                    pos++;
                    return TokenKind.SingleArrow;
                }
                else if (c2 == '=')
                {
                    pos++;
                    return TokenKind.Assignment;
                }
                else
                    return TokenKind.Operator;
            }
            else if (c == '<')
            {
                if (c2 == '>')
                    throw new ParsingException("To tell that two values are different, write '!='.", pos - 1);
                else if (c2 == '=')
                {
                    // lower than or equal "<="
                    pos++;
                }
                return TokenKind.Operator;
            }
            else if (c == ':')
            {
                if (c2 == '=')
                {
                    pos++;
                    return TokenKind.Assignment;
                }
                else
                    return TokenKind.Colon;
            }
            else if (c == ';')
                return TokenKind.Semicolon;
            else if (c == ',')
                return TokenKind.Comma;
            else if (c == '\'')
                return TokenKind.SingleQuote;
            else if (c == '\r')
            {
                if (c2 == '\n')
                    pos++;
                return TokenKind.EndOfLine;
            }
            else if (c == '\n')
                return TokenKind.EndOfLine;
            else
            {
                if (c2 == '=' && "*/^&\\".Contains(c))
                {
                    pos++;
                    return TokenKind.Assignment;
                }
                else
                    return TokenKind.Operator;
            }
        }
    }
}

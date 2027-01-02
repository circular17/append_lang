using Append.AST;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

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

        /// <summary>
        /// File being parsed, or null if names cannot come from other files
        /// </summary>
        internal SourceFile? File { get; init; }

        /// <summary>
        /// To load the modules, or null to only read their names
        /// </summary>
        internal SourceFiles? Files { get; init; }

        /// <summary>
        /// Parser for the same file, which can start again from anywhere
        /// </summary>
        private Parser MakeCopy(string text, int index, Dictionary<string, string> typeChoice)
            => new(text) { File = File, Files = Files, Tokens = Tokens, _index = index, _typeChoice = typeChoice };

        /// <summary>
        /// Whether an expression can be followed by cases. Otherwise the cases belong 
        /// to an outer expression, unless there are brackets.
        /// </summary>
        private bool _casesAllowed = true;

        /// <summary>
        /// Whether an expression can be followed by a pipe. Otherwise the pipe applies 
        /// to an outer expression, unless there are brackets.
        /// </summary>
        private bool _pipeAllowed = true;

        /// <summary>
        /// Whether the expression is what follows "else". A pipe then applies to the result of the whole condition.
        /// </summary>
        private bool _isElse;

        private int _blockDepth;

        /// <summary>
        /// Names of the types that replace the free ones, when making a function from a generic one
        /// </summary>
        private Dictionary<string, string> _typeChoice = [];

        /// <param name="start">Position of the first instruction to parse</param>
        public ASTMain Parse(int start = 0) => ParseFrom(start, ParseProgram);

        // Reuse the tokens of embedded sources. Each check needs a fresh tree.
        internal static Func<ASTMain> PrepareProgram(string source)
        {
            var tokens = Tokenize(source, 0);
            return () => new Parser(source) { Tokens = tokens }.ParseProgram();
        }

        private static List<Token> Tokenize(string source, int start)
            => [.. Tokenizer.Tokenize(source, start).Where(t => t.Kind != TokenKind.Comment)];

        private T ParseFrom<T>(int start, Func<T> parse)
        {
            _index = 0;
            Tokens = Tokenize(Text, start);
            try
            {
                return parse();
            }
            catch (ParsingException e) when (e.Position < 0)
            {
                e.Position = CurrentPosition;
                if (FindHiddenName() is string name)
                    throw new ParsingException(e.Message + Tokenizer.DescribeHiddenName(name), e.Position);
                throw;
            }
        }

        /// <summary>
        /// Finds a keyword around the current position which is also a name written before, like "@next"
        /// </summary>
        private string? FindHiddenName()
            => Tokens.Skip(_index - 1).Take(_index == 0 ? 1 : 2).Where(t => t.Kind == TokenKind.Keyword).Select(t => t.ToString())
                .FirstOrDefault(k => Tokens.Take(_index).Any(t => t.Kind == TokenKind.Identifier && t.ToString() == k 
                    || t.Kind == TokenKind.Capture && t.ToString() == "@" + k));

        private int CurrentPosition => Finished ? Text.Length : Tokens[_index].Start;

        private static T At<T>(int position, T node) where T : ASTNode
        {
            node.Position = position;
            return node;
        }

        private static Pattern At(int position, Pattern pattern)
        {
            pattern.Position = position;
            return pattern;
        }

        private ASTMain ParseProgram()
        {
            List<ASTNode> instructions = [];
            SkipEOL();
            if (File != null)
                FindTypes(File);
            var exports = ParseExports();
            List<SourceFile.Use> uses = [];
            while (IsKeyword("use"))
            {
                uses.Add(ParseUse(uses));
                ExpectEndOfLine();
            }
            while (!Finished)
            {
                if (!TryInstructionOrDefinition(out var instruction))
                    throw UnexpectedToken();
                instructions.Add(instruction);
                ParseNextVariables(instruction, instructions);
                ExpectEndOfLine();
            }
            foreach (var (name, position) in exports ?? [])
                CheckExport(name, position, instructions);
            return new ASTMain([.. instructions]) { Exports = exports?.Select(e => e.Name).ToArray(), Uses = [.. uses] };
        }

        private void ExpectEndOfLine()
        {
            if (!Finished && !IsToken(TokenKind.EndOfLine))
                throw UnexpectedToken();
            SkipEOL();
        }

        /// <summary>
        /// Finds the names of the types of the file, that can be used before their definition
        /// </summary>
        private void FindTypes(SourceFile file)
        {
            for (int i = 0; i < Tokens.Count; i++)
                if (IsToken(TokenKind.Keyword, i) && Tokens[i].ToString() == "type" && (i == 0 || IsToken(TokenKind.EndOfLine, i - 1)))
                {
                    var last = i + 1;
                    while (IsToken(TokenKind.Identifier, last) && IsToken(TokenKind.Operator, last + 1) && Tokens[last + 1].ToString() == "-")
                        last += 2;
                    if (IsToken(TokenKind.Identifier, last))
                        file.Types.Add(Tokens[last].ToString());
                }
        }

        /// <summary>
        /// Names that the other files can use: "export name, '+'" or "export ()"
        /// </summary>
        private List<(string Name, int Position)>? ParseExports()
        {
            if (!IsKeyword("export"))
                return null;
            if (File?.IsConsole == true)
                throw new ParsingException("'export' is for a file that others use. Everything is already visible here.", CurrentPosition);
            _index++;
            List<(string Name, int Position)> exports = [];
            if (!TryToken(TokenKind.Void))
                do
                {
                    SkipEOL();
                    var position = CurrentPosition;
                    if (TryToken(TokenKind.SingleQuote))
                    {
                        if (TryIdentifier(out var quoted))
                            throw new ParsingException($"Write '{Tokenizer.ToName(quoted)}' without quotes, as it exports everything that has this name.", position);
                        if (!TryDefinedOperator(out var operatorName))
                            throw new FunctionNameExpected();
                        ExpectToken(TokenKind.SingleQuote);
                        exports.Add((operatorName, position));
                    }
                    else if (TryIdentifier(out var name))
                        exports.Add((name, position));
                    else if (TryDefinedOperator(out var unquoted))
                        throw new ParsingException($"Write an operator between quotes: '{unquoted}'.", position);
                    else
                        throw NameExpected("Expecting a name to export, or '()' if there is none.");
                    if (exports.Take(exports.Count - 1).Any(e => e.Name == exports[^1].Name))
                        throw new ParsingException($"'{exports[^1].Name}' is exported several times.", position);
                } while (TryToken(TokenKind.Comma));
            ExpectEndOfLine();
            if (File != null)
                File.Exports = [.. exports.Select(e => e.Name)];
            return exports;
        }

        private static void CheckExport(string name, int position, List<ASTNode> instructions)
        {
            if (instructions.OfType<ASTDefineVar>().Any(v => v.Name == name && !v.IsConstant))
                throw new ParsingException($"The variable '{name}' can change, so only this file can use it. To give its value to the other ones, "
                    + $"export a function, for example: func () 'get{char.ToUpperInvariant(name[0])}{name[1..]}' => {Tokenizer.ToName(name)}", position);
            if (!instructions.Any(i => i is ASTFunction function && function.Name == name 
                || i is ASTTypeDef type && ModuleName.RemovePrefixes(type.Name).Trim('`') == name
                || i is ASTDefineVar variable && variable.Name == name
                || i is ASTDefinePattern definition && definition.Pattern.CapturedNames.Contains(name)))
                throw new ParsingException($"'{name}' is exported but it is not defined in this file.", position);
        }

        /// <summary>
        /// Module to use: 'use "path"', or 'use name = "path"' to write its name before everything that comes from it
        /// </summary>
        private SourceFile.Use ParseUse(List<SourceFile.Use> previous)
        {
            var start = CurrentPosition;
            _index++;
            string? alias = null;
            if (!IsToken(TokenKind.String))
            {
                if (!TryIdentifier(out alias))
                    throw NameExpected(PathExpected);
                if (previous.Any(u => u.Alias == alias))
                    throw new ParsingException($"There are several modules named '{alias}'.", start);
                if (!TryToken(TokenKind.Operator, "="))
                    throw new ParsingException(PathExpected);
            }
            var position = CurrentPosition;
            if (!IsToken(TokenKind.String))
                throw new ParsingException(PathExpected);
            if (ParseString(Tokens[_index]) is not ASTConst constant)
                throw new ParsingException("The path of a module cannot contain a value, as it is needed before running the program.", position);
            _index++;
            var path = Types.StringTypeDef.GetValue(constant.Value);
            if (IsToken(TokenKind.Operator, "=") || IsToken(TokenKind.Identifier))
                throw new ParsingException($"The name of the module is written before the path: 'use name = \"{path}\"'.", CurrentPosition);
            var use = new SourceFile.Use(path, alias, Files?.Load(path, File!, position)) { Position = position };
            if (File == null)
                return use;
            if (alias == null && use.File != null)
                foreach (var type in use.File.Types.Where(use.File.ExportsType))
                    if (File.Types.Contains(type))
                        throw new ParsingException($"The type '{type}' is defined in this file and in \"{path}\". {DescribeAlias(path)}", position);
                    else if (File.Uses.FirstOrDefault(u => u.Alias == null && u.File != use.File && u.File!.ExportsType(type)) is { } other)
                        throw new ParsingException($"The type '{type}' is defined in \"{other.Path}\" and in \"{path}\". {DescribeAlias(path)}", position);
            File.Uses.Insert(0, use);
            return use;
        }

        private const string PathExpected = "Expecting the path of a module, for example 'use \"graphics/shape\"' or 'use shape = \"graphics/shape\"'.";

        /// <summary>
        /// Tells how to distinguish what comes from a module
        /// </summary>
        internal static string DescribeAlias(string path)
            => $"To distinguish them, give a name to the module: 'use {ExampleOfAlias(path)} = \"{path}\"'.";

        private static string ExampleOfAlias(string path)
        {
            var name = path.Split('/')[^1];
            return name.All(c => char.IsLetterOrDigit(c) || c == '_') && char.IsLetter(name[0]) ? Tokenizer.ToName(name) : "name";
        }

        /// <summary>
        /// Checks a name like "shape::draw"
        /// </summary>
        private void CheckNameInModule(string name, int position)
        {
            var (alias, simpleName) = ModuleName.Split(name);
            if (alias == null || File == null)
                return;
            var use = File.Uses.FirstOrDefault(u => u.Alias == alias);
            if (use == null)
                throw new ParsingException(File.Uses.FirstOrDefault(u => u.Alias == null && ExampleOfAlias(u.Path) == Tokenizer.ToName(alias)) is { } unnamed
                    ? $"The module \"{unnamed.Path}\" is used without a name: write '{simpleName}' alone, or 'use {alias} = \"{unnamed.Path}\"' at the beginning."
                    : $"There is no module named '{alias}' here. Write for example 'use {alias} = \"path\"' at the beginning.", position);
            if (use.File?.Exports?.Contains(simpleName) == false)
                throw new ParsingException($"'{simpleName}' is not exported by \"{use.Path}\".", position);
        }

        private Exception UnexpectedToken()
        {
            if (Finished)
                return new UnexpectedEndOfFileException();
            else if (IsKeyword("use"))
                return new ParsingException("'use' is written at the beginning of the file, before everything else except 'export'.", CurrentPosition);
            else if (IsKeyword("export"))
                return new ParsingException("'export' is written only once, at the very beginning of the file.", CurrentPosition);
            else if (_index == _lambdaEnd)
                return new ParsingException(ASTLoop.BracesInLambda, CurrentPosition);
            else if (FindMisplacedWhile() is Token word)
                return new ParsingException("To repeat while a condition is true, write for example 'x < 10 loop { ... }'.", word.Start);
            else
                return new UnexpectedTokenException(Tokens[_index]);
        }

        /// <summary>
        /// The word 'while' used as in other languages, at the beginning of the instruction or before a block
        /// </summary>
        private Token? FindMisplacedWhile()
        {
            static bool IsWhile(Token token) => token.Kind == TokenKind.Identifier && token.Code.AsSpan(token.Start, token.Length).SequenceEqual("while");

            if (IsToken(TokenKind.OpenBrace) && _index > 0 && IsWhile(Tokens[_index - 1]))
                return Tokens[_index - 1];
            var start = _index;
            while (start > 0 && Tokens[start - 1].Kind is not (TokenKind.EndOfLine or TokenKind.OpenBrace))
                start--;
            return start < _index && IsWhile(Tokens[start]) && (IsToken(TokenKind.OpenBrace) || start == _index - 1) ? Tokens[start] : null;
        }

        bool Finished => _index == Tokens.Count;

        private bool IsToken(TokenKind kind)
            => _index < Tokens.Count && Tokens[_index].Kind == kind;

        private bool IsToken(TokenKind kind, string name) => IsToken(kind) && Tokens[_index].ToString() == name;

        private bool IsToken(TokenKind kind, int index)
            => index < Tokens.Count && Tokens[index].Kind == kind;

        private void SkipEOL()
        {
            while (_index < Tokens.Count && Tokens[_index].Kind == TokenKind.EndOfLine)
                _index++;
        }

        private bool TryInstructionOrDefinition([NotNullWhen(true)] out ASTNode? instruction)
        {
            if (TryTypeDef(out ASTTypeDef? type))
            {
                instruction = type;
                return true;
            }
            else if (TryFunction(out ASTFunction? function))
            {
                instruction = function;
                return true;
            }
            else if (TryVarDef(out ASTNode? def))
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
                if (!TryInnerExpression(out var result))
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
            else if (IsKeyword("loop"))
                throw new ParsingException("'loop' applies to the value before it, for example a condition or a list." + ASTLoop.Forever, position);
            else if (TryExpression(out ASTNode? expr))
            {
                var isAfterLambda = _index == _lambdaEnd;
                if (isAfterLambda && expr is ASTLambda)
                    throw UnexpectedToken();
                instruction = expr;
                // "loop" applies to the same value as a pipe would, and can start a new line as well
                if (_pipeAllowed && !_isElse && IsKeyword("loop", SkipLines(_index)))
                {
                    _index = SkipLines(_index) + 1;
                    var loop = ParseLoop(expr);
                    loop.IsAfterLambda = isAfterLambda;
                    instruction = At(position, loop);
                }
                return true;
            }

            instruction = null;
            return false;
        }

        /// <summary>
        /// Parses what follows "a loop": "body", "@name body" or cases
        /// </summary>
        private ASTLoop ParseLoop(ASTNode source)
        {
            var position = CurrentPosition;
            if (FindLoopNames() is var (hasValue, hasIndex))
            {
                var element = ParseLoopPattern();
                if (hasValue)
                {
                    ExpectToken(TokenKind.SingleArrow);
                    element = At(position, new PairPattern(element, ParseLoopPattern()));
                }
                var name = "";
                if (hasIndex)
                {
                    ExpectToken(TokenKind.Semicolon);
                    SkipEOL();
                    TryToken(TokenKind.Capture, out name);
                }
                return new ASTLoop(source, ParseLoopBody())
                {
                    Capture = (element as CapturePattern)?.Name,
                    Pattern = element is CapturePattern or AnyPattern ? null : element,
                    IndexCapture = hasIndex ? name[1..] : null
                };
            }
            if (SkipPattern(_index) is int end && !IsLambda())
            {
                while (IsToken(TokenKind.EndOfLine, end))
                    end++;
                if (IsToken(TokenKind.OpenBrace, end))
                    return TryPattern(out var pattern) ? new ASTLoop(source, ParseLoopBody()) { Pattern = pattern } 
                        : throw new ParsingException("Pattern expected.");
            }

            var isLambda = IsToken(TokenKind.Capture) && (IsToken(TokenKind.DoubleArrow, _index + 1)
                || IsToken(TokenKind.Colon, _index + 1) || IsToken(TokenKind.Semicolon, _index + 1) || IsToken(TokenKind.SingleArrow, _index + 1));
            if (!isLambda && TryToken(TokenKind.Capture, out string capture))
                return new ASTLoop(source, ParseLoopBody()) { Capture = capture[1..] };

            var cases = _casesAllowed ? ParseCases() : [];
            if (cases.Length == 0)
            {
                SkipEOL();
                if (IsToken(TokenKind.OpenBrace))
                    return new ASTLoop(source, ParseLoopBody());

                // an expression is a function to call with each value
                var allowed = (_casesAllowed, _pipeAllowed, _isElse);
                (_casesAllowed, _pipeAllowed) = (false, false);
                if (!TryExpression(out var function))
                    throw new ParsingException(LoopBodyExpected);
                (_casesAllowed, _pipeAllowed, _isElse) = allowed;
                return new ASTLoop(source, function) { Function = function };
            }
            // the value to compare is set by the type checker
            return new ASTLoop(source, At(position, 
                new ASTMatch(new ASTConst(Value.Void), cases) { IsLoopBody = true }));
        }

        private Pattern ParseLoopPattern() 
            => TryPattern(out var pattern) ? pattern : throw new ParsingException("Pattern expected.");

        /// <summary>
        /// Looks for "@key -> @value {", "@x; @i {" or both at the current position, where the last name is the index.
        /// With "=>", it would be a lambda.
        /// </summary>
        private (bool HasValue, bool HasIndex)? FindLoopNames()
        {
            if (SkipName(_index) is not int index)
                return null;
            var hasValue = IsToken(TokenKind.SingleArrow, index);
            if (hasValue)
            {
                if (SkipName(index + 1) is not int end)
                    return null;
                index = end;
            }
            var hasIndex = IsToken(TokenKind.Semicolon, index);
            if (hasIndex)
            {
                index = SkipLines(index + 1);
                if (!IsToken(TokenKind.Capture, index++))
                    return null;
            }
            return (hasValue || hasIndex) && IsToken(TokenKind.OpenBrace, SkipLines(index)) ? (hasValue, hasIndex) : null;

            int? SkipName(int index)
                => IsToken(TokenKind.Capture, index) || IsToken(TokenKind.AnyValue, index) ? index + 1 : SkipPattern(index);
        }

        /// <summary>
        /// Position after the ends of line
        /// </summary>
        private int SkipLines(int index)
        {
            while (IsToken(TokenKind.EndOfLine, index))
                index++;
            return index;
        }

        private const string LoopBodyExpected = "The instructions of a loop are written between braces: 'loop { ... }'.";

        private ASTBlock ParseLoopBody()
        {
            SkipEOL();
            if (!TryBlock(out var body))
                throw new ParsingException(LoopBodyExpected);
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

        private bool TryTypeDef([NotNullWhen(true)] out ASTTypeDef? type)
        {
            var position = CurrentPosition;
            if (!TryKeyword("type"))
            {
                type = null;
                return false;
            }

            if (_blockDepth > 0)
                throw new ParsingException("A type must be defined outside of blocks."
                    + (FindHiddenName() is string name ? Tokenizer.DescribeHiddenName(name) : ""), position);
            if (!TryIdentifier(out var typeName))
                throw NameExpected();
            List<string> freeNames = [];
            typeName = Tokenizer.ToName(typeName);
            while (TryToken(TokenKind.Operator, "-"))
            {
                CheckFreeName(typeName, position);
                freeNames.Add(typeName);
                if (!TryIdentifier(out typeName))
                    throw NameExpected();
            }
            typeName = File?.FindType(typeName.Trim('`')) ?? typeName;
            if (!TryToken(TokenKind.Operator, "="))
                throw new ParsingException("Expecting '=' and a type.");
            SkipEOL();
            TryToken(TokenKind.Pipe); // optional before the first possibility

            List<string> possibilities = [];
            _definedType = (typeName, [.. freeNames]);
            (_calculations, _defaults) = ([], []);
            ASTFunction[] calculations = [], defaults = [];
            do
            {
                SkipEOL();
                if (IsToken(TokenKind.Void))
                    CheckNoFunctionType();
                possibilities.Add(ParseSingleType());
                if (possibilities.Count == 1)
                    (calculations, defaults) = (_calculations, _defaults);
                if (calculations.Length + defaults.Length > 0 && (possibilities.Count > 1 || !possibilities[0].StartsWith("{.") || !possibilities[0].EndsWith('}')))
                    throw new ParsingException($"A record with {(calculations.Length > 0 ? "calculated fields" : "default values")} needs its own name: define it alone, and then use its name.", position);
            } while (TryNextCase());
            _definedType = null;
            CheckNoFunctionType();
            type = At(position, new ASTTypeDef(typeName, [.. possibilities]) { FreeNames = [.. freeNames], Calculations = calculations, Defaults = defaults });
            return true;
        }

        /// <summary>
        /// Type of what is after a tag, if there is something
        /// </summary>
        private string? ParseTagContentType()
        {
            if (IsToken(TokenKind.Identifier) && IsToken(TokenKind.Colon, _index + 1))
                throw new ParsingException("What a tag contains has no name, write only the type: '#tag int', or a record: '#tag {. name: int }'.");
            return TryTypeName(out var content) ? content : null;
        }

        /// <summary>
        /// Goes after the next pipe, which can be on the following lines
        /// </summary>
        private bool TryNextCase()
        {
            var start = _index;
            SkipEOL();
            if (TryToken(TokenKind.Pipe))
                return true;
            _index = start;
            return false;
        }

        private List<Parameter> ParseParameters()
        {
            List<Parameter> variables = [];
            if (TryParameter(out var variable))
            {
                variables.Add(variable);
                while (TryToken(TokenKind.Semicolon))
                {
                    if (!TryParameter(out variable))
                        throw NameExpected();
                    variables.Add(variable);
                }
            }
            return variables;
        }

        /// <summary>
        /// Parses cases: "| pattern, pattern -> body"
        /// </summary>
        private MatchCase[] ParseCases()
        {
            List<MatchCase> cases = [];
            while (TryNextCase())
            {
                List<Pattern> patterns = [];
                do
                {
                    SkipEOL();
                    if (!TryPattern(out var pattern))
                        throw new ParsingException("Pattern expected.");
                    patterns.Add(pattern);
                } while (TryToken(TokenKind.Comma));
                ExpectToken(TokenKind.SingleArrow);
                cases.Add(new MatchCase([.. patterns], ParseBranch()));
            }
            return [.. cases];
        }

        private static readonly string[] _patternOperators = ["<", "<=", ">", ">=", "!="];

        private bool TryPattern([NotNullWhen(true)] out Pattern? pattern)
        {
            var position = CurrentPosition;
            if (TryToken(TokenKind.AnyValue))
                pattern = TryPatternType(out var typeName) ? new TypePattern(null, typeName) : new AnyPattern();
            else if (TryToken(TokenKind.Capture, out string capture))
                pattern = TryPatternType(out var typeName) ? new TypePattern(capture[1..], typeName) : new CapturePattern(capture[1..]);
            else if (TryToken(TokenKind.Tag, out string tag))
            {
                TryPattern(out var content);
                pattern = new TagPattern(tag[1..], content);
            }
            else if (IsToken(TokenKind.OpenBracket) && HasCommaInBrackets())
            {
                _index++;
                List<Pattern> items = [];
                do
                {
                    SkipEOL();
                    if (!TryPattern(out var item))
                        throw new ParsingException("Pattern expected.");
                    items.Add(item);
                    SkipEOL();
                } while (TryToken(TokenKind.Comma));
                ExpectToken(TokenKind.CloseBracket);
                pattern = new TuplePattern([.. items]);
            }
            else if (IsListPattern())
                pattern = ParseListPattern();
            else if (IsToken(TokenKind.OpenRecord))
                pattern = new RecordPattern([.. ParseFields(name =>
                {
                    // "age > 18" is shorter than "age = > 18"
                    if (IsEndOfField())
                        throw new ParsingException($"In a pattern, the name given to a value starts with '@': '{{. @{name} }}'.", Tokens[_index - 1].Start);
                    var isComparison = IsToken(TokenKind.Operator) && _patternOperators.Contains(Tokens[_index].ToString());
                    if (!isComparison && !TryToken(TokenKind.Operator, "="))
                        throw new ParsingException("Expecting '=' and a pattern, or a comparison.");
                    return TryPattern(out var field) ? field : throw new ParsingException("Pattern expected.");
                }, parseCapture: ParseCapturedField)]);
            else if (IsPatternInBrackets())
            {
                _index++;
                TryPattern(out pattern);
                ExpectToken(TokenKind.CloseBracket);
            }
            else
            {
                var comparison = TryOperator(out var operatorName, _patternOperators);
                if (TryConcat(out var compared) && compared is ASTReadVar name && IsToken(TokenKind.Colon))
                    throw new ParsingException($"The name of a value starts with '@' in a pattern: '@{name.VarName}: type'.", position);
                if (compared != null)
                    pattern = new ComparisonPattern(comparison ? operatorName! : "=", compared);
                else if (comparison)
                    throw new RightOperandExpectedException();
                else
                {
                    pattern = null;
                    return false;
                }
            }
            pattern!.Position = position;
            return true;
        }

        /// <summary>
        /// Whether there is only one pattern between brackets, rather than an expression starting with a bracket
        /// </summary>
        private bool IsPatternInBrackets()
        {
            if (!IsToken(TokenKind.OpenBracket) || _index + 1 >= Tokens.Count)
                return false;
            if (Tokens[_index + 1].Kind is TokenKind.Tag or TokenKind.Capture or TokenKind.AnyValue)
                return true;
            // "({. @x })", "((@a, @b))" or "([@a])", but not "((1 + 2) * 3)" nor "((1 + 2)) * 3"
            return IsOpening(Tokens[_index + 1].Kind) && FindClosing(_index + 1) is int end && IsToken(TokenKind.CloseBracket, end + 1)
                && !IsToken(TokenKind.Operator, end + 2) && !IsToken(TokenKind.Identifier, end + 2) && !IsToken(TokenKind.Dot, end + 2);
        }

        /// <summary>
        /// Index of the token closing the bracket or brace at the given index, or null if there is none
        /// </summary>
        private int? FindClosing(int index)
        {
            var depth = 0;
            for (; index < Tokens.Count; index++)
            {
                if (IsOpening(Tokens[index].Kind))
                    depth++;
                else if (IsClosing(Tokens[index].Kind) && --depth == 0)
                    return index;
            }
            return null;
        }

        /// <summary>
        /// Whether there is a list in square brackets, rather than a dictionary or an expression starting with a list
        /// </summary>
        private bool IsListPattern()
        {
            if (!IsToken(TokenKind.OpenSquareBracket))
                return false;
            var depth = 0;
            for (var index = _index; index < Tokens.Count; index++)
            {
                if (IsOpening(Tokens[index].Kind))
                    depth++;
                else if (IsClosing(Tokens[index].Kind) && --depth == 0)
                    return !IsToken(TokenKind.OpenSquareBracket, index + 1) && !IsToken(TokenKind.Identifier, index + 1)
                        && (!IsToken(TokenKind.Operator, index + 1) || Tokens[index + 1].ToString() == "=");
                else if (depth == 1 && Tokens[index].Kind == TokenKind.SingleArrow)
                    return false;
            }
            return false;
        }

        private ListPattern ParseListPattern()
        {
            ExpectToken(TokenKind.OpenSquareBracket);
            List<Pattern> items = [];
            var restIndex = -1;
            string? restName = null;
            SkipEOL();
            if (!IsToken(TokenKind.CloseSquareBracket))
                do
                {
                    SkipEOL();
                    var position = CurrentPosition;
                    if (TryToken(TokenKind.ThreeDots))
                    {
                        if (restIndex >= 0)
                            throw new ParsingException("There can be only one '...' in a list.", position);
                        restIndex = items.Count;
                        if (TryToken(TokenKind.Capture, out string capture))
                            restName = capture[1..];
                        else if (!IsToken(TokenKind.Comma) && !IsToken(TokenKind.CloseSquareBracket) && !IsToken(TokenKind.EndOfLine))
                            throw new ParsingException("Expecting '...' alone or followed by a name, for example '...@rest'.", position);
                    }
                    else
                        items.Add(TryPattern(out var item) ? item : throw new ParsingException("Pattern expected."));
                    SkipEOL();
                } while (TryToken(TokenKind.Comma));
            ExpectToken(TokenKind.CloseSquareBracket);
            return new ListPattern([.. items], restIndex, restName);
        }

        /// <summary>
        /// Parses what is between "{." and "}": fields separated by commas or ends of line
        /// </summary>
        /// <param name="parseField">Parses what follows the name of the field</param>
        /// <param name="parseCapture">Parses "@name" instead of the name of a field, if it is possible</param>
        private List<(string Name, T Field)> ParseFields<T>(Func<string, T> parseField, bool canBeEmpty = false, Func<T>? parseCapture = null)
        {
            ExpectToken(TokenKind.OpenRecord);
            List<(string Name, T Field)> fields = [];
            do
            {
                SkipEOL();
                if (IsToken(TokenKind.CloseBrace) && (canBeEmpty || fields.Count > 0))
                    break;
                var position = CurrentPosition;
                var isCapture = IsToken(TokenKind.Capture);
                var name = isCapture ? Tokens[_index].ToString()[1..] : ParseFieldName();
                if (isCapture && parseCapture == null)
                    throw new ParsingException($"The name of a field is written without '@' when it is not inside a pattern: '{Tokenizer.ToName(name)}'.", position);
                if (fields.Any(f => f.Name == name))
                    throw new ParsingException($"There are several fields named '{name}'.", position);
                fields.Add((name, isCapture ? parseCapture!() : parseField(name)));
            } while (TryToken(TokenKind.Comma) || IsToken(TokenKind.EndOfLine));
            ExpectToken(TokenKind.CloseBrace);
            return fields;
        }

        /// <summary>
        /// Whether there is nothing after the name of a field, which is then also the name of its value: "{. name }"
        /// </summary>
        private bool IsEndOfField()
            => IsToken(TokenKind.Comma) || IsToken(TokenKind.EndOfLine) || IsToken(TokenKind.CloseBrace);

        /// <summary>
        /// Field of a pattern having the same name as its value: "@name" or "@name: type"
        /// </summary>
        private Pattern ParseCapturedField()
        {
            var name = Tokenizer.ToName(Tokens[_index].ToString()[1..]);
            TryPattern(out var pattern);
            if (IsToken(TokenKind.Operator))
                throw new ParsingException($"The name of a field is written without '@' before '{Tokens[_index]}': '{name} {Tokens[_index]} ...'.", pattern!.Position);
            return pattern!;
        }

        /// <summary>
        /// Name of a field in a record. A keyword is between backticks, as elsewhere, because the calculated fields use the names alone.
        /// </summary>
        private string ParseFieldName()
            => TryIdentifier(out var name) ? name : throw NameExpected("Expecting the name of a field.");

        /// <summary>
        /// Name of a field that is read: "a.next". A keyword does not need backticks, as there can only be a name after the dot.
        /// </summary>
        private string ParseFieldAfterDot() => TryToken(TokenKind.Keyword, out string keyword) ? keyword : ParseFieldName();

        /// <summary>
        /// Error to throw when there is no name at the current position
        /// </summary>
        private ParsingException NameExpected(string? message = null)
            => IsToken(TokenKind.Keyword) ? new ParsingException(Tokenizer.DescribeKeyword(Tokens[_index].ToString()), CurrentPosition)
                : message != null ? new ParsingException(message) : new ExpectedTokenException(TokenKind.Identifier);

        private const string CalculatedFieldInType = "A calculated field is written in the definition of a type, for example "
            + "'type square = {. side: int, area -> int => side * side }'.";

        private const string DefaultInType = "A default value is written in the definition of a type, for example "
            + "'type options = {. title: string = \"Demo\" }'.";

        /// <summary>
        /// Name of the type being defined, as long as what is parsed is directly its content
        /// </summary>
        private (string Name, string[] FreeNames)? _definedType;

        /// <summary>
        /// Calculated fields of the type being defined
        /// </summary>
        private ASTFunction[] _calculations = [];

        /// <summary>
        /// Default values of the type being defined
        /// </summary>
        private ASTFunction[] _defaults = [];

        /// <summary>
        /// Type of a record: "{. name: type }". In the definition of a type, there can also be 
        /// default values: "name: type = value", and calculated fields: "name -> type => calculation".
        /// </summary>
        private string ParseRecordType((string Name, string[] FreeNames)? defined)
        {
            var start = CurrentPosition;
            var fields = ParseFields<(string Type, ASTFunction? Calculation, ASTFunction? Default)>(name =>
            {
                if (TryToken(TokenKind.Colon))
                {
                    var typeStart = _index;
                    var type = ParseDelimitedType();
                    if (!IsToken(TokenKind.Operator) || Tokens[_index].ToString() != "=")
                        return (type, null, null);
                    if (defined == null)
                        throw new ParsingException(DefaultInType, CurrentPosition);
                    return (type, null, ParseDefault(name, type, typeStart, defined.Value.FreeNames));
                }
                if (IsToken(TokenKind.DoubleArrow))
                    throw new ParsingException($"The type of a calculated field is written after '->', for example '{name} -> int => ...'.");
                if (!IsToken(TokenKind.SingleArrow))
                    throw new ParsingException("The type of a field is written after ':', for example '{. age: int }'.");
                return defined is var (typeName, freeNames) ? ("", ParseCalculation(name, typeName, freeNames), null) 
                    : throw new ParsingException(CalculatedFieldInType);
            });
            _calculations = [.. fields.Select(f => f.Field.Calculation).OfType<ASTFunction>()];
            _defaults = [.. fields.Select(f => f.Field.Default).OfType<ASTFunction>()];
            if (_calculations.Length == fields.Count)
                throw new ParsingException("There is nothing to calculate from: add a field with a value, for example 'side: int'.", start);
            return Types.RecordTypeDef.NameFor(fields.Where(f => f.Field.Calculation == null).Select(f => (f.Name, f.Field.Type)));
        }

        /// <summary>
        /// Function that gives the default value of a field, after its type: "= value"
        /// </summary>
        /// <param name="typeStart">Index of the type, which can be another one each time if the type of the record is generic</param>
        private ASTFunction ParseDefault(string name, string type, int typeStart, string[] freeNames)
        {
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
            ExpectOperator("=");
            SkipEOL();
            var position = CurrentPosition;
            if (!TryExpression(out var value))
                throw new ExpressionExpectedException();
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            var function = At(position, new ASTFunction(name, Array.Empty<Parameter>(), value, type) { IsCalculation = true, IsDefault = true });
            if (freeNames.Length > 0 && _typeChoice.Count == 0)
                function.Generic = new GenericHeader([.. freeNames.Select(n => new FreeType(n, null))], choice =>
                {
                    var parser = MakeCopy(Text, typeStart, choice.ToDictionary());
                    return parser.ParseDefault(name, parser.ParseDelimitedType(), typeStart, freeNames);
                });
            return function;
        }

        /// <summary>
        /// Function that calculates a field, after its name: "-> type => calculation"
        /// </summary>
        private ASTFunction ParseCalculation(string name, string typeName, string[] freeNames)
        {
            var start = _index;
            var position = CurrentPosition;
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
            ExpectToken(TokenKind.SingleArrow);
            var returned = ParseReturnType();
            if (!TryToken(TokenKind.DoubleArrow))
                throw new ParsingException($"Expecting '=>' and the calculation of '{name}'.");
            SkipEOL();
            if (!TryBlockOrInstruction(out var body))
                throw new ExpressionExpectedException();
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            var function = At(position, new ASTFunction(name, [new Parameter("", string.Concat(freeNames.Select(n => 
                _typeChoice.GetValueOrDefault(n, n) + "-")) + typeName)], body, returned) { IsCalculation = true });
            if (freeNames.Length > 0 && _typeChoice.Count == 0)
                function.Generic = new GenericHeader([.. freeNames.Select(n => new FreeType(n, null))], choice =>
                    MakeCopy(Text, start, choice.ToDictionary()).ParseCalculation(name, typeName, freeNames));
            return function;
        }

        private ASTRecord ParseRecord()
        {
            var fields = ParseFieldValues(() =>
            {
                ExpectOperator("=");
                return "";
            });
            return new ASTRecord([.. fields.Select(f => f.Name)], [.. fields.Select(f => f.Field.Value)]);
        }

        /// <summary>
        /// Fields with their value, which can be calculated from the current one when copying a record
        /// </summary>
        /// <param name="parseOperator">Parses what is between the name and the value, giving the operation to do or an empty string</param>
        private List<(string Name, (string Operator, ASTNode Value) Field)> ParseFieldValues(Func<string> parseOperator)
        {
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
            var fields = ParseFields(name =>
            {
                var position = CurrentPosition;
                if (IsEndOfField())
                    return ("", At(Tokens[_index - 1].Start, new ASTReadVar(name)));
                if (IsToken(TokenKind.Dot))
                    throw new ParsingException(DescribeUnnamedField(name), position);
                if (IsToken(TokenKind.DoubleArrow) || IsToken(TokenKind.SingleArrow))
                    throw new ParsingException(CalculatedFieldInType, position);
                if (IsToken(TokenKind.Colon))
                    throw new ParsingException("The value of a field is written after '=', for example '{. age = 36 }'.");
                var operation = parseOperator();
                SkipEOL();
                return TryExpression(out var value) ? (operation, value) : throw new ExpressionExpectedException();
            }, canBeEmpty: true);
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            return fields;
        }

        /// <summary>
        /// Message when a field of a value is written alone: "{. a.name }"
        /// </summary>
        private string DescribeUnnamedField(string owner)
        {
            var path = Tokenizer.ToName(owner);
            var name = owner;
            while (TryToken(TokenKind.Dot))
            {
                name = Tokenizer.ToName(ParseFieldAfterDot());
                path += "." + name;
            }
            return IsEndOfField() ? $"Write the name of the field before its value: '{name} = {path}'." 
                : $"Write the name of the field before its value: 'name = {path} ...'.";
        }

        private void ExpectOperator(string name)
        {
            if (!TryToken(TokenKind.Operator, name))
                throw new ParsingException($"Expecting '{name}'.");
        }

        private bool TryPatternType([NotNullWhen(true)] out string? typeName)
        {
            typeName = null;
            if (!TryToken(TokenKind.Colon))
                return false;
            return TryTypeName(out typeName) ? true : throw new MissingTypeException();
        }

        /// <summary>
        /// Whether the bracket at the current position contains several values
        /// </summary>
        private bool HasCommaInBrackets()
        {
            var depth = 0;
            for (int i = _index; i < Tokens.Count; i++)
            {
                if (IsOpening(Tokens[i].Kind))
                    depth++;
                else if (IsClosing(Tokens[i].Kind))
                {
                    if (--depth == 0)
                        return false;
                }
                else if (depth == 1 && Tokens[i].Kind == TokenKind.Comma)
                    return true;
            }
            return false;
        }

        private bool TryVarDef([NotNullWhen(true)] out ASTNode? def)
        {
            var position = CurrentPosition;
            var isConstant = TryKeyword("let");
            if (!isConstant && !TryKeyword("var"))
            {
                def = null;
                return false;
            }

            if (SkipPattern(_index) != null || IsToken(TokenKind.OpenSquareBracket))
            {
                if (!isConstant)
                    throw new ParsingException("Use 'let' to name the values that a value contains.");
                if (!TryPattern(out var pattern))
                    throw new ParsingException("Pattern expected.");
                ExpectOperator("=");
                SkipEOL();
                if (!TryExpression(out var value))
                    throw new ExpressionExpectedException();
                def = At(position, new ASTDefinePattern(pattern, value));
                return true;
            }

            def = ParseVariable(position, isConstant);
            return true;
        }

        /// <summary>
        /// Other variables that are defined after a comma: "let a = 1, b = 2". Each one can use the previous ones.
        /// </summary>
        private void ParseNextVariables(ASTNode definition, List<ASTNode> instructions)
        {
            if (definition is not (ASTDefineVar or ASTDefinePattern))
                return;
            while (TryToken(TokenKind.Comma))
            {
                SkipEOL();
                if (definition is not ASTDefineVar first || SkipPattern(_index) != null || IsToken(TokenKind.OpenSquareBracket))
                    throw new ParsingException("To name the values that a value contains, write a separate 'let' on its own line.", CurrentPosition);
                var keyword = first.IsConstant ? "let" : "var";
                if (IsKeyword("let") || IsKeyword("var"))
                    throw new ParsingException($"After a comma, write only the name: '{keyword}' applies to all the variables."
                        + (IsKeyword(keyword) ? "" : $" To use '{Tokens[_index]}', write it on another line."), CurrentPosition);
                instructions.Add(ParseVariable(CurrentPosition, first.IsConstant));
            }
        }

        /// <summary>
        /// Definition of one variable, after "let" or "var": "name = value", "name: type = value" or "name: type"
        /// </summary>
        private ASTDefineVar ParseVariable(int position, bool isConstant)
        {
            if (!TryIdentifier(out var varName))
                throw NameExpected();
            var typeName = TryToken(TokenKind.Colon) ? ParseTypeBeforeEqual() : "";
            var variable = At(position, new ASTDefineVar(varName, typeName) { IsConstant = isConstant });
            if (TryToken(TokenKind.Operator, "="))
            {
                SkipEOL();
                if (!TryExpression(out ASTNode? expr))
                    throw new ExpressionExpectedException();
                variable.InitialValue = expr;
            }
            else if (isConstant)
                throw new ParsingException($"A constant needs a value: 'let {varName} = ...'.");
            else if (typeName == "")
                throw IsToken(TokenKind.Comma) ? new ParsingException($"Each variable has its own value or type, for example '{varName}: int, ...'.") 
                    : new MissingTypeException();
            return variable;
        }

        private bool TryFunction([NotNullWhen(true)] out ASTFunction? function)
        {
            if (IsToken(TokenKind.Identifier) && Tokens[_index].ToString() == "any" && IsToken(TokenKind.Identifier, _index + 1))
            {
                function = ParseGenericFunction();
                return true;
            }

            var position = CurrentPosition;
            if (!TryKeyword("func"))
            {
                function = null;
                return false;
            }

            List<Parameter> parameters = [];
            var withoutParameters = TryToken(TokenKind.Void);
            if (!withoutParameters && TryParameter(out var firstParam))
                parameters.Add(firstParam);

            if (!TryToken(TokenKind.SingleQuote))
                throw new FunctionNameExpected();
            if (!TryIdentifier(out var funcName) &&
                !TryDefinedOperator(out funcName))
                throw IsToken(TokenKind.Keyword) ? NameExpected() : new FunctionNameExpected();
            ExpectToken(TokenKind.SingleQuote);

            // 'native' can also be the name of a parameter.
            if (parameters.Count > 0 && !(IsToken(TokenKind.Identifier) && Tokens[_index].ToString() == "native"
                && !IsToken(TokenKind.Colon, _index + 1)))
                parameters.AddRange(ParseParameters());

            var returnTypeName = TryToken(TokenKind.SingleArrow) ? ParseReturnType() : "";

            function = At(position, new ASTFunction(funcName, [.. parameters], returnTypeName: returnTypeName));
            if (TryToken(TokenKind.Identifier, "native"))
            {
                function.IsNativeDeclaration = true;
                return true;
            }
            SkipEOL();
            if (TryToken(TokenKind.DoubleArrow))
            {
                SkipEOL();
                if (!TryInstruction(out var body))
                    throw new InstructionExpectedException();
                function.Body = body;
            }
            else if (IsToken(TokenKind.Pipe) && parameters.Count > 0)
            {
                var subject = At(position, new ASTReadVar(parameters[0].Name));
                function.Body = At(position, new ASTMatch(subject, ParseCases(), IsFunctionBody: true));
            }
            else
            {
                if (!TryBlock(out var body))
                    throw new FunctionBodyExpected();
                function.Body = body;
            }
            return true;
        }

        /// <summary>
        /// Generic function: "any T, U like type func ..."
        /// </summary>
        private ASTFunction ParseGenericFunction()
        {
            _index++;
            List<FreeType> freeTypes = [];
            do
            {
                SkipEOL();
                var position = CurrentPosition;
                if (!TryIdentifier(out var name))
                    throw new ParsingException("Expecting the name of a type that can be anything, for example 'any T'.");
                if (freeTypes.Any(t => t.Name == name))
                    throw new ParsingException($"The type '{name}' is several times after 'any'.", position);
                CheckFreeName(name, position);
                freeTypes.Add(new FreeType(name, TryToken(TokenKind.Identifier, "like") ? ParseSingleType() : null));
            } while (TryToken(TokenKind.Comma));
            SkipEOL();
            if (!IsKeyword("func"))
                throw new ParsingException($"Expecting 'func' after 'any {string.Join(", ", freeTypes)}'.");

            var start = _index;
            var outerChoice = _typeChoice;
            // they hide the ones of an outer function
            _typeChoice = outerChoice.Where(c => !freeTypes.Any(t => t.Name == c.Key)).ToDictionary();
            var choiceHere = _typeChoice;
            TryFunction(out var function);
            _typeChoice = outerChoice;
            function!.Generic = new GenericHeader([.. freeTypes], choice =>
            {
                var parser = MakeCopy(Text, start, choiceHere.Concat(choice).ToDictionary());
                parser.TryFunction(out var instance);
                return instance!;
            });
            return function;
        }

        /// <summary>
        /// Checks that the name of a free type is not the one of a type of a module, as its real name is different
        /// </summary>
        private void CheckFreeName(string name, int position)
        {
            if (File?.FindType(name) is string type && type != Tokenizer.ToName(name))
                throw new ParsingException($"'{name}' is already the name of a type. Choose another name for the one that can be anything.", position);
        }

        private bool TryBlock([NotNullWhen(true)] out ASTBlock? block)
        {
            var position = CurrentPosition;
            if (!TryToken(TokenKind.OpenBrace))
            {
                block = null;
                return false;
            }
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
            _blockDepth++;
            SkipEOL();
            List<ASTNode> instructions = [];
            while (!TryToken(TokenKind.CloseBrace))
            {
                if (!TryInstructionOrDefinition(out var instruction))
                    throw UnexpectedToken();
                instructions.Add(instruction);
                ParseNextVariables(instruction, instructions);
                if (!IsToken(TokenKind.EndOfLine) && !IsToken(TokenKind.CloseBrace))
                    throw UnexpectedToken();
                SkipEOL();
            }
            _blockDepth--;
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            block = At(position, new ASTBlock([.. instructions]));
            return true;
        }

        private bool IsKeyword(string keyword) => IsKeyword(keyword, _index);

        private bool IsKeyword(string keyword, int index)
            => IsToken(TokenKind.Keyword, index) && Tokens[index].ToString() == keyword;

        private bool TryKeyword(string keyword)
        {
            if (IsKeyword(keyword))
            {
                _index++;
                return true;
            }
            else
                return false;
        }

        /// <summary>
        /// Parameter of a function: "name: type", "_: type" if it is not used, or a pattern having the type of each value
        /// </summary>
        private bool TryParameter([NotNullWhen(true)] out Parameter? parameter)
        {
            var position = CurrentPosition;
            if (IsToken(TokenKind.Capture))
                throw new ParsingException($"The name of a parameter is written without '@' when it is not inside a pattern: '{Tokens[_index].ToString()[1..]}: type'.");
            if (IsToken(TokenKind.Tag) || IsToken(TokenKind.OpenBracket) || IsToken(TokenKind.OpenRecord))
            {
                if (!TryPattern(out var pattern))
                    throw new ParsingException("Pattern expected.");
                var untyped = FindUntyped(pattern);
                if (untyped != null)
                    throw new ParsingException((untyped is ComparisonPattern ? "Expecting a name and a type" : $"The type of '{untyped}' is needed") 
                        + ", as the parameters tell the types that a function accepts: "
                        + $"'{(untyped is CapturePattern ? untyped : untyped is AnyPattern ? "_" : "@name")}: type'.", untyped.Position);
                if (pattern is TypePattern)
                    throw new ParsingException("Write a parameter without brackets: 'name: type'.", position);
                parameter = new Parameter("", pattern.FindTypeName()!, pattern);
                return true;
            }

            var isUnused = TryToken(TokenKind.AnyValue);
            var name = "";
            if (!isUnused && !TryIdentifier(out name))
            {
                if (IsToken(TokenKind.Keyword) && IsToken(TokenKind.Colon, _index + 1))
                    throw NameExpected();
                parameter = null;
                return false;
            }
            if (!TryToken(TokenKind.Colon))
                throw new MissingTypeException();
            var typeName = ParseChoiceType();
            parameter = new Parameter(name ?? "", typeName, isUnused ? new TypePattern(null, typeName) { Position = position } : null);
            return true;
        }

        /// <summary>
        /// First value of a pattern without a type, or null if there is none
        /// </summary>
        private static Pattern? FindUntyped(Pattern pattern)
            => pattern is CapturePattern or AnyPattern or ComparisonPattern ? pattern
                : pattern.Items.Select(FindUntyped).FirstOrDefault(p => p != null);

        /// <summary>
        /// Position after what looks like a pattern containing other ones: "(...)", "{. ... }", "#tag (...)", "#tag @name". 
        /// It is null if it does not start like one.
        /// </summary>
        private int? SkipPattern(int index)
        {
            var start = index;
            while (IsToken(TokenKind.Tag, index))
                index++;
            if (index > start && (IsToken(TokenKind.Capture, index) || IsToken(TokenKind.AnyValue, index)))
                return index + 1;
            if (!IsToken(TokenKind.OpenBracket, index) && !IsToken(TokenKind.OpenRecord, index))
                return index > start ? index : null;
            return FindClosing(index) + 1;
        }

        private static bool IsOpening(TokenKind kind)
            => kind is TokenKind.OpenBracket or TokenKind.OpenSquareBracket or TokenKind.OpenBrace or TokenKind.OpenRecord;
        private static bool IsClosing(TokenKind kind)
            => kind is TokenKind.CloseBracket or TokenKind.CloseSquareBracket or TokenKind.CloseBrace;

        /// <summary>
        /// Whether there is a lambda at the current position. "#tag @x => x" is a tag containing a lambda.
        /// </summary>
        private bool IsLambda()
        {
            if (IsToken(TokenKind.Capture))
                return true;
            if (IsToken(TokenKind.AnyValue))
                return IsToken(TokenKind.DoubleArrow, _index + 1) || IsToken(TokenKind.Semicolon, _index + 1) || IsToken(TokenKind.Colon, _index + 1);
            if (IsToken(TokenKind.Void))
                return IsToken(TokenKind.DoubleArrow, _index + 1);
            if (SkipPattern(_index) is not int end || !IsClosing(Tokens[end - 1].Kind))
                return false;
            if (IsToken(TokenKind.DoubleArrow, end))
                return true;
            if (!IsToken(TokenKind.Semicolon, end))
                return false;

            // several parameters or several arguments: "(@a, @b); @c => ..." or "(a); @c => ..."
            var capture = Tokens.FindIndex(_index, end - _index, t => t.Kind is TokenKind.Capture or TokenKind.AnyValue);
            if (capture < 0 || IsToken(TokenKind.DoubleArrow, capture + 1))
                return false;
            var start = _index;
            var outerPosition = _lambdaPatternPosition;
            try
            {
                return TryPattern(out _) && _index == end;
            }
            catch (ParsingException)
            {
                return false;
            }
            finally
            {
                _lambdaPatternPosition = outerPosition;
                _index = start;
            }
        }

        /// <summary>
        /// Name of a type, "type-name" for a generic type, "[type]" for a list, "[type -> type]" for a dictionary, "(type, type)" for a tuple, "(type => type)" for a function 
        /// "(type | type)" for a choice, "{. name: type }" for a record or "#tag type". It can be followed by "^2" to have it twice in a tuple, 
        /// by "?" if the value is optional.
        /// </summary>
        private bool TryTypeName([NotNullWhen(true)] out string? typeName)
        {
            if (!TryTypeAlone(out typeName))
                return false;
            while (true)
            {
                if (TryToken(TokenKind.Operator, Operations.Exponentiation))
                {
                    var position = CurrentPosition;
                    if (!TryToken(TokenKind.Number, out string number) || !int.TryParse(number, out var count) || count is < 2 or > 100)
                        throw new ParsingException("Expecting the number of values after '^', from 2 to 100.", position);
                    typeName = Types.TupleTypeDef.NameFor(Enumerable.Repeat(typeName, count));
                }
                else if (TryToken(TokenKind.Operator, Types.OutcomeTypeDef.OptionalSuffix))
                {
                    typeName = Types.TypeName.WithSuffix(typeName, Types.OutcomeTypeDef.OptionalSuffix);
                    if (IsToken(TokenKind.Operator) && Tokens[_index].ToString() == Types.OutcomeTypeDef.OptionalSuffix)
                        throw new ParsingException("A type can only have one '?'.");
                }
                else if (TryToken(TokenKind.Operator, "-"))
                {
                    if (!TryTypeAlone(out var next))
                        throw new MissingTypeException();
                    typeName = Types.TypeName.ToArgument(typeName) + "-" + Types.TypeName.ToArgument(next);
                }
                else
                    return true;
            }
        }

        private bool TryTypeAlone([NotNullWhen(true)] out string? typeName)
        {
            var defined = _definedType;
            _definedType = null;
            if (TryToken(TokenKind.OpenSquareBracket))
            {
                var elementTypeName = ParseDelimitedType(isKeyAllowed: true);
                typeName = TryToken(TokenKind.SingleArrow) ? Types.DictionaryTypeDef.NameFor(elementTypeName, ParseDelimitedType())
                    : Types.ListTypeDef.NameFor(elementTypeName);
                ExpectToken(TokenKind.CloseSquareBracket);
            }
            else if (IsToken(TokenKind.OpenRecord))
                typeName = ParseRecordType(defined);
            else if (TryToken(TokenKind.OpenBracket))
            {
                typeName = ParseTypeInBrackets();
                ExpectToken(TokenKind.CloseBracket);
            }
            else if (TryToken(TokenKind.Tag, out string tag))
                typeName = Types.TagTypeDef.NameFor(tag[1..], ParseTagContentType());
            else if (TryName(out typeName))
                typeName = _typeChoice.GetValueOrDefault(typeName) ?? File?.FindType(typeName) ?? Tokenizer.ToName(typeName);
            else
                return false;
            return true;
        }

        /// <summary>
        /// Parses "type; type -> type" for a function, "type, type" for a tuple, "type | type" for a choice, or just a type
        /// </summary>
        private string ParseTypeInBrackets()
        {
            List<string> types = [];
            do
                types.Add(ParseDelimitedType());
            while (TryToken(TokenKind.Comma));
            return types.Count == 1 ? types[0] : Types.TupleTypeDef.NameFor(types);
        }

        /// <summary>
        /// Type between delimiters, so that a function type does not need brackets: "type; type => type"
        /// </summary>
        /// <param name="isKeyAllowed">Whether it can be the type of the keys of a dictionary, followed by "->"</param>
        private string ParseDelimitedType(bool isKeyAllowed = false)
        {
            List<string> parameters = [];
            var hasChoice = false;
            if (!TryToken(TokenKind.Void))
            {
                do
                {
                    parameters.Add(ParseChoiceType(out var isChoice));
                    hasChoice |= isChoice;
                } while (TryToken(TokenKind.Semicolon));
                if (parameters.Count == 1 && !IsToken(TokenKind.DoubleArrow) && (isKeyAllowed || !IsToken(TokenKind.SingleArrow)))
                    return parameters[0];
            }
            if (IsToken(TokenKind.SingleArrow))
                throw new ParsingException("The type of a function is written with '=>', for example '(int => bool)'.", CurrentPosition);
            var position = CurrentPosition;
            ExpectToken(TokenKind.DoubleArrow);
            var returned = ParseSingleType();
            if (hasChoice || IsToken(TokenKind.Pipe))
                throw new ParsingException("Brackets are needed to have both '|' and '=>', for example '(int | string) => int' or 'int | (string => int)'.", position);
            if (IsToken(TokenKind.DoubleArrow))
                throw new ParsingException("Brackets are needed to have several '=>', for example 'int => (int => int)' for a function that returns a function.", CurrentPosition);
            return Types.FunctionTypeDef.NameFor(parameters, returned);
        }

        /// <summary>
        /// Type of a variable, before the equal sign
        /// </summary>
        private string ParseTypeBeforeEqual()
        {
            var type = IsToken(TokenKind.Void) ? "" : ParseChoiceType();
            CheckNoFunctionType();
            return type;
        }

        /// <summary>
        /// Checks that it is not a function type without brackets, as it is hard to read next to an equal sign
        /// </summary>
        private void CheckNoFunctionType()
        {
            if (IsToken(TokenKind.DoubleArrow) || IsToken(TokenKind.SingleArrow) || IsToken(TokenKind.Semicolon) || IsToken(TokenKind.Void))
                throw new ParsingException("The type of a function is in brackets here, for example '(int => bool)'.", CurrentPosition);
        }

        /// <summary>
        /// Type or choice without brackets: "type | type"
        /// </summary>
        private string ParseChoiceType() => ParseChoiceType(out _);
        private string ParseChoiceType(out bool isChoice)
        {
            List<string> types = [];
            do
                types.Add(ParseSingleType());
            while (TryToken(TokenKind.Pipe));
            isChoice = types.Count > 1;
            return isChoice ? Types.TagTypeDef.NameForChoice(types) : types[0];
        }

        /// <summary>
        /// Type or choice that a function returns. As it can contain "|", there cannot be a case on the same line.
        /// </summary>
        private string ParseReturnType()
        {
            var start = _index;
            var type = "";
            try
            {
                type = ParseChoiceType();
            }
            catch (MissingTypeException) when (Tokens.Skip(start).Take(_index - start).Any(t => t.Kind == TokenKind.Pipe)) { }
            if (type == "" || IsToken(TokenKind.SingleArrow))
                throw new ParsingException("After the type that is returned, '|' adds another type. Write the cases on the next line.", CurrentPosition);
            return type;
        }

        private string ParseSingleType()
            => TryTypeName(out var name) ? name : throw new MissingTypeException();

        /// <summary>
        /// Name of something that is already defined, possibly in a module: "draw", "shape::draw"
        /// </summary>
        private bool TryName([NotNullWhen(true)] out string? name)
        {
            var position = CurrentPosition;
            if (!TryToken(TokenKind.Identifier, out name))
                return false;
            CheckNameInModule(name, position);
            return true;
        }

        /// <summary>
        /// Name that is defined here, or which is not related to a module such as the one of a field
        /// </summary>
        private bool TryIdentifier([NotNullWhen(true)] out string? identifier)
        {
            if (IsToken(TokenKind.Identifier) && ModuleName.IsQualified(Tokens[_index].ToString()))
                throw new ParsingException($"'{Tokens[_index]}' is what is defined in a module. Here, write a name without '{ModuleName.Separator}'.", CurrentPosition);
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
            if (_index < Tokens.Count && (Tokens[_index].Kind == TokenKind.Operator
                || Tokens[_index].Kind == TokenKind.Keyword && Tokens[_index].ToString() is Operations.IntDivision or Operations.Modulo))
            {
                opName = Tokens[_index].ToString();
                if (possibilities == null ||
                    possibilities.Contains(ModuleName.Split(opName).Name))
                {
                    CheckNameInModule(opName, CurrentPosition);
                    _index++;
                    return true;
                }
            }
            opName = null;
            return false;
        }

        /// <summary>
        /// Operator that is defined here, so it cannot be in a module
        /// </summary>
        private bool TryDefinedOperator([NotNullWhen(true)] out string? name)
        {
            name = null;
            return IsToken(TokenKind.Operator) && ModuleName.IsQualified(Tokens[_index].ToString()) ? false : TryOperator(out name, _definableOperators);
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
            else if (_index == _lambdaEnd)
                throw UnexpectedToken();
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
            if (!TryExcept(out expr))
                return false;
            if (!IsToken(TokenKind.Assignment))
                return true;

            // "a[key] default 0 += 1", "a[key] require += 1"
            var reading = (expr is ASTCall { FunctionName: "default", Parameters.Length: 2 } or ASTRequire) && expr.GetSubNode(0) is ASTIndex ? expr : null;
            List<ElementAccess> path = [];
            var target = reading == null ? expr : expr.GetSubNode(0);
            while (target is ASTIndex or ASTField)
            {
                path.Insert(0, target is ASTField field ? new(field.FieldName, null) : new(null, target.GetSubNode(1)));
                target = target.GetSubNode(0);
            }
            if (target is not ASTReadVar read)
                throw new LeftSideCannotBeAssignedException();
            var operatorPosition = CurrentPosition;
            var assignment = Tokens[_index].ToString();
            var operation = assignment[..^1]; // "+=" applies "+", ":=" just assigns
            if (operation != ":" && operation != Operations.BitAnd && operation != Operations.Piping && !_definableOperators.Contains(operation))
                throw UnexpectedToken();
            if (reading != null && operation == ":")
                throw new ParsingException($"':=' replaces the value without reading it, so '{reading.CalledFunctionName}' has no use.", operatorPosition);
            _index++;
            SkipEOL();
            if (operation == Operations.Piping)
            {
                // "a \= f" is "a := a \ f"
                var pipeStart = new ASTPipeStart();
                var result = ParsePipes(ParseFunctionAfterPipe(path.Count == 0 ? read : pipeStart));
                expr = path.Count == 0 ? At(position, new ASTWriteVar(read.VarName, result))
                    : At(operatorPosition, new ASTWriteElement(read.VarName, [.. path], assignment, result) 
                        { Reading = reading, PipeStart = pipeStart });
                return true;
            }
            if (!TryInnerExpression(out var assignedValue))
                throw new ExpressionExpectedException();
            if (path.Count > 0)
            {
                expr = At(operatorPosition, new ASTWriteElement(read.VarName, [.. path], assignment, assignedValue) { Reading = reading });
                return true;
            }
            if (operation == Operations.BitAnd)
                assignedValue = At(operatorPosition, new ASTLogical(read, assignedValue, IsAnd: true));
            else if (operation != ":")
                assignedValue = At(operatorPosition, new ASTCall(operation, [read, assignedValue]));
            expr = At(position, new ASTWriteVar(read.VarName, assignedValue));
            return true;
        }

        // Like else, the alternative ends before a pipe. The pipe uses either result.
        private bool TryExcept([NotNullWhen(true)] out ASTNode? expr)
        {
            if (!TryTernary(out expr))
                return false;
            while (_pipeAllowed && !_isElse)
            {
                var before = _index;
                SkipEOL();
                var position = CurrentPosition;
                if (!TryKeyword("except"))
                {
                    _index = before;
                    break;
                }
                SkipEOL();
                string? name = null;
                if (TryToken(TokenKind.Capture, out var capture))
                {
                    name = capture[1..];
                    SkipEOL();
                    if (!IsToken(TokenKind.OpenBrace))
                        throw new ParsingException("After 'except @message', write a block between braces.", CurrentPosition);
                }
                var handler = ParseBranch(isElse: true);
                expr = ParsePipes(At(position, new ASTProtect(expr, handler, name)));
                if (_casesAllowed && ParseCases() is { Length: > 0 } cases)
                    expr = At(position, new ASTMatch(expr, cases));
            }
            return true;
        }

        private bool TryTernary([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryPipe(out expr))
                return false;
            if (!TryToken(TokenKind.Operator, "?"))
            {
                if (_casesAllowed)
                {
                    var cases = ParseCases();
                    if (cases.Length > 0)
                        expr = At(position, new ASTMatch(expr, cases));
                }
                return true;
            }

            var start = _index;
            var yesBody = ParseBranch(isElse: false);
            var beforeElse = _index;
            SkipEOL();
            if (TryKeyword("else"))
            {
                // "return" and ":=" have no value, so the pipe clearly applies to what follows them
                if (yesBody is not (ASTReturn or ASTWriteVar or ASTWriteElement)
                    && FindPipe(start, beforeElse) is int pipe)
                {
                    _index = pipe;
                    throw new ParsingException("A pipe before 'else' needs brackets or braces around the branch.");
                }
                expr = At(position, new ASTIfElse(expr, yesBody, ParseBranch(isElse: true)));
                expr = ParsePipes(expr);
            }
            else
            {
                _index = beforeElse; // the end of line separates instructions
                expr = At(position, new ASTIf(expr, yesBody));
            }
            return true;
        }

        /// <summary>
        /// Expression that is part of something without value, like the one after "return". 
        /// So a pipe applies to it, even after "else".
        /// </summary>
        private bool TryInnerExpression([NotNullWhen(true)] out ASTNode? expr)
        {
            var isElse = _isElse;
            _isElse = false;
            var found = TryExpression(out expr);
            _isElse = isElse;
            return found;
        }

        private bool IsPipe(int index)
            => IsToken(TokenKind.Operator, index) && Tokens[index].ToString() == Operations.Piping;

        /// <summary>
        /// Position of the first pipe outside of brackets and braces, or null if there is none
        /// </summary>
        private int? FindPipe(int start, int end)
        {
            var depth = 0;
            for (int i = start; i < end; i++)
            {
                if (IsOpening(Tokens[i].Kind))
                    depth++;
                else if (IsClosing(Tokens[i].Kind))
                    depth--;
                else if (depth == 0 && IsPipe(i))
                    return i;
            }
            return null;
        }

        private ASTNode ParseBranch(bool isElse = false)
        {
            var allowed = (_casesAllowed, _isElse);
            (_casesAllowed, _isElse) = (false, isElse);
            SkipEOL();
            if (!TryInstruction(out var branch))
                throw new InstructionExpectedException();
            (_casesAllowed, _isElse) = allowed;
            return branch;
        }

        /// <summary>
        /// Pipe calls: "a \ f b" is "(a) f b". The pipe can start a new line.
        /// </summary>
        private bool TryPipe([NotNullWhen(true)] out ASTNode? expr)
        {
            if (TryBlock(out var block))
                expr = block;
            else if (!TryNot(out expr))
                return false;
            expr = ParsePipes(expr);
            return true;
        }

        private ASTNode ParsePipes(ASTNode expr)
        {
            while (_pipeAllowed && !_isElse)
            {
                var beforePipe = _index;
                SkipEOL();
                if (!TryToken(TokenKind.Operator, Operations.Piping))
                {
                    _index = beforePipe;
                    return expr;
                }
                SkipEOL();
                var position = CurrentPosition;
                if (TryKeyword("catch"))
                {
                    expr = At(position, new ASTProtect(expr));
                    continue;
                }
                if (IsKeyword("except"))
                    throw new ParsingException("Write 'except' without a pipe.", position);
                if (IsKeyword("loop"))
                    throw new ParsingException("Write 'loop' without a pipe.", position);
                expr = ParseFunctionAfterPipe(expr);
            }
            return expr;
        }

        private ASTNode ParseFunctionAfterPipe(ASTNode value)
        {
            if (IsKeyword(ASTWith.Name))
                return ParseWith(value);
            if (!TryCalledFunction(out var called))
                throw new FunctionNameExpected();
            return MakeCall(called, [value, .. ParseArguments(called.Name)]);
        }

        private const string WithExample = "write for example 'a with .age = 37' or 'a with {. name = \"Ada\", age = 37 }'.";

        /// <summary>
        /// Changes to a copy of a record: "with .name = value" or "with {. name = value, name += value }". 
        /// Without braces, the value stops before a pipe, as the body of a lambda.
        /// </summary>
        private ASTWith ParseWith(ASTNode record)
        {
            var position = CurrentPosition;
            TryKeyword(ASTWith.Name);
            if (IsToken(TokenKind.OpenRecord))
            {
                var changes = ParseFieldValues(ParseChange);
                if (changes.Count == 0)
                    throw new ParsingException($"There is no field to change: {WithExample}", position);
                if (TryName(out var next))
                    throw MissingPipe(ASTWith.Name, next, Tokens[_index - 1].Start);
                return At(position, new ASTWith(record, [.. changes.Select(c => new[] { c.Name })], 
                    [.. changes.Select(c => c.Field.Operator)], [.. changes.Select(c => c.Field.Value)], IsBetweenBraces: true));
            }

            List<string> path = [];
            while (TryToken(TokenKind.Dot))
                path.Add(ParseFieldAfterDot());
            if (path.Count == 0)
                throw new ParsingException($"The fields to change are expected after 'with': {WithExample}");
            var operation = ParseChange();
            SkipEOL();
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed) = (false, false);
            if (!TryTernary(out var value))
                throw new ExpressionExpectedException();
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            if ((IsToken(TokenKind.Comma) || IsToken(TokenKind.Semicolon)) && IsToken(TokenKind.Dot, _index + 1))
                throw new ParsingException("To change several fields, use braces, for example 'a with {. name = \"Ada\", age = 37 }'.");
            return At(position, new ASTWith(record, [[.. path]], [operation], [value], IsBetweenBraces: false));
        }

        /// <summary>
        /// What is before the new value of a field when copying a record: "=", or "+=" to calculate from the current value
        /// </summary>
        /// <returns>Operation, or an empty string</returns>
        private string ParseChange()
        {
            if (TryToken(TokenKind.Operator, "="))
                return "";
            if (IsToken(TokenKind.Assignment) && Tokens[_index].ToString()[..^1] is var operation
                && (operation == Operations.BitAnd || _definableOperators.Contains(operation)))
            {
                _index++;
                return operation;
            }
            throw new ParsingException("The new value is written after '=', for example 'a with .age = 37', or after an operation such as '+='.");
        }

        /// <summary>
        /// The word "not" applies to everything after it, contrary to "!" which only applies to the next value
        /// </summary>
        private bool TryNot([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryKeyword(Operations.BitNegationWeak))
                return TryOr(out expr);
            if (!TryNot(out var operand))
                throw new RightOperandExpectedException();
            expr = At(position, new ASTCall(Operations.BitNegationWeak, [operand]));
            return true;
        }

        private bool TryOr([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryAnd(out expr))
                return false;
            while (true)
            {
                if (TryKeyword(Operations.Or))
                    expr = At(position, new ASTLogical(expr, ParseLogicalOperand(TryAnd), IsAnd: false));
                else if (TryKeyword(Operations.Xor))
                    expr = At(position, new ASTCall(Operations.Xor, [expr, ParseLogicalOperand(TryAnd)]));
                else
                    return true;
            }
        }

        private bool TryAnd([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (!TryComparison(out expr))
                return false;
            while (TryToken(TokenKind.Operator, Operations.BitAnd))
                expr = At(position, new ASTLogical(expr, ParseLogicalOperand(TryComparison), IsAnd: true));
            return true;
        }

        private ASTNode ParseLogicalOperand(TryLevelHandler nextLevel)
        {
            SkipEOL();
            var position = CurrentPosition;
            if (TryKeyword(Operations.BitNegationWeak))
                throw new ParsingException("'not' applies to everything after it: "
                    + "use '!' or put brackets around it.", position);
            if (!nextLevel(out var operand))
                throw new RightOperandExpectedException();
            return operand;
        }

        delegate bool TryLevelHandler([NotNullWhen(true)] out ASTNode? expr);

        /// <summary>
        /// Operators that can be used in expressions and overloaded with functions
        /// </summary>
        private static readonly string[] _definableOperators = 
            [.. (Operations.Exponentiation + " " + Operations.Multiplication + " " + Operations.Addition + " " + Operations.Concat + " " + Operations.Comparison).Split(' ')];

        private bool TryComparison([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, Operations.ComparisonOperators, TryConcat);
        }

        private readonly string[] _concatOperators = Operations.Concat.Split(' ');
        private bool TryConcat([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, _concatOperators, TryRange);
        }

        private readonly string[] _rangeOperators = Operations.Range.Split(' ');
        private bool TryRange([NotNullWhen(true)] out ASTNode? expr)
        {
            return TryBinaryOperator(out expr, _rangeOperators, TryAddition);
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
        /// Calls: "() f", "a f" or "a f b; c". Nested calls need brackets except for "() f".
        /// The function can be negated: "a !f" is "!(a f)".
        /// </summary>
        private bool TryCall([NotNullWhen(true)] out ASTNode? expr) => TryCall(null, out expr);

        /// <param name="outerFunction">Function having this call as an argument, without brackets</param>
        private bool TryCall(string? outerFunction, [NotNullWhen(true)] out ASTNode? expr)
        {
            var start = _index;
            if (IsLambda())
            {
                expr = ParseLambda();
                return true;
            }
            if (TryToken(TokenKind.Void))
            {
                if (TryCalledFunction(out var function))
                {
                    // there is no argument, so the next name is another function: "() f g" is "(() f) g"
                    expr = MakeCall(function, []);
                    if (IsKeyword(ASTWith.Name))
                        expr = ParseWithInside(outerFunction, expr);
                    else if (TryCalledFunction(out var next))
                    {
                        var arguments = ParseArguments(next.Name);
                        CheckAmbiguousCall(outerFunction, next, arguments);
                        CheckMissingPipe(next.Name, arguments);
                        expr = MakeCall(next, [expr, .. arguments]);
                    }
                    else if (ParseArguments(function.Name).Length > 0)
                        throw new ParsingException($"'() {function.Name}' is a call without parameters.", function.Position);
                    CheckPowerOfCall(function.Name);
                    return true;
                }
                _index = start;
            }

            var position = CurrentPosition;
            if (TryToken(TokenKind.Tag, out string tag))
            {
                expr = At(position, new ASTTag(tag[1..], TryArgument(tag, out var content) ? content : null));
                return true;
            }

            if (!TryUnary(out expr))
                return false;
            if (IsKeyword(ASTWith.Name))
                expr = ParseWithInside(outerFunction, expr);
            else if (TryCalledFunction(out var called))
            {
                var arguments = ParseArguments(called.Name);
                CheckAmbiguousCall(outerFunction, called, arguments);
                CheckMissingPipe(called.Name, arguments);
                expr = MakeCall(called, [expr, .. arguments]);
                CheckPowerOfCall(called.Name);
                if (arguments.Length == 0)
                    CheckMinusAfterCall();
            }
            return true;
        }

        private ASTWith ParseWithInside(string? outerFunction, ASTNode record)
        {
            CheckAmbiguousCall(outerFunction, (ASTWith.Name, CurrentPosition, false, null), []);
            return ParseWith(record);
        }

        /// <summary>
        /// Position of the pattern being parsed as the parameter of a lambda, or -1
        /// </summary>
        private int _lambdaPatternPosition = -1;

        /// <summary>
        /// Position of the last "loop" that ended the body of a lambda without braces, or -1
        /// </summary>
        private int _lambdaEnd = -1;

        /// <summary>
        /// Function without name: "@a; @b => body" or "(@a, @b) => body". The body stops before a pipe, a case or a loop.
        /// </summary>
        private ASTLambda ParseLambda()
        {
            var position = CurrentPosition;
            // the pattern of the parameter is an expression, like "(x) => ..."
            if (_lambdaPatternPosition == position)
                throw new ParsingException("The parameter of a lambda starts with '@', for example '@x => x + 1'.", position);
            List<Parameter> parameters = [];
            if (!TryToken(TokenKind.Void))
                do
                {
                    Pattern? pattern = null;
                    var parameterPosition = CurrentPosition;
                    if (!TryToken(TokenKind.Capture, out string capture) && !TryToken(TokenKind.AnyValue))
                    {
                        var outerPosition = _lambdaPatternPosition;
                        _lambdaPatternPosition = parameterPosition;
                        if (SkipPattern(_index) == null || !TryPattern(out pattern))
                            throw new ExpectedTokenException(TokenKind.Capture);
                        _lambdaPatternPosition = outerPosition;
                        parameters.Add(new Parameter("", pattern.FindTypeName() ?? "", pattern));
                        continue;
                    }
                    var typeName = TryToken(TokenKind.Colon) ? ParseChoiceType() : "";
                    if (capture == "")
                        pattern = At(parameterPosition, typeName == "" ? new AnyPattern() : new TypePattern(null, typeName));
                    parameters.Add(new Parameter(capture == "" ? "" : capture[1..], typeName, pattern));
                } while (TryToken(TokenKind.Semicolon));
            if (IsToken(TokenKind.SingleArrow))
                throw new ParsingException("'@key -> @value' is only for the instructions of a loop. A function receives the pair: '(@key, @value) => ...'.");
            ExpectToken(TokenKind.DoubleArrow);
            SkipEOL();

            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed) = (false, false);
            var hasBraces = IsToken(TokenKind.OpenBrace);
            if (!TryBlockOrInstruction(out var body))
                throw new InstructionExpectedException();
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            if (!hasBraces && IsKeyword("loop"))
                _lambdaEnd = _index;
            return At(position, new ASTLambda([.. parameters], body));
        }

        /// <summary>
        /// Name of a function after a value, or field containing one, preceded by "!" to have the opposite of its result
        /// </summary>
        private bool TryCalledFunction(out (string Name, int Position, bool Negated, ASTNode? Field) function)
        {
            var start = _index;
            var negated = TryToken(TokenKind.Operator, Operations.BitNegationStrong);
            var position = CurrentPosition;
            if (TryName(out var name))
            {
                ASTNode? field = null;
                while (IsToken(TokenKind.Dot))
                {
                    var dotPosition = CurrentPosition;
                    _index++;
                    field = At(dotPosition, new ASTField(field ?? At(position, new ASTReadVar(name)), ParseFieldAfterDot()));
                }
                function = (field?.ToString() ?? name, position, negated, field);
                return true;
            }
            if (TryKeyword(ASTRequire.Name))
            {
                function = (ASTRequire.Name, position, negated, null);
                return true;
            }
            _index = start;
            function = default;
            return false;
        }

        private static ASTNode MakeCall((string Name, int Position, bool Negated, ASTNode? Field) function, ASTNode[] parameters)
        {
            if (function.Name == ASTRequire.Name && parameters.Length is 0 or > 2)
                throw new ParsingException("'require' is written after a value, with at most a message.", function.Position);
            ASTNode call = At<ASTNode>(function.Position, function.Name == ASTRequire.Name
                ? new ASTRequire(parameters[0], parameters.ElementAtOrDefault(1))
                : function.Field != null ? new ASTCallValue(function.Field, parameters)
                : new ASTCall(function.Name, parameters));
            return function.Negated 
                ? At(function.Position, new ASTCall(Operations.BitNegationStrong, [call])) 
                : call;
        }

        /// <summary>
        /// Gives a clear error for "a f g 5" or "a f require", instead of "a f \ g 5" and "a f \ require"
        /// </summary>
        private void CheckMissingPipe(string functionName, ASTNode[] arguments)
        {
            if (arguments.Length == 0 && (IsKeyword(ASTRequire.Name) || IsKeyword(ASTWith.Name)))
                throw MissingPipe(functionName, Tokens[_index].ToString(), CurrentPosition);
            if (arguments is [ASTReadVar next] && !Finished && (Tokens[_index].Kind is TokenKind.Number or TokenKind.String or TokenKind.Codepoint
                or TokenKind.Tag or TokenKind.Capture or TokenKind.AtSign or TokenKind.SingleQuote
                or TokenKind.OpenBracket or TokenKind.OpenRecord or TokenKind.Void
                || new[] { Types.Number.InfinityName, Types.Number.UndefinedName, "yes", "no" }.Any(IsKeyword)))
                throw MissingPipe(functionName, next.VarName, next.Position);
        }

        /// <summary>
        /// "a f -1" would be read as "(a f) - 1", but it looks like "a f (-1)"
        /// </summary>
        private void CheckMinusAfterCall()
        {
            if (!IsToken(TokenKind.Operator, "-") || _index + 1 >= Tokens.Count)
                return;
            var (name, minus, number) = (Tokens[_index - 1], Tokens[_index], Tokens[_index + 1]);
            if (name.Start + name.Length == minus.Start || minus.Start + minus.Length != number.Start || number.Kind == TokenKind.EndOfLine)
                return;
            var shown = number.Kind is TokenKind.Number or TokenKind.Identifier or TokenKind.Keyword ? number.ToString() : "...";
            throw new ParsingException($"'{name} -{shown}' is misleading. Write '{name} - {shown}' to subtract, "
                + $"or '{name} (-{shown})' to give a negative number to the function.", CurrentPosition);
        }

        /// <summary>
        /// "a f ^ 2" would be read as "(a f) ^ 2" whereas "a f b ^ 2" is "a f (b ^ 2)"
        /// </summary>
        private void CheckPowerOfCall(string functionName)
        {
            if (IsToken(TokenKind.Operator) && ModuleName.Split(Tokens[_index].ToString()).Name == Operations.Exponentiation)
                throw new ParsingException($"To apply '^' to the result of '{functionName}', put brackets around the call.", CurrentPosition);
        }

        internal static string DescribeMissingPipe(string functionName, string nextName)
            => $"To apply '{nextName}' to the result of '{functionName}', write '\\' between them: '{functionName} \\ {nextName}'.";

        private static ParsingException MissingPipe(string functionName, string nextName, int position)
            => new(DescribeMissingPipe(functionName, nextName), position);

        /// <summary>
        /// "a f b g" could be "(a f b) g" as well as "a f (b g)", so it has to be written explicitly
        /// </summary>
        private static void CheckAmbiguousCall(string? outerFunction, (string Name, int Position, bool Negated, ASTNode? Field) function, ASTNode[] arguments)
        {
            if (outerFunction == null)
                return;
            if (outerFunction.StartsWith('#'))
                throw new ParsingException($"Put brackets around the content of {outerFunction} to call '{function.Name}' inside it. "
                    + $"To apply '{function.Name}' to the tag, write '\\' before it.", function.Position);
            if (arguments.Length == 0)
                throw new ParsingException($"Put brackets around the argument of '{outerFunction}' to call '{function.Name}' inside it. "
                    + $"To apply '{function.Name}' to the result of '{outerFunction}', write '\\' before it.", function.Position);
            else
                throw new ParsingException($"Both '{outerFunction}' and '{function.Name}' have an argument. To apply '{function.Name}' "
                    + $"to the result of '{outerFunction}', write '\\' before it. Otherwise, put brackets around the argument of '{outerFunction}'.", 
                    function.Position);
        }

        private ASTNode[] ParseArguments(string functionName)
        {
            if (!TryArgument(functionName, out var argument))
                return [];
            List<ASTNode> arguments = [argument];
            while (TryToken(TokenKind.Semicolon))
            {
                if (!TryCall(functionName, out argument))
                    throw new ExpressionExpectedException();
                arguments.Add(argument);
            }
            return [.. arguments];
        }

        /// <summary>
        /// Value after a function or a tag. "a f - b" is a subtraction, a negative argument needs brackets.
        /// </summary>
        private bool TryArgument(string functionName, [NotNullWhen(true)] out ASTNode? argument)
        {
            argument = null;
            return (!IsToken(TokenKind.Operator) || Tokens[_index].ToString() == Operations.BitNegationStrong)
                && TryCall(functionName, out argument);
        }

        private bool TryUnary([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (TryToken(TokenKind.Operator, Operations.BitNegationStrong))
            {
                if (!TryUnary(out var negated))
                    throw new RightOperandExpectedException();
                expr = At(position, new ASTCall(Operations.BitNegationStrong, [negated]));
                return true;
            }
            if (!TryToken(TokenKind.Operator, "-"))
                return TryPower(out expr);

            // "-2 ^ 2" is "-(2 ^ 2)", as in mathematics
            var isPower = _index + 1 < Tokens.Count && Tokens[_index + 1].Kind == TokenKind.Operator 
                && ModuleName.Split(Tokens[_index + 1].ToString()).Name == Operations.Exponentiation;
            if (!isPower && TryToken(TokenKind.Number, out string numberStr))
                expr = At(position, NumberConstant("-" + numberStr, position));
            else if (!isPower && IsKeyword(Types.Number.InfinityName))
            {
                _index++;
                expr = At(position, new ASTSpecialNumber("-" + Types.Number.InfinityName));
            }
            else
            {
                if (!TryUnary(out var operand))
                    throw new RightOperandExpectedException();
                expr = At(position, new ASTCall("-", [operand]));
            }
            return true;
        }

        /// <summary>
        /// "a ^ b", where the exponent can be negative. "a ^ b ^ c" is "a ^ (b ^ c)", as in mathematics.
        /// </summary>
        private bool TryPower([NotNullWhen(true)] out ASTNode? expr)
        {
            if (!TryIndexed(out expr))
                return false;
            var position = CurrentPosition;
            if (TryOperator(out var power, [Operations.Exponentiation]))
            {
                SkipEOL();
                if (!TryUnary(out var exponent))
                    throw new RightOperandExpectedException();
                expr = At(position, new ASTCall(power, [expr, exponent]));
            }
            return true;
        }

        private ASTConst NumberConstant(string text, int position)
        {
            var percentPosition = CurrentPosition;
            if (TryToken(TokenKind.Operator, Operations.Percent))
            {
                // "5 % 2" is written as if it was the remainder
                if (!Finished && Tokens[_index].Kind is TokenKind.Number or TokenKind.OpenBracket)
                    throw MisplacedPercent(percentPosition);
                return new ASTConst(Types.PercentNumber.FromLiteral(text) ?? throw new ParsingException(
                    $"The number {text} cannot be exactly a percentage, which has up to 28 digits.", position));
            }
            if (TryToken(TokenKind.Operator, Operations.Degree))
            {
                if (!Finished && Tokens[_index].Start == percentPosition + 1 && Tokens[_index].ToString() is "C" or "F")
                    throw new ParsingException($"'{Operations.Degree}' is for angles, and there is no type for temperatures.", percentPosition);
                return new ASTConst(Types.AngleNumber.FromLiteral(text) ?? throw new ParsingException(
                    $"The number {text} cannot be exactly an angle, which has up to 28 digits.", position));
            }
            if (text.AsSpan().IndexOfAny(".eE") >= 0)
            {
                if (double.TryParse(text, CultureInfo.InvariantCulture, out var floatValue) 
                    && double.IsFinite(floatValue))
                    return new ASTConst(Value.FromFloat(floatValue)) { Literal = text };
            }
            else if (long.TryParse(text, CultureInfo.InvariantCulture, out var intValue) && Types.Number.IsFinite(intValue))
                return new ASTConst(Value.FromInt(intValue));
            else if (Types.DecimalNumber.FromLiteral(text) is Value largeValue)
                return new ASTConst(largeValue) { Literal = text };
            throw new ParsingException($"Number out of range: {text}", position);
        }

        private static ParsingException MisplacedPercent(int position)
            => new($"'%' only follows a number, like in '20%'. The remainder of a division is written with '{Operations.Modulo}'.", position);

        /// <summary>
        /// Function that reads a field, possibly inside other ones: "@.name", "@.name.name"
        /// </summary>
        private ASTLambda ParseFieldReader()
        {
            var start = CurrentPosition;
            _index++;
            ASTNode body = At(start, new ASTReadVar(ASTLambda.FieldOwner));
            while (IsToken(TokenKind.Dot))
            {
                var position = CurrentPosition;
                _index++;
                body = At(position, new ASTField(body, ParseFieldAfterDot()));
            }
            if (!Finished && Tokens[_index] is var next && (next.Kind is TokenKind.Identifier or TokenKind.OpenSquareBracket
                || next.Kind == TokenKind.Operator && next.ToString() is not (Operations.Piping or "?")))
                throw new ParsingException($"'{body}' only reads a field. To do more, give a name to the value: '@p => p{body.ToString()[1..]} "
                    + (next.Kind == TokenKind.OpenSquareBracket ? "[...]'." : next.Kind == TokenKind.Operator ? $"{next} ...'." 
                    : $"{next}'. To apply '{next}' to the result, write '\\' before it."), CurrentPosition);
            return At(start, new ASTLambda([new Parameter(ASTLambda.FieldOwner, "")], body));
        }

        /// <summary>
        /// Value that can be followed by indexes and fields: "a[i][j]", "a.name"
        /// </summary>
        private bool TryIndexed([NotNullWhen(true)] out ASTNode? expr)
        {
            if (IsToken(TokenKind.AtSign) && IsToken(TokenKind.Dot, _index + 1))
            {
                expr = ParseFieldReader();
                return true;
            }
            if (!TryAtom(out expr))
                return false;
            while (IsToken(TokenKind.OpenSquareBracket) || IsToken(TokenKind.Dot))
            {
                var position = CurrentPosition;
                if (TryToken(TokenKind.Dot))
                {
                    expr = At(position, new ASTField(expr, ParseFieldAfterDot()));
                    continue;
                }
                var indexes = ParseItems();
                if (indexes.Length != 1)
                    throw new ParsingException("Expecting one index.", position);
                expr = At(position, new ASTIndex(expr, indexes[0]));
            }
            if (IsToken(TokenKind.Operator) && Tokens[_index].ToString() == Operations.Percent)
                throw MisplacedPercent(CurrentPosition);
            if (IsToken(TokenKind.Operator) && Tokens[_index].ToString() == Operations.Degree)
                throw new ParsingException("'°' only follows a number, like in '90°'. For something else, multiply it by 1°, like in 'n * 1°'.", CurrentPosition);
            return true;
        }

        /// <summary>
        /// List "[a, b]" or dictionary "[a -> b, c -> d]"
        /// </summary>
        private ASTItems ParseListOrDictionary()
        {
            var items = ParseItems(isKeyAllowed: true, out var hasKeys);
            return hasKeys ? new ASTDictionary(items) : new ASTList(items);
        }

        private ASTNode[] ParseItems() => ParseItems(isKeyAllowed: false, out _);

        /// <summary>
        /// Parses expressions in square brackets, separated by commas or ends of line
        /// </summary>
        /// <param name="isKeyAllowed">Whether each value can be preceded by a key and "->"</param>
        private ASTNode[] ParseItems(bool isKeyAllowed, out bool hasKeys)
        {
            hasKeys = false;
            ExpectToken(TokenKind.OpenSquareBracket);
            var allowed = (_casesAllowed, _pipeAllowed, _isElse);
            (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
            List<ASTNode> items = [];
            SkipEOL();
            if (!IsToken(TokenKind.CloseSquareBracket))
                do
                {
                    SkipEOL();
                    if (IsToken(TokenKind.CloseSquareBracket) && items.Count > 0)
                        break;
                    if (!TryExpression(out var item))
                        throw new ExpressionExpectedException();
                    var position = CurrentPosition;
                    var isKey = isKeyAllowed && TryToken(TokenKind.SingleArrow);
                    if (items.Count > 0 && isKey != hasKeys)
                        throw new ParsingException("Either all the values have a key before '->', or none of them.", position);
                    hasKeys = isKey;
                    items.Add(item);
                    if (isKey)
                    {
                        SkipEOL();
                        if (!TryExpression(out var value))
                            throw new ExpressionExpectedException();
                        items.Add(value);
                    }
                } while (TryToken(TokenKind.Comma) || IsToken(TokenKind.EndOfLine));
            ExpectToken(TokenKind.CloseSquareBracket);
            (_casesAllowed, _pipeAllowed, _isElse) = allowed;
            return [.. items];
        }

        private bool TryAtom([NotNullWhen(true)] out ASTNode? expr)
        {
            var position = CurrentPosition;
            if (TryToken(TokenKind.OpenBracket))
            {
                var allowed = (_casesAllowed, _pipeAllowed, _isElse);
                (_casesAllowed, _pipeAllowed, _isElse) = (true, true, false);
                SkipEOL();
                if (!TryExpression(out expr))
                    throw new ExpressionExpectedException();
                SkipEOL();
                if (IsToken(TokenKind.Comma))
                {
                    List<ASTNode> items = [expr];
                    while (TryToken(TokenKind.Comma))
                    {
                        SkipEOL();
                        if (!TryExpression(out var item))
                            throw new ExpressionExpectedException();
                        items.Add(item);
                        SkipEOL();
                    }
                    expr = At(position, new ASTTuple([.. items]));
                }
                ExpectToken(TokenKind.CloseBracket);
                (_casesAllowed, _pipeAllowed, _isElse) = allowed;
                return true;
            }
            else if (TryToken(TokenKind.Number, out string numberStr))
                expr = NumberConstant(numberStr, position);
            else if (TryToken(TokenKind.Codepoint, out string literal))
            {
                if (!int.TryParse(literal.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var code)
                    || Types.TextFunctions.FromNumber(code) is not Value value)
                    throw new ParsingException($"{literal} is not a valid Unicode scalar value. Use 0 to 55295 or 57344 to 1114111.", position);
                expr = new ASTConst(value) { Literal = literal };
            }
            else if (IsKeyword(Types.Number.InfinityName) || IsKeyword(Types.Number.UndefinedName))
                expr = new ASTSpecialNumber(Tokens[_index++].ToString());
            else if (IsToken(TokenKind.String))
            {
                expr = ParseString(Tokens[_index]);
                _index++;
            }
            else if (TryName(out var varName))
                expr = new ASTReadVar(varName);
            else if (IsToken(TokenKind.OpenSquareBracket))
                expr = ParseListOrDictionary();
            else if (IsToken(TokenKind.OpenRecord))
                expr = ParseRecord();
            else if (TryToken(TokenKind.SingleQuote))
            {
                if (!TryName(out var functionName) && !TryOperator(out functionName, 
                    [.. _definableOperators, Operations.BitNegationStrong]))
                    throw new FunctionNameExpected();
                ExpectToken(TokenKind.SingleQuote);
                expr = new ASTFunctionRef(functionName);
            }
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

        /// <summary>
        /// Parses a string literal, which can contain values in braces when it is between double quotes
        /// </summary>
        private ASTNode ParseString(Token literal)
        {
            if (Tokenizer.IsRawText(Text, literal.Start))
                return new ASTConst(Value.FromString(Tokenizer.ReadRawText(literal.ToString()))) { Literal = literal.ToString() };
            List<string> texts = [];
            List<ASTNode> values = [];
            var text = new StringBuilder();
            var pos = literal.Start + 1;
            var end = literal.Start + literal.Length - 1;
            while (pos < end)
            {
                var c = Text[pos];
                if (c is '"' or '{' or '}' && Text[pos + 1] == c)
                {
                    text.Append(c); // doubled character
                    pos += 2;
                }
                else if (c == '{')
                {
                    var start = pos + 1;
                    Tokenizer.SkipStringValue(Text, ref pos);
                    texts.Add(text.ToString());
                    text.Clear();
                    values.Add(ParseStringValue(start, pos - 1));
                }
                else if (c == '}')
                    throw new ParsingException("Unexpected }, write }} to have a brace in a string.", pos);
                else
                {
                    text.Append(c);
                    pos++;
                }
            }
            if (values.Count == 0)
                return new ASTConst(Value.FromString(text.ToString()));
            texts.Add(text.ToString());
            return new ASTInterpolation([.. texts], [.. values]);
        }

        private ASTNode ParseStringValue(int start, int end)
        {
            // keep the beginning of the program so that positions are the same
            var parser = MakeCopy(Text[..end], 0, _typeChoice);
            return parser.ParseFrom(start, () =>
            {
                parser.SkipEOL();
                if (!parser.TryExpression(out var value))
                    throw new ExpressionExpectedException();
                parser.SkipEOL();
                if (!parser.Finished)
                    throw parser.UnexpectedToken();
                return value;
            });
        }
    }
}

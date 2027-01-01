using Append.Parsing;

namespace Append
{
    /// <summary>
    /// Reads instructions, runs them at once and writes their value
    /// </summary>
    internal class InteractiveConsole(bool optimize)
    {
        private const string Prompt = "> ";
        private const string NextPrompt = ". ";
        private const string Help = """
            Write an instruction to run it, for example:
              1 + 2
              let list = [3, 1, 2]
              list sort '<'
              \ map @x => x * 10      applies to the previous value
              + 5 or previous + 5      the same with an operator

            A name can be defined again. If something is not finished, like after "{",
            the next lines are a part of it. After a case "|", an empty line ends the cases.

              :help       writes this text
              :reset      forgets everything that is defined
              :quit       leaves the console
              Ctrl+C      stops what is running
            """;

        private Session _session = new(optimize);
        private volatile bool _isRunning;
        private string _source = "";

        public void Run()
        {
            Console.CancelKeyPress += (_, e) =>
            {
                // while waiting for an instruction, it leaves the console
                e.Cancel = _isRunning;
                _session.Interrupt();
            };
            _session.OnWarning = Warn;
            Console.WriteLine("Append console. Write :help for help or :quit to leave.");
            while (ReadSource() is string source)
                switch (source.Trim())
                {
                    case ":quit":
                        return;
                    case ":help":
                        Console.WriteLine(Help);
                        break;
                    case ":reset":
                        _session = new Session(optimize) { OnWarning = Warn };
                        break;
                    case "quit" or "exit" or "help" when !_session.HasVariable(source.Trim()):
                        Console.WriteLine($"Write :{(source.Trim() == "help" ? "help" : "quit")} with a colon.");
                        break;
                    case var command when command.StartsWith(':'):
                        Console.WriteLine($"There is no command '{command}'. Write :help to see them.");
                        break;
                    default:
                        RunSource(source);
                        break;
                }
            Console.WriteLine();
        }

        private void Warn(CompileWarning warning) => Console.WriteLine($"warning: {warning.Describe(_source)}");

        private void RunSource(string source)
        {
            _source = source;
            _isRunning = true;
            try
            {
                _session.RunNext(source);
                if (_session.Description != null)
                    Console.WriteLine(_session.Description);
            }
            catch (AppendException e)
            {
                Console.WriteLine(e.Describe(source));
            }
            finally
            {
                _isRunning = false;
            }
        }

        /// <summary>
        /// Reads lines until the instruction is finished
        /// </summary>
        /// <returns>null at the end of the input</returns>
        private static string? ReadSource()
        {
            Console.Write(Prompt);
            var source = Console.ReadLine();
            var emptyLines = 0;
            while (source != null && emptyLines < 2 && ExpectsMore(source, out var isNested) && (emptyLines == 0 || isNested))
            {
                Console.Write(NextPrompt);
                if (Console.ReadLine() is not string line)
                    break;
                emptyLines = string.IsNullOrWhiteSpace(line) ? emptyLines + 1 : 0;
                source += "\n" + line;
            }
            return source?.TrimEnd();
        }

        /// <summary>
        /// Whether the instruction needs other lines, or can have other cases
        /// </summary>
        /// <param name="isNested">Whether something is not closed. An empty line does not end it.</param>
        private static bool ExpectsMore(string source, out bool isNested)
        {
            isNested = false;
            if (string.IsNullOrWhiteSpace(source) || source.TrimStart().StartsWith(':'))
                return false;
            var prefix = Session.FindPrefix(source);
            try
            {
                var depth = 0;
                foreach (var token in Tokenizer.Tokenize(source, 0))
                    depth += token.Kind switch
                    {
                        TokenKind.OpenBrace or TokenKind.OpenBracket or TokenKind.OpenSquareBracket or TokenKind.OpenRecord => 1,
                        TokenKind.CloseBrace or TokenKind.CloseBracket or TokenKind.CloseSquareBracket => -1,
                        _ => 0
                    };
                isNested = depth > 0;
                if (source.TrimEnd().Split('\n')[^1].TrimStart().StartsWith('|'))
                    return true;
                new Parser(prefix + source).Parse();
                return false;
            }
            catch (UnterminatedTextException)
            {
                return isNested = true;
            }
            catch (ParsingException e)
            {
                return e.Position >= prefix.Length + source.TrimEnd().Length;
            }
        }
    }
}

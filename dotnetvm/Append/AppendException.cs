namespace Append
{
    /// <summary>
    /// Error in an Append program, located in its source code when the position is known
    /// </summary>
    public abstract class AppendException(string message, int position = -1) : Exception(message)
    {
        /// <summary>
        /// Index in the source code, or -1 if unknown
        /// </summary>
        public int Position { get; internal set; } = position;

        /// <summary>
        /// Path of the module containing the error, from the folder of the program. It is null if the error is in the program itself.
        /// </summary>
        public string? FileName { get; private set; }
        private string? _fileText;

        private string? _message;
        public override string Message => _message ?? base.Message;

        /// <param name="position">Position in the text of the file</param>
        internal void SetFile(int position, string? name, string text, string message)
            => (Position, FileName, _fileText, _message) = (position, name, name == null ? null : text, message);

        /// <summary>
        /// Message prefixed with the line and column (starting from 1), and with the file if it is not the program
        /// </summary>
        public string Describe(string source) => Describe(Message, Position, _fileText ?? source, FileName);

        internal static string Describe(string message, int position, string source, string? fileName)
        {
            if (position < 0)
                return message;
            int line = 1, column = 1;
            for (int i = 0; i < position && i < source.Length; i++)
            {
                if (source[i] == '\n' || source[i] == '\r' && (i + 1 == source.Length || source[i + 1] != '\n'))
                {
                    line++;
                    column = 1;
                }
                else
                    column++;
            }
            return $"{(fileName == null ? "" : fileName + ": ")}line {line}, column {column}: {message}";
        }
    }
}

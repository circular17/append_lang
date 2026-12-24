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
        /// Message prefixed with the line and column (starting from 1)
        /// </summary>
        public string Describe(string source) => Describe(Message, Position, source);

        internal static string Describe(string message, int position, string source)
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
            return $"line {line}, column {column}: {message}";
        }
    }
}

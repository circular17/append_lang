namespace Append
{
    /// <summary>
    /// Something in an Append program that is probably a mistake, but does not prevent it from running
    /// </summary>
    /// <param name="Position">Index in the source code, or -1 if unknown</param>
    public record CompileWarning(string Message, int Position)
    {
        /// <summary>
        /// Message prefixed with the line and column (starting from 1)
        /// </summary>
        public string Describe(string source) => AppendException.Describe(Message, Position, source);
    }
}

namespace Append
{
    /// <summary>
    /// Something in an Append program that is probably a mistake, but does not prevent it from running
    /// </summary>
    /// <param name="Position">Index in the source code, or -1 if unknown</param>
    public record CompileWarning(string Message, int Position)
    {
        /// <summary>
        /// Path of the module, from the folder of the program. It is null if the warning is about the program itself.
        /// </summary>
        public string? FileName { get; init; }
        internal string? FileText { get; init; }

        /// <summary>
        /// Message prefixed with the line and column (starting from 1), and with the file if it is not the program
        /// </summary>
        public string Describe(string source) 
            => AppendException.Describe(Message, Position, FileName == null ? source : FileText ?? source, FileName);
    }
}

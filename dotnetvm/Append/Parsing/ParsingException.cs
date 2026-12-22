namespace Append.Parsing
{
    /// <summary>
    /// The source code is not well-formed
    /// </summary>
    public class ParsingException(string message, int position = -1) : AppendException(message, position)
    {
    }
}

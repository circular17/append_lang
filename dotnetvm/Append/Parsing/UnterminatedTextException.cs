namespace Append.Parsing
{
    /// <summary>
    /// A text between "&lt;&lt;" and ">>" is not closed. It can go on the following lines.
    /// </summary>
    public class UnterminatedTextException(int position) : ParsingException("This text is not closed: '>>' is missing.", position)
    {
    }
}

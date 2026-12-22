namespace Append
{
    /// <summary>
    /// The program is well-formed but names or types are not consistent
    /// </summary>
    public class CompileException(string message, int position) : AppendException(message, position)
    {
    }
}

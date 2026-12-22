namespace Append
{
    /// <summary>
    /// Error while running a program
    /// </summary>
    public class RunException(string message) : AppendException(message)
    {
    }
}

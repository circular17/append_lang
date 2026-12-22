namespace Append.Parsing
{
    internal class UnexpectedTokenException(Token token) 
        : ParsingException(token.Kind == TokenKind.EndOfLine ? 
            "Unexpected end of line" :
            $"Unexpected token '{token}'")
    {
    }
}

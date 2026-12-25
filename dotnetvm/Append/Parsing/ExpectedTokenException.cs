namespace Append.Parsing
{
    internal class ExpectedTokenException(TokenKind token) 
        : ParsingException($"Expecting {TokenName(token)} token.")
    {
        public static string TokenName(TokenKind kind)
        {
            return kind switch
            {
                TokenKind.Unknown => "unknown",
                TokenKind.Number => "number",
                TokenKind.Operator => "operator",
                TokenKind.Identifier => "identifier",
                TokenKind.Keyword => "keyword",
                TokenKind.Comment => "comment",
                TokenKind.SingleQuote => "single quote",
                TokenKind.EndOfLine => "end of line",
                TokenKind.Void => "()",
                TokenKind.Tag => "#tag",
                TokenKind.Capture => "@name",
                TokenKind.AnyValue => "_",
                TokenKind.Comma => ",",
                TokenKind.OpenBrace => "{",
                TokenKind.CloseBrace => "}",
                TokenKind.OpenBracket => "(",
                TokenKind.CloseBracket => ")",
                TokenKind.String => "string",
                TokenKind.OpenSquareBracket => "[",
                TokenKind.CloseSquareBracket => "]",
                TokenKind.OpenWideBracket => "{| or [|",
                TokenKind.CloseWideBracket => "|} or |]",
                TokenKind.OpenRecord => "{.",
                TokenKind.CloseRecord => ".}",
                TokenKind.Pipe => "|",
                TokenKind.DoubleArrow => "=>",
                TokenKind.Assignment => "assignment",
                TokenKind.Dot => ".",
                TokenKind.Colon => ":",
                TokenKind.Semicolon => ";",
                TokenKind.SingleArrow => "->",
                TokenKind.ThreeDots => "...",
                TokenKind.EmptyLinkedList => "<>",
                _ => $"<{(int)kind}>"
            };
        }
    }
}

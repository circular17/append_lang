namespace Append.Parsing
{
    public record class Token(TokenKind Kind, int Start, int Length, string Code)
    {
        /// <summary>
        /// Text of the token, without the backticks around a name
        /// </summary>
        public override string ToString()
        {
            var text = Code.Substring(Start, Length);
            return Kind is TokenKind.Identifier or TokenKind.Capture || Kind == TokenKind.Operator && ModuleName.IsQualified(text) ? text.Replace("`", "") : text;
        }
    }
}

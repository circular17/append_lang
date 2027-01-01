namespace Append.Parsing
{
    public enum TokenKind
    {
        Unknown,
        Number,
        Codepoint,        // #13
        String,           // "..." or <<...>>
        Operator,
        Identifier,
        Keyword,
        Comment,          // "// ..." or "/* ... */"
        SingleQuote,
        EndOfLine,
        Void,             // ()
        Tag,              // #name
        Capture,          // @name
        AtSign,           // @ alone, as in @.name
        AnyValue,         // _
        Comma,            // ,
        OpenBrace,        // {
        CloseBrace,       // }
        OpenBracket,      // (
        CloseBracket,     // )
        OpenSquareBracket,  // [
        CloseSquareBracket, // ]
        OpenWideBracket,  // {|, [|
        CloseWideBracket, // |}, |]   
        OpenRecord,       // {.
        Pipe,             // |
        DoubleArrow,      // =>
        Assignment,
        Dot,              // .
        Colon,            // :
        Semicolon,        // ;
        SingleArrow,      // ->
        ThreeDots,        // ...
    }
}

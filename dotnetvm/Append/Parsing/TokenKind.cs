namespace Append.Parsing
{
    public enum TokenKind
    {
        Unknown,
        Number,
        String,           // "..."
        Operator,
        Identifier,
        Keyword,
        Comment,          // "// ..." or "/* ... */"
        SingleQuote,
        EndOfLine,
        Void,             // ()
        Tag,              // #name
        Capture,          // @name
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
        CloseRecord,      // .}
        Pipe,             // |
        DoubleArrow,      // =>
        Assignment,
        Dot,              // .
        Colon,            // :
        Semicolon,        // ;
        SingleArrow,      // ->
        ThreeDots,        // ...
        EmptyLinkedList,  // <>
    }
}

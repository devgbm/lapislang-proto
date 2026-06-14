namespace Lapis.Syntax;

/// <summary>
/// The kind of a lexical token, covering keywords, identifiers, literals,
/// string-interpolation pieces, and operators/punctuation (spec §2).
/// </summary>
public enum TokenKind
{
    // Special
    Eof,
    Error,

    // Identifiers
    Identifier,

    // Numeric literals
    IntLiteral,
    DecLiteral,

    // String literal pieces — every string literal, interpolated or not, is
    // lexed as StringStart, { StringText | InterpStart ... InterpEnd }, StringEnd.
    // See Lexer.cs for the full description of the token sequence.
    StringStart,
    StringText,
    StringEnd,
    InterpStart,
    InterpEnd,

    // Keywords (spec §2.4)
    Def,
    Var,
    Type,
    Enum,
    Func,
    Self,
    If,
    Else,
    Loop,
    Break,
    Continue,
    For,
    In,
    Match,
    Return,
    Import,
    Export,
    Pub,
    Move,
    Copy,
    True,
    False,

    // Punctuation & operators
    Plus,           // +
    Minus,          // -
    Star,           // *
    Slash,          // /
    Percent,        // %
    PlusEq,         // +=
    MinusEq,        // -=
    StarEq,         // *=
    SlashEq,        // /=
    PercentEq,      // %=
    Eq,             // =
    EqEq,           // ==
    Bang,           // !
    BangEq,         // !=
    Lt,             // <
    LtEq,           // <=
    Gt,             // >
    GtEq,           // >=
    AmpAmp,         // &&
    PipePipe,       // ||
    Amp,            // &
    Arrow,          // =>
    Question,       // ?
    Dot,            // .
    DotDot,         // ..
    DotDotEq,       // ..=
    Comma,          // ,
    Semicolon,      // ;
    Colon,          // :
    LParen,         // (
    RParen,         // )
    LBrace,         // {
    RBrace,         // }
    LBracket,       // [
    RBracket,       // ]
}

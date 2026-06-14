using Lapis.Diagnostics;

namespace Lapis.Syntax;

/// <summary>
/// A single lexical token: its kind, the exact source text it was lexed
/// from, an optional decoded value (e.g. the numeric value of a literal or
/// the decoded text of a string segment), and its source span.
/// </summary>
public sealed record Token(TokenKind Kind, string Text, object? Value, SourceSpan Span)
{
    public override string ToString() => $"{Kind} '{Text}'";
}

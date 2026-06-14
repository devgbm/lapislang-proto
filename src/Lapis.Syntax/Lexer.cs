using System.Globalization;
using System.Text;
using Lapis.Diagnostics;

namespace Lapis.Syntax;

/// <summary>
/// Hand-written tokenizer for the Lapis lexical grammar (spec §2).
///
/// <para>
/// <b>String interpolation.</b> Every string literal — interpolated or not —
/// is lexed as a flat sequence of tokens rather than a single opaque literal:
/// </para>
///
/// <code>
/// StringStart, { StringText | (InterpStart, ...tokens..., InterpEnd) }, StringEnd
/// </code>
///
/// <para>
/// A plain string <c>"hello"</c> lexes as
/// <c>StringStart, StringText("hello"), StringEnd</c>. An interpolated
/// string <c>"a${b}c"</c> lexes as
/// <c>StringStart, StringText("a"), InterpStart, Identifier("b"), InterpEnd,
/// StringText("c"), StringEnd</c>. <c>StringText</c> segments may be empty
/// (e.g. <c>"${x}"</c> produces an empty leading and trailing
/// <c>StringText</c>). The tokens between <c>InterpStart</c> and
/// <c>InterpEnd</c> are ordinary tokens for the embedded expression,
/// including nested strings (which recursively follow the same shape) and
/// nested <c>{ }</c> blocks — the lexer tracks brace depth per
/// interpolation so that only the matching, depth-0 <c>}</c> ends the
/// interpolation.
/// </para>
///
/// <para>
/// <b>Range vs. decimal point.</b> A <c>.</c> immediately followed by
/// another <c>.</c> is always lexed as the range operator (<c>..</c> /
/// <c>..=</c>), never as part of a number. A numeral is only extended with a
/// fractional part if the <c>.</c> is immediately followed by a digit, so
/// <c>1.</c> lexes as <c>IntLiteral(1)</c> followed by <c>Dot</c>, while
/// <c>1.0</c> lexes as a single <c>DecLiteral</c>.
/// </para>
/// </summary>
public sealed class Lexer
{
    private static readonly Dictionary<string, TokenKind> Keywords = new()
    {
        ["def"] = TokenKind.Def,
        ["var"] = TokenKind.Var,
        ["type"] = TokenKind.Type,
        ["enum"] = TokenKind.Enum,
        ["func"] = TokenKind.Func,
        ["self"] = TokenKind.Self,
        ["if"] = TokenKind.If,
        ["else"] = TokenKind.Else,
        ["loop"] = TokenKind.Loop,
        ["break"] = TokenKind.Break,
        ["continue"] = TokenKind.Continue,
        ["for"] = TokenKind.For,
        ["in"] = TokenKind.In,
        ["match"] = TokenKind.Match,
        ["return"] = TokenKind.Return,
        ["import"] = TokenKind.Import,
        ["export"] = TokenKind.Export,
        ["pub"] = TokenKind.Pub,
        ["move"] = TokenKind.Move,
        ["copy"] = TokenKind.Copy,
        ["true"] = TokenKind.True,
        ["false"] = TokenKind.False,
    };

    private readonly SourceFile _file;
    private readonly string _src;
    private readonly DiagnosticBag _diagnostics;
    private readonly List<Token> _tokens = [];

    /// <summary>
    /// Brace-nesting depth for each currently-open string interpolation.
    /// When the top entry is 0 and a <c>}</c> is seen, that <c>}</c> closes
    /// the interpolation (emits <see cref="TokenKind.InterpEnd"/>) instead
    /// of being an ordinary <see cref="TokenKind.RBrace"/>.
    /// </summary>
    private readonly List<int> _interpDepths = [];

    private int _pos;

    public Lexer(SourceFile file, DiagnosticBag diagnostics)
    {
        _file = file;
        _src = file.Text;
        _diagnostics = diagnostics;
    }

    public static List<Token> Tokenize(SourceFile file, DiagnosticBag diagnostics) =>
        new Lexer(file, diagnostics).Tokenize();

    public List<Token> Tokenize()
    {
        while (true)
        {
            SkipWhitespaceAndComments();

            if (_pos >= _src.Length)
            {
                Add(TokenKind.Eof, _pos, 0, string.Empty);
                break;
            }

            var c = _src[_pos];

            if (c == '"')
            {
                LexStringStart();
            }
            else if (char.IsDigit(c))
            {
                LexNumber();
            }
            else if (IsIdentStart(c))
            {
                LexIdentifierOrKeyword();
            }
            else if (c == '}' && _interpDepths.Count > 0 && _interpDepths[^1] == 0)
            {
                _interpDepths.RemoveAt(_interpDepths.Count - 1);
                Add(TokenKind.InterpEnd, _pos, 1, "}");
                _pos++;
                LexStringSegment();
            }
            else
            {
                LexOperator();
            }
        }

        return _tokens;
    }

    // ------------------------------------------------------------------
    // Whitespace & comments
    // ------------------------------------------------------------------

    private void SkipWhitespaceAndComments()
    {
        while (_pos < _src.Length)
        {
            var c = _src[_pos];

            if (char.IsWhiteSpace(c))
            {
                _pos++;
            }
            else if (c == '/' && Peek(1) == '/')
            {
                while (_pos < _src.Length && _src[_pos] != '\n')
                {
                    _pos++;
                }
            }
            else if (c == '/' && Peek(1) == '*')
            {
                var start = _pos;
                _pos += 2;
                var depth = 1;
                while (_pos < _src.Length && depth > 0)
                {
                    if (_src[_pos] == '/' && Peek(1) == '*')
                    {
                        depth++;
                        _pos += 2;
                    }
                    else if (_src[_pos] == '*' && Peek(1) == '/')
                    {
                        depth--;
                        _pos += 2;
                    }
                    else
                    {
                        _pos++;
                    }
                }

                if (depth > 0)
                {
                    ReportError(start, _pos - start, "LAP0202", "unterminated block comment");
                }
            }
            else
            {
                break;
            }
        }
    }

    // ------------------------------------------------------------------
    // Identifiers & keywords
    // ------------------------------------------------------------------

    private static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_';

    private static bool IsIdentCont(char c) => char.IsLetterOrDigit(c) || c == '_';

    private void LexIdentifierOrKeyword()
    {
        var start = _pos;
        while (_pos < _src.Length && IsIdentCont(_src[_pos]))
        {
            _pos++;
        }

        var text = _src[start.._pos];
        var kind = Keywords.GetValueOrDefault(text, TokenKind.Identifier);

        if (kind is TokenKind.True or TokenKind.False)
        {
            Add(kind, start, _pos - start, text, kind == TokenKind.True);
        }
        else
        {
            Add(kind, start, _pos - start, text);
        }
    }

    // ------------------------------------------------------------------
    // Numeric literals
    // ------------------------------------------------------------------

    private void LexNumber()
    {
        var start = _pos;

        // 0x / 0b / 0o prefixed integers.
        if (_src[_pos] == '0' && Peek(1) is 'x' or 'X' or 'b' or 'B' or 'o' or 'O')
        {
            var prefixChar = char.ToLowerInvariant(_src[_pos + 1]);
            var radix = prefixChar switch { 'x' => 16, 'b' => 2, 'o' => 8, _ => 10 };
            _pos += 2;

            var digitsStart = _pos;
            while (_pos < _src.Length && (IsRadixDigit(_src[_pos], radix) || _src[_pos] == '_'))
            {
                _pos++;
            }

            var text = _src[start.._pos];
            var digits = _src[digitsStart.._pos].Replace("_", "");

            if (digits.Length == 0)
            {
                ReportError(start, _pos - start, "LAP0203", $"expected digits after '0{_src[start + 1]}'");
                Add(TokenKind.IntLiteral, start, _pos - start, text, 0L);
                return;
            }

            try
            {
                var value = Convert.ToInt64(digits, radix);
                Add(TokenKind.IntLiteral, start, _pos - start, text, value);
            }
            catch (Exception)
            {
                ReportError(start, _pos - start, "LAP0204", $"integer literal '{text}' is out of range");
                Add(TokenKind.IntLiteral, start, _pos - start, text, 0L);
            }

            return;
        }

        // Integer part.
        while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '_'))
        {
            _pos++;
        }

        var isDec = false;

        // Fractional part — only if '.' is followed by a digit (otherwise it's
        // the range operator or a separate '.' token, see class docs).
        if (_pos < _src.Length && _src[_pos] == '.' && char.IsDigit(Peek(1)))
        {
            isDec = true;
            _pos++; // '.'
            while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '_'))
            {
                _pos++;
            }
        }

        // Exponent part.
        if (_pos < _src.Length && _src[_pos] is 'e' or 'E')
        {
            var expEnd = _pos + 1;
            if (expEnd < _src.Length && _src[expEnd] is '+' or '-')
            {
                expEnd++;
            }

            if (expEnd < _src.Length && char.IsDigit(_src[expEnd]))
            {
                isDec = true;
                _pos = expEnd;
                while (_pos < _src.Length && char.IsDigit(_src[_pos]))
                {
                    _pos++;
                }
            }
        }

        var rawText = _src[start.._pos];
        var cleaned = rawText.Replace("_", "");

        if (isDec)
        {
            var value = double.Parse(cleaned, CultureInfo.InvariantCulture);
            Add(TokenKind.DecLiteral, start, _pos - start, rawText, value);
        }
        else
        {
            if (long.TryParse(cleaned, out var value))
            {
                Add(TokenKind.IntLiteral, start, _pos - start, rawText, value);
            }
            else
            {
                ReportError(start, _pos - start, "LAP0204", $"integer literal '{rawText}' is out of range");
                Add(TokenKind.IntLiteral, start, _pos - start, rawText, 0L);
            }
        }
    }

    private static bool IsRadixDigit(char c, int radix) => radix switch
    {
        16 => Uri.IsHexDigit(c),
        2 => c is '0' or '1',
        8 => c is >= '0' and <= '7',
        _ => char.IsDigit(c),
    };

    // ------------------------------------------------------------------
    // String literals (incl. interpolation)
    // ------------------------------------------------------------------

    private void LexStringStart()
    {
        Add(TokenKind.StringStart, _pos, 1, "\"");
        _pos++;
        LexStringSegment();
    }

    /// <summary>
    /// Scans one run of literal string text, ending at <c>${</c> (emits
    /// <see cref="TokenKind.InterpStart"/> and returns to the main loop to
    /// lex the embedded expression), at the closing <c>"</c> (emits
    /// <see cref="TokenKind.StringEnd"/>), or at EOF/newline (unterminated
    /// string error).
    /// </summary>
    private void LexStringSegment()
    {
        var textStart = _pos;
        var rawStart = _pos;
        var value = new StringBuilder();

        while (true)
        {
            if (_pos >= _src.Length || _src[_pos] == '\n')
            {
                Add(TokenKind.StringText, rawStart, _pos - rawStart, _src[rawStart.._pos], value.ToString());
                ReportError(textStart, Math.Max(_pos - textStart, 1), "LAP0210", "unterminated string literal");
                Add(TokenKind.StringEnd, _pos, 0, string.Empty);
                return;
            }

            var c = _src[_pos];

            if (c == '"')
            {
                Add(TokenKind.StringText, rawStart, _pos - rawStart, _src[rawStart.._pos], value.ToString());
                Add(TokenKind.StringEnd, _pos, 1, "\"");
                _pos++;
                return;
            }

            if (c == '$' && Peek(1) == '{')
            {
                Add(TokenKind.StringText, rawStart, _pos - rawStart, _src[rawStart.._pos], value.ToString());
                Add(TokenKind.InterpStart, _pos, 2, "${");
                _pos += 2;
                _interpDepths.Add(0);
                return;
            }

            if (c == '\\')
            {
                AppendEscape(value);
                continue;
            }

            value.Append(c);
            _pos++;
        }
    }

    private void AppendEscape(StringBuilder value)
    {
        var start = _pos;
        var escape = Peek(1);

        switch (escape)
        {
            case 'n':
                value.Append('\n');
                _pos += 2;
                return;
            case 't':
                value.Append('\t');
                _pos += 2;
                return;
            case 'r':
                value.Append('\r');
                _pos += 2;
                return;
            case '\\':
                value.Append('\\');
                _pos += 2;
                return;
            case '"':
                value.Append('"');
                _pos += 2;
                return;
            case '$':
                value.Append('$');
                _pos += 2;
                return;
            case 'u':
                AppendUnicodeEscape(value, start);
                return;
            default:
                ReportError(start, 2, "LAP0211", $"invalid escape sequence '\\{escape}'");
                value.Append(escape == '\0' ? '\\' : escape);
                _pos += escape == '\0' ? 1 : 2;
                return;
        }
    }

    private void AppendUnicodeEscape(StringBuilder value, int start)
    {
        // start points at '\', start+1 at 'u'.
        if (Peek(2) != '{')
        {
            ReportError(start, 2, "LAP0212", "invalid unicode escape, expected '\\u{XXXX}'");
            value.Append('u');
            _pos += 2;
            return;
        }

        var digitsStart = _pos + 3;
        var p = digitsStart;
        while (p < _src.Length && Uri.IsHexDigit(_src[p]))
        {
            p++;
        }

        if (p == digitsStart || p >= _src.Length || _src[p] != '}')
        {
            ReportError(start, p - start, "LAP0212", "invalid unicode escape, expected '\\u{XXXX}'");
            _pos = Math.Min(p + 1, _src.Length);
            return;
        }

        var hex = _src[digitsStart..p];
        var codePoint = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        if (codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))
        {
            ReportError(start, p + 1 - start, "LAP0213", $"unicode escape '\\u{{{hex}}}' is out of range");
        }
        else
        {
            value.Append(char.ConvertFromUtf32(codePoint));
        }

        _pos = p + 1;
    }

    // ------------------------------------------------------------------
    // Operators & punctuation
    // ------------------------------------------------------------------

    private void LexOperator()
    {
        var c = _src[_pos];
        var next = Peek(1);

        switch (c)
        {
            case '+':
                AddTwoOrOne(next == '=', TokenKind.PlusEq, TokenKind.Plus, "+=", "+");
                return;
            case '-':
                AddTwoOrOne(next == '=', TokenKind.MinusEq, TokenKind.Minus, "-=", "-");
                return;
            case '*':
                AddTwoOrOne(next == '=', TokenKind.StarEq, TokenKind.Star, "*=", "*");
                return;
            case '/':
                AddTwoOrOne(next == '=', TokenKind.SlashEq, TokenKind.Slash, "/=", "/");
                return;
            case '%':
                AddTwoOrOne(next == '=', TokenKind.PercentEq, TokenKind.Percent, "%=", "%");
                return;
            case '=':
                if (next == '=')
                {
                    Add(TokenKind.EqEq, _pos, 2, "==");
                    _pos += 2;
                }
                else if (next == '>')
                {
                    Add(TokenKind.Arrow, _pos, 2, "=>");
                    _pos += 2;
                }
                else
                {
                    Add(TokenKind.Eq, _pos, 1, "=");
                    _pos++;
                }
                return;
            case '!':
                AddTwoOrOne(next == '=', TokenKind.BangEq, TokenKind.Bang, "!=", "!");
                return;
            case '<':
                AddTwoOrOne(next == '=', TokenKind.LtEq, TokenKind.Lt, "<=", "<");
                return;
            case '>':
                AddTwoOrOne(next == '=', TokenKind.GtEq, TokenKind.Gt, ">=", ">");
                return;
            case '&':
                AddTwoOrOne(next == '&', TokenKind.AmpAmp, TokenKind.Amp, "&&", "&");
                return;
            case '|':
                if (next == '|')
                {
                    Add(TokenKind.PipePipe, _pos, 2, "||");
                    _pos += 2;
                }
                else
                {
                    ReportError(_pos, 1, "LAP0201", "unexpected character '|'");
                    Add(TokenKind.Error, _pos, 1, "|");
                    _pos++;
                }
                return;
            case '?':
                Add(TokenKind.Question, _pos, 1, "?");
                _pos++;
                return;
            case '.':
                if (next == '.')
                {
                    if (Peek(2) == '=')
                    {
                        Add(TokenKind.DotDotEq, _pos, 3, "..=");
                        _pos += 3;
                    }
                    else
                    {
                        Add(TokenKind.DotDot, _pos, 2, "..");
                        _pos += 2;
                    }
                }
                else
                {
                    Add(TokenKind.Dot, _pos, 1, ".");
                    _pos++;
                }
                return;
            case ',':
                Add(TokenKind.Comma, _pos, 1, ",");
                _pos++;
                return;
            case ';':
                Add(TokenKind.Semicolon, _pos, 1, ";");
                _pos++;
                return;
            case ':':
                Add(TokenKind.Colon, _pos, 1, ":");
                _pos++;
                return;
            case '(':
                Add(TokenKind.LParen, _pos, 1, "(");
                _pos++;
                return;
            case ')':
                Add(TokenKind.RParen, _pos, 1, ")");
                _pos++;
                return;
            case '{':
                if (_interpDepths.Count > 0)
                {
                    _interpDepths[^1]++;
                }
                Add(TokenKind.LBrace, _pos, 1, "{");
                _pos++;
                return;
            case '}':
                if (_interpDepths.Count > 0)
                {
                    _interpDepths[^1]--;
                }
                Add(TokenKind.RBrace, _pos, 1, "}");
                _pos++;
                return;
            case '[':
                Add(TokenKind.LBracket, _pos, 1, "[");
                _pos++;
                return;
            case ']':
                Add(TokenKind.RBracket, _pos, 1, "]");
                _pos++;
                return;
            default:
                ReportError(_pos, 1, "LAP0201", $"unexpected character '{c}'");
                Add(TokenKind.Error, _pos, 1, c.ToString());
                _pos++;
                return;
        }
    }

    private void AddTwoOrOne(bool takeTwo, TokenKind two, TokenKind one, string twoText, string oneText)
    {
        if (takeTwo)
        {
            Add(two, _pos, 2, twoText);
            _pos += 2;
        }
        else
        {
            Add(one, _pos, 1, oneText);
            _pos++;
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private char Peek(int offset) =>
        _pos + offset < _src.Length ? _src[_pos + offset] : '\0';

    private SourceSpan SpanAt(int start, int length)
    {
        var (line, column) = _file.GetLineColumn(start);
        return _file.Span(line, column, length);
    }

    private void Add(TokenKind kind, int start, int length, string text, object? value = null) =>
        _tokens.Add(new Token(kind, text, value, SpanAt(start, length)));

    private void ReportError(int start, int length, string code, string message) =>
        _diagnostics.AddError(SpanAt(start, length), code, message);
}

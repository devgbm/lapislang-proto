using Lapis.Diagnostics;
using Lapis.Syntax;

namespace Lapis.Tests.Syntax;

public class LexerTests
{
    private static (List<Token> Tokens, DiagnosticBag Diagnostics) Lex(string source)
    {
        var diagnostics = new DiagnosticBag();
        var file = new SourceFile("test.ls", source);
        var tokens = Lexer.Tokenize(file, diagnostics);
        return (tokens, diagnostics);
    }

    private static List<TokenKind> Kinds(string source) => Lex(source).Tokens.Select(t => t.Kind).ToList();

    // ------------------------------------------------------------------
    // Keywords
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("def", TokenKind.Def)]
    [InlineData("var", TokenKind.Var)]
    [InlineData("type", TokenKind.Type)]
    [InlineData("enum", TokenKind.Enum)]
    [InlineData("func", TokenKind.Func)]
    [InlineData("self", TokenKind.Self)]
    [InlineData("if", TokenKind.If)]
    [InlineData("else", TokenKind.Else)]
    [InlineData("loop", TokenKind.Loop)]
    [InlineData("break", TokenKind.Break)]
    [InlineData("continue", TokenKind.Continue)]
    [InlineData("for", TokenKind.For)]
    [InlineData("in", TokenKind.In)]
    [InlineData("match", TokenKind.Match)]
    [InlineData("return", TokenKind.Return)]
    [InlineData("import", TokenKind.Import)]
    [InlineData("export", TokenKind.Export)]
    [InlineData("pub", TokenKind.Pub)]
    [InlineData("move", TokenKind.Move)]
    [InlineData("copy", TokenKind.Copy)]
    public void LexesKeywords(string source, TokenKind expected)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(expected, tokens[0].Kind);
        Assert.Equal(source, tokens[0].Text);
        Assert.Equal(TokenKind.Eof, tokens[1].Kind);
    }

    [Fact]
    public void LexesBoolLiterals()
    {
        var (tokens, diagnostics) = Lex("true false");
        Assert.Empty(diagnostics);
        Assert.Equal(TokenKind.True, tokens[0].Kind);
        Assert.Equal(true, tokens[0].Value);
        Assert.Equal(TokenKind.False, tokens[1].Kind);
        Assert.Equal(false, tokens[1].Value);
    }

    // ------------------------------------------------------------------
    // Identifiers
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("foo")]
    [InlineData("_foo")]
    [InlineData("foo_bar123")]
    [InlineData("Person")]
    [InlineData("T")]
    public void LexesIdentifiers(string source)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(TokenKind.Identifier, tokens[0].Kind);
        Assert.Equal(source, tokens[0].Text);
    }

    // ------------------------------------------------------------------
    // Numeric literals
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("123", 123L)]
    [InlineData("1_000_000", 1000000L)]
    [InlineData("0xFF", 255L)]
    [InlineData("0b1010", 10L)]
    [InlineData("0o17", 15L)]
    [InlineData("0", 0L)]
    public void LexesIntLiterals(string source, long expected)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(TokenKind.IntLiteral, tokens[0].Kind);
        Assert.Equal(expected, tokens[0].Value);
        Assert.Equal(source, tokens[0].Text);
    }

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("1.5e10", 1.5e10)]
    [InlineData("0.001", 0.001)]
    [InlineData("1e3", 1e3)]
    [InlineData("1.5e-3", 1.5e-3)]
    public void LexesDecLiterals(string source, double expected)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(TokenKind.DecLiteral, tokens[0].Kind);
        Assert.Equal(expected, tokens[0].Value);
        Assert.Equal(source, tokens[0].Text);
    }

    [Fact]
    public void TrailingDotIsIntThenDot()
    {
        var (tokens, diagnostics) = Lex("1.toString");
        Assert.Empty(diagnostics);
        Assert.Equal(TokenKind.IntLiteral, tokens[0].Kind);
        Assert.Equal(1L, tokens[0].Value);
        Assert.Equal(TokenKind.Dot, tokens[1].Kind);
        Assert.Equal(TokenKind.Identifier, tokens[2].Kind);
    }

    [Fact]
    public void RangeOperatorTakesPrecedenceOverDecimalPoint()
    {
        var (tokens, _) = Lex("0..10");
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.DotDot, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void InclusiveRangeOperator()
    {
        var (tokens, _) = Lex("0..=10");
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.DotDotEq, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    // ------------------------------------------------------------------
    // Operators / punctuation
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("+", TokenKind.Plus)]
    [InlineData("-", TokenKind.Minus)]
    [InlineData("*", TokenKind.Star)]
    [InlineData("/", TokenKind.Slash)]
    [InlineData("%", TokenKind.Percent)]
    [InlineData("+=", TokenKind.PlusEq)]
    [InlineData("-=", TokenKind.MinusEq)]
    [InlineData("*=", TokenKind.StarEq)]
    [InlineData("/=", TokenKind.SlashEq)]
    [InlineData("%=", TokenKind.PercentEq)]
    [InlineData("=", TokenKind.Eq)]
    [InlineData("==", TokenKind.EqEq)]
    [InlineData("!", TokenKind.Bang)]
    [InlineData("!=", TokenKind.BangEq)]
    [InlineData("<", TokenKind.Lt)]
    [InlineData("<=", TokenKind.LtEq)]
    [InlineData(">", TokenKind.Gt)]
    [InlineData(">=", TokenKind.GtEq)]
    [InlineData("&&", TokenKind.AmpAmp)]
    [InlineData("||", TokenKind.PipePipe)]
    [InlineData("&", TokenKind.Amp)]
    [InlineData("=>", TokenKind.Arrow)]
    [InlineData("?", TokenKind.Question)]
    [InlineData(".", TokenKind.Dot)]
    [InlineData("..", TokenKind.DotDot)]
    [InlineData("..=", TokenKind.DotDotEq)]
    [InlineData(",", TokenKind.Comma)]
    [InlineData(";", TokenKind.Semicolon)]
    [InlineData(":", TokenKind.Colon)]
    [InlineData("(", TokenKind.LParen)]
    [InlineData(")", TokenKind.RParen)]
    [InlineData("{", TokenKind.LBrace)]
    [InlineData("}", TokenKind.RBrace)]
    [InlineData("[", TokenKind.LBracket)]
    [InlineData("]", TokenKind.RBracket)]
    public void LexesOperators(string source, TokenKind expected)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(expected, tokens[0].Kind);
        Assert.Equal(source, tokens[0].Text);
        Assert.Equal(TokenKind.Eof, tokens[1].Kind);
    }

    // ------------------------------------------------------------------
    // Whitespace & comments
    // ------------------------------------------------------------------

    [Fact]
    public void SkipsLineComments()
    {
        var (tokens, diagnostics) = Lex("1 // a comment\n2");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void SkipsBlockComments()
    {
        var (tokens, diagnostics) = Lex("1 /* comment */ 2");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void SkipsNestedBlockComments()
    {
        var (tokens, diagnostics) = Lex("1 /* outer /* inner */ still outer */ 2");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    // ------------------------------------------------------------------
    // String literals
    // ------------------------------------------------------------------

    [Fact]
    public void LexesPlainString()
    {
        var (tokens, diagnostics) = Lex("\"hello, world\"");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [TokenKind.StringStart, TokenKind.StringText, TokenKind.StringEnd, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
        Assert.Equal("hello, world", tokens[1].Value);
    }

    [Fact]
    public void LexesEmptyString()
    {
        var (tokens, diagnostics) = Lex("\"\"");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [TokenKind.StringStart, TokenKind.StringText, TokenKind.StringEnd, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
        Assert.Equal(string.Empty, tokens[1].Value);
    }

    [Theory]
    [InlineData(@"""\n""", "\n")]
    [InlineData(@"""\t""", "\t")]
    [InlineData(@"""\r""", "\r")]
    [InlineData(@"""\\""", "\\")]
    [InlineData("\"\\\"\"", "\"")]
    [InlineData(@"""\$""", "$")]
    [InlineData(@"""\u{41}""", "A")]
    [InlineData(@"""\u{1F600}""", "\U0001F600")]
    public void LexesEscapeSequences(string source, string expected)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);
        Assert.Equal(expected, tokens[1].Value);
    }

    [Fact]
    public void LexesSimpleInterpolation()
    {
        var (tokens, diagnostics) = Lex("\"value = ${a + b}\"");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [
                TokenKind.StringStart,
                TokenKind.StringText,
                TokenKind.InterpStart,
                TokenKind.Identifier,
                TokenKind.Plus,
                TokenKind.Identifier,
                TokenKind.InterpEnd,
                TokenKind.StringText,
                TokenKind.StringEnd,
                TokenKind.Eof,
            ],
            tokens.Select(t => t.Kind).ToList());

        Assert.Equal("value = ", tokens[1].Value);
        Assert.Equal(string.Empty, tokens[7].Value);
    }

    [Fact]
    public void LexesInterpolationWithNestedBraceBlock()
    {
        // `${ match x { _ => 1 } }` — the inner `{` `}` for the match arm
        // must not terminate the interpolation early.
        var (tokens, diagnostics) = Lex("\"${match x { _ => 1 }}\"");
        Assert.Empty(diagnostics);

        var kinds = tokens.Select(t => t.Kind).ToList();
        Assert.Equal(TokenKind.StringStart, kinds[0]);
        Assert.Equal(TokenKind.StringText, kinds[1]);
        Assert.Equal(TokenKind.InterpStart, kinds[2]);
        Assert.Contains(TokenKind.LBrace, kinds);
        Assert.Contains(TokenKind.RBrace, kinds);
        Assert.Equal(TokenKind.InterpEnd, kinds[^4]);
        Assert.Equal(TokenKind.StringText, kinds[^3]);
        Assert.Equal(TokenKind.StringEnd, kinds[^2]);
        Assert.Equal(TokenKind.Eof, kinds[^1]);
    }

    [Fact]
    public void LexesNestedStringInsideInterpolation()
    {
        var (tokens, diagnostics) = Lex("\"outer ${\"inner\"} end\"");
        Assert.Empty(diagnostics);

        Assert.Equal(
            [
                TokenKind.StringStart,
                TokenKind.StringText,
                TokenKind.InterpStart,
                TokenKind.StringStart,
                TokenKind.StringText,
                TokenKind.StringEnd,
                TokenKind.InterpEnd,
                TokenKind.StringText,
                TokenKind.StringEnd,
                TokenKind.Eof,
            ],
            tokens.Select(t => t.Kind).ToList());

        Assert.Equal("outer ", tokens[1].Value);
        Assert.Equal("inner", tokens[4].Value);
        Assert.Equal(" end", tokens[7].Value);
    }

    [Fact]
    public void LexesMultipleInterpolationsInOneString()
    {
        var (tokens, diagnostics) = Lex("\"${a}-${b}\"");
        Assert.Empty(diagnostics);
        Assert.Equal(
            [
                TokenKind.StringStart,
                TokenKind.StringText,
                TokenKind.InterpStart,
                TokenKind.Identifier,
                TokenKind.InterpEnd,
                TokenKind.StringText,
                TokenKind.InterpStart,
                TokenKind.Identifier,
                TokenKind.InterpEnd,
                TokenKind.StringText,
                TokenKind.StringEnd,
                TokenKind.Eof,
            ],
            tokens.Select(t => t.Kind).ToList());

        Assert.Equal("-", tokens[5].Value);
    }

    // ------------------------------------------------------------------
    // Error recovery
    // ------------------------------------------------------------------

    [Fact]
    public void UnterminatedStringProducesDiagnosticAndRecovers()
    {
        var (tokens, diagnostics) = Lex("\"abc\n1");
        Assert.NotEmpty(diagnostics);
        Assert.Contains(diagnostics, d => d.Code == "LAP0210");

        // Recovers and keeps lexing.
        Assert.Equal(
            [TokenKind.StringStart, TokenKind.StringText, TokenKind.StringEnd, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void InvalidEscapeProducesDiagnosticAndRecovers()
    {
        var (tokens, diagnostics) = Lex(@"""\q""");
        Assert.Contains(diagnostics, d => d.Code == "LAP0211");
        Assert.Equal(
            [TokenKind.StringStart, TokenKind.StringText, TokenKind.StringEnd, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void UnterminatedBlockCommentProducesDiagnostic()
    {
        var (tokens, diagnostics) = Lex("1 /* unterminated");
        Assert.Contains(diagnostics, d => d.Code == "LAP0202");
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    [Fact]
    public void UnexpectedCharacterProducesDiagnosticAndErrorToken()
    {
        var (tokens, diagnostics) = Lex("1 @ 2");
        Assert.Contains(diagnostics, d => d.Code == "LAP0201");
        Assert.Equal(
            [TokenKind.IntLiteral, TokenKind.Error, TokenKind.IntLiteral, TokenKind.Eof],
            tokens.Select(t => t.Kind).ToList());
    }

    // ------------------------------------------------------------------
    // Golden test — worked example from spec §16
    // ------------------------------------------------------------------

    [Fact]
    public void LexesWorkedExampleFromSpec()
    {
        const string source = """
            import { Point } from "./geometry.ls";

            def Origin = Point.origin;

            func main() Int {
                var p = .Point { x: 3.0, y: 4.0 };
                println("distance = ${p.distanceTo(Origin)}");
                return 0;
            }
            """;

        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);

        var kinds = tokens.Select(t => t.Kind).ToList();

        Assert.Equal(TokenKind.Import, kinds[0]);
        Assert.Equal(TokenKind.LBrace, kinds[1]);
        Assert.Equal(TokenKind.Identifier, kinds[2]);
        Assert.Equal(TokenKind.RBrace, kinds[3]);
        Assert.Equal(TokenKind.Identifier, kinds[4]); // "from" is not a keyword
        Assert.Equal(TokenKind.StringStart, kinds[5]);
        Assert.Equal(TokenKind.StringText, kinds[6]);
        Assert.Equal(TokenKind.StringEnd, kinds[7]);
        Assert.Equal(TokenKind.Semicolon, kinds[8]);

        Assert.Equal(TokenKind.Def, kinds[9]);
        Assert.Equal(TokenKind.Identifier, kinds[10]);
        Assert.Equal(TokenKind.Eq, kinds[11]);
        Assert.Equal(TokenKind.Identifier, kinds[12]);
        Assert.Equal(TokenKind.Dot, kinds[13]);
        Assert.Equal(TokenKind.Identifier, kinds[14]);
        Assert.Equal(TokenKind.Semicolon, kinds[15]);

        Assert.Equal(TokenKind.Func, kinds[16]);
        Assert.Equal(TokenKind.Identifier, kinds[17]); // main
        Assert.Equal(TokenKind.LParen, kinds[18]);
        Assert.Equal(TokenKind.RParen, kinds[19]);
        Assert.Equal(TokenKind.Identifier, kinds[20]); // Int
        Assert.Equal(TokenKind.LBrace, kinds[21]);

        Assert.Equal(TokenKind.Var, kinds[22]);
        Assert.Equal(TokenKind.Identifier, kinds[23]); // p
        Assert.Equal(TokenKind.Eq, kinds[24]);
        Assert.Equal(TokenKind.Dot, kinds[25]);
        Assert.Equal(TokenKind.Identifier, kinds[26]); // Point
        Assert.Equal(TokenKind.LBrace, kinds[27]);
        Assert.Equal(TokenKind.Identifier, kinds[28]); // x
        Assert.Equal(TokenKind.Colon, kinds[29]);
        Assert.Equal(TokenKind.DecLiteral, kinds[30]); // 3.0
        Assert.Equal(TokenKind.Comma, kinds[31]);
        Assert.Equal(TokenKind.Identifier, kinds[32]); // y
        Assert.Equal(TokenKind.Colon, kinds[33]);
        Assert.Equal(TokenKind.DecLiteral, kinds[34]); // 4.0
        Assert.Equal(TokenKind.RBrace, kinds[35]);
        Assert.Equal(TokenKind.Semicolon, kinds[36]);

        Assert.Equal(TokenKind.Identifier, kinds[37]); // println
        Assert.Equal(TokenKind.LParen, kinds[38]);
        Assert.Equal(TokenKind.StringStart, kinds[39]);
        Assert.Equal(TokenKind.StringText, kinds[40]); // "distance = "
        Assert.Equal(TokenKind.InterpStart, kinds[41]);
        Assert.Equal(TokenKind.Identifier, kinds[42]); // p
        Assert.Equal(TokenKind.Dot, kinds[43]);
        Assert.Equal(TokenKind.Identifier, kinds[44]); // distanceTo
        Assert.Equal(TokenKind.LParen, kinds[45]);
        Assert.Equal(TokenKind.Identifier, kinds[46]); // Origin
        Assert.Equal(TokenKind.RParen, kinds[47]);
        Assert.Equal(TokenKind.InterpEnd, kinds[48]);
        Assert.Equal(TokenKind.StringText, kinds[49]); // ""
        Assert.Equal(TokenKind.StringEnd, kinds[50]);
        Assert.Equal(TokenKind.RParen, kinds[51]);
        Assert.Equal(TokenKind.Semicolon, kinds[52]);

        Assert.Equal(TokenKind.Return, kinds[53]);
        Assert.Equal(TokenKind.IntLiteral, kinds[54]);
        Assert.Equal(TokenKind.Semicolon, kinds[55]);
        Assert.Equal(TokenKind.RBrace, kinds[56]);
        Assert.Equal(TokenKind.Eof, kinds[57]);

        Assert.Equal("distance = ", tokens[40].Value);
        Assert.Equal(string.Empty, tokens[49].Value);
    }

    // ------------------------------------------------------------------
    // Round-trip: concatenating token text reproduces the source
    // (modulo whitespace/comments).
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("def a = 1 + 2 * (3 - 4) / 5 % 6;")]
    [InlineData("\"hello ${1 + 2} world\"")]
    [InlineData("0xFF 0b1010 0o17 1.5e-10 1_000")]
    public void RoundTripsTokenText(string source)
    {
        var (tokens, diagnostics) = Lex(source);
        Assert.Empty(diagnostics);

        var reconstructed = string.Concat(tokens.Where(t => t.Kind != TokenKind.Eof).Select(t => t.Text));
        Assert.Equal(source.Replace(" ", ""), reconstructed.Replace(" ", ""));
    }
}

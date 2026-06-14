using Lapis.Diagnostics;
using Lapis.Syntax;

namespace Lapis.Tests.Syntax;

/// <summary>
/// Lexes every `.ls` file under /tests/conformance and asserts a clean,
/// non-empty token stream — groundwork for the round-tripping checks
/// `lapis fmt` will rely on in later phases.
/// </summary>
public class LexerConformanceTests
{
    private static string ConformanceDir
    {
        get
        {
            var dir = AppContext.BaseDirectory;
            while (dir is not null && !Directory.Exists(Path.Combine(dir, "tests", "conformance")))
            {
                dir = Path.GetDirectoryName(dir);
            }

            Assert.NotNull(dir);
            return Path.Combine(dir!, "tests", "conformance");
        }
    }

    public static IEnumerable<object[]> ConformanceFiles() =>
        Directory.EnumerateFiles(ConformanceDir, "*.ls").Select(f => new object[] { f });

    [Theory]
    [MemberData(nameof(ConformanceFiles))]
    public void LexesConformanceFileWithoutDiagnostics(string path)
    {
        var diagnostics = new DiagnosticBag();
        var file = SourceFile.FromFile(path);
        var tokens = Lexer.Tokenize(file, diagnostics);

        Assert.Empty(diagnostics);
        Assert.NotEmpty(tokens);
        Assert.Equal(TokenKind.Eof, tokens[^1].Kind);
    }
}

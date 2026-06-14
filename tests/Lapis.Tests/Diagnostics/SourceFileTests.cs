using Lapis.Diagnostics;
using Xunit;

namespace Lapis.Tests.Diagnostics;

public class SourceFileTests
{
    [Fact]
    public void GetLineColumnTranslatesOffsetsAcrossLines()
    {
        var source = new SourceFile("test.ls", "abc\ndef\nghi");

        Assert.Equal((1, 1), source.GetLineColumn(0));
        Assert.Equal((1, 4), source.GetLineColumn(3)); // the '\n'
        Assert.Equal((2, 1), source.GetLineColumn(4)); // 'd'
        Assert.Equal((3, 3), source.GetLineColumn(10)); // 'i'
    }

    [Fact]
    public void GetLineTextReturnsLineWithoutNewline()
    {
        var source = new SourceFile("test.ls", "line one\r\nline two\nline three");

        Assert.Equal("line one", source.GetLineText(1));
        Assert.Equal("line two", source.GetLineText(2));
        Assert.Equal("line three", source.GetLineText(3));
        Assert.Equal(3, source.LineCount);
    }
}

namespace Lapis.Diagnostics;

/// <summary>
/// An in-memory source file plus line-start offsets, used to translate
/// absolute character positions into 1-based line/column pairs for
/// diagnostics and to render source-line excerpts.
/// </summary>
public sealed class SourceFile
{
    public string Path { get; }
    public string Text { get; }

    /// <summary>Character offset of the start of each line (line 0 always starts at offset 0).</summary>
    private readonly int[] _lineStarts;

    public SourceFile(string path, string text)
    {
        Path = path;
        Text = text;
        _lineStarts = ComputeLineStarts(text);
    }

    public static SourceFile FromFile(string path) => new(path, File.ReadAllText(path));

    private static int[] ComputeLineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }
        return starts.ToArray();
    }

    public int LineCount => _lineStarts.Length;

    /// <summary>Converts an absolute character offset into a 1-based (line, column) pair.</summary>
    public (int Line, int Column) GetLineColumn(int offset)
    {
        var line = Array.BinarySearch(_lineStarts, offset);
        if (line < 0)
        {
            // BinarySearch returns the bitwise complement of the next-larger index.
            line = ~line - 1;
        }
        line = Math.Clamp(line, 0, _lineStarts.Length - 1);
        var column = offset - _lineStarts[line] + 1;
        return (line + 1, column);
    }

    /// <summary>Returns the source text of the given 1-based line number, without the trailing newline.</summary>
    public string GetLineText(int line)
    {
        if (line < 1 || line > _lineStarts.Length)
        {
            return string.Empty;
        }

        var start = _lineStarts[line - 1];
        var end = line < _lineStarts.Length ? _lineStarts[line] : Text.Length;

        // Trim trailing \r\n / \n.
        while (end > start && (Text[end - 1] == '\n' || Text[end - 1] == '\r'))
        {
            end--;
        }

        return Text[start..end];
    }

    /// <summary>Builds a span for the given 1-based line/column and length, tagged with this file's path.</summary>
    public SourceSpan Span(int line, int column, int length) => new(Path, line, column, length);
}

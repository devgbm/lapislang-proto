namespace Lapis.Diagnostics;

/// <summary>
/// A location range within a source file, used to point diagnostics at the
/// offending source text.
/// </summary>
public readonly record struct SourceSpan(string File, int Line, int Column, int Length)
{
    /// <summary>A zero-length span at the given position, used when no better span is known.</summary>
    public static SourceSpan At(string file, int line, int column) => new(file, line, column, 0);

    public override string ToString() => $"{File}:{Line}:{Column}";
}

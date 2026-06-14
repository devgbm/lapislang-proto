using System.Text;

namespace Lapis.Diagnostics;

/// <summary>
/// Renders diagnostics to a TextWriter in a compiler-style format:
///
///   file.ls:3:10: error LAP0101: type mismatch: expected `Int`, found `Str`
///     3 | var x: Int = "oops";
///       |          ^
/// </summary>
public static class DiagnosticRenderer
{
    /// <summary>
    /// Renders each diagnostic, looking up source excerpts in <paramref name="sources"/>
    /// by <see cref="SourceSpan.File"/>. Files not present in <paramref name="sources"/>
    /// are rendered without an excerpt.
    /// </summary>
    public static void Render(TextWriter writer, IEnumerable<Diagnostic> diagnostics, IReadOnlyDictionary<string, SourceFile> sources)
    {
        foreach (var diagnostic in diagnostics)
        {
            writer.WriteLine(diagnostic.ToString());

            if (sources.TryGetValue(diagnostic.Span.File, out var source) && diagnostic.Span.Line >= 1)
            {
                var lineText = source.GetLineText(diagnostic.Span.Line);
                var lineLabel = diagnostic.Span.Line.ToString();
                var gutter = new string(' ', lineLabel.Length);

                writer.WriteLine($"  {lineLabel} | {lineText}");

                var caretLine = new StringBuilder();
                caretLine.Append("  ").Append(gutter).Append(" | ");
                var column = Math.Max(1, diagnostic.Span.Column);
                caretLine.Append(' ', column - 1);
                var caretLength = Math.Max(1, diagnostic.Span.Length);
                caretLine.Append('^', caretLength);
                writer.WriteLine(caretLine.ToString());
            }
        }
    }

    /// <summary>Writes a one-line summary, e.g. "3 errors, 1 warning".</summary>
    public static void RenderSummary(TextWriter writer, DiagnosticBag bag)
    {
        var errors = bag.ErrorCount;
        var warnings = bag.WarningCount;

        if (errors == 0 && warnings == 0)
        {
            return;
        }

        var parts = new List<string>();
        if (errors > 0)
        {
            parts.Add($"{errors} error{(errors == 1 ? "" : "s")}");
        }
        if (warnings > 0)
        {
            parts.Add($"{warnings} warning{(warnings == 1 ? "" : "s")}");
        }

        writer.WriteLine(string.Join(", ", parts));
    }
}

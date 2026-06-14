namespace Lapis.Diagnostics;

public enum DiagnosticSeverity
{
    Error,
    Warning,
    Info,
}

/// <summary>
/// A single compiler diagnostic: an error/warning/info message tied to a
/// source location, with a stable diagnostic code (e.g. "LAP0101").
/// </summary>
public sealed record Diagnostic(
    DiagnosticSeverity Severity,
    SourceSpan Span,
    string Code,
    string Message)
{
    public static Diagnostic Error(SourceSpan span, string code, string message) =>
        new(DiagnosticSeverity.Error, span, code, message);

    public static Diagnostic Warning(SourceSpan span, string code, string message) =>
        new(DiagnosticSeverity.Warning, span, code, message);

    public static Diagnostic Info(SourceSpan span, string code, string message) =>
        new(DiagnosticSeverity.Info, span, code, message);

    public override string ToString()
    {
        var severity = Severity switch
        {
            DiagnosticSeverity.Error => "error",
            DiagnosticSeverity.Warning => "warning",
            DiagnosticSeverity.Info => "info",
            _ => "unknown",
        };
        return $"{Span}: {severity} {Code}: {Message}";
    }
}

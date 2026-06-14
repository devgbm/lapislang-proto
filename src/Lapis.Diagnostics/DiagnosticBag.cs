using System.Collections;

namespace Lapis.Diagnostics;

/// <summary>
/// Collects diagnostics produced during a compilation pass. Shared by the
/// lexer, parser, type checker, CTFE engine, and code generator so the CLI
/// can report every error from a single run rather than stopping at the
/// first failure.
/// </summary>
public sealed class DiagnosticBag : IEnumerable<Diagnostic>
{
    private readonly List<Diagnostic> _diagnostics = [];

    public int Count => _diagnostics.Count;

    public bool HasErrors => _diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);

    public int ErrorCount => _diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error);

    public int WarningCount => _diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning);

    public void Add(Diagnostic diagnostic) => _diagnostics.Add(diagnostic);

    public void AddError(SourceSpan span, string code, string message) =>
        Add(Diagnostic.Error(span, code, message));

    public void AddWarning(SourceSpan span, string code, string message) =>
        Add(Diagnostic.Warning(span, code, message));

    public void AddInfo(SourceSpan span, string code, string message) =>
        Add(Diagnostic.Info(span, code, message));

    /// <summary>Merges another bag's diagnostics into this one (e.g. combining per-module results).</summary>
    public void AddRange(IEnumerable<Diagnostic> diagnostics) => _diagnostics.AddRange(diagnostics);

    public IEnumerator<Diagnostic> GetEnumerator() => _diagnostics.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

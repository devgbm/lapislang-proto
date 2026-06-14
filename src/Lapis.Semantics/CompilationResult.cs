using Lapis.Diagnostics;

namespace Lapis.Semantics;

/// <summary>
/// The outcome of running one of <see cref="LapisCompiler"/>'s pipeline
/// entry points (<c>run</c>, <c>build</c>, <c>check</c>, etc.).
/// </summary>
public sealed class CompilationResult
{
    public DiagnosticBag Diagnostics { get; } = new();

    public IReadOnlyDictionary<string, SourceFile> Sources { get; }

    /// <summary>
    /// True if this pipeline stage is fully implemented. Earlier phases
    /// return <c>false</c> for stages they don't yet support so the CLI can
    /// report "not yet implemented" without it looking like a compile error.
    /// </summary>
    public bool Implemented { get; init; }

    /// <summary>Process exit code to use when this stage's result is "implemented" (e.g. JIT-run exit code).</summary>
    public int ExitCode { get; init; }

    public CompilationResult(IReadOnlyDictionary<string, SourceFile> sources)
    {
        Sources = sources;
    }

    public bool Success => Implemented && !Diagnostics.HasErrors;
}

using Lapis.Diagnostics;

namespace Lapis.Semantics;

/// <summary>
/// Facade over the full Lapis compilation pipeline (lex → parse → bind →
/// type-check → CTFE fold → monomorphize → codegen). The CLI calls into
/// this class and never touches individual pipeline stages directly, so
/// later phases can flesh out each stage without reshaping the CLI.
///
/// In this phase (project scaffolding), every entry point loads the
/// requested source file(s) and returns <see cref="CompilationResult.Implemented"/>
/// = <c>false</c>, since lexing/parsing/etc. don't exist yet.
/// </summary>
public sealed class LapisCompiler
{
    public int CtfeStepBudget { get; }

    public LapisCompiler(int ctfeStepBudget)
    {
        CtfeStepBudget = ctfeStepBudget;
    }

    /// <summary>Compiles and JIT-executes <paramref name="entryFile"/> (`lapis run`).</summary>
    public CompilationResult Run(string entryFile, IReadOnlyList<string> programArgs)
    {
        var result = LoadEntry(entryFile, out _);
        return new CompilationResult(result) { Implemented = false };
    }

    /// <summary>Ahead-of-time compiles <paramref name="entryFile"/> to a native executable (`lapis build`).</summary>
    public CompilationResult Build(string entryFile, string? outputPath)
    {
        var result = LoadEntry(entryFile, out _);
        return new CompilationResult(result) { Implemented = false };
    }

    /// <summary>Type-checks <paramref name="entryFile"/> without code generation (`lapis check`).</summary>
    public CompilationResult Check(string entryFile)
    {
        var result = LoadEntry(entryFile, out _);
        return new CompilationResult(result) { Implemented = false };
    }

    /// <summary>Emits the generated LLVM IR for <paramref name="entryFile"/> (`lapis --emit-llvm`).</summary>
    public CompilationResult EmitLlvm(string entryFile)
    {
        var result = LoadEntry(entryFile, out _);
        return new CompilationResult(result) { Implemented = false };
    }

    /// <summary>Reformats <paramref name="path"/> (a file or directory) in place (`lapis fmt`).</summary>
    public CompilationResult Format(string path, bool checkOnly)
    {
        return new CompilationResult(new Dictionary<string, SourceFile>()) { Implemented = false };
    }

    /// <summary>Discovers and runs <c>*_test.ls</c> files under <paramref name="directory"/> (`lapis test`).</summary>
    public CompilationResult Test(string directory)
    {
        return new CompilationResult(new Dictionary<string, SourceFile>()) { Implemented = false };
    }

    private static Dictionary<string, SourceFile> LoadEntry(string entryFile, out SourceFile entry)
    {
        entry = SourceFile.FromFile(entryFile);
        return new Dictionary<string, SourceFile> { [entry.Path] = entry };
    }
}

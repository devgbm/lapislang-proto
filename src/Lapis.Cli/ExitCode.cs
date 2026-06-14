namespace Lapis.Cli;

/// <summary>Process exit codes used by the <c>lapis</c> CLI.</summary>
public static class ExitCode
{
    /// <summary>The command completed successfully.</summary>
    public const int Success = 0;

    /// <summary>The compiler reported one or more errors (see emitted diagnostics).</summary>
    public const int CompileError = 1;

    /// <summary>The command-line invocation itself was invalid (bad args, missing file, etc.).</summary>
    public const int UsageError = 2;

    /// <summary>The requested command is not yet implemented in this build.</summary>
    public const int NotImplemented = 3;
}

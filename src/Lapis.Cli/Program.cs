using System.CommandLine;
using Lapis.Cli;
using Lapis.Diagnostics;
using Lapis.Semantics;

var fileArgument = new Argument<string>("file")
{
    Description = "Path to a Lapis source file (.ls)",
};

var runArgsArgument = new Argument<string[]>("args")
{
    Description = "Arguments passed to the program's main function",
    Arity = ArgumentArity.ZeroOrMore,
};

var outputOption = new Option<string?>("--output", "-o")
{
    Description = "Output path for the compiled executable",
};

var emitLlvmOption = new Option<bool>("--emit-llvm")
{
    Description = "Dump the generated LLVM IR instead of executing/compiling",
};

var checkOnlyOption = new Option<bool>("--check")
{
    Description = "Report files that would be reformatted without modifying them",
};

var rootCommand = new RootCommand("lapis - the Lapis (\"Typewise\") language toolchain");

var runCommand = new Command("run", "Compile and JIT-execute a Lapis script");
runCommand.Add(fileArgument);
runCommand.Add(runArgsArgument);
runCommand.SetAction(parseResult =>
{
    var file = parseResult.GetValue(fileArgument)!;
    var args = parseResult.GetValue(runArgsArgument) ?? [];
    return RunPipeline(file, compiler => compiler.Run(file, args), "run");
});

var buildCommand = new Command("build", "Ahead-of-time compile a Lapis script to a native executable");
buildCommand.Add(fileArgument);
buildCommand.Add(outputOption);
buildCommand.SetAction(parseResult =>
{
    var file = parseResult.GetValue(fileArgument)!;
    var output = parseResult.GetValue(outputOption);
    return RunPipeline(file, compiler => compiler.Build(file, output), "build");
});

var checkCommand = new Command("check", "Type-check a Lapis script without generating code");
checkCommand.Add(fileArgument);
checkCommand.SetAction(parseResult =>
{
    var file = parseResult.GetValue(fileArgument)!;
    return RunPipeline(file, compiler => compiler.Check(file), "check");
});

var fmtPathArgument = new Argument<string>("path")
{
    Description = "A Lapis source file or a directory to format",
};

var fmtCommand = new Command("fmt", "Reformat Lapis source files");
fmtCommand.Add(fmtPathArgument);
fmtCommand.Add(checkOnlyOption);
fmtCommand.SetAction(parseResult =>
{
    var path = parseResult.GetValue(fmtPathArgument)!;
    var checkOnly = parseResult.GetValue(checkOnlyOption);
    return RunPipeline(path, compiler => compiler.Format(path, checkOnly), "fmt", requireFile: false);
});

var testDirArgument = new Argument<string>("directory")
{
    Description = "Directory to search for *_test.ls files",
};

var testCommand = new Command("test", "Discover and run *_test.ls files");
testCommand.Add(testDirArgument);
testCommand.SetAction(parseResult =>
{
    var dir = parseResult.GetValue(testDirArgument)!;
    return RunPipeline(dir, compiler => compiler.Test(dir), "test", requireFile: false);
});

var emitLlvmCommand = new Command("emit-llvm", "Dump the generated LLVM IR for a Lapis script");
emitLlvmCommand.Add(fileArgument);
emitLlvmCommand.SetAction(parseResult =>
{
    var file = parseResult.GetValue(fileArgument)!;
    return RunPipeline(file, compiler => compiler.EmitLlvm(file), "emit-llvm");
});

rootCommand.Add(runCommand);
rootCommand.Add(buildCommand);
rootCommand.Add(checkCommand);
rootCommand.Add(fmtCommand);
rootCommand.Add(testCommand);
rootCommand.Add(emitLlvmCommand);

return rootCommand.Parse(args).Invoke();

int RunPipeline(string path, Func<LapisCompiler, CompilationResult> stage, string commandName, bool requireFile = true)
{
    if (requireFile && !File.Exists(path))
    {
        Console.Error.WriteLine($"lapis {commandName}: no such file: {path}");
        return ExitCode.UsageError;
    }

    var config = LapisConfig.Load(requireFile ? Path.GetDirectoryName(Path.GetFullPath(path))! : Path.GetFullPath(path));
    var compiler = new LapisCompiler(config.CtfeStepBudget);

    var result = stage(compiler);

    if (result.Diagnostics.Count > 0)
    {
        DiagnosticRenderer.Render(Console.Error, result.Diagnostics, result.Sources);
        DiagnosticRenderer.RenderSummary(Console.Error, result.Diagnostics);
    }

    if (!result.Implemented)
    {
        Console.Error.WriteLine($"lapis {commandName}: not yet implemented in this build");
        return ExitCode.NotImplemented;
    }

    if (result.Diagnostics.HasErrors)
    {
        return ExitCode.CompileError;
    }

    return result.ExitCode;
}

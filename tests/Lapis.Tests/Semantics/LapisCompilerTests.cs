using Lapis.Cli;
using Lapis.Semantics;
using Xunit;

namespace Lapis.Tests.Semantics;

public class LapisCompilerTests
{
    [Fact]
    public void CheckOfExistingFileIsNotYetImplemented()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, "func main() Int { return 0; }");

            var compiler = new LapisCompiler(LapisConfig.DefaultCtfeStepBudget);
            var result = compiler.Check(tempFile);

            Assert.False(result.Implemented);
            Assert.Empty(result.Diagnostics);
            Assert.Contains(Path.GetFullPath(tempFile), result.Sources.Keys);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}

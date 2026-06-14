using Lapis.Diagnostics;
using Xunit;

namespace Lapis.Tests.Diagnostics;

public class DiagnosticBagTests
{
    [Fact]
    public void EmptyBagHasNoErrors()
    {
        var bag = new DiagnosticBag();

        Assert.False(bag.HasErrors);
        Assert.Equal(0, bag.Count);
    }

    [Fact]
    public void AddErrorIsCountedSeparatelyFromWarnings()
    {
        var bag = new DiagnosticBag();
        var span = SourceSpan.At("test.ls", 1, 1);

        bag.AddWarning(span, "LAP0001", "a warning");
        bag.AddError(span, "LAP0002", "an error");

        Assert.True(bag.HasErrors);
        Assert.Equal(2, bag.Count);
        Assert.Equal(1, bag.ErrorCount);
        Assert.Equal(1, bag.WarningCount);
    }
}

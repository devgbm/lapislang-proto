using Lapis.Cli;
using Xunit;

namespace Lapis.Tests.Cli;

public class LapisConfigTests
{
    [Fact]
    public void DefaultBudgetIsOneMillion()
    {
        Assert.Equal(1_000_000, LapisConfig.Default.CtfeStepBudget);
    }

    [Fact]
    public void ParsesStepBudgetFromCtfeSection()
    {
        var config = LapisConfig.Parse("""
            [ctfe]
            step_budget = 42
            """);

        Assert.Equal(42, config.CtfeStepBudget);
    }

    [Fact]
    public void IgnoresUnknownKeysAndSections()
    {
        var config = LapisConfig.Parse("""
            [package]
            name = "my-project"

            [ctfe]
            step_budget = 7
            other = "ignored"
            """);

        Assert.Equal(7, config.CtfeStepBudget);
    }

    [Fact]
    public void FallsBackToDefaultWhenMissing()
    {
        var config = LapisConfig.Parse("");

        Assert.Equal(LapisConfig.DefaultCtfeStepBudget, config.CtfeStepBudget);
    }
}

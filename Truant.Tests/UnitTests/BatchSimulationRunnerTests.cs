using Truant.Simulation;

namespace Truant.Tests.UnitTests;

public class BatchSimulationRunnerTests
{
    [Fact]
    public void Run_WithSameSeed_IsReproducible()
    {
        var runner = new BatchSimulationRunner();
        BatchSimulationResult first = runner.Run(iterations: 100, days: 100, seed: 123456789);
        BatchSimulationResult second = runner.Run(iterations: 100, days: 100, seed: 123456789);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Run_ReturnsValidAggregateValues()
    {
        BatchSimulationResult result = new BatchSimulationRunner().Run(iterations: 100, days: 100, seed: 987654321);
        Assert.Equal(987654321UL, result.Seed);
        Assert.Equal(100, result.Iterations);
        Assert.Equal(100, result.Days);
        Assert.InRange(result.Completed, 0, result.Iterations);
        Assert.InRange(result.CompletionRate, 0, 1);
        Assert.True(result.AveragePleasure >= 0);
        Assert.InRange(result.MinimumPleasure, 0, result.MaximumPleasure);
        Assert.True(result.MaximumPleasure >= result.AveragePleasure);
        Assert.True(result.AveragePleasurePerDay >= 0);
        Assert.True(result.AverageSemesterPleasurePerDay >= 0);
        Assert.InRange(result.AverageDaysCompleted, 0, result.Days);
    }

    [Fact]
    public void Run_ForOneDay_UsesCorrectPleasureAndCompletionAccounting()
    {
        BatchSimulationResult result = new BatchSimulationRunner().Run(
            iterations: 20,
            days: 1,
            seed: 42);

        Assert.Equal(20, result.Completed);
        Assert.Equal(1, result.AveragePleasure);
        Assert.Equal(1, result.AveragePleasurePerDay);
        Assert.Equal(1, result.AverageSemesterPleasurePerDay);
        Assert.Equal(1, result.AverageDaysCompleted);
        Assert.Equal(1, result.CompletionRate);
    }

    [Fact]
    public void Run_WithDifferentSeeds_ProducesDifferentScenarioAggregates()
    {
        var runner = new BatchSimulationRunner();
        BatchSimulationResult first = runner.Run(iterations: 100, days: 100, seed: 1);
        BatchSimulationResult second = runner.Run(iterations: 100, days: 100, seed: 2);
        Assert.NotEqual(first, second with { Seed = first.Seed });
    }
}

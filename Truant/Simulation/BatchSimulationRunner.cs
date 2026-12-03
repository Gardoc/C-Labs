using Truant.Models;
using Truant.Rules;
using Truant.Strategies;

namespace Truant.Simulation;

public sealed record BatchSimulationResult(
    ulong Seed,
    int Iterations,
    int Days,
    int Completed,
    double AveragePleasure,
    double MinimumPleasure,
    double MaximumPleasure,
    double AveragePleasurePerDay,
    double AverageSemesterPleasurePerDay,
    double AverageDaysCompleted,
    double CompletionRate);

public sealed class BatchSimulationRunner
{
    public BatchSimulationResult Run(int iterations = 1000, int days = SemesterSimulator.SemesterLength, ulong? seed = null)
    {
        if (iterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(iterations));
        if (days <= 0)
            throw new ArgumentOutOfRangeException(nameof(days));

        ulong actualSeed = seed ?? unchecked((ulong)Random.Shared.NextInt64(1, long.MaxValue));
        var random = new RandomGenerator(actualSeed);
        var strategy = new StudentStrategy(new TeacherPredictor(), verbose: false);
        int completed = 0;
        double totalPleasure = 0;
        double minimumPleasure = double.PositiveInfinity;
        double maximumPleasure = 0;
        double totalDays = 0;
        double totalSemesterPleasurePerDay = 0;

        for (int iteration = 0; iteration < iterations; iteration++)
        {
            var teachers = TeacherGenerator.CreateTeachers(random);
            var history = new List<DayResult>(days);
            var state = new StudentState();

            for (int day = 0; day < days; day++)
            {
                var decisions = strategy.Decide(history);
                var yesterday = history.Count == 0
                    ? Enum.GetValues<Subject>().ToDictionary(subject => subject, _ => false)
                    : history[^1].Asked;
                var asked = new Dictionary<Subject, bool>();
                bool expelled = false;

                foreach (var teacher in teachers)
                {
                    bool wasAsked = TeacherRuleLogic.ShouldAsk(
                        teacher,
                        yesterday,
                        () => random.NextDouble());
                    asked[teacher.Subject] = wasAsked;

                    if (!decisions[teacher.Subject])
                    {
                        state.MissedLessons++;
                        state.Pleasure++;
                        if (wasAsked)
                        {
                            state.IsExpelled = true;
                            state.Pleasure = 0;
                            expelled = true;
                            break;
                        }
                    }
                }

                history.Add(new DayResult(asked));
                if (expelled)
                    break;

                state.Pleasure++;
                state.DaysCompleted++;
            }

            if (!state.IsExpelled)
                completed++;
            totalPleasure += state.Pleasure;
            minimumPleasure = Math.Min(minimumPleasure, state.Pleasure);
            maximumPleasure = Math.Max(maximumPleasure, state.Pleasure);
            totalDays += state.DaysCompleted;
            if (state.DaysCompleted > 0)
                totalSemesterPleasurePerDay += state.Pleasure / state.DaysCompleted;
        }

        return new BatchSimulationResult(
            actualSeed,
            iterations,
            days,
            completed,
            totalPleasure / iterations,
            minimumPleasure,
            maximumPleasure,
            totalDays == 0 ? 0 : totalPleasure / totalDays,
            totalSemesterPleasurePerDay / iterations,
            totalDays / iterations,
            (double)completed / iterations);
    }
}

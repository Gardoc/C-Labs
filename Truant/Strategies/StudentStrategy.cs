using Truant.Models;

namespace Truant.Strategies;

public class StudentStrategy
{
    private readonly ITeacherPredictor predictor;
    private readonly bool verbose;
    private const double ConfidenceThreshold = 0.45;
    private const double AttendProbabilityThreshold = 0.10;

    public StudentStrategy() : this(new TeacherPredictor(), true)
    {
    }

    public StudentStrategy(ITeacherPredictor predictor, bool verbose = true)
    {
        this.predictor = predictor;
        this.verbose = verbose;
    }

    public Dictionary<Subject, bool> Decide(List<DayResult> history)
    {
        var decisions = new Dictionary<Subject, bool>();
        foreach (Subject subject in Enum.GetValues<Subject>())
        {
            decisions[subject] = ShouldAttend(subject, history);
        }

        return decisions;

    }

    private bool ShouldAttend(Subject subject, List<DayResult> history)
    {
        if (history.Count == 0)
        {
            return true;
        }

        PredictionResult prediction = predictor.Predict(subject, history);
        double askprobability = prediction.AskProbability;
        double confidence = prediction.Confidence;
        if (confidence < ConfidenceThreshold)
        {
            LogDecision(subject, prediction, "ПРИЙТИ");
            return true;
        }

        bool attend = askprobability > AttendProbabilityThreshold;
        LogDecision(subject, prediction, attend ? "ПРИЙТИ" : "ПРОГУЛЯТЬ");
        return attend;
    }

    private void LogDecision(Subject subject, PredictionResult prediction, string decision)
    {
        if (!verbose)
            return;

        Console.WriteLine(
            $"    {subject}: P(спросит) = {prediction.AskProbability:P1}, " +
            $"уверенность = {prediction.Confidence:P1} -> {decision}");
    }
}

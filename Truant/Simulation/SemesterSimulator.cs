using Truant.Clients;
using Truant.Contracts.Teacher;
using Truant.Models;
using Truant.Persistance;
using Truant.Strategies;

namespace Truant.Simulation;

public class SemesterSimulator
{
    public const int SemesterLength = 100;
    private RandomGenerator random;
    private readonly StudentStrategy strategy;
    private StudentState studentState;
    private List<DayResult> history;
    private readonly SemesterRepository repository;
    private readonly TeacherServiceClient teacherServiceClient;

    private int currentDay;
    private long semesterId;

    public SemesterSimulator(RandomGenerator random, StudentStrategy strategy, SemesterRepository repository, TeacherServiceClient teacherServiceClient)
    {
        this.random = random;
        this.strategy = strategy;
        this.repository = repository;
        this.teacherServiceClient = teacherServiceClient;

        studentState = new StudentState();
        history = new List<DayResult>();
        currentDay = 0;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        studentState = new StudentState();
        history = new List<DayResult>();
        currentDay = 0;

        semesterId = await repository.CreateSemesterAsync(studentState, currentDay, random.State, cancellationToken);
        foreach (Subject subject in Enum.GetValues<Subject>())
            await teacherServiceClient.InitializeAsync(semesterId, subject, random.NextSeed(), cancellationToken);
        await repository.UpdateRandomStateAsync(semesterId, random.State, cancellationToken);

        Console.WriteLine($"Создан новый семестр. ID: {semesterId}");
    }

    public async Task ResumeAsync(long semesterId, CancellationToken cancellationToken = default)
    {
        SemesterSnapshot? snapshot = await repository.LoadSemesterAsync(semesterId, cancellationToken, includeLegacyTeachers: false);

        if (snapshot == null)
        {
            throw new InvalidOperationException($"Семестр с ID {semesterId} не найден.");
        }

        if (snapshot.Status != "in_progress")
        {
            throw new InvalidOperationException($"Нельзя продолжить семестр со статусом: {snapshot.Status}");
        }

        this.semesterId = snapshot.Id;
        currentDay = snapshot.CurrentDay;

        studentState = snapshot.Student;
        history = snapshot.History;

        random = new RandomGenerator(unchecked((ulong)snapshot.RandomState));

        Console.WriteLine("Семестр успешно восстановлен!");
        Console.WriteLine($"ID: {semesterId}");
        Console.WriteLine($"Продолжаем с дня: {currentDay + 1}");
        Console.WriteLine($"Дней в истории: {history.Count}");
        Console.WriteLine();
    }

    public async Task<bool> RunDayAsync(CancellationToken cancellationToken = default)
    {
        currentDay++;

        Console.WriteLine($"День {currentDay}");

        var decisions = strategy.Decide(history);
        var today = new Dictionary<Subject, bool>();

        bool isExpelled = false;

        foreach (Subject subject in Enum.GetValues<Subject>())
        {
            var request = new AskTeacherRequest
            {
                SemesterId = semesterId,
                DayNumber = currentDay,
            };

            AskTeacherResponse response = await teacherServiceClient.AskAsync(request, subject, cancellationToken);

            bool willAsk = response.WasAsked;

            today[subject] = willAsk;

            bool willAttend = decisions[subject];

            Console.WriteLine(
                $"{subject}: " +
                $"студент {(willAttend ? "пришел" : "прогулял")}, " +
                $"преподаватель {(willAsk ? "спросил" : "не спросил")}");

            if (!willAttend)
            {
                studentState.MissedLessons++;
                studentState.Pleasure++;

                if (willAsk)
                {
                    studentState.IsExpelled = true;
                    studentState.Pleasure = 0;
                    isExpelled = true;

                    Console.WriteLine("СТУДЕНТ ВЫЛЕТЕЛ!");
                    break;
                }
            }
        }

        if (!isExpelled)
        {
            studentState.Pleasure++;
            studentState.DaysCompleted++;
        }

        var dayResult = new DayResult(today);
        history.Add(dayResult);

        await repository.SaveDayAsync(semesterId, currentDay, studentState, dayResult, random.State, cancellationToken);

        if (isExpelled)
        {
            return false;
        }

        if (currentDay >= SemesterLength)
        {
            await repository.CompleteSemesterAsync(semesterId, cancellationToken);
            Console.WriteLine("Семестр завершён.");
        }

        Console.WriteLine($"Удовольствие: {studentState.Pleasure}");

        Console.WriteLine(
            $"Среднее удовольствие в день: " +
            $"{studentState.Pleasure / studentState.DaysCompleted:F2}");

        Console.WriteLine();

        return true;
    }

    public StudentState GetStudentState()
    {
        return studentState;
    }
}

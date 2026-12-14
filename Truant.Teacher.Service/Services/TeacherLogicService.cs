using System.Net.Http.Json;
using Truant.Contracts.History;
using Truant.Contracts.Teacher;
using Truant.Teacher.Service.Data;
using Truant.Teacher.Service.Models;

namespace Truant.Teacher.Service.Services;

public sealed class TeacherLogicService
{
    private static readonly string[] Subjects = ["Calculus", "LinearAlgebra", "DiscreteMath", "Programming", "Physics", "English"];
    private readonly TeacherRepository repository;
    private readonly HttpClient historyClient;
    private readonly string subject;
    private readonly SemaphoreSlim sessionLock = new(1, 1);

    public TeacherLogicService(TeacherRepository repository, HttpClient historyClient, IConfiguration configuration)
    {
        this.repository = repository;
        this.historyClient = historyClient;
        subject = configuration["Teacher:Subject"] ?? throw new InvalidOperationException("Teacher:Subject не задан.");
        if (!Subjects.Contains(subject, StringComparer.Ordinal))
            throw new InvalidOperationException($"Неизвестный предмет преподавателя: {subject}.");
    }

    public async Task<TeacherSessionResponse> InitializeAsync(InitializeTeacherRequest request, CancellationToken cancellationToken = default)
    {
        if (request.SemesterId <= 0) throw new ArgumentException("Некорректный ID семестра.", nameof(request));
        var random = new TeacherRandomGenerator(unchecked((ulong)request.RandomSeed));
        int rule = random.Next(0, 3);
        string? subjectA = rule == 0 ? null : Subjects[random.Next(0, Subjects.Length)];
        string? subjectB = null;
        if (rule == 2)
        {
            do
            {
                subjectB = Subjects[random.Next(0, Subjects.Length)];
            }
            while (subjectB == subjectA);
        }
        await repository.SaveSessionAsync(new TeacherSession
        {
            SemesterId = request.SemesterId, Subject = subject, Rule = rule,
            SubjectA = subjectA, SubjectB = subjectB, RandomState = random.State
        }, cancellationToken);
        return new TeacherSessionResponse { SemesterId = request.SemesterId, Subject = subject };
    }

    public async Task<AskTeacherResponse?> AskAsync(AskTeacherRequest request, CancellationToken cancellationToken = default)
    {
        await sessionLock.WaitAsync(cancellationToken);
        try
        {
        TeacherAnswer? savedAnswer = await repository.GetAnswerAsync(request.SemesterId, request.DayNumber, subject, cancellationToken);
        if (savedAnswer != null)
        {
            await PublishAnswerAsync(request, savedAnswer.WasAsked, cancellationToken);
            return new AskTeacherResponse { Subject = subject, WasAsked = savedAnswer.WasAsked };
        }
        TeacherSession? teacher = await repository.GetSessionAsync(request.SemesterId, subject, cancellationToken);
        if (teacher == null) return null;
        bool wasAsked;
        switch (teacher.Rule)
        {
            case 0:
                var random = new TeacherRandomGenerator(unchecked((ulong)teacher.RandomState));
                wasAsked = random.NextDouble() < 0.5;
                teacher.RandomState = random.State;
                break;
            case 1:
                wasAsked = await WasAskedYesterdayAsync(request, teacher.SubjectA!, cancellationToken);
                break;
            case 2:
                bool askedA = await WasAskedYesterdayAsync(request, teacher.SubjectA!, cancellationToken);
                bool askedB = await WasAskedYesterdayAsync(request, teacher.SubjectB!, cancellationToken);
                wasAsked = askedA != askedB;
                break;
            default: throw new InvalidOperationException($"Неизвестное правило преподавателя: {teacher.Rule}");
        }
        await repository.SaveAnswerAsync(teacher, request.DayNumber, wasAsked, cancellationToken);
        await PublishAnswerAsync(request, wasAsked, cancellationToken);
        return new AskTeacherResponse { Subject = subject, WasAsked = wasAsked };
        }
        finally
        {
            sessionLock.Release();
        }
    }

    private async Task PublishAnswerAsync(AskTeacherRequest request, bool wasAsked, CancellationToken cancellationToken)
    {
        using var historyResponse = await historyClient.PostAsJsonAsync("api/History/queue", new QueueHistoryRequest
        {
            SemesterId = request.SemesterId, DayNumber = request.DayNumber, Subject = subject, WasAsked = wasAsked
        }, cancellationToken);
        historyResponse.EnsureSuccessStatusCode();
    }

    private async Task<bool> WasAskedYesterdayAsync(AskTeacherRequest request, string referencedSubject, CancellationToken cancellationToken)
    {
        if (request.DayNumber <= 1) return false;
        string url = $"api/History/{request.SemesterId}/yesterday/{Uri.EscapeDataString(referencedSubject)}?dayNumber={request.DayNumber}";
        using var response = await historyClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"History Service не вернул историю для {referencedSubject}: {(int)response.StatusCode}.");
        YesterdayHistoryResponse? result = await response.Content.ReadFromJsonAsync<YesterdayHistoryResponse>(cancellationToken: cancellationToken);
        return result?.WasAsked ?? throw new InvalidOperationException("History Service вернул пустой ответ.");
    }
}

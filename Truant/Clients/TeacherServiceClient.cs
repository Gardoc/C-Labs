using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Truant.Contracts.Teacher;
using Truant.Models;

namespace Truant.Clients;

public sealed class TeacherServiceClient
{
    private readonly IHttpClientFactory clientFactory;
    private readonly IReadOnlyDictionary<Subject, string> serviceNames;

    public TeacherServiceClient(IHttpClientFactory clientFactory, IConfiguration configuration)
    {
        this.clientFactory = clientFactory;
        serviceNames = Enum.GetValues<Subject>().ToDictionary(subject => subject, subject => configuration[$"TeacherServices:{subject}"] ?? throw new InvalidOperationException($"Адрес преподавателя {subject} не найден."));
    }

    public async Task InitializeAsync(long semesterId, Subject subject, long randomSeed, CancellationToken cancellationToken = default)
    {
        using var response = await GetClient(subject).PostAsJsonAsync("api/Teacher/session", new InitializeTeacherRequest { SemesterId = semesterId, RandomSeed = randomSeed }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<AskTeacherResponse> AskAsync(AskTeacherRequest request, Subject subject, CancellationToken cancellationToken = default)
    {
        using var response = await GetClient(subject).PostAsJsonAsync("api/Teacher/ask", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AskTeacherResponse>(cancellationToken: cancellationToken) ?? throw new InvalidOperationException($"Преподаватель {subject} вернул пустой ответ.");
    }

    private HttpClient GetClient(Subject subject)
    {
        if (!serviceNames.ContainsKey(subject)) throw new ArgumentOutOfRangeException(nameof(subject));
        return clientFactory.CreateClient($"teacher:{subject}");
    }
}

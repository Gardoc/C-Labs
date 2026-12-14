using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Truant.Models;
using Truant.Persistance;
using Truant.Services;
using Truant.Simulation;
using Truant.Strategies;
using Truant.Clients;

var startupOptions = new SimulationStartupOptions();

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);

builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddSingleton<RandomGenerator>();
builder.Services.AddSingleton<StudentStrategy>();
builder.Services.AddSingleton<SemesterSimulator>();
builder.Services.AddSingleton<BatchSimulationRunner>();
builder.Services.AddSingleton<SemesterRepository>();
foreach (Subject subject in Enum.GetValues<Subject>())
{
    string url = builder.Configuration[$"TeacherServices:{subject}"]
        ?? throw new InvalidOperationException($"Адрес преподавателя {subject} не найден.");
    builder.Services.AddHttpClient($"teacher:{subject}", client =>
    {
        client.BaseAddress = new Uri(url.TrimEnd('/') + "/");
    });
}
builder.Services.AddSingleton<TeacherServiceClient>();
builder.Services.AddSingleton(startupOptions);

builder.Services.AddSingleton(provider =>
{
    string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Строка подключения не найдена.");

    return new DatabaseConnectionFactory(connectionString);
});

builder.Services.AddHostedService<SemesterHostedService>();
builder.Services.AddHostedService<KeyboardShutdownService>();

var host = builder.Build();

SemesterSnapshot? latestSemester;

using (var scope = host.Services.CreateScope())
{
    var repository = scope.ServiceProvider.GetRequiredService<SemesterRepository>();

    latestSemester = await repository.GetLatestUnfinishedSemesterAsync(includeLegacyTeachers: false);
}

Console.WriteLine("=================================");
Console.WriteLine("       СИМУЛЯТОР СЕМЕСТРА");
Console.WriteLine("=================================");
Console.WriteLine();

Console.WriteLine("1. Начать новый семестр");

if (latestSemester != null)
{
    Console.WriteLine(
        $"2. Продолжить последний незавершённый семестр " +
        $"(ID: {latestSemester.Id}, день: {latestSemester.CurrentDay})");
}
else
{
    Console.WriteLine("2. Продолжить последний семестр (нет доступных)");
}

Console.WriteLine("3. Запустить 1000 симуляций по 100 дней");

Console.WriteLine();

while (true)
{
    Console.Write("Выберите режим: ");
    string? choice = Console.ReadLine();

    if (choice == "1")
    {
        startupOptions.ResumeExisting = false;
        break;
    }

    if (choice == "2" && latestSemester != null)
    {
        startupOptions.ResumeExisting = true;
        startupOptions.SemesterId = latestSemester.Id;
        break;
    }

    if (choice == "3")
    {
        var runner = host.Services.GetRequiredService<BatchSimulationRunner>();
        var result = runner.Run();
        Console.WriteLine();
        Console.WriteLine($"Seed: {result.Seed}");
        Console.WriteLine($"Завершено семестров: {result.Completed}/{result.Iterations} ({result.CompletionRate:P1})");
        Console.WriteLine($"Среднее удовольствие: {result.AveragePleasure:F2}");
        Console.WriteLine($"Минимальное удовольствие: {result.MinimumPleasure:F2}");
        Console.WriteLine($"Максимальное удовольствие: {result.MaximumPleasure:F2}");
        Console.WriteLine($"Среднее удовольствие за пройденный день: {result.AveragePleasurePerDay:F2}");
        Console.WriteLine($"Среднее семестровое удовольствие за день: {result.AverageSemesterPleasurePerDay:F2}");
        Console.WriteLine($"Среднее число пройденных дней: {result.AverageDaysCompleted:F2}/{result.Days}");
        return;
    }

    Console.WriteLine("Некорректный выбор. Попробуйте ещё раз.");
    Console.WriteLine();
}

Console.WriteLine();

await host.RunAsync();

using Truant.History.Service.Data;

namespace Truant.History.Service;

public sealed class HistoryQueueWorker : BackgroundService
{
    private readonly HistoryRepository repository;

    public HistoryQueueWorker(HistoryRepository repository) => this.repository = repository;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await repository.ProcessQueueAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMilliseconds(100), stoppingToken);
        }
    }
}

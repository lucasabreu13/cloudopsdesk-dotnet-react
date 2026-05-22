namespace CloudOpsDesk.Worker;

public sealed class Worker(
    CloudOpsDesk.Application.Abstractions.IOutboxProcessor outboxProcessor,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dispatched = await outboxProcessor.DispatchPendingAsync(20, stoppingToken);

                if (dispatched > 0)
                {
                    logger.LogInformation("Dispatched {OutboxCount} outbox messages.", dispatched);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unexpected error while dispatching outbox messages.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}

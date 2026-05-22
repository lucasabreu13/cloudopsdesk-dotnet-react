namespace CloudOpsDesk.Application.Abstractions;

public interface IOutboxProcessor
{
    Task<int> DispatchPendingAsync(int batchSize, CancellationToken cancellationToken);
}

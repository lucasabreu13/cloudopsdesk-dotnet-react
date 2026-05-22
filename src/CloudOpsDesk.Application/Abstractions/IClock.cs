namespace CloudOpsDesk.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

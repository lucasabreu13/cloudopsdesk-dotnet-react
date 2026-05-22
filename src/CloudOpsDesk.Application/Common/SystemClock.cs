using CloudOpsDesk.Application.Abstractions;

namespace CloudOpsDesk.Application.Common;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

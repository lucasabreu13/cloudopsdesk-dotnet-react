using System.Text.Json;
using System.Text.Json.Serialization;
using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Tickets;
using Microsoft.Extensions.Caching.Distributed;

namespace CloudOpsDesk.Infrastructure.Caching;

public sealed class DistributedDashboardCache(IDistributedCache cache) : IDashboardCache
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(45)
    };

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    public async Task<DashboardResponse?> GetAsync(string tenantSlug, CancellationToken cancellationToken)
    {
        var payload = await cache.GetStringAsync(BuildKey(tenantSlug), cancellationToken);

        return string.IsNullOrWhiteSpace(payload)
            ? null
            : JsonSerializer.Deserialize<DashboardResponse>(payload, SerializerOptions);
    }

    public Task SetAsync(string tenantSlug, DashboardResponse dashboard, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(dashboard, SerializerOptions);

        return cache.SetStringAsync(BuildKey(tenantSlug), payload, CacheOptions, cancellationToken);
    }

    public Task RemoveAsync(string tenantSlug, CancellationToken cancellationToken)
    {
        return cache.RemoveAsync(BuildKey(tenantSlug), cancellationToken);
    }

    private static string BuildKey(string tenantSlug) => $"cloudopsdesk:dashboard:{tenantSlug.Trim().ToLowerInvariant()}";

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}

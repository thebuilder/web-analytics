using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using TheBuilder.WebAnalytics.Configuration;

namespace TheBuilder.WebAnalytics.Services;

public interface IAnalyticsConnectionNameService
{
    Task<string> GetDisplayNameAsync(
        AnalyticsConnection connection,
        CancellationToken cancellationToken);
}

public sealed class AnalyticsConnectionNameService(
    IAnalyticsProviderClientResolver clients,
    IMemoryCache cache) : IAnalyticsConnectionNameService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    // Short, so the name comes back soon after the provider does, but long enough that a provider that
    // hangs does not hold up every dashboard load for its full timeout.
    private static readonly TimeSpan FailureCacheDuration = TimeSpan.FromMinutes(1);

    public async Task<string> GetDisplayNameAsync(
        AnalyticsConnection connection,
        CancellationToken cancellationToken)
    {
        var fallback = FirstNonEmpty(
            AnalyticsProviderCatalog.Default.Get(connection.Provider).GetIdentifier(connection),
            connection.DisplayName,
            connection.Key.ToString());
        if (!connection.IsConfigured) return fallback;

        var cacheKey = string.Join(':',
            "analytics-connection-name",
            connection.Key,
            connection.Provider,
            connection.ProjectId,
            connection.SiteId,
            connection.Team ?? string.Empty);

        try
        {
            return await cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheDuration;
                return await clients.Get(connection).GetDisplayNameAsync(connection, cancellationToken);
            }) ?? fallback;
        }
        catch (Exception exception) when (IsLookupFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            return cache.Set(cacheKey, fallback, FailureCacheDuration);
        }
    }

    private static bool IsLookupFailure(Exception exception) =>
        exception is OperationCanceledException or AnalyticsProviderApiException or HttpRequestException or JsonException;

    private static string FirstNonEmpty(params string[] values) =>
        values.First(value => !string.IsNullOrWhiteSpace(value));
}

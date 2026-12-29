using Microsoft.Extensions.Caching.Memory;

namespace TheBuilder.WebAnalytics.Services;

/// <summary>
/// Caches reports and lets identical requests share one operation. It does not limit how many run at
/// once: <see cref="AnalyticsProviderRequestGate"/> queues the calls to the provider.
/// </summary>
public sealed class AnalyticsReportCache : IDisposable
{
    internal const int DefaultMaximumEntries = 500;

    private readonly MemoryCache _cache;
    private readonly Dictionary<string, InflightOperation> _inflight = [];
    private readonly object _inflightLock = new();
    public AnalyticsReportCache()
        : this(DefaultMaximumEntries)
    {
    }

    internal AnalyticsReportCache(int maximumEntries)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumEntries);
        _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = maximumEntries });
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        TimeSpan duration,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(factory);
        cancellationToken.ThrowIfCancellationRequested();

        if (duration <= TimeSpan.Zero)
        {
            return await factory(cancellationToken);
        }

        if (_cache.TryGetValue(key, out T? cached))
        {
            return cached!;
        }

        InflightOperation operation;
        InflightOperation? cancellingOperation = null;
        lock (_inflightLock)
        {
            if (_cache.TryGetValue(key, out cached))
            {
                return cached!;
            }

            if (!_inflight.TryGetValue(key, out operation!))
            {
                operation = new InflightOperation(typeof(T));
                operation.Task = new Lazy<Task<object?>>(() => CreateAsync(key, duration, factory, operation));
                _inflight[key] = operation;
            }

            if (operation.CancellationRequested)
            {
                cancellingOperation = operation;
            }

            if (operation.ValueType != typeof(T))
            {
                throw new InvalidOperationException($"The report cache key '{key}' is already in use for {operation.ValueType.Name}.");
            }

            if (cancellingOperation is null)
            {
                operation.Waiters++;
                _ = operation.Task!.Value;
            }
        }

        if (cancellingOperation is not null)
        {
            try
            {
                await cancellingOperation.Task!.Value.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellingOperation.CancellationRequested)
            {
                // The cancelled operation has to leave the in-flight list before this retry starts.
            }

            return await GetOrCreateAsync(key, duration, factory, cancellationToken);
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return (T)(await operation.Task!.Value.WaitAsync(cancellationToken))!;
        }
        finally
        {
            ReleaseWaiter(operation);
        }
    }

    public void Dispose() => _cache.Dispose();

    private async Task<object?> CreateAsync<T>(
        string key,
        TimeSpan duration,
        Func<CancellationToken, Task<T>> factory,
        InflightOperation operation)
    {
        try
        {
            var value = await factory(operation.Cancellation.Token);
            _cache.Set(key, value, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = duration,
                Size = 1
            });
            return value;
        }
        finally
        {
            lock (_inflightLock)
            {
                if (_inflight.GetValueOrDefault(key) == operation)
                {
                    _inflight.Remove(key);
                }

                operation.IsCompleted = true;
                DisposeCancellationIfUnused(operation);
            }
        }
    }

    private void ReleaseWaiter(InflightOperation operation)
    {
        var cancelOperation = false;
        lock (_inflightLock)
        {
            operation.Waiters--;
            if (operation.Waiters != 0)
            {
                return;
            }

            if (operation.IsCompleted)
            {
                DisposeCancellationIfUnused(operation);
            }
            else if (!operation.CancellationRequested)
            {
                operation.CancellationRequested = true;
                operation.CancellationInProgress = true;
                cancelOperation = true;
            }
        }

        if (!cancelOperation)
        {
            return;
        }

        try
        {
            operation.Cancellation.Cancel();
        }
        finally
        {
            lock (_inflightLock)
            {
                operation.CancellationInProgress = false;
                DisposeCancellationIfUnused(operation);
            }
        }
    }

    private static void DisposeCancellationIfUnused(InflightOperation operation)
    {
        if (!operation.IsCompleted ||
            operation.Waiters != 0 ||
            operation.CancellationInProgress ||
            operation.CancellationDisposed)
        {
            return;
        }

        operation.Cancellation.Dispose();
        operation.CancellationDisposed = true;
    }

    private sealed class InflightOperation(Type valueType)
    {
        public Type ValueType { get; } = valueType;
        public CancellationTokenSource Cancellation { get; } = new();
        public Lazy<Task<object?>>? Task { get; set; }
        public int Waiters { get; set; }
        public bool IsCompleted { get; set; }
        public bool CancellationRequested { get; set; }
        public bool CancellationInProgress { get; set; }
        public bool CancellationDisposed { get; set; }
    }
}

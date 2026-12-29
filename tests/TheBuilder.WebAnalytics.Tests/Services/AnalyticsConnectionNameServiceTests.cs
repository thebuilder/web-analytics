using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Moq;
using TheBuilder.WebAnalytics.Configuration;
using TheBuilder.WebAnalytics.Models;
using TheBuilder.WebAnalytics.Services;

namespace TheBuilder.WebAnalytics.Tests.Services;

public sealed class AnalyticsConnectionNameServiceTests
{
    [Fact]
    public async Task Resolves_and_caches_the_vercel_project_name()
    {
        var client = new Mock<IAnalyticsProviderClient>(MockBehavior.Strict);
        var connection = CreateConnection();
        client.Setup(item => item.GetDisplayNameAsync(connection, It.IsAny<CancellationToken>()))
            .ReturnsAsync("health-platform");
        var service = CreateService(client.Object);

        var first = await service.GetDisplayNameAsync(connection, CancellationToken.None);
        var second = await service.GetDisplayNameAsync(connection, CancellationToken.None);

        Assert.Equal("health-platform", first);
        Assert.Equal(first, second);
        client.Verify(item => item.GetDisplayNameAsync(connection, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Falls_back_to_project_id_when_metadata_is_unavailable()
    {
        var client = new Mock<IAnalyticsProviderClient>(MockBehavior.Strict);
        var connection = CreateConnection();
        client.Setup(item => item.GetDisplayNameAsync(connection, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AnalyticsProviderApiException(System.Net.HttpStatusCode.Forbidden, AnalyticsProvider.Vercel));
        var service = CreateService(client.Object);

        var result = await service.GetDisplayNameAsync(connection, CancellationToken.None);

        Assert.Equal("project", result);
    }

    [Fact]
    public async Task A_failed_lookup_is_not_repeated_for_a_minute()
    {
        var clock = new TestClock();
        var client = new Mock<IAnalyticsProviderClient>(MockBehavior.Strict);
        var connection = CreateConnection();
        client.SetupSequence(item => item.GetDisplayNameAsync(connection, It.IsAny<CancellationToken>()))
            // What a provider that hangs ends in: the HTTP client's timeout.
            .ThrowsAsync(new TaskCanceledException("timed out"))
            .ReturnsAsync("health-platform");
        var service = CreateService(client.Object, clock);

        Assert.Equal("project", await service.GetDisplayNameAsync(connection, CancellationToken.None));
        clock.UtcNow += TimeSpan.FromSeconds(59);
        Assert.Equal("project", await service.GetDisplayNameAsync(connection, CancellationToken.None));
        clock.UtcNow += TimeSpan.FromSeconds(2);
        Assert.Equal("health-platform", await service.GetDisplayNameAsync(connection, CancellationToken.None));
    }

    [Fact]
    public async Task A_dashboard_that_was_closed_says_nothing_about_the_provider()
    {
        using var closed = new CancellationTokenSource();
        var client = new Mock<IAnalyticsProviderClient>(MockBehavior.Strict);
        var connection = CreateConnection();
        client.Setup(item => item.GetDisplayNameAsync(connection, closed.Token))
            .Returns(async () =>
            {
                await closed.CancelAsync();
                throw new OperationCanceledException(closed.Token);
            });
        client.Setup(item => item.GetDisplayNameAsync(connection, CancellationToken.None))
            .ReturnsAsync("health-platform");
        var service = CreateService(client.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetDisplayNameAsync(connection, closed.Token));

        Assert.Equal("health-platform", await service.GetDisplayNameAsync(connection, CancellationToken.None));
    }

    [Fact]
    public async Task Caches_project_names_per_connection_identity()
    {
        var client = new Mock<IAnalyticsProviderClient>(MockBehavior.Strict);
        client.Setup(item => item.GetDisplayNameAsync(
                It.IsAny<AnalyticsConnection>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalyticsConnection connection, CancellationToken _) => connection.DisplayName);
        var service = CreateService(client.Object);
        var flags = CreateConnection() with
        {
            Key = Guid.Parse("22222222-2222-2222-2222-222222222220"),
            DisplayName = "Mock · Feature flags",
            AccessToken = string.Empty,
            ProjectId = string.Empty,
            Team = null,
            MockScenario = MockAnalyticsScenario.Flags
        };
        var events = flags with
        {
            Key = Guid.Parse("33333333-3333-3333-3333-333333333330"),
            DisplayName = "Mock · Custom events",
            MockScenario = MockAnalyticsScenario.Events
        };

        var flagName = await service.GetDisplayNameAsync(flags, CancellationToken.None);
        var eventName = await service.GetDisplayNameAsync(events, CancellationToken.None);

        Assert.Equal("Mock · Feature flags", flagName);
        Assert.Equal("Mock · Custom events", eventName);
        client.Verify(item => item.GetDisplayNameAsync(
            It.IsAny<AnalyticsConnection>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static AnalyticsConnection CreateConnection() => new(
        Guid.Parse("11111111-1111-1111-1111-111111111110"),
        "Old display name",
        AnalyticsProvider.Vercel,
        "secret",
        "project",
        "team_123",
        string.Empty,
        [],
        [],
        true,
        new HashSet<Guid>(),
        new HashSet<string>());

    private static AnalyticsConnectionNameService CreateService(IAnalyticsProviderClient client, TestClock? clock = null) =>
        new(new TestAnalyticsProviderClientResolver(client), new MemoryCache(new MemoryCacheOptions { Clock = clock }));

    private sealed class TestClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }
}

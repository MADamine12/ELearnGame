using System.Threading.Channels;
using LearnRealm.Application.Abstractions;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace LearnRealm.Api.Hubs;

public sealed record LeaderboardScoreChanged(Guid UserId, int TotalExperiencePoints);

public sealed class LeaderboardUpdateQueue : ILeaderboardUpdatePublisher
{
    private readonly Channel<LeaderboardScoreChanged> _updates =
        Channel.CreateBounded<LeaderboardScoreChanged>(
            new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });

    public Task PublishScoreChangedAsync(
        Guid userId,
        int totalExperiencePoints,
        CancellationToken cancellationToken) =>
        _updates.Writer.WriteAsync(
            new LeaderboardScoreChanged(userId, totalExperiencePoints),
            cancellationToken).AsTask();

    public IAsyncEnumerable<LeaderboardScoreChanged> ReadAllAsync(CancellationToken cancellationToken) =>
        _updates.Reader.ReadAllAsync(cancellationToken);
}

public sealed class LeaderboardUpdateWorker(
    LeaderboardUpdateQueue updates,
    IHubContext<LeaderboardsHub> hubContext,
    ILogger<LeaderboardUpdateWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var update in updates.ReadAllAsync(stoppingToken))
        {
            try
            {
                await Task.WhenAll(
                    SendAsync(LeaderboardPeriod.Weekly, update, stoppingToken),
                    SendAsync(LeaderboardPeriod.AllTime, update, stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to publish a leaderboard update for user {UserId}.", update.UserId);
            }
        }
    }

    private Task SendAsync(
        LeaderboardPeriod period,
        LeaderboardScoreChanged update,
        CancellationToken cancellationToken) =>
        hubContext.Clients
            .Group(LeaderboardsHub.PeriodGroupName(period))
            .SendAsync("LeaderboardChanged", update, cancellationToken);
}

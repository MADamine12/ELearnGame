using LearnRealm.Application.Abstractions;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace LearnRealm.Api.Hubs;

public sealed class DuelTimeoutWorker(
    IServiceScopeFactory scopeFactory,
    IHubContext<DuelsHub> hubContext,
    ILogger<DuelTimeoutWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var duelService = scope.ServiceProvider.GetRequiredService<IDuelRealtimeService>();
                var expiredRounds = await duelService.AdvanceExpiredRoundsAsync(stoppingToken);
                foreach (var result in expiredRounds)
                {
                    var eventName = result.Status == DuelStatus.Completed
                        ? "DuelCompleted"
                        : "DuelRoundCompleted";
                    await hubContext.Clients
                        .Group(DuelsHub.GroupName(result.DuelId))
                        .SendAsync(eventName, result, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to advance expired duel rounds.");
            }
        }
    }
}

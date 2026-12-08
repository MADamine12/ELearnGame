using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Api.Controllers;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LearnRealm.Api.Hubs;

[Authorize]
public sealed class LeaderboardsHub(
    ILeaderboardService leaderboards,
    TimeProvider timeProvider) : Hub
{
    public async Task<IReadOnlyList<LeaderboardRow>> JoinLeaderboard(
        LeaderboardPeriod period,
        Guid? classId = null,
        bool friendsOnly = false,
        int limit = 50)
    {
        if (!CurrentUser.TryGetId(Context.User!, out var userId))
        {
            throw new HubException("A valid user identity is required.");
        }

        if (!Enum.IsDefined(period) || limit is < 1 or > 100)
        {
            throw new HubException("Leaderboard parameters are invalid.");
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var periodStartDate = period == LeaderboardPeriod.Weekly
            ? today.AddDays(-(((int)today.DayOfWeek + 6) % 7))
            : new DateOnly(1, 1, 1);
        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            PeriodGroupName(period),
            Context.ConnectionAborted);

        return await leaderboards.GetAsync(
            new LeaderboardQuery(
                period,
                periodStartDate,
                classId,
                Limit: limit,
                ViewerUserId: userId,
                FriendsOnly: friendsOnly),
            Context.ConnectionAborted);
    }

    public Task LeaveLeaderboard(LeaderboardPeriod period) =>
        Enum.IsDefined(period)
            ? Groups.RemoveFromGroupAsync(Context.ConnectionId, PeriodGroupName(period), Context.ConnectionAborted)
            : Task.FromException(new HubException("Leaderboard period is invalid."));

    internal static string PeriodGroupName(LeaderboardPeriod period) => $"leaderboard:{period}";
}

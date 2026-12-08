using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Api.Controllers;
using LearnRealm.Domain.Enums;
using LearnRealm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LearnRealm.Api.Hubs;

[Authorize(Roles = "Student")]
public sealed class DuelsHub(IDuelRealtimeService duels) : Hub
{
    public async Task<DuelJoinResult> JoinDuel(Guid duelId)
    {
        if (!CurrentUser.TryGetId(Context.User!, out var userId))
        {
            throw new HubException("A valid student identity is required.");
        }

        var result = await duels.JoinAsync(userId, duelId, Context.ConnectionAborted);
        if (result is null)
        {
            throw new HubException("The duel was not found or the student is not a participant.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(duelId), Context.ConnectionAborted);
        var currentState = await duels.JoinAsync(userId, duelId, Context.ConnectionAborted);
        if (currentState is null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(duelId), Context.ConnectionAborted);
            throw new HubException("The duel is no longer available.");
        }

        await Clients.Caller.SendAsync("DuelJoined", currentState, Context.ConnectionAborted);
        if (result.StartedNow && currentState.CurrentQuestion is not null)
        {
            await Clients.Group(GroupName(duelId))
                .SendAsync("DuelStarted", currentState, Context.ConnectionAborted);
        }

        return currentState;
    }

    public async Task<DuelAnswerResult> SubmitAnswer(
        Guid duelId,
        int roundNumber,
        QuestionAnswerSubmission answer)
    {
        if (!CurrentUser.TryGetId(Context.User!, out var userId))
        {
            throw new HubException("A valid student identity is required.");
        }

        try
        {
            var result = await duels.SubmitAnswerAsync(
                userId,
                duelId,
                roundNumber,
                answer,
                Context.ConnectionAborted);
            if (result is null)
            {
                throw new HubException("The duel was not found or the student is not a participant.");
            }

            if (!result.RoundCompleted)
            {
                await Clients.Caller.SendAsync("DuelAnswerEvaluated", result, Context.ConnectionAborted);
                await Clients.OthersInGroup(GroupName(duelId)).SendAsync(
                    "DuelOpponentAnswered",
                    new { result.DuelId, result.RoundNumber },
                    Context.ConnectionAborted);
            }
            else
            {
                var eventName = result.Status == DuelStatus.Completed
                    ? "DuelCompleted"
                    : "DuelRoundCompleted";
                await Clients.Group(GroupName(duelId)).SendAsync(eventName, result, Context.ConnectionAborted);
            }

            return result;
        }
        catch (DuelActionRejectedException exception)
        {
            throw new HubException(exception.Message);
        }
    }

    internal static string GroupName(Guid duelId) => $"duel:{duelId:N}";
}

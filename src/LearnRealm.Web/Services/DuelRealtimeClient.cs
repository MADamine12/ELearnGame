using LearnRealm.Application.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace LearnRealm.Web.Services;

public sealed class DuelRealtimeClient(
    IConfiguration configuration,
    AuthSessionStore sessionStore) : IAsyncDisposable
{
    private HubConnection? _connection;
    private Guid? _activeDuelId;

    public event Action<DuelJoinResult>? DuelJoined;
    public event Action<DuelAnswerResult>? DuelAnswerEvaluated;
    public event Action<DuelAnswerResult>? DuelRoundCompleted;
    public event Action<DuelAnswerResult>? DuelCompleted;
    public event Action<int>? OpponentAnsweredRound;
    public event Action<string>? ConnectionError;

    public async Task<DuelJoinResult> JoinAsync(Guid duelId, CancellationToken cancellationToken = default)
    {
        var connection = await EnsureConnectedAsync(cancellationToken);
        _activeDuelId = duelId;
        var state = await connection.InvokeAsync<DuelJoinResult>(
            "JoinDuel",
            duelId,
            cancellationToken);
        return state;
    }

    public async Task<DuelAnswerResult> SubmitAsync(
        Guid duelId,
        int roundNumber,
        QuestionAnswerSubmission answer,
        CancellationToken cancellationToken = default)
    {
        var connection = await EnsureConnectedAsync(cancellationToken);
        return await connection.InvokeAsync<DuelAnswerResult>(
            "SubmitAnswer",
            duelId,
            roundNumber,
            answer,
            cancellationToken);
    }

    private async Task<HubConnection> EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connection is { State: HubConnectionState.Connected })
        {
            return _connection;
        }
        if (_connection is { State: HubConnectionState.Reconnecting })
        {
            throw new InvalidOperationException("The duel connection is reconnecting. Please wait a moment.");
        }

        var session = await sessionStore.GetAsync();
        if (session is null)
        {
            throw new InvalidOperationException("Sign in to join a duel.");
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        var baseUrl = configuration["Api:BaseUrl"] ?? "http://localhost:8080/";
        var hubUrl = new Uri(new Uri(baseUrl, UriKind.Absolute), "hubs/duels");
        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options => options.AccessTokenProvider = () => Task.FromResult<string?>(session.AccessToken))
            .WithAutomaticReconnect()
            .Build();

        connection.On<DuelJoinResult>("DuelJoined", result => DuelJoined?.Invoke(result));
        connection.On<DuelJoinResult>("DuelStarted", result => DuelJoined?.Invoke(result));
        connection.On<DuelAnswerResult>("DuelAnswerEvaluated", result => DuelAnswerEvaluated?.Invoke(result));
        connection.On<DuelAnswerResult>("DuelRoundCompleted", result => DuelRoundCompleted?.Invoke(result));
        connection.On<DuelAnswerResult>("DuelCompleted", result => DuelCompleted?.Invoke(result));
        connection.On<OpponentAnswered>("DuelOpponentAnswered", update => OpponentAnsweredRound?.Invoke(update.RoundNumber));
        connection.Reconnected += async _ =>
        {
            if (_activeDuelId is not Guid activeDuelId)
            {
                return;
            }

            try
            {
                var state = await connection.InvokeAsync<DuelJoinResult>("JoinDuel", activeDuelId);
                DuelJoined?.Invoke(state);
            }
            catch (HubException exception)
            {
                ConnectionError?.Invoke(exception.Message);
            }
            catch (HttpRequestException)
            {
                ConnectionError?.Invoke("The duel could not be rejoined after reconnecting.");
            }
        };
        _connection = connection;
        await connection.StartAsync(cancellationToken);
        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        var connection = _connection;
        _connection = null;
        _activeDuelId = null;
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }

    private sealed record OpponentAnswered(Guid DuelId, int RoundNumber);
}

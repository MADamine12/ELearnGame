using LearnRealm.Application.Models;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace LearnRealm.Web.Services;

public sealed class LeaderboardRealtimeClient(
    IConfiguration configuration,
    AuthSessionStore sessionStore) : IAsyncDisposable
{
    private HubConnection? _connection;
    private LeaderboardPeriod? _activePeriod;
    private bool _friendsOnly;

    public event Action? Changed;
    public event Action<string>? ConnectionError;

    public async Task<IReadOnlyList<LeaderboardRow>> JoinAsync(
        LeaderboardPeriod period,
        bool friendsOnly,
        CancellationToken cancellationToken = default)
    {
        var oldConnection = _connection;
        _connection = null;
        if (oldConnection is not null)
        {
            await oldConnection.DisposeAsync();
        }

        var session = await sessionStore.GetAsync();
        if (session is null)
        {
            throw new InvalidOperationException("Sign in to view the leaderboard.");
        }

        var baseUrl = configuration["Api:BaseUrl"] ?? "http://localhost:8080/";
        var hubUrl = new Uri(new Uri(baseUrl, UriKind.Absolute), "hubs/leaderboards");
        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options => options.AccessTokenProvider = () => Task.FromResult<string?>(session.AccessToken))
            .WithAutomaticReconnect()
            .Build();
        _connection = connection;
        connection.On<ScoreUpdate>("LeaderboardChanged", _ => Changed?.Invoke());
        _activePeriod = period;
        _friendsOnly = friendsOnly;
        connection.Reconnected += async _ =>
        {
            if (_activePeriod is not LeaderboardPeriod activePeriod)
            {
                return;
            }

            try
            {
                await connection.InvokeAsync<IReadOnlyList<LeaderboardRow>>(
                    "JoinLeaderboard",
                    activePeriod,
                    null,
                    _friendsOnly,
                    50);
                Changed?.Invoke();
            }
            catch (HubException exception)
            {
                ConnectionError?.Invoke(exception.Message);
            }
            catch (HttpRequestException)
            {
                ConnectionError?.Invoke("The leaderboard could not be rejoined after reconnecting.");
            }
        };
        await connection.StartAsync(cancellationToken);
        return await connection.InvokeAsync<IReadOnlyList<LeaderboardRow>>(
            "JoinLeaderboard",
            period,
            null,
            friendsOnly,
            50,
            cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        var connection = _connection;
        _connection = null;
        _activePeriod = null;
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }

    private sealed record ScoreUpdate(Guid UserId, int TotalExperiencePoints);
}

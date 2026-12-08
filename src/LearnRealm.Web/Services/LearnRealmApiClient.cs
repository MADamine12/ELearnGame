using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LearnRealm.Application.Models;

namespace LearnRealm.Web.Services;

public sealed class LearnRealmApiClient(
    HttpClient httpClient,
    AuthSessionStore sessionStore)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AuthResponse> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var session = await SendAsync<AuthResponse>(
            HttpMethod.Post,
            "api/auth/login",
            command,
            authorize: false,
            cancellationToken);
        await sessionStore.SetAsync(session);
        return session;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        var session = await SendAsync<AuthResponse>(
            HttpMethod.Post,
            "api/auth/register",
            command,
            authorize: false,
            cancellationToken);
        await sessionStore.SetAsync(session);
        return session;
    }

    public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, path, body: null, authorize: true, cancellationToken);

    public Task<T> PostAsync<TRequest, T>(
        string path,
        TRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, path, request, authorize: true, cancellationToken);

    public Task<T> PostWithoutBodyAsync<T>(string path, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, path, body: null, authorize: true, cancellationToken);

    public Task PutAsync<TRequest>(
        string path,
        TRequest request,
        CancellationToken cancellationToken = default) =>
        SendNoContentAsync(HttpMethod.Put, path, request, cancellationToken);

    public Task PostNoContentAsync<TRequest>(
        string path,
        TRequest request,
        CancellationToken cancellationToken = default) =>
        SendNoContentAsync(HttpMethod.Post, path, request, cancellationToken);

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string path,
        object? body,
        bool authorize,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        await AddAuthorizationAsync(request, authorize);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException($"The API returned an empty response for {path}.");
    }

    private async Task SendNoContentAsync<TRequest>(
        HttpMethod method,
        string path,
        TRequest body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        await AddAuthorizationAsync(request, authorize: true);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }
    }

    private async Task AddAuthorizationAsync(HttpRequestMessage request, bool authorize)
    {
        if (!authorize)
        {
            return;
        }

        var session = await sessionStore.GetAsync();
        if (session is null)
        {
            throw new InvalidOperationException("Sign in to continue.");
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
    }

    private static async Task<LearnRealmApiException> CreateExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = responseBody;
        try
        {
            var problem = JsonSerializer.Deserialize<ApiProblem>(responseBody, JsonOptions);
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                message = problem.Detail;
            }
            else if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                message = problem.Title;
            }
        }
        catch (JsonException)
        {
            // Keep the API's plain-text response as the visible error.
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            message = response.StatusCode == HttpStatusCode.Unauthorized
                ? "Your session has expired. Please sign in again."
                : $"The request failed with status {(int)response.StatusCode}.";
        }

        return new LearnRealmApiException(response.StatusCode, message);
    }

    private sealed record ApiProblem(string? Title, string? Detail);
}

public sealed class LearnRealmApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

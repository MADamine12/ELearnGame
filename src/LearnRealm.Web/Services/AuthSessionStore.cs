using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace LearnRealm.Web.Services;

public sealed class AuthSessionStore(ProtectedSessionStorage storage)
{
    private const string StorageKey = "learnrealm.auth";

    public event Action<AuthResponse?>? Changed;

    public async Task<AuthResponse?> GetAsync()
    {
        var stored = await storage.GetAsync<AuthResponse>(StorageKey);
        if (!stored.Success || stored.Value is null || stored.Value.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return null;
        }

        return stored.Value;
    }

    public async Task SetAsync(AuthResponse session)
    {
        await storage.SetAsync(StorageKey, session);
        Changed?.Invoke(session);
    }

    public async Task ClearAsync()
    {
        await storage.DeleteAsync(StorageKey);
        Changed?.Invoke(null);
    }
}

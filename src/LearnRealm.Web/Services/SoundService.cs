using Microsoft.JSInterop;

namespace LearnRealm.Web.Services;

public sealed class SoundService(IJSRuntime javascript)
{
    public bool IsEnabled { get; private set; }
    public event Action<bool>? EnabledChanged;

    public async Task SetEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        await javascript.InvokeVoidAsync("learnRealmEffects.setSoundEnabled", cancellationToken, enabled);
        IsEnabled = enabled;
        EnabledChanged?.Invoke(enabled);
    }

    public ValueTask PlayAsync(string sound, CancellationToken cancellationToken = default) =>
        javascript.InvokeVoidAsync("learnRealmEffects.play", cancellationToken, sound);
}

using LearnRealm.Web.Components;
using LearnRealm.Web.Services;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:8080/";
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
    (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException("Api:BaseUrl must be an absolute HTTP or HTTPS URL.");
}
if (!apiUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal))
{
    apiUri = new Uri(apiUri.AbsoluteUri + "/", UriKind.Absolute);
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<ProtectedSessionStorage>();
builder.Services.AddScoped<AuthSessionStore>();
builder.Services.AddScoped<SoundService>();
builder.Services.AddHttpClient<LearnRealmApiClient>(client => client.BaseAddress = apiUri);
builder.Services.AddScoped<DuelRealtimeClient>();
builder.Services.AddScoped<LeaderboardRealtimeClient>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

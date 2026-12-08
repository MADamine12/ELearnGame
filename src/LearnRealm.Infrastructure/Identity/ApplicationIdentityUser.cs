using Microsoft.AspNetCore.Identity;

namespace LearnRealm.Infrastructure.Identity;

public sealed class ApplicationIdentityUser : IdentityUser<Guid>
{
}

public sealed class JwtOptions
{
    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "LearnRealm";
    public string Audience { get; set; } = "LearnRealm";
    public int AccessTokenMinutes { get; set; } = 30;
}

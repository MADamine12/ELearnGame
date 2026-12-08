using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using LearnRealm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LearnRealm.Infrastructure.Identity;

public sealed class IdentityOperationException(string message) : Exception(message)
{
}

public sealed class AuthService(
    UserManager<ApplicationIdentityUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    SignInManager<ApplicationIdentityUser> signInManager,
    LearnRealmDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.UserName) || string.IsNullOrWhiteSpace(command.Email))
        {
            throw new ArgumentException("User name and email are required.", nameof(command));
        }

        var userName = command.UserName.Trim();
        var email = command.Email.Trim();
        if (userName.Length is < 3 or > 100)
        {
            throw new ArgumentException("User name must be between 3 and 100 characters.", nameof(command));
        }

        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
        {
            throw new ArgumentException("A valid email address is required.", nameof(command));
        }

        if (string.IsNullOrWhiteSpace(command.Password))
        {
            throw new ArgumentException("A password is required.", nameof(command));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var userId = Guid.NewGuid();
        var domainUser = new User
        {
            Id = userId,
            UserName = userName,
            Email = email,
            Role = UserRole.Student,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
        dbContext.GameUsers.Add(domainUser);
        dbContext.Profiles.Add(new Profile
        {
            UserId = userId,
            DisplayName = userName
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var identityUser = new ApplicationIdentityUser
        {
            Id = userId,
            UserName = userName,
            Email = email,
            EmailConfirmed = false
        };
        var created = await userManager.CreateAsync(identityUser, command.Password);
        EnsureSucceeded(created, "Unable to create the account");

        await EnsureRoleExistsAsync(UserRole.Student.ToString());
        var roleResult = await userManager.AddToRoleAsync(identityUser, UserRole.Student.ToString());
        EnsureSucceeded(roleResult, "Unable to assign the student role");
        await transaction.CommitAsync(cancellationToken);

        return CreateToken(identityUser, UserRole.Student);
    }

    public async Task<AuthResponse?> LoginAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password))
        {
            return null;
        }

        var identityUser = await userManager.FindByEmailAsync(command.Email.Trim());
        if (identityUser is null)
        {
            return null;
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            identityUser,
            command.Password,
            lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return null;
        }

        var domainUser = await dbContext.GameUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == identityUser.Id && user.IsActive, cancellationToken);
        if (domainUser is null)
        {
            return null;
        }

        return CreateToken(identityUser, domainUser.Role);
    }

    private AuthResponse CreateToken(ApplicationIdentityUser user, UserRole role)
    {
        if (_jwt.AccessTokenMinutes <= 0 || Encoding.UTF8.GetByteCount(_jwt.SigningKey) < 32)
        {
            throw new InvalidOperationException("JWT signing configuration is invalid.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_jwt.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthResponse(user.Id, user.UserName ?? string.Empty, role, accessToken, expiresAt);
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        EnsureSucceeded(result, $"Unable to create the {roleName} role");
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
            throw new IdentityOperationException($"{message}: {errors}");
        }
    }
}

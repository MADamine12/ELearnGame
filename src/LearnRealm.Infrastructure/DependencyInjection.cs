using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Application.Services;
using LearnRealm.Infrastructure.Identity;
using LearnRealm.Infrastructure.Persistence;
using LearnRealm.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LearnRealm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLearnRealmInfrastructure(this IServiceCollection services)
    {
        services.AddIdentityCore<ApplicationIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<LearnRealmDbContext>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IQuestCatalogService, QuestCatalogService>();
        services.AddScoped<IShopCatalogService, ShopCatalogService>();
        services.AddScoped<IDuelService, DuelService>();
        services.AddScoped<IDuelRealtimeService, DuelRealtimeService>();
        services.AddHttpClient<IDifficultyPredictor, GroqDifficultyPredictor>(client =>
            client.Timeout = TimeSpan.FromSeconds(20));
        services.AddScoped<ITeacherService, TeacherService>();
        services.AddScoped<IAdminService, AdminService>();

        services.AddScoped<IShopRepository, ShopRepository>();
        services.AddScoped<IQuestRewardRepository, QuestRewardRepository>();
        services.AddScoped<IQuestionAttemptRepository, QuestionAttemptRepository>();
        services.AddScoped<ILeaderboardRepository, LeaderboardRepository>();

        services.AddScoped<IQuestionAttemptService, QuestionAttemptService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IQuestRewardService, QuestRewardService>();
        services.AddScoped<ILeaderboardService, LeaderboardService>();
        services.AddScoped<IPlayerProgressService, PlayerProgressService>();

        services.AddScoped<IXpService, XpService>();
        services.AddScoped<IHeartsService, HeartsService>();
        services.AddScoped<IStreakService, StreakService>();
        services.AddScoped<IAdaptiveDifficultyService, AdaptiveDifficultyService>();
        services.AddScoped<ISpacedRepetitionService, SpacedRepetitionService>();
        services.AddScoped<IBossBattleService, BossBattleService>();
        services.AddScoped<IPowerUpService, PowerUpService>();
        services.AddScoped<IAnswerValidationService, AnswerValidationService>();
        services.AddScoped<IAntiCheatService, AntiCheatService>();
        services.AddScoped<IAchievementService, AchievementService>();
        services.AddScoped<IDuelScoringService, DuelScoringService>();
        services.AddScoped<ICertificateEligibilityService, CertificateEligibilityService>();

        return services;
    }
}

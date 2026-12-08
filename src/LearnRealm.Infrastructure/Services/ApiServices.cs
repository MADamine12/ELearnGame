using System.Security.Cryptography;
using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using LearnRealm.Infrastructure.Identity;
using LearnRealm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearnRealm.Infrastructure.Services;

public sealed class QuestCatalogService(
    LearnRealmDbContext dbContext,
    IXpService xpService,
    TimeProvider timeProvider) : IQuestCatalogService
{
    public async Task<IReadOnlyList<WorldSummary>> GetWorldsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.GameUsers.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null)
        {
            return [];
        }

        var level = xpService.GetLevelForTotalXp(user.ExperiencePoints);
        return await dbContext.Worlds.AsNoTracking()
            .Where(world => world.IsPublished)
            .OrderBy(world => world.SortOrder)
            .Select(world => new WorldSummary(
                world.Id,
                world.Name,
                world.Slug,
                world.Description,
                world.Subject,
                world.Quests.Any(quest => quest.IsPublished) &&
                world.Quests
                    .Where(quest => quest.IsPublished)
                    .OrderBy(quest => quest.SortOrder)
                    .Select(quest => quest.RequiredLevel)
                    .FirstOrDefault() <= level))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<QuestSummary>?> GetQuestsAsync(
        Guid userId,
        Guid worldId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.GameUsers.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        var worldExists = await dbContext.Worlds.AnyAsync(
            world => world.Id == worldId && world.IsPublished,
            cancellationToken);
        if (user is null || !worldExists)
        {
            return null;
        }

        var level = xpService.GetLevelForTotalXp(user.ExperiencePoints);
        var quests = await dbContext.Quests.AsNoTracking()
            .Where(quest => quest.WorldId == worldId && quest.IsPublished)
            .OrderBy(quest => quest.SortOrder)
            .Select(quest => new
            {
                Quest = quest,
                IsCompleted = quest.Progresses.Any(progress =>
                    progress.UserId == userId && progress.Status == QuestProgressStatus.Completed)
            })
            .ToListAsync(cancellationToken);

        var summaries = new List<QuestSummary>(quests.Count);
        var previousCompleted = true;
        foreach (var item in quests)
        {
            var unlocked = previousCompleted && item.Quest.RequiredLevel <= level;
            summaries.Add(new QuestSummary(
                item.Quest.Id,
                item.Quest.Name,
                item.Quest.Description,
                item.Quest.SortOrder,
                item.Quest.Difficulty,
                unlocked));
            previousCompleted = item.IsCompleted;
        }

        return summaries;
    }

    public async Task<QuestDetail?> GetQuestAsync(Guid userId, Guid questId, CancellationToken cancellationToken)
    {
        var quest = await dbContext.Quests.AsNoTracking()
            .Include(candidate => candidate.Questions)
                .ThenInclude(question => question.AnswerOptions)
            .Include(candidate => candidate.World)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == questId &&
                candidate.IsPublished &&
                candidate.World.IsPublished,
                cancellationToken);
        if (quest is null)
        {
            return null;
        }

        var availableQuests = await GetQuestsAsync(userId, quest.WorldId, cancellationToken);
        if (availableQuests?.SingleOrDefault(candidate => candidate.Id == questId)?.IsUnlocked != true)
        {
            return null;
        }

        var publishedQuestions = quest.Questions
            .Where(question => question.IsPublished)
            .OrderBy(question => question.SortOrder)
            .ToArray();
        var questionIds = publishedQuestions.Select(question => question.Id).ToArray();
        var attempts = await dbContext.QuestionAttempts.AsNoTracking()
            .Where(attempt => attempt.UserId == userId && questionIds.Contains(attempt.QuestionId))
            .OrderByDescending(attempt => attempt.AnsweredAtUtc)
            .ThenByDescending(attempt => attempt.Id)
            .Select(attempt => new
            {
                attempt.QuestionId,
                attempt.IsCorrect,
                attempt.ReviewDueAtUtc
            })
            .ToListAsync(cancellationToken);
        var latestAttemptByQuestion = attempts
            .GroupBy(attempt => attempt.QuestionId)
            .ToDictionary(group => group.Key, group => group.First());
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var dueQuestionIds = latestAttemptByQuestion
            .Where(pair => pair.Value.ReviewDueAtUtc is DateTime dueAt && dueAt <= nowUtc)
            .Select(pair => pair.Key)
            .ToHashSet();
        var availableQuestions = publishedQuestions
            .Where(question =>
                !latestAttemptByQuestion.TryGetValue(question.Id, out var latestAttempt) ||
                dueQuestionIds.Contains(question.Id) ||
                (!latestAttempt.IsCorrect && latestAttempt.ReviewDueAtUtc is null))
            .ToArray();
        var nextReviewAtUtc = latestAttemptByQuestion.Values
            .Where(attempt => attempt.ReviewDueAtUtc is DateTime dueAt && dueAt > nowUtc)
            .Select(attempt => attempt.ReviewDueAtUtc)
            .Min();
        var isCompleted = await dbContext.QuestProgresses.AsNoTracking()
            .AnyAsync(progress =>
                progress.UserId == userId &&
                progress.QuestId == questId &&
                progress.Status == QuestProgressStatus.Completed,
                cancellationToken);
        var canComplete = !isCompleted &&
            questionIds.Length > 0 &&
            questionIds.All(questionId =>
                latestAttemptByQuestion.TryGetValue(questionId, out var attempt) && attempt.IsCorrect);

        return new QuestDetail(
            quest.Id,
            quest.Name,
            quest.Description,
            quest.IsBossQuest,
            quest.BossHealth,
            quest.TimeLimitSeconds,
            quest.ExperienceReward,
            quest.CoinReward,
            availableQuestions
                .Select(question => new QuestionForStudent(
                    question.Id,
                    question.Prompt,
                    question.Type,
                    question.Difficulty,
                    question.TimeLimitSeconds,
                    question.AnswerOptions
                        .OrderBy(option => option.SortOrder)
                        .Select(option => new AnswerOptionForStudent(option.Id, option.Text, option.SortOrder))
                        .ToArray()))
                .ToArray(),
            questionIds.Length,
            nextReviewAtUtc,
            isCompleted,
            canComplete);
    }
}

public sealed class ShopCatalogService(LearnRealmDbContext dbContext) : IShopCatalogService
{
    public async Task<IReadOnlyList<ShopItemSummary>> GetAvailableItemsAsync(CancellationToken cancellationToken) =>
        await dbContext.Items.AsNoTracking()
            .Where(item => item.IsAvailable)
            .OrderBy(item => item.CoinPrice)
            .Select(item => new ShopItemSummary(
                item.Id,
                item.Name,
                item.Description,
                item.Type,
                item.CoinPrice,
                item.AssetUrl))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryEntrySummary>> GetInventoryAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.Inventories.AsNoTracking()
            .Where(entry => entry.UserId == userId && entry.Quantity > 0)
            .OrderBy(entry => entry.Item.Name)
            .Select(entry => new InventoryEntrySummary(
                entry.ItemId,
                entry.Item.Name,
                entry.Item.Type,
                entry.Quantity,
                entry.ExpiresAtUtc))
            .ToListAsync(cancellationToken);
}

public sealed class DuelService(LearnRealmDbContext dbContext) : IDuelService
{
    private const int QuestionsPerDuel = 5;

    public async Task<DuelSummary?> CreateAsync(Guid playerId, Guid opponentId, CancellationToken cancellationToken)
    {
        if (playerId == opponentId)
        {
            return null;
        }

        var players = await dbContext.GameUsers.AsNoTracking()
            .Where(user => (user.Id == playerId || user.Id == opponentId) &&
                           user.IsActive &&
                           user.Role == UserRole.Student)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        if (players.Count != 2)
        {
            return null;
        }

        var questionIds = await dbContext.Questions.AsNoTracking()
            .Where(question =>
                question.IsPublished &&
                question.Quest.IsPublished &&
                question.Quest.World.IsPublished)
            .Select(question => question.Id)
            .ToListAsync(cancellationToken);
        if (questionIds.Count < QuestionsPerDuel)
        {
            return null;
        }

        for (var index = questionIds.Count - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (questionIds[index], questionIds[swapIndex]) = (questionIds[swapIndex], questionIds[index]);
        }

        var duel = new Duel
        {
            PlayerOneId = playerId,
            PlayerTwoId = opponentId,
            Status = DuelStatus.Waiting
        };
        for (var index = 0; index < QuestionsPerDuel; index++)
        {
            duel.Rounds.Add(new DuelRound
            {
                DuelId = duel.Id,
                QuestionId = questionIds[index],
                RoundNumber = index + 1
            });
        }

        dbContext.Duels.Add(duel);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToSummary(duel);
    }

    public async Task<DuelSummary?> GetAsync(Guid playerId, Guid duelId, CancellationToken cancellationToken)
    {
        var duel = await dbContext.Duels.AsNoTracking()
            .Include(candidate => candidate.Rounds)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == duelId &&
                (candidate.PlayerOneId == playerId || candidate.PlayerTwoId == playerId),
                cancellationToken);
        return duel is null ? null : ToSummary(duel);
    }

    private static DuelSummary ToSummary(Duel duel) =>
        new(duel.Id, duel.PlayerOneId, duel.PlayerTwoId, duel.Status, duel.Rounds.Count);
}

public sealed class TeacherService(LearnRealmDbContext dbContext, IDifficultyPredictor difficultyPredictor) : ITeacherService
{
    public Task<DifficultyPrediction> PredictDifficultyAsync(
        PredictDifficultyCommand command,
        CancellationToken cancellationToken)
    {
        EnsureValidText(command.Prompt, 4000, nameof(command.Prompt));
        return difficultyPredictor.PredictAsync(command, cancellationToken);
    }

    public async Task<WorldSummary> CreateWorldAsync(
        Guid teacherId,
        CreateWorldCommand command,
        CancellationToken cancellationToken)
    {
        EnsureValidText(command.Name, 120, nameof(command.Name));
        EnsureValidText(command.Slug, 140, nameof(command.Slug));
        EnsureValidText(command.Description, 2000, nameof(command.Description));
        if (!Enum.IsDefined(command.Subject))
        {
            throw new ArgumentOutOfRangeException(nameof(command.Subject));
        }

        if (!await IsTeacherAsync(teacherId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Teacher access is required.");
        }

        var world = new World
        {
            Name = command.Name.Trim(),
            Slug = command.Slug.Trim().ToLowerInvariant(),
            Description = command.Description.Trim(),
            Subject = command.Subject,
            CreatedByUserId = teacherId,
            SortOrder = await dbContext.Worlds.CountAsync(cancellationToken)
        };
        dbContext.Worlds.Add(world);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new WorldSummary(world.Id, world.Name, world.Slug, world.Description, world.Subject, false);
    }

    public async Task<WorldQuestionCreated?> CreateWorldQuestionAsync(
        Guid teacherId,
        Guid worldId,
        CreateWorldQuestionCommand command,
        CancellationToken cancellationToken)
    {
        EnsureValidText(command.Prompt, 4000, nameof(command.Prompt));
        if (command.Options is null)
        {
            throw new ArgumentException("Question values are invalid.", nameof(command));
        }

        var world = await dbContext.Worlds.SingleOrDefaultAsync(
            candidate => candidate.Id == worldId && candidate.CreatedByUserId == teacherId,
            cancellationToken);
        if (world is null || !await IsTeacherAsync(teacherId, cancellationToken))
        {
            return null;
        }

        // The world has one automatically managed quest that collects its questions.
        var quest = await dbContext.Quests
            .OrderBy(candidate => candidate.SortOrder)
            .FirstOrDefaultAsync(candidate => candidate.WorldId == worldId, cancellationToken);
        if (quest is null)
        {
            quest = new Quest
            {
                WorldId = worldId,
                Name = $"{world.Name} Quest".Length > 160 ? world.Name[..150] + " Quest" : $"{world.Name} Quest",
                Description = world.Description,
                SortOrder = 0,
                RequiredLevel = 0,
                ExperienceReward = 0,
                CoinReward = 0,
                Difficulty = DifficultyLevel.Medium
            };
            dbContext.Quests.Add(quest);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var prediction = await difficultyPredictor.PredictAsync(
            new PredictDifficultyCommand(
                command.Prompt,
                command.Type,
                command.Options.Select(option => option.Text).ToArray()),
            cancellationToken);

        var questionId = await CreateQuestionAsync(
            teacherId,
            quest.Id,
            new CreateQuestionCommand(
                command.Prompt,
                command.Type,
                prediction.Difficulty,
                command.Explanation,
                command.CorrectAnswer,
                command.TimeLimitSeconds,
                command.Options),
            cancellationToken);
        if (questionId is null)
        {
            return null;
        }

        // Quest difficulty = average of its questions; quest XP = sum of question XP; coins = 1/5 of XP.
        var difficulties = await dbContext.Questions
            .Where(candidate => candidate.QuestId == quest.Id)
            .Select(candidate => candidate.Difficulty)
            .ToListAsync(cancellationToken);
        quest.Difficulty = (DifficultyLevel)(int)Math.Round(difficulties.Average(level => (int)level));
        quest.ExperienceReward = difficulties.Sum(DifficultyXp.For);
        quest.CoinReward = quest.ExperienceReward / 5;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new WorldQuestionCreated(
            questionId.Value,
            quest.Id,
            prediction.Difficulty,
            prediction.SuggestedXp,
            quest.Difficulty,
            quest.ExperienceReward,
            prediction.Reasoning);
    }

    public async Task<QuestSummary?> CreateQuestAsync(
        Guid teacherId,
        Guid worldId,
        CreateQuestCommand command,
        CancellationToken cancellationToken)
    {
        EnsureValidText(command.Name, 160, nameof(command.Name));
        EnsureValidText(command.Description, 3000, nameof(command.Description));
        if (command.SortOrder < 0 ||
            command.RequiredLevel < 0 ||
            command.ExperienceReward < 0 ||
            command.CoinReward < 0 ||
            !Enum.IsDefined(command.Difficulty) ||
            (command.IsBossQuest && (command.BossHealth is null or <= 0)) ||
            (command.IsBossQuest && (command.TimeLimitSeconds is null or <= 0)))
        {
            throw new ArgumentException("Quest values are invalid.", nameof(command));
        }

        var world = await dbContext.Worlds.SingleOrDefaultAsync(
            candidate => candidate.Id == worldId && candidate.CreatedByUserId == teacherId,
            cancellationToken);
        if (world is null || !await IsTeacherAsync(teacherId, cancellationToken))
        {
            return null;
        }

        var quest = new Quest
        {
            WorldId = worldId,
            Name = command.Name.Trim(),
            Description = command.Description.Trim(),
            SortOrder = command.SortOrder,
            RequiredLevel = command.RequiredLevel,
            // Teacher picked the difficulty manually; award default XP for it when no XP was given.
            ExperienceReward = command.ExperienceReward > 0 ? command.ExperienceReward : DifficultyXp.For(command.Difficulty),
            CoinReward = command.CoinReward,
            Difficulty = command.Difficulty,
            IsBossQuest = command.IsBossQuest,
            BossHealth = command.IsBossQuest ? command.BossHealth : null,
            TimeLimitSeconds = command.TimeLimitSeconds
        };
        dbContext.Quests.Add(quest);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new QuestSummary(quest.Id, quest.Name, quest.Description, quest.SortOrder, quest.Difficulty, false);
    }

    public async Task<Guid?> CreateQuestionAsync(
        Guid teacherId,
        Guid questId,
        CreateQuestionCommand command,
        CancellationToken cancellationToken)
    {
        EnsureValidText(command.Prompt, 4000, nameof(command.Prompt));
        if (!Enum.IsDefined(command.Type) ||
            !Enum.IsDefined(command.Difficulty) ||
            command.TimeLimitSeconds <= 0 ||
            command.Options is null)
        {
            throw new ArgumentException("Question values are invalid.", nameof(command));
        }

        var quest = await dbContext.Quests
            .Include(candidate => candidate.World)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == questId &&
                candidate.World.CreatedByUserId == teacherId,
                cancellationToken);
        if (quest is null || !await IsTeacherAsync(teacherId, cancellationToken))
        {
            return null;
        }

        if (command.Type is QuestionType.MultipleChoice or QuestionType.TrueFalse)
        {
            var invalidOptionCount = command.Type == QuestionType.TrueFalse
                ? command.Options.Count != 2
                : command.Options.Count < 2;
            if (invalidOptionCount || command.Options.Count(option => option.IsCorrect) != 1)
            {
                throw new ArgumentException("Choice questions require valid options and exactly one correct option.");
            }
        }
        else if (command.Options.Count != 0 || string.IsNullOrWhiteSpace(command.CorrectAnswer))
        {
            throw new ArgumentException("This question type requires a correct answer and must not include choices.");
        }
        else
        {
            EnsureValidText(command.CorrectAnswer!, 2000, nameof(command.CorrectAnswer));
        }

        var question = new Question
        {
            QuestId = questId,
            Prompt = command.Prompt.Trim(),
            Type = command.Type,
            Difficulty = command.Difficulty,
            Explanation = command.Explanation?.Trim(),
            CorrectAnswer = command.CorrectAnswer,
            SortOrder = await dbContext.Questions.CountAsync(candidate => candidate.QuestId == questId, cancellationToken),
            TimeLimitSeconds = command.TimeLimitSeconds
        };
        foreach (var option in command.Options.OrderBy(option => option.SortOrder))
        {
            EnsureValidText(option.Text, 2000, nameof(command.Options));
            if (option.SortOrder < 0)
            {
                throw new ArgumentException("Answer option order cannot be negative.", nameof(command.Options));
            }

            question.AnswerOptions.Add(new AnswerOption
            {
                QuestionId = question.Id,
                Text = option.Text.Trim(),
                IsCorrect = option.IsCorrect,
                SortOrder = option.SortOrder
            });
        }

        dbContext.Questions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);
        return question.Id;
    }

    public async Task<ClassAnalytics?> GetClassAnalyticsAsync(
        Guid teacherId,
        Guid classId,
        CancellationToken cancellationToken)
    {
        var ownsClass = await dbContext.Classes.AnyAsync(
            classroom => classroom.Id == classId && classroom.TeacherUserId == teacherId,
            cancellationToken);
        if (!ownsClass)
        {
            return null;
        }

        var studentIds = dbContext.Enrollments
            .Where(enrollment => enrollment.ClassId == classId && enrollment.Role == EnrollmentRole.Student)
            .Select(enrollment => enrollment.UserId);
        var enrolledStudents = await studentIds.CountAsync(cancellationToken);
        var completedQuests = await dbContext.QuestProgresses
            .CountAsync(progress => studentIds.Contains(progress.UserId) &&
                                    progress.Status == QuestProgressStatus.Completed,
                cancellationToken);
        var attempts = await dbContext.QuestionAttempts
            .Where(attempt => studentIds.Contains(attempt.UserId))
            .Select(attempt => new { attempt.IsCorrect })
            .ToListAsync(cancellationToken);
        var averageAccuracy = attempts.Count == 0 ? 0m : attempts.Count(attempt => attempt.IsCorrect) * 100m / attempts.Count;
        return new ClassAnalytics(classId, enrolledStudents, completedQuests, averageAccuracy);
    }

    private Task<bool> IsTeacherAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.GameUsers.AnyAsync(user =>
            user.Id == userId &&
            user.IsActive &&
            (user.Role == UserRole.Teacher || user.Role == UserRole.Admin),
            cancellationToken);

    private static void EnsureValidText(string value, int maxLength, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"Value must be non-empty and no longer than {maxLength} characters.", parameter);
        }
    }
}

public sealed class AdminService(
    LearnRealmDbContext dbContext,
    UserManager<ApplicationIdentityUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager) : IAdminService
{
    public async Task<IReadOnlyList<AdminUserSummary>> GetUsersAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        await dbContext.GameUsers.AsNoTracking()
            .OrderBy(user => user.UserName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new AdminUserSummary(user.Id, user.UserName, user.Email, user.Role, user.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<bool> UpdateUserRoleAsync(
        Guid userId,
        UserRole role,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.GameUsers.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        var identityUser = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || identityUser is null || !Enum.IsDefined(role))
        {
            return false;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var currentRoles = await userManager.GetRolesAsync(identityUser);
        var removeResult = await userManager.RemoveFromRolesAsync(identityUser, currentRoles);
        EnsureIdentitySucceeded(removeResult);
        if (!await roleManager.RoleExistsAsync(role.ToString()))
        {
            EnsureIdentitySucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(role.ToString())));
        }

        var addResult = await userManager.AddToRoleAsync(identityUser, role.ToString());
        EnsureIdentitySucceeded(addResult);
        user.Role = role;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ContentReviewSummary>> GetPendingContentAsync(CancellationToken cancellationToken)
    {
        var worlds = await dbContext.Worlds.AsNoTracking()
            .Where(world => !world.IsPublished && !world.IsRejected)
            .Select(world => new ContentReviewSummary(world.Id, "World", world.Name, world.CreatedByUserId, world.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        var quests = await dbContext.Quests.AsNoTracking()
            .Where(quest => !quest.IsPublished && !quest.IsRejected)
            .Select(quest => new ContentReviewSummary(
                quest.Id,
                "Quest",
                quest.Name,
                quest.World.CreatedByUserId,
                quest.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        var questions = await dbContext.Questions.AsNoTracking()
            .Where(question => !question.IsPublished && !question.IsRejected)
            .Select(question => new ContentReviewSummary(
                question.Id,
                "Question",
                question.Prompt,
                question.Quest.World.CreatedByUserId,
                question.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return worlds.Concat(quests).Concat(questions)
            .OrderBy(content => content.SubmittedAtUtc)
            .ToArray();
    }

    public async Task<bool> ReviewContentAsync(
        Guid contentId,
        string contentType,
        bool approve,
        CancellationToken cancellationToken)
    {
        switch (contentType.Trim().ToLowerInvariant())
        {
            case "world":
            {
                var world = await dbContext.Worlds.SingleOrDefaultAsync(
                    item => item.Id == contentId && !item.IsPublished && !item.IsRejected,
                    cancellationToken);
                if (world is null) return false;
                world.IsPublished = approve;
                world.IsRejected = !approve;
                break;
            }
            case "quest":
            {
                var quest = await dbContext.Quests.SingleOrDefaultAsync(
                    item => item.Id == contentId && !item.IsPublished && !item.IsRejected,
                    cancellationToken);
                if (quest is null) return false;
                quest.IsPublished = approve;
                quest.IsRejected = !approve;
                break;
            }
            case "question":
            {
                var question = await dbContext.Questions.SingleOrDefaultAsync(
                    item => item.Id == contentId && !item.IsPublished && !item.IsRejected,
                    cancellationToken);
                if (question is null) return false;
                question.IsPublished = approve;
                question.IsRejected = !approve;
                break;
            }
            default:
                throw new ArgumentException("Content type must be world, quest, or question.", nameof(contentType));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void EnsureIdentitySucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new IdentityOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        }
    }
}

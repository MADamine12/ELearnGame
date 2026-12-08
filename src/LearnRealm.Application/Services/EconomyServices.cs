using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;

namespace LearnRealm.Application.Services;

public sealed class ShopService(IShopRepository repository) : IShopService
{
    public async Task<ShopPurchaseResult> PurchaseAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A valid user ID is required.", nameof(userId));
        }

        if (itemId == Guid.Empty)
        {
            throw new ArgumentException("A valid item ID is required.", nameof(itemId));
        }

        var item = await repository.GetAvailableItemAsync(itemId, cancellationToken);
        if (item is null)
        {
            return new ShopPurchaseResult(ShopPurchaseStatus.ItemUnavailable, itemId);
        }

        if (item.CoinPrice < 0)
        {
            throw new InvalidOperationException($"Item {item.Id} has a negative coin price.");
        }

        return await repository.TryPurchaseAtomicallyAsync(
            userId,
            item.Id,
            item.CoinPrice,
            cancellationToken);
    }
}

public sealed class QuestRewardService(IQuestRewardRepository repository) : IQuestRewardService
{
    public async Task<QuestRewardResult> CompleteQuestAsync(
        Guid userId,
        Guid questId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A valid user ID is required.", nameof(userId));
        }

        if (questId == Guid.Empty)
        {
            throw new ArgumentException("A valid quest ID is required.", nameof(questId));
        }

        var quest = await repository.GetPublishedQuestAsync(questId, cancellationToken);
        if (quest is null)
        {
            return new QuestRewardResult(false, 0, 0, QuestExists: false);
        }

        if (quest.ExperienceReward < 0 || quest.CoinReward < 0)
        {
            throw new InvalidOperationException("Quest rewards cannot be negative.");
        }

        var awarded = await repository.TryCompleteAndAwardAsync(
            userId,
            questId,
            quest.ExperienceReward,
            quest.CoinReward,
            cancellationToken);

        return new QuestRewardResult(awarded, awarded ? quest.ExperienceReward : 0, awarded ? quest.CoinReward : 0);
    }
}

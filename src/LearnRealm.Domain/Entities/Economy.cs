using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class Item : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public int CoinPrice { get; set; }
    public string? AssetUrl { get; set; }
    public bool IsAvailable { get; set; } = true;
}

public sealed class Inventory : Entity
{
    public Guid UserId { get; set; }
    public Guid ItemId { get; set; }
    public int Quantity { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public User User { get; set; } = null!;
    public Item Item { get; set; } = null!;
}

public sealed class Transaction : Entity
{
    public Guid UserId { get; set; }
    public Guid? ItemId { get; set; }
    public TransactionType Type { get; set; }
    public CurrencyType Currency { get; set; } = CurrencyType.Coins;
    public int Amount { get; set; }
    public string? Description { get; set; }
    public User User { get; set; } = null!;
    public Item? Item { get; set; }
}

namespace LearnRealm.Web.Components.Game;

public enum MonsterBody
{
    Blob,
    Tall,
    Round,
    Fluffy
}

public enum MonsterMood
{
    Idle,
    Happy,
    Sad,
    Hit,
    Win
}

public enum MonsterSize
{
    Small,
    Medium,
    Large
}

public enum AnswerStoneState
{
    Idle,
    Hover,
    Selected,
    Correct,
    Wrong
}

public enum BossReaction
{
    Idle,
    Roar,
    Hit,
    Defeated
}

public enum FeedbackKind
{
    Great,
    Oops,
    Combo
}

public enum WorldMapNodeState
{
    Locked,
    Unlocked,
    Completed,
    Boss
}

public sealed record MonsterCatalogEntry(
    string Id,
    string Name,
    string Color,
    MonsterBody Body,
    int EyeCount,
    bool HasHorns,
    string Personality);

public static class MonsterCatalog
{
    public static IReadOnlyList<MonsterCatalogEntry> All { get; } =
    [
        new("ember", "Ember", "#F69A45", MonsterBody.Fluffy, 2, false, "Warm and bouncy"),
        new("nova", "Nova", "#8A71DF", MonsterBody.Blob, 3, true, "Curious and clever"),
        new("sprout", "Sprout", "#70C982", MonsterBody.Tall, 2, false, "Calm and kind"),
        new("bubble", "Bubble", "#62B7DE", MonsterBody.Round, 4, false, "Silly and bright"),
        new("blossom", "Blossom", "#EF91A8", MonsterBody.Blob, 2, true, "Cheery and brave"),
        new("comet", "Comet", "#5E72C9", MonsterBody.Tall, 1, true, "Mighty and mysterious")
    ];

    public static MonsterCatalogEntry Get(string id) =>
        All.FirstOrDefault(entry => entry.Id == id) ?? All[0];
}

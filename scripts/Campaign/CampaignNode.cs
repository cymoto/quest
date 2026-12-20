using Quest.Story;

namespace Quest.Campaign;

/// <summary>One of the run's stops: a story event, a fight ("fight1", "fight2", "boss") or the weapon shop ("shop").</summary>
public sealed class CampaignNode
{
    public const string StoryKind = "story";

    public int Index;
    public string Kind;
    /// <summary>The event for a story node; null for fights.</summary>
    public StoryEvent Event;

    public const string BossKind = "boss";
    public const string ShopKind = "shop";

    public bool IsStory => Kind == StoryKind;
    public bool IsShop => Kind == ShopKind;
    public bool IsFight => !IsStory && !IsShop;

    public bool IsBoss => Kind == BossKind;
}

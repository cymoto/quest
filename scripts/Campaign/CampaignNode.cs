using Quest.Story;

namespace Quest.Campaign;

/// <summary>One of the run's 13 stops: a story event or a fight ("fight1", "fight2", "boss").</summary>
public sealed class CampaignNode
{
    public const string StoryKind = "story";

    public int Index;
    public string Kind;
    /// <summary>The event for a story node; null for fights.</summary>
    public StoryEvent Event;

    public bool IsStory => Kind == StoryKind;
    public bool IsFight => !IsStory;
    public const string BossKind = "boss";

    public bool IsBoss => Kind == BossKind;
}

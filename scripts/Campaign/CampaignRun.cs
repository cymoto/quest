using System.Collections.Generic;
using System.Linq;
using Quest.Combat;
using Quest.Core;
using Quest.Story;

namespace Quest.Campaign;

/// <summary>Whether the run is still going, or was won (the last fight beaten) or lost (the party wiped).</summary>
public enum RunOutcome { Ongoing, Won, Lost }

/// <summary>
/// A run in progress: the stops (campaign.shape), where the party is, the vote log and fight totals.
/// Story results and fight results come in here; the run moves itself on.
/// </summary>
public sealed class CampaignRun
{
    private readonly EventResolver _resolver;
    private readonly TuningData _tuning;

    public CampaignRun(RunData data, List<CampaignNode> nodes, EventResolver resolver, TuningData tuning)
    {
        Data = data;
        Nodes = nodes;
        _resolver = resolver;
        _tuning = tuning;
        Shop = new WeaponShop(tuning);
    }

    public RunData Data { get; }
    public List<CampaignNode> Nodes { get; }
    public int Position { get; private set; }
    public RunOutcome Outcome { get; private set; } = RunOutcome.Ongoing;
    public List<VoteLogEntry> VoteLog { get; } = new();
    public List<FightResult> Fights { get; } = new();
    /// <summary>The weapon shop's rules, for the shop stops.</summary>
    public WeaponShop Shop { get; }

    public CampaignNode Current => Position < Nodes.Count ? Nodes[Position] : null;
    public bool IsOver => Outcome != RunOutcome.Ongoing;

    // ---- story nodes ----

    public List<StoryChoice> VisibleChoices() => _resolver.VisibleChoices(Current.Event, Data);

    /// <summary>Resolves the current story node with the votes cast (player id → visible choice index).</summary>
    public StoryResolution ResolveStory(IReadOnlyDictionary<int, int> votes)
    {
        var resolution = _resolver.Resolve(Current.Event, votes, Data);
        VoteLog.Add(VoteLogEntry.From(Position, resolution, NameOf));
        return resolution;
    }

    private string NameOf(int playerId) => Data.Member(playerId)?.DisplayName ?? $"Player {playerId}";

    // ---- fight nodes ----

    /// <summary>What the current fight node passes to the Combat screen (PLAN.md section 6.5).</summary>
    public FightSetup FightSetup() => new()
    {
        FightKey = FightKeyFor(Current),
        Seed = $"{Data.Seed}/node{Position}",
        Heroes = Data.Party.Select(HeroSetup.FromMember).ToList(),
        Changes = Data.NextFight,
        BossHpPercent = Data.BossHpPercent,
        BossName = Data.Villain,
        Scenery = SceneryBeforeHere(),
    };

    /// <summary>The scenery of the last story event before the current stop, or the default if there was none.</summary>
    private Scenery SceneryBeforeHere() =>
        Nodes.Take(Position).LastOrDefault(n => n.IsStory)?.Event.Scenery ?? Scenery.Default;

    /// <summary>
    /// Ordinary fight nodes open the fight they name. The boss node opens the fight that campaign.villainBoss lists
    /// for the run's villain, or the crowned skeleton's fight ("boss") for a villain not listed (PLAN.md 6.4).
    /// </summary>
    private string FightKeyFor(CampaignNode node) => node.IsBoss ? BossFightFor(Data.Villain) : node.Kind;

    private string BossFightFor(string villain)
    {
        var path = $"campaign.villainBoss.{villain}";
        return !villain.Contains('.') && _tuning.Has(path) ? _tuning.Str(path) : CampaignNode.BossKind;
    }

    /// <summary>Carries HP forward, gets downed heroes up, pays out gold, clears next-fight changes. A loss ends the run.</summary>
    public void ApplyFightResult(FightResult result)
    {
        Fights.Add(result);
        foreach (var hero in result.Heroes) Data.Member(hero.PlayerId)?.SetHpAfterFight(hero.IsDown ? 0 : hero.Hp);
        if (!result.Won) { Outcome = RunOutcome.Lost; return; }
        GetDownedHeroesUp();
        PayGold(Current.Kind);
        Data.NextFight.Clear();
        if (Current.IsBoss) Outcome = RunOutcome.Won;
    }

    private void GetDownedHeroesUp()
    {
        double getUpHp = _tuning.Num("campaign.downedGetUpHp");
        foreach (var member in Data.Party.Where(m => m.Hp <= 0)) member.SetHpAfterFight(getUpHp);
    }

    /// <summary>Every hero gets the fight's gold (shop.goldPerFight), to spend at the next weapon shop.</summary>
    private void PayGold(string fightKind)
    {
        string path = $"shop.goldPerFight.{fightKind}";
        int gold = _tuning.Has(path) ? _tuning.Int(path) : 0;
        foreach (var member in Data.Party) member.AddGold(gold);
    }

    // ---- shop nodes ----

    /// <summary>A player's purchase at the shop. False when it isn't allowed (wrong class, too little gold).</summary>
    public bool Buy(int playerId, string itemId)
    {
        var member = Data.Member(playerId);
        return Current?.IsShop == true && member != null && Shop.Buy(member, itemId);
    }

    /// <summary>Moves to the next node (after the result screen or the fight).</summary>
    public void Advance()
    {
        if (IsOver) return;
        Position++;
        if (Position >= Nodes.Count) Outcome = RunOutcome.Won;
    }

    /// <summary>A client left: their hero leaves the run (PLAN.md section 12).</summary>
    public void RemovePlayer(int playerId) => Data.RemovePlayer(playerId);
}

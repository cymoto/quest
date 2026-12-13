using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// The arrow prompts above heroes: one PromptBadge for each prompt in the snapshot, placed over its hero.
/// Badges are kept and reused from frame to frame; spare ones are hidden.
/// A Node2D is a node with a position in 2D space; its children are drawn relative to it.
/// </summary>
public partial class PromptView : Node2D
{
    private const float HeightAboveFeet = 46;
    private readonly List<PromptBadge> _badges = new();
    private CombatSnapshot _snapshot;

    // _Ready runs once, when the node and its children have entered the scene tree. ZIndex is the draw
    // order: a higher number is drawn later, on top, so the prompts sit above every unit.
    public override void _Ready() => ZIndex = CombatLayout.ZAboveAll;

    public bool IsUpFor(int playerId) => _snapshot?.Prompts.Any(p => p.PlayerId == playerId) == true;

    public void Show(CombatSnapshot snapshot, CombatPresenter presenter)
    {
        _snapshot = snapshot;
        while (_badges.Count < snapshot.Prompts.Count) _badges.Add(NewBadge());
        for (int i = 0; i < _badges.Count; i++)
        {
            _badges[i].Visible = i < snapshot.Prompts.Count;
            if (!_badges[i].Visible) continue;
            var prompt = snapshot.Prompts[i];
            _badges[i].Position = presenter.HeroFeet(prompt.HeroId) - new Vector2(0, HeightAboveFeet);
            _badges[i].Show(prompt);
        }
    }

    private PromptBadge NewBadge()
    {
        var badge = new PromptBadge();
        AddChild(badge);
        return badge;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// Keeps one view per hero, enemy and shot in step with the latest snapshot, and turns one-off combat
/// events into animations and floating numbers. Call Play with the frame's events before Apply.
/// </summary>
public partial class CombatPresenter : Node2D
{
    private static readonly Color FireColour = new(1f, 0.45f, 0.1f, 0.45f);
    private const float FanSpacing = 5;

    private readonly Dictionary<int, HeroView> _heroes = new();
    private readonly Dictionary<int, EnemyView> _enemies = new();
    private readonly Dictionary<int, ShotView> _shots = new();
    private static readonly Color DrainColour = new(1f, 0.85f, 0.3f, 0.8f);
    private List<FireState> _fires = new();
    private CombatSnapshot _snapshot;

    /// <summary>Raised for big messages such as "Wave 2 of 5".</summary>
    public event Action<string> Banner;

    public Vector2 HeroFeet(int heroId) => _heroes.TryGetValue(heroId, out var v) ? v.Position : Vector2.Zero;

    public void Apply(CombatSnapshot snapshot)
    {
        SyncHeroes(snapshot.Heroes);
        SyncEnemies(snapshot.Enemies);
        SyncShots(snapshot.Shots);
        _fires = snapshot.Fires;
        _snapshot = snapshot;
        QueueRedraw();
    }

    // ---- views ----

    private void SyncHeroes(List<HeroState> heroes)
    {
        foreach (var state in heroes)
        {
            if (_heroes.TryGetValue(state.Id, out var view)) view.Sync(state);
            else AddView(_heroes, state.Id, HeroView.Create(state));
        }
        RemoveMissing(_heroes, heroes.Select(h => h.Id));
    }

    private void SyncEnemies(List<EnemyState> enemies)
    {
        var fans = FanOffsets(enemies);
        foreach (var state in enemies)
        {
            if (_enemies.TryGetValue(state.Id, out var view)) view.Sync(state, fans[state.Id]);
            else AddView(_enemies, state.Id, EnemyView.Create(state));
        }
        RemoveMissing(_enemies, enemies.Select(e => e.Id));
    }

    private void SyncShots(List<ShotState> shots)
    {
        foreach (var state in shots)
        {
            if (_shots.TryGetValue(state.Id, out var view)) view.Sync(state);
            else AddView(_shots, state.Id, ShotView.Create(state));
        }
        RemoveMissing(_shots, shots.Select(s => s.Id));
    }

    private void AddView<T>(Dictionary<int, T> views, int id, T view) where T : Node
    {
        views[id] = view;
        AddChild(view);
    }

    private static void RemoveMissing<T>(Dictionary<int, T> views, IEnumerable<int> present) where T : Node
    {
        var keep = present.ToHashSet();
        foreach (var id in views.Keys.Where(id => !keep.Contains(id)).ToList())
        {
            views[id].QueueFree();
            views.Remove(id);
        }
    }

    /// <summary>Enemies sharing a square are spread out sideways so each stays visible.</summary>
    private static Dictionary<int, Vector2> FanOffsets(List<EnemyState> enemies)
    {
        var offsets = new Dictionary<int, Vector2>();
        foreach (var group in enemies.GroupBy(e => (e.Row, e.Col)))
        {
            var list = group.ToList();
            for (int i = 0; i < list.Count; i++)
                offsets[list[i].Id] = new Vector2((i - (list.Count - 1) / 2f) * FanSpacing, i % 2);
        }
        return offsets;
    }

    // ---- events ----

    public void Play(IEnumerable<CombatEvent> events)
    {
        foreach (var e in events) PlayOne(e);
    }

    private void PlayOne(CombatEvent e)
    {
        switch (e.Kind)
        {
            case CombatEventKind.HeroAbility: PlayHeroAbility(e); break;
            case CombatEventKind.HeroMoved: Hero(e.UnitId)?.PlayOnce("walk"); break;
            case CombatEventKind.EnemyStruck: Enemy(e.UnitId)?.PlayOnce("attack"); break;
            case CombatEventKind.EnemyShot: Enemy(e.UnitId)?.PlayOnce("shoot"); break;
            case CombatEventKind.EnemyDied: KillEnemyView(e.UnitId); break;
            case CombatEventKind.EnemyDamaged: Float(e.Pos, $"{e.Amount:0}", Colors.White); break;
            case CombatEventKind.HeroDamaged: Float(e.Pos, $"-{e.Amount:0}", Ui.Bad); break;
            case CombatEventKind.HeroHealed: if (e.Amount >= 1) Float(e.Pos, $"+{e.Amount:0}", Ui.Good); break;
            case CombatEventKind.HeroRevived: Float(e.Pos, "Revived!", Ui.Good); break;
            case CombatEventKind.HeroDown: Float(e.Pos, "Down!", Ui.Bad); break;
            case CombatEventKind.PromptPassed: Float(e.Pos, e.Text, Ui.Gold); break;
            case CombatEventKind.PromptFailed: Float(e.Pos, e.Text, Ui.Bad); break;
            case CombatEventKind.EnemyShieldBroken: Float(e.Pos, "Shield broken!", Ui.Shield); break;
            case CombatEventKind.WaveStarted: Banner?.Invoke(e.Text); break;
            case CombatEventKind.FightWon: Banner?.Invoke("Victory!"); break;
            case CombatEventKind.FightLost: Banner?.Invoke("Defeat"); break;
        }
    }

    private HeroView Hero(int id) => _heroes.GetValueOrDefault(id);
    private EnemyView Enemy(int id) => _enemies.GetValueOrDefault(id);

    private void PlayHeroAbility(CombatEvent e)
    {
        var view = Hero(e.UnitId);
        if (view == null) return;
        view.PlayOnce(e.Text == "Basic" ? "attack" : "shield");
    }

    /// <summary>The dying view leaves the dictionary so the next snapshot doesn't free it before it fades.</summary>
    private void KillEnemyView(int id)
    {
        if (!_enemies.Remove(id, out var view)) return;
        view.Die();
    }

    private void Float(GridPos pos, string text, Color colour) =>
        AddChild(FloatingText.Make(text, CombatLayout.Feet(pos.Row, pos.Col) - new Vector2(0, 34), colour));

    public override void _Draw()
    {
        foreach (var fire in _fires) DrawFire(fire);
        if (_snapshot == null) return;
        foreach (var hero in _snapshot.Heroes.Where(h => h.Draining)) DrawDrain(hero);
    }

    /// <summary>Placeholder drain particles: golden dots streaming from each drained enemy into the censer.</summary>
    private void DrawDrain(HeroState cleric)
    {
        var censer = CombatLayout.Centre(cleric.Row, cleric.Col);
        float phase = (Time.GetTicksMsec() % 600) / 600f;
        foreach (var enemy in _snapshot.Enemies.Where(e => e.Row == cleric.Row && (e.Col - cleric.Col) * cleric.Facing > 0))
        {
            var from = CombatLayout.Centre(enemy.Row, enemy.Col);
            for (int i = 0; i < 4; i++) DrawCircle(from.Lerp(censer, (phase + i / 4f) % 1f), 1.2f, DrainColour);
        }
    }

    private void DrawFire(FireState fire)
    {
        for (int col = fire.FromCol; col <= fire.ToCol; col++)
        {
            var rect = CombatLayout.SquareRect(fire.Row, col).Grow(-2);
            float flicker = 0.75f + 0.25f * Mathf.Sin((float)Time.GetTicksMsec() / 60f + col);
            DrawRect(rect, FireColour * new Color(1, 1, 1, flicker));
        }
    }
}

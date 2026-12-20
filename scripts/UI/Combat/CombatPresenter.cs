using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.UI.Combat.Effects;

namespace Quest.UI.Combat;

/// <summary>
/// Keeps one view per hero, enemy and shot in step with the latest snapshot, and turns one-off combat
/// events into animations and floating numbers. Call Play with the frame's events before Apply.
///
/// Snapshots and events: a snapshot is the full state of the fight right now (where everyone is, their HP);
/// events are things that just happened (an enemy died, a hero was hit). The snapshot keeps views in the
/// right place; events trigger one-off effects such as an attack animation or a "-12" floating up.
/// Online clients receive exactly these two things from the host, so this class works for them unchanged.
/// It's a Node2D whose children are the unit views (HeroView, EnemyView, ShotView, each a Node2D too). In Godot
/// a node's children move and draw with it, so adding a view as a child is all it takes to put it on screen,
/// and freeing the child removes it.
/// </summary>
public partial class CombatPresenter : Node2D
{
    private const float FanSpacing = 5;
    // Sheet JSON can name extra points on a sprite ("anchors"), such as where the hand is, so effects can attach
    // to the right pixel.
    private const string AnchorHand = "anchor_hand";
    private const double ExplosionSeconds = 0.4;
    private const double HammerImpactSeconds = 0.4;
    private const double GrapeshotSeconds = 0.3;
    private const double FrostBeamSeconds = 0.4;
    private const double FrostFrameSeconds = 0.08;
    /// <summary>The frost beam runs at a unit's chest, this far above the feet.</summary>
    private const float ChestHeight = 18;

    private readonly Dictionary<int, HeroView> _heroes = new();
    private readonly Dictionary<int, EnemyView> _enemies = new();
    private readonly Dictionary<int, ShotView> _shots = new();
    private readonly GroundMarks _marks = new();

    /// <summary>Raised for big messages such as "Wave 2 of 5".</summary>
    // Plain C# events: the presenter doesn't know about the HUD or the camera, it just announces "show a banner" or
    // "shake", and CombatScreen, which owns all three, connects them.
    public event Action<string> Banner;

    /// <summary>Raised when the screen should shake (a slam, a roar, an explosion); 1 is a full-strength shake.</summary>
    public event Action<float> Shake;

    // _Ready runs once when the presenter enters the scene tree, before any unit view is added,
    // so the ground marks are its first child and draw under everything else.
    public override void _Ready() => AddChild(_marks);

    public Vector2 HeroFeet(int heroId) => _heroes.TryGetValue(heroId, out var v) ? v.Position : Vector2.Zero;

    public void Apply(CombatSnapshot snapshot)
    {
        SyncHeroes(snapshot.Heroes);
        SyncEnemies(snapshot.Enemies);
        SyncShots(snapshot.Shots);
        LinkAnchorChains(snapshot.Shots);
        _marks.Show(snapshot);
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

    /// <summary>A flying anchor's chain runs back to the hand of the enemy who threw it, wherever he stands now.</summary>
    private void LinkAnchorChains(List<ShotState> shots)
    {
        foreach (var shot in shots.Where(s => s.Kind == nameof(ProjectileKind.Anchor)))
        {
            var thrower = Enemy(shot.ShooterId);
            _shots[shot.Id].ChainFrom(thrower?.Anchor(AnchorHand));
        }
    }

    /// <summary>New units get a view node, added as a child so it is drawn and gets _Process calls.</summary>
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
            // QueueFree deletes the node at the end of this frame (deleting mid-frame could break other code).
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
            case CombatEventKind.ChargeStarted: Hero(e.UnitId)?.PlayOnce("kneel"); break;
            case CombatEventKind.ChargeReleased: Hero(e.UnitId)?.FireHolyArrow(); break;
            case CombatEventKind.EnemyStruck: PlayEnemy(e.UnitId, "attack", "cast"); break;
            case CombatEventKind.EnemyShot: PlayEnemy(e.UnitId, "shoot", "attack"); break;
            case CombatEventKind.EnemyCast: PlayEnemy(e.UnitId, "cast"); break;
            case CombatEventKind.HolyLance: StrikeHolyLance(e.UnitId); break;
            case CombatEventKind.HammerLanded: LandHammer(e.Pos); break;
            case CombatEventKind.GrapeShot: SprayGrapeshot(e.Pos, (int)e.Amount); break;
            case CombatEventKind.EnemyDied: KillEnemyView(e.UnitId); break;
            case CombatEventKind.EnemyDamaged: ShowEnemyHit(e); break;
            case CombatEventKind.EnemyImmune: Float(e.Pos, "immune", Ui.Shield); break;
            case CombatEventKind.EnemySurfaced: PlayEnemy(e.UnitId, "erupt"); break;
            case CombatEventKind.Explosion: Explode(e.Pos, (int)e.Amount); break;
            case CombatEventKind.FrostBeam: FireFrostBeam(e.Pos.Row); break;
            case CombatEventKind.TideWave: SweepTide(); break;
            case CombatEventKind.BoulderLanded: Shake?.Invoke(0.5f); break;
            case CombatEventKind.ScreenShake: Shake?.Invoke((float)e.Amount); break;
            case CombatEventKind.BossPhaseChanged: PlayEnemy(e.UnitId, "roar"); break;
            case CombatEventKind.HeroDamaged: ShowHeroHit(e); break;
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

    /// <summary>Basic attacks swing; an ult raises the shield (the Paladin's holy wave). Skills animate from their own events.</summary>
    private void PlayHeroAbility(CombatEvent e)
    {
        var view = Hero(e.UnitId);
        if (view == null) return;
        if (view.ClassKey == "pirate") { PlayCannon(view, e.Text); return; }
        if (e.Text == "Basic") view.PlayOnce("attack");
        else if (e.Text == "Ult") view.PlayOnce("shield");
    }

    /// <summary>The Pirate's shot (basic) and fire (ult) both go off from his cannon with a muzzle blast.</summary>
    private void PlayCannon(HeroView pirate, string slot)
    {
        if (slot != "Basic" && slot != "Ult") return;
        pirate.PlayOnce("attack");
        AddChild(pirate.MakeMuzzleBlast());
    }

    // ---- hit feedback ----

    /// <summary>The enemy flashes and jolts away from the hero who hit it; its number pops up above it.</summary>
    private void ShowEnemyHit(CombatEvent e)
    {
        // A hit that did nothing (a blocked hit already says "immune") shows no "0".
        if (e.Amount < 0.5) return;
        var view = Enemy(e.UnitId);
        // Enemies come from the right, so with no attacker to go by (a story effect, a debug kill) they jolt right.
        view?.ReactToHit(AwayFrom(view, Hero(e.OtherId), fallback: 1), e.Amount);
        Float(e.Pos, $"{e.Amount:0}", Colors.White, FloatingText.Weight(e.Amount, view?.MaxHp ?? 0));
    }

    /// <summary>The hero flashes and jolts away from the enemy who hit them; a red "-12" pops up.</summary>
    private void ShowHeroHit(CombatEvent e)
    {
        var view = Hero(e.UnitId);
        view?.ReactToHit(AwayFrom(view, Enemy(e.OtherId), fallback: -1), e.Amount);
        Float(e.Pos, $"-{e.Amount:0}", Ui.Bad, FloatingText.Weight(e.Amount, view?.MaxHp ?? 0));
    }

    /// <summary>+1 (right) or -1 (left): the side of the target away from the attacker; fallback when unknown or level.</summary>
    private static int AwayFrom(UnitView target, UnitView attacker, int fallback)
    {
        if (target == null || attacker == null) return fallback;
        float gap = target.Position.X - attacker.Position.X;
        return Mathf.IsZeroApprox(gap) ? fallback : Mathf.Sign(gap);
    }

    private void PlayEnemy(int id, params string[] animations)
    {
        var view = Enemy(id);
        view?.PlayOnce(view.FirstAnimation(animations));
    }

    /// <summary>
    /// He thrusts, and the beam appears at his lance tip (added to the presenter so it stays put as he moves).
    /// With the war hammer he points the hammer forward instead ("holy"), and the beam starts at its head.
    /// </summary>
    private void StrikeHolyLance(int heroId)
    {
        var view = Hero(heroId);
        if (view == null) return;
        view.PlayOnce(view.FirstAnimation("holy", "attack"));
        AddChild(HolyLanceBeam.Make(view.LanceTip, view.FacesLeft));
    }

    /// <summary>The dying view leaves the dictionary so the next snapshot doesn't free it before it fades.</summary>
    private void KillEnemyView(int id)
    {
        if (!_enemies.Remove(id, out var view)) return;
        view.Die();
    }

    // ---- the shop weapons ----

    /// <summary>The war hammer comes down: dust and cracks on the square it hit, and a small shake.</summary>
    private void LandHammer(GridPos square)
    {
        AddChild(Flipbook.Make(EffectSprites.HammerImpactSheet, EffectSprites.HammerImpactFrames,
            HammerImpactSeconds / EffectSprites.HammerImpactFrames, HammerImpactSeconds,
            CombatLayout.SquareRect(square.Row, square.Col).GetCenter(), CombatLayout.ZIndex(square.Row, CombatLayout.LayerOverlay)));
        Shake?.Invoke(0.35f);
    }

    /// <summary>
    /// The grape shot fans out over the block in front of the Pirate (the same squares the rules hit, from
    /// GrapeshotBlock). The picture is drawn for a 2 by 2 block facing right, so it is mirrored (FlipH) when he
    /// faces left, turned upside down (FlipV) when the block sits above his row (he is on the bottom row), and
    /// stretched (Scale) if tuning.json makes the block a different size.
    /// </summary>
    private void SprayGrapeshot(GridPos pirate, int facing)
    {
        int depth = Tuning.Int("pirate.grapeshot.depth"), rows = Tuning.Int("pirate.grapeshot.rows");
        int top = GrapeshotBlock.TopRow(pirate.Row, rows, GridRows);
        int near = pirate.Col + facing, far = pirate.Col + facing * depth;
        // Merge gives the smallest rectangle holding both: the block's top-left square and its bottom-right square.
        var block = CombatLayout.SquareRect(top, Math.Min(near, far)).Merge(CombatLayout.SquareRect(top + rows - 1, Math.Max(near, far)));
        var spray = Flipbook.Make(EffectSprites.GrapeshotSheet, EffectSprites.GrapeshotFrames,
            GrapeshotSeconds / EffectSprites.GrapeshotFrames, GrapeshotSeconds,
            block.GetCenter(), CombatLayout.ZIndex(top + rows - 1, CombatLayout.LayerOverlay));
        spray.FlipH = facing < 0;
        spray.FlipV = top < pirate.Row;
        spray.Scale = block.Size / EffectSprites.GrapeshotFrameSize;
        AddChild(spray);
    }

    // ---- boss and enemy attacks ----

    /// <summary>A blast on every square within 'radius' of the centre (0 is just that square), and a shake.</summary>
    private void Explode(GridPos centre, int radius)
    {
        for (int row = centre.Row - radius; row <= centre.Row + radius; row++)
            for (int col = centre.Col - radius; col <= centre.Col + radius; col++)
                if (IsOnGrid(row, col)) AddExplosion(row, col);
        Shake?.Invoke(1);
    }

    private void AddExplosion(int row, int col)
    {
        // Flipbook: a small sprite node that plays a strip of frames once and then frees itself. ZIndex decides draw
        // order among siblings (higher draws on top); CombatLayout picks it from the row so lower rows overlap higher ones.
        var blast = Flipbook.Make(EffectSprites.ExplosionSheet, EffectSprites.ExplosionFrames,
            ExplosionSeconds / EffectSprites.ExplosionFrames, ExplosionSeconds,
            CombatLayout.Centre(row, col), CombatLayout.ZIndex(row, CombatLayout.LayerOverlay));
        blast.Offset = EffectSprites.ExplosionCentreOffset;
        AddChild(blast);
    }

    /// <summary>The lich's frost lance: a shimmering beam tile on every square of the row at chest height.</summary>
    private void FireFrostBeam(int row)
    {
        for (int col = 0; col < GridCols; col++)
            AddChild(Flipbook.Make(EffectSprites.FrostBeamSheet, EffectSprites.FrostBeamFrames, FrostFrameSeconds, FrostBeamSeconds,
                CombatLayout.Feet(row, col) - new Vector2(0, ChestHeight), CombatLayout.ZIndex(row, CombatLayout.LayerOverlay)));
    }

    /// <summary>The admiral's tide sweeps across the whole grid from right to left.</summary>
    private void SweepTide()
    {
        float left = CombatLayout.Origin.X;
        AddChild(TideSweep.Make(left, left + GridCols * CombatLayout.SquareWidth, CombatLayout.Origin.Y));
    }

    // Tuning is the autoload holding data/tuning.json; the presenter reads sizes from it but never changes the fight.
    private static Core.TuningData Tuning => Quest.Autoload.Tuning.Data;
    private static int GridCols => Tuning.Int("general.gridCols");
    private static int GridRows => Tuning.Int("general.gridRows");
    private static bool IsOnGrid(int row, int col) => row >= 0 && row < GridRows && col >= 0 && col < GridCols;

    private void Float(GridPos pos, string text, Color colour, float weight = 0) =>
        AddChild(FloatingText.Make(text, CombatLayout.Feet(pos.Row, pos.Col) - new Vector2(0, 34), colour, weight));
}

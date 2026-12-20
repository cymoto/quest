using System.Linq;
using Quest.Combat.Enemies;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>Turns the simulation's state into a CombatSnapshot.</summary>
public static class SnapshotBuilder
{
    public static CombatSnapshot From(CombatSim sim) => new()
    {
        Time = sim.Time,
        Wave = sim.Waves.WaveNumber,
        WaveCount = sim.Waves.WaveCount,
        NextWaveIn = sim.Waves.SecondsUntilNextWave,
        Outcome = sim.Outcome.ToString(),
        StartSlowLeft = sim.StartSlowLeft,
        Heroes = sim.Heroes.Select(h => Hero(h, sim)).ToList(),
        Enemies = sim.Enemies.Where(e => !e.IsDead).Select(Enemy).ToList(),
        Shots = sim.Projectiles.Where(p => !p.Ended).Select(Shot).ToList(),
        Fires = sim.Fires.Select(f => new FireState { Row = f.Row, FromCol = f.FromCol, ToCol = f.ToCol, TimeLeft = f.TimeLeft }).ToList(),
        HolyWaves = sim.HolyWaves.Select(w => w.ToState()).ToList(),
        Rubble = sim.Grid.Rubble.Select(r => new DangerTileState { Row = r.Key.Row, Col = r.Key.Col, Kind = "rubble", TimeLeft = r.Value }).ToList(),
        DangerTiles = sim.DangerSquares().Select(d => new DangerTileState { Row = d.Square.Row, Col = d.Square.Col, Kind = d.Kind, TimeLeft = d.TimeLeft }).ToList(),
        SlowedRows = Enumerable.Range(0, sim.Grid.Rows).Where(sim.Auras.SlowsRow).ToList(),
        BuffedRows = Enumerable.Range(0, sim.Grid.Rows).Where(sim.Auras.BuffsRow).ToList(),
        Prompts = sim.Heroes.Where(h => h.Kit.ActivePrompt != null).Select(h => h.Kit.ActivePrompt.ToState(h)).ToList(),
    };

    private static HeroState Hero(HeroUnit h, CombatSim sim)
    {
        var state = new HeroState
        {
            Id = h.Id, PlayerId = h.PlayerId, ClassKey = h.ClassKey, Row = h.Pos.Row, Col = h.Pos.Col,
            Facing = h.Facing, Hp = h.Hp, MaxHp = h.MaxHp, Shield = h.Shield, Down = h.IsDown,
            PlayerControlled = h.PlayerControlled, Invulnerable = h.Invulnerable, Slowed = h.AuraRate < 1,
            Weapon = h.Loadout.Weapon,
        };
        foreach (var slot in new[] { AbilitySlot.Basic, AbilitySlot.Skill, AbilitySlot.Ult })
        {
            state.CooldownLeft[(int)slot] = h.CooldownLeft(slot);
            state.CooldownLength[(int)slot] = h.Kit.CooldownLength(slot);
        }
        h.Kit.FillState(state);
        return state;
    }

    private static EnemyState Enemy(EnemyUnit e) => new()
    {
        Id = e.Id, TypeId = e.Type.Id, Sheet = e.Sheet, Name = e.DisplayName, Tint = e.Type.Tint,
        DrawScale = e.Type.DrawScale, IsBoss = e.IsBoss, Row = e.Pos.Row, Col = e.Pos.Col, Facing = e.Facing,
        Hp = e.Hp, MaxHp = e.MaxHp, Shield = e.Shield, MaxShield = e.MaxShield, Frozen = e.Frozen,
        Slowed = e.SpeedFactor < 1, Aiming = e.Timer(EnemyTimers.Aim) > 0, Buffed = e.Buffed, Carried = e.Carried,
        Pose = e.Type.Pose(e),
        Phase = BigBossType.PhaseOf(e),
    };

    private static ShotState Shot(Projectile p) => new()
    {
        Id = p.Id, Kind = p.Kind.ToString(), Row = p.Row, X = p.X, Dir = p.Dir, Stuck = p.IsStuck, SizeStep = p.SizeStep,
        ShooterId = p.Shooter?.Id ?? 0,
    };
}

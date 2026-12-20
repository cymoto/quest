using System.Collections.Generic;

namespace Quest.Combat;

/// <summary>
/// Everything the screen needs to draw a fight at one moment. Built from the simulation on the host and
/// sent to clients about 20 times a second, so host and clients draw from the same thing.
/// </summary>
public sealed class CombatSnapshot
{
    public double Time { get; set; }
    public int Wave { get; set; }
    public int WaveCount { get; set; }
    public double NextWaveIn { get; set; }
    public string Outcome { get; set; } = "Ongoing";
    public double StartSlowLeft { get; set; }
    public List<HeroState> Heroes { get; set; } = new();
    public List<EnemyState> Enemies { get; set; } = new();
    public List<ShotState> Shots { get; set; } = new();
    public List<FireState> Fires { get; set; } = new();
    public List<PromptState> Prompts { get; set; } = new();
    public List<HolyWaveState> HolyWaves { get; set; } = new();
    /// <summary>Squares marked with a warning (danger_tile): an attack lands there soon.</summary>
    public List<DangerTileState> DangerTiles { get; set; } = new();
    /// <summary>Squares covered in rubble (they block walking, not shots).</summary>
    public List<DangerTileState> Rubble { get; set; } = new();
    /// <summary>Rows an ice wizard slows (heroes there move and recharge slower).</summary>
    public List<int> SlowedRows { get; set; } = new();
    /// <summary>Rows a necromancer buffs (other enemies there hit harder and act faster).</summary>
    public List<int> BuffedRows { get; set; } = new();
}

/// <summary>One marked square in a snapshot: a warning of an attack about to land, or a square of rubble.</summary>
public sealed class DangerTileState
{
    public int Row { get; set; }
    public int Col { get; set; }
    /// <summary>What is coming ("blast", "slam", "boulder", "frost", "broadside", "erupt").</summary>
    public string Kind { get; set; }
    /// <summary>Seconds until it lands, so the screen can blink faster near the end.</summary>
    public double TimeLeft { get; set; }
}

/// <summary>The Paladin's holy wave as it sweeps across the grid, pushing enemies to the right.</summary>
public sealed class HolyWaveState
{
    /// <summary>The wave front in columns; -0.5 is the grid's left edge.</summary>
    public double Front { get; set; }
}

/// <summary>One hero as the screen should draw it: square, facing, HP, shield, cooldowns and what it is busy with.</summary>
public sealed class HeroState
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public string ClassKey { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
    public int Facing { get; set; }
    public double Hp { get; set; }
    public double MaxHp { get; set; }
    public double Shield { get; set; }
    public bool Down { get; set; }
    public bool PlayerControlled { get; set; }
    public bool Invulnerable { get; set; }
    /// <summary>The shop weapon in hand ("hammer", "grapeshot"...), or "" for classes without one. Picks the sprite sheet.</summary>
    public string Weapon { get; set; } = "";
    /// <summary>True while an ice wizard's aura slows this hero.</summary>
    public bool Slowed { get; set; }
    /// <summary>Seconds left and full length for basic, skill and ult, in that order.</summary>
    public double[] CooldownLeft { get; set; } = new double[3];
    public double[] CooldownLength { get; set; } = new double[3];
    /// <summary>Pirate: whether the cannon is loaded. Null for other classes.</summary>
    public bool? Loaded { get; set; }
    /// <summary>Progress 0 to 1 of a busy action (reload, fire), or -1 when not busy.</summary>
    public double BusyProgress { get; set; } = -1;
    public string BusyLabel { get; set; } = "";
    /// <summary>Cleric: faith meter, or null for other classes.</summary>
    public double? Faith { get; set; }
    public double FaithMax { get; set; }
    /// <summary>Cleric: seconds charged so far while praying, or -1 when not charging.</summary>
    public double ChargeSeconds { get; set; } = -1;
    public double ChargeMax { get; set; }
}

/// <summary>One enemy as the screen should draw it: kind, square, facing, HP, shield and what it is doing.</summary>
public sealed class EnemyState
{
    public int Id { get; set; }
    public string TypeId { get; set; }
    public string Sheet { get; set; }
    public string Name { get; set; }
    public string Tint { get; set; }
    public double DrawScale { get; set; } = 1;
    public bool IsBoss { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
    public int Facing { get; set; }
    public double Hp { get; set; }
    public double MaxHp { get; set; }
    public double Shield { get; set; }
    public double MaxShield { get; set; }
    public bool Frozen { get; set; }
    public bool Slowed { get; set; }
    public bool Aiming { get; set; }
    /// <summary>True while a necromancer's aura buffs this enemy.</summary>
    public bool Buffed { get; set; }
    public bool Carried { get; set; }
    /// <summary>A special look from its type ("leap", "faded", "burrowed", "fuse"), or null.</summary>
    public string Pose { get; set; }
    /// <summary>A boss's phase (1, then 2 after its phase change); 1 for everyone else.</summary>
    public int Phase { get; set; } = 1;
}

/// <summary>One shot in flight (arrow, cannonball, rock, anchor...), with its position along its row.</summary>
public sealed class ShotState
{
    public int Id { get; set; }
    public string Kind { get; set; }
    public int Row { get; set; }
    public double X { get; set; }
    public int Dir { get; set; }
    public bool Stuck { get; set; }
    public int SizeStep { get; set; }
    /// <summary>The enemy that fired it, or 0 for a hero's shot (the anchor's chain is drawn back to its thrower).</summary>
    public int ShooterId { get; set; }
}

/// <summary>A stretch of burning squares along one row, and how long the fire has left.</summary>
public sealed class FireState
{
    public int Row { get; set; }
    public int FromCol { get; set; }
    public int ToCol { get; set; }
    public double TimeLeft { get; set; }
}

/// <summary>An arrow prompt a player is entering (the Paladin's parry or the Cleric's heal) and how far they are.</summary>
public sealed class PromptState
{
    public int Id { get; set; }
    public int HeroId { get; set; }
    public int PlayerId { get; set; }
    /// <summary>"parry" or "heal".</summary>
    public string Purpose { get; set; }
    /// <summary>Arrows as "up", "down", "left", "right".</summary>
    public List<string> Arrows { get; set; } = new();
    public int Progress { get; set; }
    public double TimeLeft { get; set; }
    public double Duration { get; set; }
    public int QueueLength { get; set; }
}

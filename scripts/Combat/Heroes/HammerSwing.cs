using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// The Paladin's war hammer (a shop weapon): a slow overhead swing. He picks the square in front as he starts,
/// can't move or act while the hammer comes down, and it lands paladin.hammer.hitDelay seconds later on every
/// enemy in that square.
/// </summary>
public sealed class HammerSwing
{
    private readonly HeroUnit _hero;
    private readonly CombatSim _sim;
    /// <summary>The square it will land on and the seconds until it does, while a swing is coming down.</summary>
    private (GridPos Square, double Left)? _swing;

    public HammerSwing(HeroUnit hero, CombatSim sim)
    {
        _hero = hero;
        _sim = sim;
    }

    public bool IsSwinging => _swing != null;

    private double Num(string key) => _sim.Tuning.Num($"paladin.hammer.{key}");

    public double Cooldown => Num("cd");

    public void Start() => _swing = (_hero.Ahead(), Num("hitDelay"));

    public void Update(double dt)
    {
        if (_swing is not var (square, left)) return;
        left -= dt;
        if (left > 0) { _swing = (square, left); return; }
        _swing = null;
        Land(square);
    }

    /// <summary>Every enemy in the square takes the hit; the screen shows the impact there even when it is empty.</summary>
    private void Land(GridPos square)
    {
        foreach (var enemy in _sim.Grid.EnemiesAt(square).ToList()) _sim.DamageEnemy(enemy, Num("dmg"), _hero);
        _sim.Emit(new CombatEvent(CombatEventKind.HammerLanded, _hero.Id, Pos: square));
    }

    /// <summary>He went down mid-swing: the hammer never lands.</summary>
    public void Cancel() => _swing = null;
}

using System;
using System.Collections.Generic;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// Effects living enemies spread over their row (PLAN.md section 6.2), worked out again every frame from who
/// is alive and where, so they end the moment the source dies or anyone changes rows. Two sources of the same
/// kind in one row don't stack: the strongest wins.
/// </summary>
public sealed class RowAuras
{
    private readonly Dictionary<int, double> _heroSlow = new();
    private readonly Dictionary<int, List<(EnemyUnit Source, double Damage, double Speed)>> _enemyBuffs = new();

    /// <summary>Heroes in this row move and recharge at this rate (the ice wizard).</summary>
    public void SlowHeroes(int row, double rate) =>
        _heroSlow[row] = Math.Min(rate, _heroSlow.GetValueOrDefault(row, 1));

    /// <summary>Every other enemy in this row hits harder and acts faster (the necromancer).</summary>
    public void BuffEnemies(int row, EnemyUnit source, double damageMult, double speedMult)
    {
        if (!_enemyBuffs.TryGetValue(row, out var list)) _enemyBuffs[row] = list = new();
        list.Add((source, damageMult, speedMult));
    }

    public double HeroRate(int row) => _heroSlow.GetValueOrDefault(row, 1);
    public bool SlowsRow(int row) => _heroSlow.ContainsKey(row);
    public bool BuffsRow(int row) => _enemyBuffs.ContainsKey(row);

    /// <summary>The strongest buff on this enemy from a source other than itself; (1, 1) for none.</summary>
    public (double Damage, double Speed) BuffFor(EnemyUnit enemy)
    {
        (double damage, double speed) best = (1, 1);
        if (!_enemyBuffs.TryGetValue(enemy.Pos.Row, out var list)) return best;
        foreach (var buff in list)
        {
            if (buff.Source == enemy) continue;
            best = (Math.Max(best.damage, buff.Damage), Math.Max(best.speed, buff.Speed));
        }
        return best;
    }
}

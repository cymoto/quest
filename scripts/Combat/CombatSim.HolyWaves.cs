using System.Collections.Generic;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>Holy waves sweeping the grid (the Paladin's ult).</summary>
public sealed partial class CombatSim
{
    public List<HolyWave> HolyWaves { get; } = new();

    public void StartHolyWave(HeroUnit caster)
    {
        HolyWaves.Add(new HolyWave(this, caster));
        Emit(new CombatEvent(CombatEventKind.HolyWaveStarted, caster.Id, Pos: caster.Pos));
    }

    private void UpdateHolyWaves(double dt)
    {
        foreach (var wave in HolyWaves) wave.Update(dt);
        HolyWaves.RemoveAll(w => w.IsDone);
    }
}

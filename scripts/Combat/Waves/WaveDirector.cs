using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Enemies;

namespace Quest.Combat.Waves;

/// <summary>
/// Runs a fight's waves: a pause before wave 1, one spawn every spawnEvery seconds, and a pause
/// between waves once a wave is fully spawned and every enemy (but the boss) is dead.
/// </summary>
public sealed class WaveDirector
{
    private enum Phase { Pause, Spawning, Clearing, Done }

    private readonly FightPlan _plan;
    private readonly CombatSim _sim;
    private readonly Queue<string> _pending = new();
    private Phase _phase = Phase.Pause;
    private double _timer;
    private int _waveIndex = -1;
    private int _wavesCleared;

    /// <summary>Marks a random-type spawn in the queue.</summary>
    private const string RandomType = "";

    public WaveDirector(FightPlan plan, CombatSim sim, double startDelay)
    {
        _plan = plan;
        _sim = sim;
        _timer = startDelay;
    }

    public int WaveNumber => _waveIndex + 1;
    public int WaveCount => _plan.Waves.Count;
    public bool AllWavesSpawned => _phase == Phase.Done;
    /// <summary>Waves whose every enemy (but the boss) is dead; skipped waves don't count.</summary>
    public int WavesCleared => _wavesCleared;
    public double SecondsUntilNextWave => _phase == Phase.Pause ? _timer : 0;
    public int SpawnsLeftInWave => _pending.Count;

    private double SpawnEvery => _plan.SpawnEvery ?? _sim.Tuning.Num("fights.spawnEvery");
    private double PauseBetween => _sim.Tuning.Num("fights.pauseBetween");
    private bool IsLastWave => _waveIndex >= _plan.Waves.Count - 1;

    public void Update(double dt)
    {
        switch (_phase)
        {
            case Phase.Pause: UpdatePause(dt); break;
            case Phase.Spawning: UpdateSpawning(dt); break;
            case Phase.Clearing: UpdateClearing(); break;
        }
    }

    private void UpdatePause(double dt)
    {
        _timer -= dt;
        if (_timer <= 0) StartNextWave();
    }

    private void StartNextWave()
    {
        _waveIndex++;
        var wave = _plan.Waves[_waveIndex];
        var listed = _plan.ShuffleSpawns ? _sim.Rng.Shuffled(wave.ExtraSpawns) : wave.ExtraSpawns;
        foreach (var type in listed) _pending.Enqueue(type);
        for (int i = 0; i < wave.RandomSpawns; i++) _pending.Enqueue(RandomType);
        _sim.Emit(new CombatEvent(CombatEventKind.WaveStarted, Amount: WaveNumber, Text: $"Wave {WaveNumber} of {WaveCount}"));
        if (_plan.BossWave == WaveNumber) _sim.SpawnBoss();
        _phase = Phase.Spawning;
        _timer = 0;
    }

    private void UpdateSpawning(double dt)
    {
        _timer -= dt;
        if (_timer > 0) return;
        if (!TrySpawnNext()) return;
        _timer = SpawnEvery;
        if (_pending.Count == 0) _phase = Phase.Clearing;
    }

    /// <summary>Spawns the next queued enemy; false when no spawn square was free (it tries again next frame).</summary>
    private bool TrySpawnNext()
    {
        var type = _pending.Peek();
        if (type == RandomType) type = PickRandomType();
        if (_sim.SpawnEnemy(type) == null) return false;
        _pending.Dequeue();
        return true;
    }

    /// <summary>One roll: archer (only under the archer cap), then spearman, otherwise skeleton.</summary>
    private string PickRandomType()
    {
        double roll = _sim.Rng.NextDouble();
        if (roll < _plan.ArcherChance)
            return _sim.LivingArcherCount() < _plan.MaxArchers ? StarterEnemies.Archer : StarterEnemies.Skeleton;
        if (roll < _plan.ArcherChance + _plan.SpearmanChance) return StarterEnemies.Spearman;
        return StarterEnemies.Skeleton;
    }

    /// <summary>Debug: no more waves; the fight ends once the enemies on the grid are gone.</summary>
    public void SkipRemainingWaves()
    {
        _pending.Clear();
        _phase = Phase.Done;
    }

    private void UpdateClearing()
    {
        if (_sim.Enemies.Any(e => !e.IsDead && !e.IsBoss)) return;
        _wavesCleared++;
        if (IsLastWave) { _phase = Phase.Done; return; }
        _phase = Phase.Pause;
        _timer = PauseBetween;
    }
}

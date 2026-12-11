using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    public struct SpawnEntry { public EnemyData enemy; public double beat; public float height; }
    public sealed class WaveManager : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [SerializeField] public Transform enemyRoot;
        [SerializeField] public BossProjectile projectilePrefab;
        private readonly List<Enemy> actors = new List<Enemy>();
        private readonly Dictionary<Enemy, Enemy> poolPrefabs = new Dictionary<Enemy, Enemy>();
        private readonly List<BossProjectile> projectiles = new List<BossProjectile>();
        public IReadOnlyList<Enemy> Actors => actors;
        public int Pending { get; private set; }
        public int Scheduled { get; private set; }
        public int Killed { get; private set; }
        public double HealthScale { get; private set; }
        public int Living { get { int count = 0; foreach (Enemy actor in actors) if (actor.Alive) count++; return count; } }
        public bool HasBoss { get { foreach (Enemy actor in actors) if (actor.Alive && actor.Data.boss != BossKind.None) return true; return false; } }
        public void WarmPool()
        { for (int i = actors.Count; i < flow.config.field.initialEnemyPool; i++) CreateActor(flow.config.enemies[0].prefab); }
        private Enemy CreateActor(Enemy prefab)
        { Enemy actor = Instantiate(prefab, enemyRoot); actor.gameObject.SetActive(false); actors.Add(actor); poolPrefabs.Add(actor, prefab); return actor; }
        public static List<SpawnEntry> MakeSchedule(WaveData wave, RunRandom random, double period, FieldSettings field)
        {
            List<EnemyData> contents = new List<EnemyData>();
            foreach (WaveEntry entry in wave.entries) for (int i = 0; i < entry.count; i++) contents.Add(entry.enemy);
            if (wave.shuffle) for (int i = contents.Count - 1; i > 0; i--) { int j = random.Range(i + 1); EnemyData swap = contents[i]; contents[i] = contents[j]; contents[j] = swap; }
            List<SpawnEntry> result = new List<SpawnEntry>();
            int burstRemaining = 0; double burstTime = 0;
            for (int i = 0; i < contents.Count; i++)
            {
                double seconds = contents.Count <= 1 ? 0 : wave.nominalSeconds * i / (contents.Count - 1);
                if (wave.burstEverySeconds > 0 && burstRemaining == 0 && i > 0 && seconds >= burstTime + wave.burstEverySeconds)
                { burstTime = seconds; burstRemaining = wave.burstMinimum + random.Range(Math.Max(1, wave.burstMaximum - wave.burstMinimum + 1)); }
                if (burstRemaining > 0) { seconds = burstTime; burstRemaining--; }
                EnemyData enemy = contents[i];
                result.Add(new SpawnEntry { enemy = enemy, beat = Math.Ceiling(seconds / period - 1e-9), height = enemy.flying ? random.Between(field.flyingHeights.x, field.flyingHeights.y) : field.groundY });
            }
            if (wave.boss) result.Add(new SpawnEntry { enemy = wave.boss, beat = Math.Ceiling(wave.nominalSeconds * wave.bossTimeFraction / period), height = wave.boss.flying ? field.flyingHeights.y : field.groundY });
            // Stable insertion sort retains seeded order when quantization puts several spawns on one beat.
            for (int i = 1; i < result.Count; i++) { SpawnEntry entry = result[i]; int j = i - 1; while (j >= 0 && result[j].beat > entry.beat) { result[j + 1] = result[j]; j--; } result[j + 1] = entry; }
            return result;
        }
        public void Begin()
        {
            Clear();
            WaveData wave = flow.CurrentWave;
            HealthScale = flow.config.difficulties.entries[flow.run.difficulty].enemyHpMultiplier * wave.healthMultiplier;
            if (flow.run.endless) HealthScale *= Math.Pow(flow.config.endless.hpPerWave, flow.run.wave - flow.config.waves.Length);
            List<SpawnEntry> schedule = MakeSchedule(wave, flow.random, flow.clock.Period, flow.config.field);
            Pending = Scheduled = schedule.Count; Killed = 0;
            flow.AddScheduled(Scheduled);
            foreach (SpawnEntry entry in schedule)
            { SpawnEntry captured = entry; flow.clock.Schedule(captured.beat, () => { Pending--; Spawn(captured.enemy, captured.height); }); }
        }
        public Enemy Spawn(EnemyData data, float height)
        {
            Enemy actor = null;
            foreach (Enemy candidate in actors) if (!candidate.gameObject.activeSelf && poolPrefabs[candidate] == data.prefab) { actor = candidate; break; }
            if (!actor) actor = CreateActor(data.prefab);
            actor.Spawn(flow, data, new Vector2(flow.config.field.spawnX, height), HealthScale);
            return actor;
        }
        public void SpawnReinforcement(EnemyData data)
        { Scheduled++; flow.AddScheduled(1); Spawn(data, data.flying ? flow.random.Between(flow.config.field.flyingHeights.x, flow.config.field.flyingHeights.y) : flow.config.field.groundY); }
        public void KillRecorded() { Killed++; }
        public void Advance(double seconds)
        {
            for (int i = 0; i < actors.Count; i++) if (actors[i].Alive) actors[i].Advance(seconds);
            foreach (BossProjectile projectile in projectiles) if (projectile.gameObject.activeSelf) projectile.Advance();
        }
        public void Beat() { for (int i = 0; i < actors.Count; i++) if (actors[i].Alive && flow.Playing) actors[i].OnBeat(); }
        public void CheckComplete()
        { if (flow.Playing && Pending == 0 && Living == 0) { foreach (BossProjectile p in projectiles) if (p.gameObject.activeSelf) return; flow.CompleteWave(); } }
        public List<Enemy> Near(Vector2 position, float radius, Enemy exclude = null)
        {
            List<Enemy> result = new List<Enemy>();
            foreach (Enemy actor in actors) if (actor != exclude && actor.Alive && Vector2.SqrMagnitude(actor.Position - position) <= radius * radius) result.Add(actor);
            result.Sort((a, b) => { int compare = Vector2.SqrMagnitude(a.Position - position).CompareTo(Vector2.SqrMagnitude(b.Position - position)); return compare != 0 ? compare : actors.IndexOf(a).CompareTo(actors.IndexOf(b)); });
            return result;
        }
        public Enemy Nearest(Vector2 point, float radius, HashSet<int> exclude)
        { Enemy result = null; float best = radius * radius; foreach (Enemy actor in actors) if (actor.Alive && !exclude.Contains(actor.GetInstanceID())) { float distance = (actor.Position - point).sqrMagnitude; if (distance <= best) { best = distance; result = actor; } } return result; }
        public void LaunchBossProjectile(Enemy boss)
        {
            BossProjectile projectile = null;
            foreach (BossProjectile p in projectiles) if (!p.gameObject.activeSelf) { projectile = p; break; }
            if (!projectile) { projectile = Instantiate(projectilePrefab, enemyRoot); projectiles.Add(projectile); }
            projectile.Launch(flow, boss);
        }
        public void HitProjectiles(Vector2 point, float radius, CastContext context, double raw, bool bypass, HashSet<int> unique = null)
        {
            foreach (BossProjectile p in projectiles)
            {
                if (!p.gameObject.activeSelf || Vector2.Distance(point, p.transform.position) > radius + p.Radius || (unique != null && !unique.Add(p.GetInstanceID()))) continue;
                p.Hit(raw * context.Additive(context.element, DamageSource.Direct) * context.rhythmMultiplier * (bypass ? 1 : flow.combat.Resistance(context.element, p.Affinity, true)));
            }
        }
        public void Clear()
        { foreach (Enemy actor in actors) actor.gameObject.SetActive(false); foreach (BossProjectile projectile in projectiles) projectile.gameObject.SetActive(false); Pending = 0; }
    }
}

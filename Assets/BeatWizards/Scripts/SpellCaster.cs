using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    public sealed class SpellCaster : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [SerializeField] public Transform muzzle;
        [SerializeField] public SpriteRenderer obstacleVisual, aimMarker;
        public int SelectedElement { get; private set; } = -1;
        public int SelectedCategory { get; private set; } = -1;
        public double Charge { get; private set; }
        private readonly double[] cooldownEnds = new double[3];
        private double obstacleEnd;
        public float ObstacleX { get; private set; }
        public float ObstacleWidth { get; private set; }
        public bool ObstacleActive => flow.Playing && flow.clock.Beat < obstacleEnd;
        private sealed class Boulder
        { public SpellData spell; public CastContext context; public double start; public float x; public readonly HashSet<int> hits = new HashSet<int>(); public ReactionChain chain = new ReactionChain(); }
        private readonly List<Boulder> boulders = new List<Boulder>();
        private struct GustPush { public int generation; public double distance; }
        private sealed class Gust
        {
            public CastContext context;
            public double remainingSeconds, nextBeat;
            public float unitsPerSecond, targetY;
            public readonly Dictionary<Enemy, GustPush> pushes = new Dictionary<Enemy, GustPush>();
        }
        private readonly List<Gust> gusts = new List<Gust>();
        public void SelectElement(int index) { if (flow.InputReady) SelectedElement = index; }
        public void SelectCategory(int index) { if (flow.InputReady) SelectedCategory = index; }
        public double Remaining(int category) => Math.Max(0, cooldownEnds[category] - flow.clock.Beat);
        public void AddCharge(double amount) { Charge = Math.Clamp(Charge + amount, 0, flow.config.rhythm.chargeCapacity); }
        public void Restore(RunData run)
        { Charge = run.charge; for (int i = 0; i < 3; i++) cooldownEnds[i] = flow.clock.Beat + run.cooldownRemaining[i]; ClearSelection(); }
        public void Capture(RunData run)
        { run.charge = Charge; for (int i = 0; i < 3; i++) run.cooldownRemaining[i] = Remaining(i); }
        public void ClearSelection() { SelectedElement = SelectedCategory = -1; }
        public bool TryCast(Vector2 position, double inputDsp)
        {
            if (!flow.InputReady || SelectedElement < 0 || SelectedCategory < 0 || !flow.config.field.bounds.Contains(position)) return false;
            Category category = (Category)SelectedCategory;
            if (category == Category.Ultimate ? Charge < flow.config.rhythm.chargeCapacity : Remaining((int)category) > 1e-9) return false;
            SpellData spell = flow.config.Spell((Element)SelectedElement, category);
            CastContext context = flow.rhythm.Accept(spell, inputDsp, flow.profile.settings.latencyMilliseconds);
            if (category == Category.Ultimate) Charge = 0;
            else cooldownEnds[(int)category] = flow.clock.Beat + flow.stats.Cooldown(category, flow.rhythm.Overdrive);
            if (flow.rhythm.LastGrade == Grade.Perfect && spell.element == Element.Wind)
                for (int i = 0; i < 3; i++) if (i != (int)category) cooldownEnds[i] = Math.Max(flow.clock.Beat, cooldownEnds[i] - context.mage.perfectCooldownReductionBeats);
            flow.RecordCast(spell, flow.rhythm.LastGrade);
            ClearSelection(); flow.music.PlayEffect(spell.castSound);
            Cast(spell, context, position, inputDsp);
            return true;
        }
        private float Radius(SpellData spell, CastContext context) => spell.radius * (float)Math.Max(0, 1 + context.Value(Stat.Radius));
        private void Cast(SpellData spell, CastContext context, Vector2 target, double inputDsp)
        {
            double beat = flow.clock.Beat;
            switch (spell.element)
            {
                case Element.Fire:
                    switch (spell.category)
                    {
                        case Category.Single: Delayed(spell, context, target, inputDsp, false); break;
                        case Category.Area: Delayed(spell, context, target, inputDsp, true); break;
                        default: Periodic(spell, context, target, beat, beat, beat + spell.durationSeconds / flow.clock.Period); break;
                    }
                    break;
                case Element.Water:
                    switch (spell.category)
                    {
                        case Category.Single: Delayed(spell, context, target, inputDsp, false); break;
                        case Category.Utility:
                            flow.wall.AddShield(spell.shieldHp * Math.Max(0, 1 + context.Value(Stat.Shield)) * context.mage.shieldMultiplier, spell.durationSeconds); break;
                        default: Periodic(spell, context, target, beat, beat, beat + spell.durationSeconds / flow.clock.Period); break;
                    }
                    break;
                case Element.Wind:
                    switch (spell.category)
                    {
                        case Category.Single: Area(spell, context, target, Radius(spell, context), spell.damage); break;
                        case Category.Area: DelayedChainLightning(spell, context, target, inputDsp); break;
                        case Category.Utility:
                            float duration = Mathf.Max(.1f, spell.durationSeconds);
                            gusts.Add(new Gust { context = context, remainingSeconds = duration, nextBeat = Math.Floor(beat) + 1,
                                unitsPerSecond = spell.knockback * (float)Math.Max(0, 1 + context.Value(Stat.WindKnockback)) / duration, targetY = target.y });
                            flow.effects.Line(muzzle.position, new Vector2(flow.config.field.bounds.xMax, target.y), flow.config.presentation.elementColors[(int)spell.element]);
                            flow.effects.Custom(spell.visualPrefab, muzzle.position, duration);
                            break;
                        default: Periodic(spell, context, target, beat, beat, beat + spell.durationSeconds / flow.clock.Period); break;
                    }
                    break;
                case Element.Earth:
                    switch (spell.category)
                    {
                        case Category.Single: Delayed(spell, context, target, inputDsp, false); break;
                        case Category.Area: boulders.Add(new Boulder { spell = spell, context = context, start = beat, x = flow.config.field.wallX }); break;
                        case Category.Utility:
                            ObstacleX = target.x; ObstacleWidth = spell.width;
                            obstacleEnd = beat + spell.durationSeconds * Math.Max(0, 1 + context.Value(Stat.ObstacleDuration)) / flow.clock.Period;
                            obstacleVisual.transform.position = new Vector3(target.x, flow.config.field.groundY, 0);
                            obstacleVisual.transform.localScale = new Vector3(spell.width, spell.radius, 1); break;
                        default: Periodic(spell, context, target, beat, beat, beat + spell.durationSeconds / flow.clock.Period); break;
                    }
                    break;
            }
        }
        private void Delayed(SpellData spell, CastContext context, Vector2 target, double inputDsp, bool secondary)
        {
            double impact = Math.Max(flow.clock.Beat, BeatClock.Align(flow.clock.DspToBeat(inputDsp), spell.minimumTravelSeconds, flow.clock.Period));
            Vector2 origin = spell.element == Element.Fire ? new Vector2(target.x, flow.config.field.bounds.yMax) : spell.element == Element.Earth ? new Vector2(target.x, flow.config.field.bounds.yMin) : (Vector2)muzzle.position;
            double arrival = spell.stretchTravelToBeat ? impact : Math.Min(impact, flow.clock.Beat + spell.minimumTravelSeconds / flow.clock.Period);
            flow.effects.Travel(origin, target, flow.config.presentation.elementColors[(int)spell.element], flow.clock.Beat, impact, Radius(spell, context), arrival);
            flow.clock.Schedule(impact, () =>
            {
                Area(spell, context, target, Radius(spell, context), spell.damage);
                if (!secondary) return;
                for (int i = 0; i < spell.secondaryCount; i++)
                {
                    double angle = 2 * Math.PI * i / Math.Max(1, spell.secondaryCount);
                    Vector2 point = target + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * spell.secondaryOffset;
                    flow.clock.Schedule(impact + spell.secondaryDelayBeats, () => Area(spell, context, point, spell.secondaryRadius * (float)Math.Max(0, 1 + context.Value(Stat.Radius)), spell.secondaryDamage));
                }
            });
        }
        private void DelayedChainLightning(SpellData spell, CastContext context, Vector2 target, double inputDsp)
        {
            double inputBeat = flow.clock.DspToBeat(inputDsp);
            double delaySeconds = Math.Max(0, spell.chainDelayBeats) * flow.clock.Period;
            // Use the input timestamp, and keep late-processed inputs on a whole future beat.
            double impact = Math.Max(Math.Ceiling(flow.clock.Beat), BeatClock.Align(inputBeat, delaySeconds, flow.clock.Period));
            flow.clock.Schedule(impact, () => ChainLightning(spell, context, target));
        }
        private void ChainLightning(SpellData spell, CastContext context, Vector2 target)
        {
            HashSet<int> hit = new HashSet<int>(); ReactionChain chain = new ReactionChain();
            Vector2 previous = target;
            float radius = spell.chainStartRadius;
            for (int i = 0; i < spell.secondaryCount; i++)
            {
                Enemy nearest = flow.waves.Nearest(previous, radius, hit);
                if (!nearest) break;
                hit.Add(nearest.GetInstanceID());
                flow.effects.Line(previous, nearest.Position, flow.config.presentation.elementColors[(int)spell.element]);
                flow.combat.Submit(flow.combat.MakeHit(nearest, context, spell.damage, spell.status, chain));
                previous = nearest.Position; radius = spell.chainJumpRadius;
            }
            flow.waves.HitProjectiles(target, spell.chainStartRadius, context, spell.damage, false);
            flow.music.PlayEffect(spell.impactSound);
        }
        private void Periodic(SpellData spell, CastContext context, Vector2 target, double start, double previous, double end)
        {
            double next = Math.Min(end, Math.Floor(previous + 1e-9) + 1);
            flow.clock.Schedule(next, () =>
            {
                double seconds = (next - previous) * flow.clock.Period;
                if (spell.element == Element.Wind || spell.element == Element.Earth)
                {
                    int count = Math.Max(1, spell.secondaryCount);
                    for (int i = 0; i < count; i++)
                    { Vector2 position = RandomPosition(spell); Area(spell, context, position, Radius(spell, context), spell.damage); }
                }
                else if (spell.element == Element.Water && spell.category == Category.Ultimate)
                {
                    ReactionChain chain = new ReactionChain();
                    foreach (Enemy enemy in flow.waves.Actors)
                    {
                        if (!enemy.Alive) continue;
                        Hit hit = flow.combat.MakeHit(enemy, context, spell.damage * seconds, spell.status, chain);
                        hit.progressiveFreeze = true;
                        flow.combat.Submit(hit);
                        if (enemy.Alive && enemy.status == Status.Freeze)
                        { enemy.statusStrength = Math.Max(enemy.statusStrength, flow.config.combat.freezeSlow + (1 - flow.config.combat.freezeSlow) * (next - start) / Math.Max(1e-9, end - start)); }
                    }
                    flow.effects.Flash(target, flow.config.field.bounds.width, flow.config.presentation.elementColors[(int)spell.element], flow.config.presentation.effectSeconds);
                }
                else if (spell.element == Element.Fire && (spell.category == Category.Utility || spell.category == Category.Ultimate))
                {
                    ReactionChain chain = new ReactionChain();
                    foreach (Enemy enemy in flow.waves.Actors)
                    {
                        if (!enemy.Alive) continue;
                        bool inside = spell.category == Category.Utility ? Math.Abs(enemy.Position.x - target.x) <= spell.width / 2 : DistanceToSegment(enemy.Position, muzzle.position, target) <= spell.width / 2;
                        if (!inside) continue;
                        Hit hit = flow.combat.MakeHit(enemy, context, spell.damage * seconds, spell.status, chain); hit.ignoreAffinity = spell.ignoreAffinity; hit.statusRawBase = spell.damage;
                        flow.combat.Submit(hit);
                    }
                    Vector2 from = spell.category == Category.Utility ? new Vector2(target.x, flow.config.field.bounds.yMin) : (Vector2)muzzle.position;
                    Vector2 to = spell.category == Category.Utility ? new Vector2(target.x, flow.config.field.bounds.yMax) : target;
                    flow.effects.Line(from, to, flow.config.presentation.elementColors[(int)spell.element], spell.width);
                    flow.waves.HitProjectiles(target, spell.width, context, spell.damage * seconds, spell.ignoreAffinity);
                }
                else Area(spell, context, target, Radius(spell, context), spell.damage * seconds);
                if (next < end - 1e-9 && flow.Playing) Periodic(spell, context, target, start, next, end);
            });
        }
        private Vector2 RandomPosition(SpellData spell)
        {
            List<Enemy> living = flow.waves.Near(new Vector2(flow.config.field.bounds.center.x, flow.config.field.bounds.center.y), float.MaxValue);
            if (living.Count > 0 && flow.random.Value() < spell.occupiedTargetChance) return living[flow.random.Range(living.Count)].Position + Vector2.right * flow.random.Between(-spell.radius, spell.radius);
            return new Vector2(flow.random.Between(flow.config.field.bounds.xMin, flow.config.field.bounds.xMax), flow.random.Between(flow.config.field.bounds.yMin, flow.config.field.bounds.yMax));
        }
        public static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        { Vector2 delta = end - start; float t = Mathf.Clamp01(Vector2.Dot(point - start, delta) / Mathf.Max(1e-9f, delta.sqrMagnitude)); return Vector2.Distance(point, start + t * delta); }
        private void Area(SpellData spell, CastContext context, Vector2 target, float radius, double raw)
        {
            ReactionChain chain = new ReactionChain();
            List<Enemy> targets = flow.waves.Near(target, radius);
            foreach (Enemy enemy in targets)
            {
                Hit hit = flow.combat.MakeHit(enemy, context, raw, spell.status, chain);
                hit.ignoreAffinity = spell.ignoreAffinity; hit.executeOrdinary = spell.executeOrdinary;
                flow.combat.Submit(hit);
                if (enemy.Alive && spell.knockback > 0) flow.combat.Knockback(enemy, spell.knockback, true, context, chain);
            }
            flow.waves.HitProjectiles(target, radius, context, raw, spell.ignoreAffinity);
            flow.effects.Flash(target, radius, flow.config.presentation.elementColors[(int)spell.element], flow.config.presentation.effectSeconds);
            flow.effects.Custom(spell.visualPrefab, target, flow.config.presentation.effectSeconds);
            flow.Shake(flow.config.presentation.effectSeconds);
            flow.music.PlayEffect(spell.impactSound);
        }
        public void Advance(double seconds)
        {
            obstacleVisual.enabled = ObstacleActive;
            AdvanceGusts(seconds);
            for (int i = boulders.Count - 1; i >= 0; i--)
            {
                Boulder b = boulders[i]; float previous = b.x; b.x += b.spell.speed * (float)seconds;
                float radius = Mathf.Lerp(b.spell.radius, b.spell.finalRadius, Mathf.Clamp01(b.x / flow.config.field.bounds.xMax)) * (float)Math.Max(0, 1 + b.context.Value(Stat.Radius));
                Vector2 start = new Vector2(previous, flow.config.field.groundY), end = new Vector2(b.x, flow.config.field.groundY);
                foreach (Enemy enemy in flow.waves.Actors)
                {
                    if (!enemy.Alive || b.hits.Contains(enemy.GetInstanceID()) || DistanceToSegment(enemy.Position, start, end) > radius) continue;
                    b.hits.Add(enemy.GetInstanceID()); Hit hit = flow.combat.MakeHit(enemy, b.context, b.spell.damage, b.spell.status, b.chain);
                    flow.clock.Schedule(Math.Ceiling(flow.clock.Beat), () => flow.combat.Submit(hit));
                }
                flow.waves.HitProjectiles(end, radius, b.context, b.spell.damage, false, b.hits);
                flow.effects.Boulder(end, radius, flow.config.presentation.elementColors[(int)Element.Earth], i);
                if (b.x > flow.config.field.bounds.xMax) { flow.effects.EndBoulder(i); boulders.RemoveAt(i); }
            }
        }
        private void AdvanceGusts(double seconds)
        {
            for (int i = gusts.Count - 1; i >= 0; i--)
            {
                Gust gust = gusts[i];
                double elapsed = Math.Min(seconds, gust.remainingSeconds);
                gust.remainingSeconds = Math.Max(0, gust.remainingSeconds - elapsed);
                float distance = gust.unitsPerSecond * (float)elapsed;
                foreach (Enemy enemy in flow.waves.Actors)
                {
                    if (!enemy.Alive) continue;
                    double actual = enemy.Push(distance, false);
                    if (actual <= 0 || gust.context.mage.knockbackDamagePerUnit <= 0) continue;
                    if (!gust.pushes.TryGetValue(enemy, out GustPush pushed) || pushed.generation != enemy.Generation)
                        pushed = new GustPush { generation = enemy.Generation };
                    pushed.distance += actual; gust.pushes[enemy] = pushed;
                }
                if (flow.clock.Beat >= gust.nextBeat || gust.remainingSeconds <= 1e-9)
                {
                    // Movement is continuous; settle knockback damage on beats, not once per rendered frame.
                    ReactionChain chain = new ReactionChain();
                    foreach (KeyValuePair<Enemy, GustPush> pushed in gust.pushes)
                        if (pushed.Key.Alive && pushed.Key.Generation == pushed.Value.generation)
                            flow.combat.DamageFromKnockback(pushed.Key, pushed.Value.distance, gust.context, chain);
                    gust.pushes.Clear(); gust.nextBeat = Math.Floor(flow.clock.Beat) + 1;
                    if (gust.remainingSeconds > 1e-9)
                        flow.effects.Line(muzzle.position, new Vector2(flow.config.field.bounds.xMax, gust.targetY), flow.config.presentation.elementColors[(int)Element.Wind]);
                }
                if (gust.remainingSeconds <= 1e-9) gusts.RemoveAt(i);
            }
        }
        public void Clear() { boulders.Clear(); gusts.Clear(); obstacleEnd = 0; obstacleVisual.enabled = false; ClearSelection(); }
    }
}

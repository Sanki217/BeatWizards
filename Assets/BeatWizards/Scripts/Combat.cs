using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    public sealed class ReactionChain
    {
        public readonly HashSet<string> visited = new HashSet<string>();
        public int events, reactions;
        public bool warned;
    }
    public struct Hit
    {
        public Enemy target; public int generation;
        public CastContext context; public ReactionChain chain;
        public double raw, statusRawBase; public Element element; public Status status;
        public DamageSource source;
        public int depth;
        public bool ignoreAffinity, executeOrdinary, statusOnly, fullFreeze, progressiveFreeze, burnReaction;
        public double durationMultiplier, strengthMultiplier, tickMultiplier;
    }
    public sealed class Combat : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [SerializeField] public GameConfig config;
        private readonly Queue<Hit> pending = new Queue<Hit>();
        private bool resolving;
        public static Element StatusElement(Status status) => status == Status.Burn ? Element.Fire : status == Status.Freeze ? Element.Water : status == Status.Shock ? Element.Wind : Element.Earth;
        public static bool Opposite(Element a, Element b) => a != Element.Neutral && b != Element.Neutral && ((int)a ^ 1) == (int)b;
        public double Resistance(Element attack, Element affinity, bool greater)
        {
            if (affinity == Element.Neutral) return config.combat.neutral;
            if (attack == affinity) return greater ? config.combat.greaterSame : config.combat.lesserSame;
            if (Opposite(attack, affinity)) return greater ? config.combat.greaterOpposite : config.combat.lesserOpposite;
            return config.combat.neutral;
        }
        public Hit MakeHit(Enemy target, CastContext context, double raw, Status status, ReactionChain chain = null)
        {
            return new Hit { target = target, generation = target.Generation, context = context, raw = raw, element = context.element, status = status,
                chain = chain ?? new ReactionChain(), durationMultiplier = 1, strengthMultiplier = 1, tickMultiplier = 1 };
        }
        public void Submit(Hit hit)
        {
            if (hit.depth > config.combat.maximumChainDepth || hit.chain.events >= config.combat.maximumChainEvents)
            { if (!hit.chain.warned) { Debug.LogWarning("Reaction chain reached the configured safety limit."); hit.chain.warned = true; } return; }
            hit.chain.events++; pending.Enqueue(hit);
            if (resolving) return;
            resolving = true;
            try { while (pending.Count > 0 && flow.Playing) Resolve(pending.Dequeue()); }
            finally { pending.Clear(); resolving = false; }
        }
        public void Clear() { pending.Clear(); }
        private bool Visit(Hit hit, string kind)
            => hit.chain.visited.Add(hit.target.GetInstanceID() + ":" + hit.generation + ":" + kind);
        private void Resolve(Hit hit)
        {
            Enemy target = hit.target;
            if (!target || !target.Alive || target.Generation != hit.generation) return;
            Status existing = target.status;
            ReactionRule reaction = hit.status != Status.None ? config.reactions.Find(existing, hit.element) : null;
            bool reacts = reaction != null && Visit(hit, "reaction" + existing + hit.element);
            if (!hit.statusOnly)
            {
                double amount = hit.raw * hit.context.Additive(hit.element, hit.source) * hit.context.rhythmMultiplier;
                if (!hit.ignoreAffinity) amount *= Resistance(hit.element, target.Data.element, target.Data.greaterAffinity);
                if (existing == Status.Shock) amount *= 1 + target.statusStrength;
                if (existing == Status.Burn && hit.element == Element.Fire) amount *= 1 + hit.context.mage.burningTargetBonus;
                if (hit.source == DamageSource.Reaction && existing == Status.Freeze) amount *= 1 + hit.context.mage.freezeReactionBonus;
                if (hit.executeOrdinary && target.Data.boss == BossKind.None) amount = target.Health;
                if (double.IsNaN(amount) || double.IsInfinity(amount)) { Debug.LogError("Non-finite damage rejected. Inspect extreme balance values."); return; }
                double removed = target.RemoveHealth(amount);
                flow.RecordDamage(removed, hit.element, hit.source);
                if (!hit.context.ultimate || config.rhythm.ultimateDamageCharges)
                    flow.caster.AddCharge(removed * config.rhythm.chargePerHp * hit.context.chargeMultiplier * (hit.burnReaction ? 1 + hit.context.mage.burnReactionChargeBonus : 1));
                flow.effects.DamageText(target.Position, removed, config.presentation.elementColors[(int)hit.element]);
                if (target.Health <= 0)
                {
                    Vector2 position = target.Position; double hp = target.MaximumHealth;
                    target.Die(); flow.RecordKill();
                    if (existing == Status.Burn && hit.context.mage.deathExplosionHpFraction > 0 && Visit(hit, "death"))
                        Spread(hit, position, hit.context.mage.deathExplosionRadius, int.MaxValue, hp * hit.context.mage.deathExplosionHpFraction, Element.Fire, Status.Burn, false, 1, 1, 1, 0);
                    return;
                }
            }
            if (reacts) React(hit, reaction, existing);
            else if (hit.status != Status.None) ApplyStatus(target, hit);
            if (hit.source == DamageSource.Status) return;
            if (existing == Status.Shock && hit.context.mage.conductivityRawFraction > 0 && Visit(hit, "conductivity"))
                Spread(hit, target.Position, hit.context.mage.conductivityRadius, hit.context.mage.conductivityTargets, hit.raw * hit.context.mage.conductivityRawFraction, Element.Wind, Status.Shock, false, 1, 1, 1, 0, DamageSource.Proc, "conductivity");
            if (existing == Status.Stun && hit.element == Element.Earth && hit.context.mage.aftershockRawFraction > 0 && Visit(hit, "aftershock"))
                Spread(hit, target.Position, hit.context.mage.aftershockRadius, int.MaxValue, hit.raw * hit.context.mage.aftershockRawFraction, Element.Earth, Status.None, false, 1, 1, 1, 0, DamageSource.Proc, "aftershock");
        }
        private void React(Hit hit, ReactionRule rule, Status old)
        {
            hit.chain.reactions++; flow.RecordReaction(hit.chain.reactions);
            Enemy target = hit.target;
            target.status = Status.None;
            flow.effects.Flash(target.Position, rule.radius, config.presentation.elementColors[(int)hit.element], config.presentation.effectSeconds);
            flow.effects.Custom(rule.visualPrefab, target.Position, config.presentation.effectSeconds); flow.music.PlayEffect(rule.sound);
            Hit result = hit; result.source = DamageSource.Reaction; result.depth++; result.status = rule.resultStatus;
            result.durationMultiplier = rule.durationMultiplier; result.strengthMultiplier = rule.strengthMultiplier; result.tickMultiplier = rule.tickMultiplier;
            result.fullFreeze = rule.fullFreeze; result.burnReaction = old == Status.Burn || rule.resultStatus == Status.Burn;
            // These twelve directional cases deliberately follow the sketch, not a generic ability graph.
            switch (old)
            {
                case Status.Freeze when hit.element == Element.Fire:
                case Status.Freeze when hit.element == Element.Earth:
                    result.raw = hit.raw * rule.damageMultiplier * (1 + hit.context.mage.freezeReactionBonus);
                    result.status = Status.None; Submit(result); break;
                case Status.Shock when hit.element == Element.Fire:
                case Status.Shock when hit.element == Element.Water:
                case Status.Burn when hit.element == Element.Earth:
                    result.element = StatusElement(rule.resultStatus); ApplyStatus(target, result);
                    Spread(result, target.Position, rule.radius * (rule.resultStatus == Status.Burn ? (float)Math.Max(0, 1 + hit.context.Value(Stat.BurnRadius)) : 1), int.MaxValue, hit.raw, result.element, result.status, true, rule.durationMultiplier, rule.strengthMultiplier, rule.tickMultiplier, 0);
                    break;
                case Status.Burn when hit.element == Element.Wind:
                case Status.Freeze when hit.element == Element.Wind:
                case Status.Stun when hit.element == Element.Wind:
                    Spread(result, target.Position, rule.radius, rule.impactCount, hit.raw * rule.damageMultiplier, StatusElement(rule.resultStatus), rule.resultStatus, false, rule.durationMultiplier, rule.strengthMultiplier, rule.tickMultiplier, rule.delayBeats);
                    break;
                default:
                    result.element = StatusElement(rule.resultStatus); ApplyStatus(target, result); break;
            }
        }
        public void ApplyStatus(Enemy target, Hit hit)
        {
            if (!target.Alive || hit.status == Status.None) return;
            if (hit.status == Status.Stun && target.Data.majorBoss && target.status == Status.Stun) return;
            if (hit.status == Status.Stun && target.Data.majorBoss && flow.clock.Beat < target.stunRecoveryEnd) return;
            double seconds = 0, strength = 0;
            switch (hit.status)
            {
                case Status.Burn: seconds = config.combat.burnSeconds * Math.Max(0, 1 + hit.context.Value(Stat.BurnDuration)); break;
                case Status.Freeze: seconds = config.combat.freezeSeconds * Math.Max(0, 1 + hit.context.Value(Stat.FreezeDuration)); strength = Math.Min(config.combat.maximumFreezeSlow, config.combat.freezeSlow * Math.Max(0, 1 + hit.context.Value(Stat.FreezeStrength))) * hit.strengthMultiplier; break;
                case Status.Shock: seconds = config.combat.shockSeconds * Math.Max(0, 1 + hit.context.Value(Stat.ShockDuration)); strength = config.combat.shockAmplification * Math.Max(0, 1 + hit.context.Value(Stat.ShockStrength)) * hit.strengthMultiplier; break;
                case Status.Stun: seconds = config.combat.stunSeconds * Math.Max(0, 1 + hit.context.Value(Stat.StunDuration)) * target.ControlStun(); break;
            }
            // Settle the old burn before replacing its snapshot so rapid refreshes cannot erase its DPS.
            TickStatus(target, Math.Min(flow.clock.Beat, target.statusEnd));
            if (!target.Alive) return;
            bool same = target.status == hit.status;
            if (!same) target.statusStart = flow.clock.Beat;
            target.status = hit.status; target.statusEnd = flow.clock.Beat + Math.Max(0, seconds * hit.durationMultiplier) / flow.clock.Period;
            target.statusLastTick = flow.clock.Beat;
            target.statusRawDps = (hit.statusRawBase > 0 ? hit.statusRawBase : hit.raw) * config.combat.burnRawDpsFraction * hit.strengthMultiplier * hit.tickMultiplier;
            target.statusStrength = strength; target.statusContext = hit.context;
            target.statusBurnReaction = hit.burnReaction;
            target.fullFreeze = hit.fullFreeze; target.progressiveFreeze = hit.progressiveFreeze || hit.context.mage.progressiveFreeze;
        }
        public void TickStatus(Enemy target, double untilBeat)
        {
            if (!target.Alive || target.status != Status.Burn || untilBeat <= target.statusLastTick) return;
            double seconds = (untilBeat - target.statusLastTick) * flow.clock.Period;
            target.statusLastTick = untilBeat;
            Hit tick = MakeHit(target, target.statusContext, target.statusRawDps * seconds, Status.None);
            tick.element = Element.Fire; tick.source = DamageSource.Status; tick.burnReaction = target.statusBurnReaction; Submit(tick);
        }
        private void Spread(Hit parent, Vector2 position, float radius, int count, double raw, Element element, Status status, bool statusOnly,
            double duration, double strength, double ticks, double delay, DamageSource source = DamageSource.Reaction, string blockedProc = null)
        {
            List<Enemy> targets = flow.waves.Near(position, radius, parent.target);
            for (int i = 0; i < Math.Min(count, targets.Count); i++)
            {
                Hit child = MakeHit(targets[i], parent.context, raw, status, parent.chain);
                child.element = element; child.source = source; child.depth = parent.depth + 1; child.statusOnly = statusOnly;
                child.durationMultiplier = duration; child.strengthMultiplier = strength; child.tickMultiplier = ticks; child.burnReaction = parent.burnReaction;
                if (blockedProc != null) Visit(child, blockedProc);
                if (delay > 0) flow.clock.Schedule(Math.Ceiling(flow.clock.Beat) + delay, () => Submit(child)); else Submit(child);
            }
        }
        public void Knockback(Enemy target, float distance, bool lift, CastContext context, ReactionChain chain)
            => DamageFromKnockback(target, target.Push(distance, lift), context, chain);
        public void DamageFromKnockback(Enemy target, double actual, CastContext context, ReactionChain chain)
        {
            if (target.Alive && actual > 0 && context.mage.knockbackDamagePerUnit > 0)
            { Hit hit = MakeHit(target, context, actual * context.mage.knockbackDamagePerUnit, Status.None, chain); hit.source = DamageSource.Proc; Submit(hit); }
        }
    }
}

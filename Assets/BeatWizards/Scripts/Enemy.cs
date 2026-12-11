using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Enemy : MonoBehaviour
    {
        [SerializeField] public SpriteRenderer body, healthBack, healthFill;
        [HideInInspector] public SpriteRenderer statusMarker; // Retained for existing prefab references; never displayed.
        [SerializeField] public Transform visual;
        [SerializeField] public CircleCollider2D hitbox;
        [SerializeField] public Animator animator;
        public EnemyData Data { get; private set; }
        public double Health { get; private set; }
        public double MaximumHealth { get; private set; }
        public int Generation { get; private set; }
        public bool Alive => gameObject.activeSelf && Health > 0;
        public Status status;
        public double statusStart, statusEnd, statusLastTick, statusRawDps, statusStrength, stunRecoveryEnd;
        public CastContext statusContext;
        public bool fullFreeze, progressiveFreeze, statusBurnReaction;
        private double nextAttack, nextProjectile, nextReinforcement, liftEnd;
        private bool telegraph;
        private GameFlow flow;
        private Status shownStatus;
        private readonly GameObject[] statusVisuals = new GameObject[4];
        public Vector2 Position => transform.position;
        public void Spawn(GameFlow owner, EnemyData data, Vector2 position, double hpScale)
        {
            flow = owner; Data = data; Generation++; MaximumHealth = Health = data.health * hpScale;
            transform.position = position; gameObject.SetActive(true);
            status = Status.None; statusContext = null; statusEnd = stunRecoveryEnd = liftEnd = 0;
            nextAttack = Math.Ceiling(flow.clock.Beat) + data.telegraphBeats;
            nextProjectile = flow.clock.Beat + data.projectileIntervalBeats;
            nextReinforcement = flow.clock.Beat + data.reinforcementIntervalBeats;
            telegraph = false; body.sprite = data.sprite ? data.sprite : body.sprite;
            body.color = data.tint; visual.localScale = new Vector3(data.visualSize.x, data.visualSize.y, 1);
            body.sortingOrder = -(int)(data.visualSize.y * 100);
            hitbox.radius = data.hitboxRadius;
            healthBack.enabled = healthFill.enabled = false;
            if (statusMarker) statusMarker.enabled = false;
            ResetStatusVisuals();
            if (animator) { animator.runtimeAnimatorController = data.animation; animator.enabled = data.animation != null; }
        }
        public void Advance(double seconds)
        {
            if (!Alive) return;
            double beat = flow.clock.Beat;
            if (status != Status.None && beat >= statusEnd)
            {
                flow.combat.TickStatus(this, Math.Min(beat, statusEnd));
                if (!Alive) return;
                if (status == Status.Stun && Data.majorBoss) stunRecoveryEnd = statusEnd + flow.config.combat.majorStunRecoveryBeats;
                status = Status.None;
            }
            double speed = Data.speed;
            if (status == Status.Stun) speed = 0;
            if (status == Status.Freeze)
            {
                double slow = statusStrength;
                if (progressiveFreeze) slow += (1 - slow) * Math.Clamp((beat - statusStart) / Math.Max(1e-9, statusEnd - statusStart), 0, 1);
                if (fullFreeze) slow = 1;
                speed *= 1 - Math.Clamp(slow * ControlSlow(), 0, 1);
            }
            if (status == Status.Shock && !statusContext.mage.removeShockSpeed) speed *= 1 + flow.config.combat.shockMoveBonus;
            float stop = flow.config.field.wallX + Data.attackRange;
            if (!Data.flying && flow.caster.ObstacleActive && Position.x >= flow.caster.ObstacleX)
                stop = Mathf.Max(stop, flow.caster.ObstacleX + flow.caster.ObstacleWidth / 2 + Data.hitboxRadius);
            Vector3 position = transform.position;
            position.x = Mathf.Max(stop, position.x - (float)(speed * seconds)); transform.position = position;
        }
        public void OnBeat()
        {
            if (!Alive) return;
            flow.combat.TickStatus(this, Math.Min(flow.clock.Beat, statusEnd));
            if (!Alive) return;
            double beat = flow.clock.Beat;
            if (status == Status.Stun) { nextAttack = Math.Max(nextAttack, Math.Floor(beat) + 1); return; }
            bool inRange = Position.x <= flow.config.field.wallX + Data.attackRange + 1e-5;
            if (inRange && Data.telegraphBeats > 0 && !telegraph && beat >= nextAttack - Data.telegraphBeats)
            {
                telegraph = true; nextAttack = Math.Max(nextAttack, beat + Data.telegraphBeats);
                flow.effects.Flash(Position, Data.hitboxRadius * 2, Color.red, (float)(Data.telegraphBeats * flow.clock.Period));
            }
            if (inRange && beat >= nextAttack)
            {
                flow.wall.Damage(Data.attackDamage); flow.music.PlayEffect(Data.attackSound);
                flow.effects.Line(Position, new Vector2(flow.config.field.wallX, Position.y), Data.tint);
                nextAttack = beat + Data.attackIntervalBeats; telegraph = false;
            }
            if (!inRange) telegraph = false;
            if (Data.projectileIntervalBeats > 0 && beat >= nextProjectile)
            { flow.waves.LaunchBossProjectile(this); nextProjectile = beat + Data.projectileIntervalBeats; }
            if (Data.reinforcement && Data.reinforcementIntervalBeats > 0 && beat >= nextReinforcement)
            {
                for (int i = 0; i < Data.reinforcementCount; i++) flow.waves.SpawnReinforcement(Data.reinforcement);
                nextReinforcement = beat + Data.reinforcementIntervalBeats;
            }
        }
        public double RemoveHealth(double amount)
        {
            double removed = Math.Min(Health, Math.Max(0, amount)); Health -= removed;
            healthBack.enabled = healthFill.enabled = true;
            return removed;
        }
        public void Die()
        {
            Health = 0; status = Status.None;
            flow.music.PlayEffect(Data.deathSound);
            flow.effects.Flash(Position, Data.hitboxRadius * 2, Data.tint, flow.config.presentation.effectSeconds);
            gameObject.SetActive(false);
        }
        public double Push(float distance, bool lift)
        {
            double factor = Data.majorBoss ? flow.config.combat.majorKnockback : Data.boss != BossKind.None ? flow.config.combat.miniKnockback : 1;
            float applied = Mathf.Min((float)(distance * factor), flow.config.field.bounds.xMax - Position.x);
            transform.position += Vector3.right * applied;
            if (lift) liftEnd = flow.clock.Beat + flow.config.presentation.liftSeconds / flow.clock.Period;
            return Math.Max(0, applied);
        }
        public double ControlSlow() => Data.majorBoss ? flow.config.combat.majorSlow : Data.boss != BossKind.None ? flow.config.combat.miniSlow : 1;
        public double ControlStun() => Data.majorBoss ? flow.config.combat.majorStun : Data.boss != BossKind.None ? flow.config.combat.miniStun : 1;
        private void RefreshStatusVisual()
        {
            if (shownStatus == status) return;
            ResetStatusVisuals();
            shownStatus = status;
            if (status == Status.None) return;
            int index = (int)Combat.StatusElement(status);
            GameObject[] prefabs = flow.config.presentation.statusVisualPrefabs;
            if (!statusVisuals[index] && prefabs != null && index < prefabs.Length && prefabs[index])
                statusVisuals[index] = Instantiate(prefabs[index], visual, false);
            if (statusVisuals[index]) statusVisuals[index].SetActive(true);
        }
        private void ResetStatusVisuals()
        {
            foreach (GameObject effect in statusVisuals) if (effect) effect.SetActive(false);
            shownStatus = Status.None;
        }
        private void OnDisable() => ResetStatusVisuals();
        private void LateUpdate()
        {
            if (!Alive || flow == null) return;
            double beat = flow.clock.Beat;
            visual.localPosition = Vector3.up * (float)(Math.Sin(beat * Math.PI * 2) * flow.config.presentation.bobHeight + (beat < liftEnd ? flow.config.presentation.liftHeight : 0));
            healthFill.transform.localScale = new Vector3((float)(Health / MaximumHealth), 1, 1);
            if (statusMarker) statusMarker.enabled = false;
            RefreshStatusVisual();
            Color tint = status == Status.None ? Data.tint : flow.config.presentation.elementColors[(int)Combat.StatusElement(status)];
            body.color = telegraph && flow.profile.settings.flashes ? Color.Lerp(tint, Color.white, (float)(flow.config.presentation.telegraphFlashMinimum + flow.config.presentation.telegraphFlashAmplitude * Math.Sin(beat * Math.PI * 2))) : tint;
        }
    }
}

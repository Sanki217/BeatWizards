using UnityEngine;
namespace BeatWizards
{
    public sealed class BossProjectile : MonoBehaviour
    {
        [SerializeField] public SpriteRenderer body;
        public Element Affinity { get; private set; }
        public float Radius { get; private set; }
        private GameFlow flow;
        private double startBeat, endBeat, health, damage;
        private Vector2 start, end;
        public void Launch(GameFlow owner, Enemy boss)
        {
            flow = owner; Affinity = boss.Data.element; Radius = boss.Data.projectileRadius;
            health = boss.Data.projectileHp; damage = boss.Data.projectileDamage;
            startBeat = flow.clock.Beat; endBeat = startBeat + boss.Data.projectileTravelBeats;
            start = boss.Position; end = new Vector2(flow.config.field.wallX, start.y);
            body.color = flow.config.presentation.elementColors[(int)Affinity]; transform.localScale = Vector3.one * Radius * 2;
            transform.position = start; gameObject.SetActive(true);
        }
        public void Advance()
        {
            if (!gameObject.activeSelf) return;
            transform.position = Vector2.Lerp(start, end, (float)((flow.clock.Beat - startBeat) / (endBeat - startBeat)));
            if (flow.clock.Beat >= endBeat) { gameObject.SetActive(false); flow.wall.Damage(damage); }
        }
        public void Hit(double damage) { health -= damage; if (health <= 0) gameObject.SetActive(false); }
    }
}

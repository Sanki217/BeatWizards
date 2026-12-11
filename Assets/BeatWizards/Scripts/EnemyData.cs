using UnityEngine;
namespace BeatWizards
{
    [CreateAssetMenu(menuName = "Beat Wizards/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public string id, displayName;
        public double health, attackDamage;
        public float speed, attackRange;
        public double attackIntervalBeats;
        public bool flying, ranged, greaterAffinity;
        public Element element = Element.Neutral;
        public BossKind boss;
        public bool majorBoss;
        public Enemy prefab;
        [Header("Visuals and independent hitbox")]
        public Sprite sprite; public Vector2 visualSize = Vector2.one;
        public float hitboxRadius = .35f;
        public Color tint = Color.white;
        public AnimatorOverrideController animation;
        public AudioClip attackSound, deathSound;
        [Header("Boss mechanics — beats unless specified")]
        public double telegraphBeats, projectileIntervalBeats, projectileTravelBeats, projectileHp, projectileDamage;
        public float projectileRadius = .65f;
        public EnemyData reinforcement;
        public int reinforcementCount;
        public double reinforcementIntervalBeats;
    }
}

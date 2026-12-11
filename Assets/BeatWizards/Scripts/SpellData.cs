using UnityEngine;
namespace BeatWizards
{
    [CreateAssetMenu(menuName = "Beat Wizards/Spell")]
    public sealed class SpellData : ScriptableObject
    {
        public string id, displayName;
        public Element element; public Category category;
        [Header("Damage: raw HP, or raw HP/sec for periodic spells")]
        public double damage;
        public float radius, width, range, minimumTravelSeconds, speed, durationSeconds;
        [Tooltip("Stretch projectile motion until its beat-aligned hit. If disabled, travel takes Minimum Travel Seconds and the projectile holds at its target until impact.")]
        public bool stretchTravelToBeat = true;
        public Status status;
        public bool ignoreAffinity, executeOrdinary;
        public float knockback;
        [Header("Secondary explosions / chain jumps / ultimate strikes per beat")]
        public int secondaryCount;
        public double secondaryDamage;
        public float secondaryRadius, secondaryOffset, secondaryDelayBeats = 1;
        public float chainStartRadius, chainJumpRadius, finalRadius;
        [Tooltip("Chain Lightning waits at least this many beats, then resolves the entire chain on a whole beat.")]
        [Min(0)] public float chainDelayBeats = 1;
        public double shieldHp;
        [Range(0, 1)] public float occupiedTargetChance = .8f;
        [Header("Replaceable presentation (optional)")]
        public Sprite icon; public GameObject visualPrefab; public AudioClip castSound, impactSound;
        [TextArea] public string tuningNotes;
    }
}

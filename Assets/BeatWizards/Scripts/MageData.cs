using UnityEngine;
namespace BeatWizards
{
    [CreateAssetMenu(menuName = "Beat Wizards/Mage")]
    public sealed class MageData : ScriptableObject
    {
        public string id, displayName, unlockAchievement;
        public MageKind kind;
        [TextArea(3, 8)] public string description;
        public Element weakElement;
        public double weakness, baseDamageMultiplier = 1;
        [Header("Pyromancer")]
        public double deathExplosionHpFraction, burningTargetBonus, burnReactionChargeBonus;
        public float deathExplosionRadius;
        [Header("Cryomancer")]
        public bool progressiveFreeze;
        public double freezeReactionBonus, shieldMultiplier = 1;
        [Header("Stormcaller")]
        public double conductivityRawFraction, perfectCooldownReductionBeats;
        public float conductivityRadius;
        public int conductivityTargets;
        public bool removeShockSpeed;
        [Header("Geomancer")]
        public double knockbackDamagePerUnit, aftershockRawFraction, wallHealthBonus;
        public float aftershockRadius;
        [Header("Chronomancer — zero uses shared config")]
        public int alternatePerfectPoints, overdriveThreshold;
        public double overdriveDurationBeats;
        [Header("Replaceable presentation")]
        public Sprite sprite, icon; public AnimatorOverrideController animation; public AudioClip theme;
    }
}

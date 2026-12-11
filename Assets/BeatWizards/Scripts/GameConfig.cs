using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeatWizards
{
    [CreateAssetMenu(menuName = "Beat Wizards/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Content — definitions are never changed during a run")]
        public SpellData[] spells;
        public ReactionData reactions;
        public EnemyData[] enemies;
        public EnemyData[] bosses;
        public WaveData[] waves;
        public MageData[] mages;
        public UpgradeData[] upgrades;
        public DifficultyData difficulties;
        public AchievementData achievements;
        public RhythmSettings rhythm = new RhythmSettings();
        public CombatSettings combat = new CombatSettings();
        public EconomySettings economy = new EconomySettings();
        public ScoreSettings scoring = new ScoreSettings();
        public EndlessSettings endless = new EndlessSettings();
        public FieldSettings field = new FieldSettings();
        public PresentationSettings presentation = new PresentationSettings();
        public UpgradeData Upgrade(string id) { foreach (UpgradeData x in upgrades) if (x.id == id) return x; return null; }
        public MageData Mage(string id) { foreach (MageData x in mages) if (x.id == id) return x; return null; }
        public SpellData Spell(Element element, Category category) { foreach (SpellData x in spells) if (x.element == element && x.category == category) return x; return null; }
        private void OnValidate()
        {
            if (rhythm.perfectSeconds >= rhythm.goodSeconds || rhythm.minimumWindowGapSeconds <= 0)
                Debug.LogWarning("Beat Wizards: Perfect must precede Good; timing gap must be positive.", this);
            if (combat.maximumChainEvents <= 0 || combat.maximumChainDepth <= 0) Debug.LogWarning("Chain safety limits must be positive.", this);
        }
    }
    [Serializable] public class RhythmSettings
    {
        [Min(0)] public double perfectSeconds = .060, goodSeconds = .150;
        [Min(0)] public double minimumWindowGapSeconds = .010;
        public double perfectDamage = 1.25, goodDamage = 1.10, offbeatDamage = 1;
        public double streakCoefficient = .025;
        [Min(1)] public int overdriveThreshold = 30;
        public double overdriveDurationBeats = 16, overdriveDamage = 1.25, overdriveCharge = 1.5, overdriveCooldown = .5;
        public double singleCooldownBeats = 1, areaCooldownBeats = 4, utilityCooldownBeats = 12;
        public double minimumCooldownBeats = .25;
        [Range(0, 1)] public float maximumCooldownReduction = .75f;
        public double chargeCapacity = 100, chargePerHp = .005, initialCharge;
        public bool ultimateDamageCharges;
        public float audioStartLeadSeconds = .15f;
        [Min(1)] public int calibrationTaps = 12;
    }
    [Serializable] public class CombatSettings
    {
        [Header("Affinity — multipliers")]
        public double greaterSame = .10, lesserSame = .55, neutral = 1, lesserOpposite = 1.45, greaterOpposite = 2;
        [Header("Status — seconds and fractions")]
        public double burnSeconds = 4, burnRawDpsFraction = .20, freezeSeconds = 4, freezeSlow = .40;
        public double shockSeconds = 4, shockAmplification = .30, shockMoveBonus = .20, stunSeconds = 1;
        public double maximumFreezeSlow = .90;
        public double miniSlow = .75, miniStun = .50, miniKnockback = .30;
        public double majorSlow = .40, majorStun = .20, majorKnockback, majorStunRecoveryBeats = 1;
        [Header("Reaction/proc emergency bounds")]
        [Min(1)] public int maximumChainDepth = 12, maximumChainEvents = 4096;
        [Header("Wall")]
        public double wallMaxHp = 1000, wallStartingFraction = 1, minimumWallHp = 1, maximumWallReduction = .80;
    }
    [Serializable] public class RaritySettings
    {
        public string name; public double multiplier; public float initialWeight, finalWeight; public int price;
    }
    [Serializable] public class EconomySettings
    {
        public long startingGold = 100;
        public bool preWaveShop;
        [Min(1)] public int offerCount = 4, bossChoiceCount = 3;
        public List<RaritySettings> rarities = new List<RaritySettings>();
        public float rarityFinalWave = 20;
        public double baseBudget = 200, budgetPerWave = 30, completionShare = .30, killShare = .20, wallShare = .50, rhythmShare = .05;
        public float goodAccuracyWeight = .5f;
        public double inflationPerWave = .035, maximumDiscount = .60;
        public int minimumPrice = 1, rerollBase = 20, rerollIncrement = 10;
        [Tooltip("Gold floor after scaling reroll price by the fraction of shop slots still containing items.")]
        [Min(0)] public int minimumRerollPrice = 5;
        public bool discountRerolls;
        public double repairGoldPerPercent = 1, repairButtonFraction = .10;
        public bool interestEnabled;
        public double interestFraction;
        public int[] bossRewardRarities = { 2, 3, 3, 4 };
    }
    [Serializable] public class ScoreSettings
    {
        public double killWeight = 30, accuracyWeight = 25, wallWeight = 20, reactionWeight = 15, streakWeight = 10;
        public double reactionTarget = 100, streakTarget = 100, maximumNormalized = 100, numericScale = 1000, difficultyIncrement = .15;
        public double[] rankThresholds = { 98, 90, 80, 65, 50, 0 };
        public string[] rankLabels = { "S+", "S", "A", "B", "C", "D" };
    }
    [Serializable] public class EndlessSettings
    {
        public double bpmPerWave = 2, maximumBpm = 240, hpPerWave = 1.12, countPerWave = 1.04;
        public int bossEveryWaves = 5, startingCount = 150, maximumSpawnCount = 1200;
        public int burstMinimum = 3, burstMaximum = 6;
        public float burstEverySeconds = 6, bossTimeFraction = .2f;
        public Vector2 durationSeconds = new Vector2(75, 90);
        public EnemyData[] pool;
        public EnemyData[] bossRotation;
    }
    [Serializable] public class FieldSettings
    {
        public Rect bounds = new Rect(0, 0, 18, 5);
        public float groundY = .5f;
        public Vector2 flyingHeights = new Vector2(2, 4);
        public float spawnX = 18, wallX;
        public int initialEnemyPool = 80;
    }
    [Serializable] public class PresentationSettings
    {
        public Color[] elementColors = { new Color(1,.32f,.15f), new Color(.3f,.75f,1), new Color(1,.9f,.3f), new Color(.65f,.43f,.25f), new Color(.5f,.7f,.5f) };
        [Tooltip("Optional looping status effects attached to the enemy visual: Burn, Freeze, Shock, Stun. Disabled on status removal and pooled reuse.")]
        public GameObject[] statusVisualPrefabs = new GameObject[4];
        public float cameraSpeed = 18, beatPulse = .04f, bobHeight = .07f, hitFlashSeconds = .12f;
        public float effectSeconds = .30f, damageTextSeconds = .8f, damageTextRise = 1, liftSeconds = .35f, liftHeight = .8f;
        public float damageTextBaseHeight = .6f;
        [Min(.1f)] public float damageTextHeightStep = .45f, damageTextHorizontalSpacing = 1.1f;
        [Min(1)] public int damageTextHeightSlots = 6;
        public float hudRefreshSeconds = .10f, effectOpacity = .45f, beamVisualWidth = .12f;
        public float cameraShake = .06f, overdriveFlashOpacity = .06f;
        public int effectPool = 80, textPool = 40;
        public Vector3 combatCamera = new Vector3(8, 2, -10), cityCamera = new Vector3(-8, 2, -10);
        public float cameraSize = 6.4f;
        public float telegraphFlashMinimum = .5f, telegraphFlashAmplitude = .5f;
    }
}

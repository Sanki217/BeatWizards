using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeatWizards
{
    public enum Element { Fire, Water, Wind, Earth, Neutral }
    public enum Category { Single, Area, Utility, Ultimate }
    public enum Status { None, Burn, Freeze, Shock, Stun }
    public enum MageKind { Pyromancer, Cryomancer, Stormcaller, Geomancer, Chronomancer }
    public enum Grade { Perfect, Good, Offbeat }
    public enum BossKind { None, GiantGoblin, Colossus, Dragon, GreaterElemental }
    public enum FlowState { MainMenu, Selection, City, Wave, VictoryChoice, Results }
    public enum DamageSource { Direct, Status, Reaction, Proc }
    public enum Stat
    {
        Damage, SingleDamage, AreaDamage, UltimateDamage, Radius,
        SingleCooldown, AreaCooldown, UtilityCooldown, FireDamage, BurnRadius,
        WaterDamage, Shield, WindDamage, WindKnockback, EarthDamage, ObstacleDuration,
        BurnDamage, BurnDuration, FreezeStrength, FreezeDuration, ShockStrength, ShockDuration,
        StunDuration, ReactionDamage, PerfectDamage, GoodDamage, TimingWindow, Streak,
        OverdriveDuration, Charge, WallHealth, WallReduction, Regeneration, Gold, Discount,
        OtherElementDamage, OffbeatDamage, AllCooldown, DirectDamage
    }
    public enum AchievementTrigger { Waves, Victory, Streak, Reactions, Chain, HealthyVictory, DifficultyVictory, Rank, FireDamage }
    [Serializable] public class Modifier { public Stat stat; public double amount; }
    [Serializable] public class Purchase { public string upgradeId; public int rarity; public Element element; }
    [Serializable] public class Offer { public string upgradeId; public int rarity; public Element element; public bool locked; }
    [Serializable] public class Metrics
    {
        public int kills, scheduled, completedWaves, reactions, longestChain, highestStreak;
        public int[] grades = new int[3];
        public int[] spellCasts = new int[16];
        public double[] damage = new double[4];
        public double[] sourceDamage = new double[4];
        public double wallFractionSum, minWallFraction = 1, duration, maxHit;
        public long goldEarned, goldSpent;
        public int purchases;
        public double Accuracy(float goodWeight) => (grades[0] + grades[1] * goodWeight) / Math.Max(1, grades[0] + grades[1] + grades[2]);
    }
    [Serializable] public class RunData
    {
        public int version = 1;
        public string id;
        public string mageId;
        public int difficulty, wave = 1;
        public bool endless, standardRecorded, ended, debug;
        public FlowState state;
        public int checkpoint;
        public uint randomState;
        public long gold;
        public double wallHealth, charge, overdriveRemaining;
        public int streak, previousElement = -1;
        public double[] cooldownRemaining = new double[3];
        public List<Purchase> purchases = new List<Purchase>();
        public List<Offer> offers = new List<Offer>();
        public List<Offer> bossOffers = new List<Offer>();
        public int rerolls, visitPurchases;
        public Metrics metrics = new Metrics();
        public Metrics endlessMetrics = new Metrics();
        public double committedFire;
        public string rewardBreakdown;
        public string pendingEvent;
        public bool pendingVictory, pendingRecord;
    }
    [Serializable] public class Record
    {
        public string mageId; public int difficulty; public bool endless;
        public double score, normalized, maxHit, damage, seconds; public int wave, streak;
        public string rank;
    }
    [Serializable] public class SettingsData
    {
        public float master = 0.8f, music = 0.5f, effects = 0.6f;
        public double latencyMilliseconds;
        public bool flashes = true, shake = true, damageNumbers = true, metronome = true;
        public string bindings;
    }
    [Serializable] public class ProfileData
    {
        public int version = 1, unlockedDifficulty = 1;
        public string firstMage;
        public List<string> mages = new List<string>();
        public List<string> achievements = new List<string>();
        public List<Record> records = new List<Record>();
        public List<string> committedEvents = new List<string>();
        public double fireDamage;
        public SettingsData settings = new SettingsData();
    }
    // This small generator's entire state is saved. No shared UnityEngine.Random state.
    public sealed class RunRandom
    {
        public uint state;
        public RunRandom(uint seed) { state = seed == 0 ? 1u : seed; }
        public uint Next() { uint x = state; x ^= x << 13; x ^= x >> 17; x ^= x << 5; return state = x; }
        public double Value() => Next() / ((double)uint.MaxValue + 1);
        public int Range(int count) => count <= 0 ? 0 : (int)(Value() * count);
        public float Between(float min, float max) => min + (max - min) * (float)Value();
    }
}

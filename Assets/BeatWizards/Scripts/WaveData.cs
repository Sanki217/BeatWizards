using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    [Serializable] public class WaveEntry { public EnemyData enemy; [Min(0)] public int count; }
    [CreateAssetMenu(menuName = "Beat Wizards/Wave")]
    public sealed class WaveData : ScriptableObject
    {
        public string id;
        [Min(0)] public float nominalSeconds;
        public List<WaveEntry> entries = new List<WaveEntry>();
        public EnemyData boss;
        [Range(0, 1)] public float bossTimeFraction = .2f;
        public int burstMinimum = 3, burstMaximum = 6;
        public float burstEverySeconds = 6;
        public bool shuffle = true;
        public double healthMultiplier = 1;
        public double rewardOverride = -1;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    [Serializable] public class DifficultyEntry { public double bpm, enemyHpMultiplier; }
    [CreateAssetMenu(menuName = "Beat Wizards/Difficulties")]
    public sealed class DifficultyData : ScriptableObject { public List<DifficultyEntry> entries = new List<DifficultyEntry>(); }
}

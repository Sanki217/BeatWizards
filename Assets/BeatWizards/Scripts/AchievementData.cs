using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    [Serializable] public class AchievementEntry
    { public string id, label; public AchievementTrigger trigger; public double target; public string unlockMageId; }
    [CreateAssetMenu(menuName = "Beat Wizards/Achievements")]
    public sealed class AchievementData : ScriptableObject { public List<AchievementEntry> entries = new List<AchievementEntry>(); }
}

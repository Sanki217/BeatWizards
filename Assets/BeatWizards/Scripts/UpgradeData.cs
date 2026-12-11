using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    [CreateAssetMenu(menuName = "Beat Wizards/Upgrade")]
    public sealed class UpgradeData : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string description;
        public Sprite icon;
        public List<Modifier> modifiers = new List<Modifier>();
        public bool fixedTradeoff, chooseElement;
        public int minimumRarity, maximumRarity = 4, stackLimit;
        public string unlockAchievement;
    }
}

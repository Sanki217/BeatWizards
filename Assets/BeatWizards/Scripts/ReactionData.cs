using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    [Serializable] public class ReactionRule
    {
        public string label; public Status existingStatus; public Element incomingElement;
        public Status resultStatus;
        public double damageMultiplier, durationMultiplier = 1, strengthMultiplier = 1, tickMultiplier = 1;
        public float radius = 2, delayBeats = 1;
        public int impactCount = 3;
        public bool fullFreeze;
        public GameObject visualPrefab; public AudioClip sound;
    }
    [CreateAssetMenu(menuName = "Beat Wizards/Reactions")]
    public sealed class ReactionData : ScriptableObject
    {
        public List<ReactionRule> pairs = new List<ReactionRule>();
        public ReactionRule Find(Status status, Element element)
        { foreach (ReactionRule rule in pairs) if (rule.existingStatus == status && rule.incomingElement == element) return rule; return null; }
    }
}

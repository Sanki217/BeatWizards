using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Wall : MonoBehaviour
    {
        [SerializeField] public GameConfig config;
        [SerializeField] public PlayerStats stats;
        [SerializeField] public GameFlow flow;
        [SerializeField] public BeatClock clock;
        [SerializeField] public SpriteRenderer shieldVisual;
        public double Health { get; private set; }
        public double Shield { get; private set; }
        private double shieldEnd;
        public double Fraction => Health / stats.MaximumWall;
        public void Restore(double hp) { Health = Math.Clamp(hp, 0, stats.MaximumWall); ClearShield(); }
        public void PreserveFraction(double fraction) { Health = stats.MaximumWall * fraction; }
        public void Damage(double raw)
        {
            if (Health <= 0 || !flow.Playing) return;
            double damage = Math.Max(0, raw) * (1 - Math.Clamp(stats.Get(Stat.WallReduction), 0, config.combat.maximumWallReduction));
            double absorbed = Math.Min(Shield, damage); Shield -= absorbed; Health = Math.Max(0, Health - (damage - absorbed));
            if (Health <= 0) flow.Defeat();
        }
        public void AddShield(double strength, double seconds)
        { Shield = Math.Max(0, strength); shieldEnd = clock.Beat + seconds / clock.Period; }
        public void Advance()
        { if (clock.Beat >= shieldEnd) Shield = 0; if (shieldVisual) shieldVisual.enabled = Shield > 0; }
        public void Beat() { Health = Math.Min(stats.MaximumWall, Health + stats.MaximumWall * Math.Max(0, stats.Get(Stat.Regeneration))); }
        public void Repair(double amount) { Health = Math.Min(stats.MaximumWall, Health + Math.Max(0, amount)); }
        public void ClearShield() { Shield = 0; if (shieldVisual) shieldVisual.enabled = false; }
    }
}

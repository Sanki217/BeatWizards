using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Rhythm : MonoBehaviour
    {
        [SerializeField] public GameConfig config;
        [SerializeField] public BeatClock clock;
        [SerializeField] public PlayerStats stats;
        public int Streak { get; private set; }
        public int PreviousElement { get; private set; } = -1;
        public double OverdriveEnd { get; private set; }
        public Grade LastGrade { get; private set; }
        public bool Overdrive => clock.Beat < OverdriveEnd;
        public static Grade Judge(double error, double period, double perfect, double good, double gap, double width)
        {
            good = Math.Min(good * Math.Max(0, 1 + width), period / 2 - gap);
            perfect = Math.Min(perfect * Math.Max(0, 1 + width), good - gap);
            error = Math.Abs(error);
            return error <= perfect + 1e-10 ? Grade.Perfect : error <= good + 1e-10 ? Grade.Good : Grade.Offbeat;
        }
        public CastContext Accept(SpellData spell, double inputDsp, double latencyMilliseconds)
        {
            double coordinate = clock.DspToBeat(inputDsp - latencyMilliseconds / 1000);
            double error = (coordinate - Math.Round(coordinate)) * clock.Period;
            LastGrade = Judge(error, clock.Period, config.rhythm.perfectSeconds, config.rhythm.goodSeconds, config.rhythm.minimumWindowGapSeconds, stats.Get(Stat.TimingWindow));
            int previous = Streak;
            if (LastGrade == Grade.Perfect)
                Streak += stats.Mage.alternatePerfectPoints > 0 && PreviousElement >= 0 && PreviousElement != (int)spell.element ? stats.Mage.alternatePerfectPoints : 1;
            else if (LastGrade == Grade.Offbeat) Streak = 0;
            int threshold = stats.Mage.overdriveThreshold > 0 ? stats.Mage.overdriveThreshold : config.rhythm.overdriveThreshold;
            if (Streak / threshold > previous / threshold && !Overdrive)
            {
                double duration = stats.Mage.overdriveDurationBeats > 0 ? stats.Mage.overdriveDurationBeats : config.rhythm.overdriveDurationBeats;
                OverdriveEnd = clock.Beat + duration * Math.Max(0, 1 + stats.Get(Stat.OverdriveDuration));
            }
            PreviousElement = (int)spell.element;
            double grade = LastGrade == Grade.Perfect ? config.rhythm.perfectDamage * Math.Max(0, 1 + stats.Get(Stat.PerfectDamage)) : LastGrade == Grade.Good ? config.rhythm.goodDamage * Math.Max(0, 1 + stats.Get(Stat.GoodDamage)) : config.rhythm.offbeatDamage * Math.Max(0, 1 + stats.Get(Stat.OffbeatDamage));
            return new CastContext
            {
                element = spell.element, category = spell.category, ultimate = spell.category == Category.Ultimate,
                mage = stats.Mage, stats = stats.Snapshot(), elements = stats.ElementSnapshot(),
                rhythmMultiplier = grade * (1 + config.rhythm.streakCoefficient * Math.Sqrt(Streak) * Math.Max(0, 1 + stats.Get(Stat.Streak))) * (Overdrive ? config.rhythm.overdriveDamage : 1) * stats.Mage.baseDamageMultiplier,
                chargeMultiplier = Math.Max(0, 1 + stats.Get(Stat.Charge)) * (Overdrive ? config.rhythm.overdriveCharge : 1)
            };
        }
        public void Restore(RunData run)
        { Streak = run.streak; PreviousElement = run.previousElement; OverdriveEnd = clock.Beat + run.overdriveRemaining; }
        public void Capture(RunData run)
        { run.streak = Streak; run.previousElement = PreviousElement; run.overdriveRemaining = Math.Max(0, OverdriveEnd - clock.Beat); }
    }
}

using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Progress : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        public static double Normalized(GameConfig config, Metrics m, int normalEnemyCount, bool endless)
        {
            ScoreSettings s = config.scoring;
            double progress = endless ? 1 : Math.Clamp((double)m.completedWaves / config.waves.Length, 0, 1);
            double kills = (double)m.kills / Math.Max(1, endless ? m.scheduled : normalEnemyCount);
            double accuracy = m.Accuracy(config.economy.goodAccuracyWeight);
            double wall = m.wallFractionSum / Math.Max(1, m.completedWaves);
            double other = s.accuracyWeight * accuracy + s.wallWeight * wall + s.reactionWeight * Math.Min(1, m.reactions / s.reactionTarget) + s.streakWeight * Math.Min(1, m.highestStreak / s.streakTarget);
            return Math.Clamp(s.killWeight * Math.Min(1, kills) + other * progress, 0, s.maximumNormalized);
        }
        public int NormalEnemyCount()
        { int count = 0; foreach (WaveData wave in flow.config.waves) { foreach (WaveEntry entry in wave.entries) count += entry.count; if (wave.boss) count++; } return count; }
        public string Rank(double normalized)
        { for (int i = 0; i < flow.config.scoring.rankThresholds.Length; i++) if (normalized >= flow.config.scoring.rankThresholds[i]) return flow.config.scoring.rankLabels[i]; return flow.config.scoring.rankLabels[flow.config.scoring.rankLabels.Length - 1]; }
        public void Commit(string eventId, bool victory, bool record)
        {
            if (flow.run.debug) return;
            ProfileData profile = flow.profile; RunData run = flow.run;
            string key = run.id + ":" + eventId;
            if (profile.committedEvents.Contains(key)) { run.committedFire = run.metrics.damage[(int)Element.Fire]; return; }
            profile.committedEvents.Add(key);
            profile.fireDamage += Math.Max(0, run.metrics.damage[(int)Element.Fire] - run.committedFire);
            run.committedFire = run.metrics.damage[(int)Element.Fire];
            Metrics m = run.metrics;
            double score = Normalized(flow.config, m, NormalEnemyCount(), false);
            foreach (AchievementEntry achievement in flow.config.achievements.entries)
            {
                bool earned = false;
                switch (achievement.trigger)
                {
                    case AchievementTrigger.Waves: earned = m.completedWaves >= achievement.target; break;
                    case AchievementTrigger.Victory: earned = victory; break;
                    case AchievementTrigger.Streak: earned = m.highestStreak >= achievement.target; break;
                    case AchievementTrigger.Reactions: earned = m.reactions >= achievement.target; break;
                    case AchievementTrigger.Chain: earned = m.longestChain >= achievement.target; break;
                    case AchievementTrigger.HealthyVictory: earned = victory && m.minWallFraction >= achievement.target; break;
                    case AchievementTrigger.DifficultyVictory: earned = victory && run.difficulty + 1 >= achievement.target; break;
                    case AchievementTrigger.Rank: earned = victory && score >= achievement.target; break;
                    case AchievementTrigger.FireDamage: earned = profile.fireDamage >= achievement.target; break;
                }
                if (!earned || profile.achievements.Contains(achievement.id)) continue;
                profile.achievements.Add(achievement.id); flow.Notify("Achievement: " + achievement.label);
                if (!string.IsNullOrEmpty(achievement.unlockMageId) && !profile.mages.Contains(achievement.unlockMageId)) profile.mages.Add(achievement.unlockMageId);
            }
            if (victory) profile.unlockedDifficulty = Math.Max(profile.unlockedDifficulty, Math.Min(flow.config.difficulties.entries.Count, run.difficulty + 2));
            if (record) RecordRun(run.endless);
            flow.SaveProfile();
        }
        private void RecordRun(bool endless)
        {
            Metrics m = endless ? flow.run.endlessMetrics : flow.run.metrics;
            double normalized = Normalized(flow.config, m, NormalEnemyCount(), endless);
            Record record = new Record { mageId = flow.run.mageId, difficulty = flow.run.difficulty, endless = endless,
                normalized = normalized, score = Math.Round(normalized * flow.config.scoring.numericScale * (1 + flow.config.scoring.difficultyIncrement * flow.run.difficulty)),
                rank = Rank(normalized), wave = flow.run.wave, streak = m.highestStreak, maxHit = m.maxHit, seconds = m.duration };
            foreach (double damage in m.damage) record.damage += damage;
            Record previous = flow.profile.records.Find(r => r.mageId == record.mageId && r.difficulty == record.difficulty && r.endless == endless);
            if (previous == null) flow.profile.records.Add(record);
            else
            {
                previous.wave = Math.Max(previous.wave, record.wave); previous.maxHit = Math.Max(previous.maxHit, record.maxHit);
                previous.streak = Math.Max(previous.streak, record.streak); previous.damage = Math.Max(previous.damage, record.damage);
                if (record.score > previous.score) { previous.score = record.score; previous.normalized = record.normalized; previous.rank = record.rank; previous.seconds = record.seconds; }
            }
        }
    }
}

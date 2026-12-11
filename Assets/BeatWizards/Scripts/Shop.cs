using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Shop : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        public bool CanReroll { get { if (!flow.CityReady || flow.run.bossOffers.Count > 0 || flow.run.gold < RerollPrice()) return false; foreach (Offer offer in flow.run.offers) if (offer == null || !offer.locked) return true; return false; } }
        public long Price(Offer offer)
        {
            double discount = Math.Clamp(flow.stats.Get(Stat.Discount), 0, flow.config.economy.maximumDiscount);
            return Math.Max(flow.config.economy.minimumPrice, (long)Math.Round(flow.config.economy.rarities[offer.rarity].price * (1 + flow.config.economy.inflationPerWave * (flow.run.wave - 1)) * (1 - discount), MidpointRounding.AwayFromZero));
        }
        public long RerollPrice()
        {
            EconomySettings settings = flow.config.economy;
            int remainingItems = 0;
            foreach (Offer offer in flow.run.offers)
                if (offer != null && !string.IsNullOrEmpty(offer.upgradeId)) remainingItems++;
            double price = (settings.rerollBase + settings.rerollIncrement * flow.run.rerolls)
                * remainingItems / Math.Max(1.0, flow.run.offers.Count);
            if (settings.discountRerolls) price *= 1 - Math.Clamp(flow.stats.Get(Stat.Discount), 0, settings.maximumDiscount);
            return Math.Max(settings.minimumRerollPrice, (long)Math.Ceiling(price));
        }
        private bool Eligible(UpgradeData upgrade, int rarity)
        {
            if (rarity < upgrade.minimumRarity || rarity > upgrade.maximumRarity) return false;
            if (!flow.run.debug && !string.IsNullOrEmpty(upgrade.unlockAchievement) && !flow.profile.achievements.Contains(upgrade.unlockAchievement)) return false;
            if (upgrade.stackLimit > 0) { int count = 0; foreach (Purchase p in flow.run.purchases) if (p.upgradeId == upgrade.id) count++; if (count >= upgrade.stackLimit) return false; }
            return true;
        }
        public Offer Generate(int forcedRarity = -1, HashSet<string> exclude = null)
        {
            List<int> rarities = new List<int>(); List<double> weights = new List<double>(); double total = 0;
            float t = Mathf.Clamp01((flow.run.wave - 1) / Mathf.Max(1, flow.config.economy.rarityFinalWave - 1));
            for (int i = 0; i < flow.config.economy.rarities.Count; i++)
            {
                if (forcedRarity >= 0 && forcedRarity != i) continue;
                bool any = false; foreach (UpgradeData upgrade in flow.config.upgrades) if (Eligible(upgrade, i) && (exclude == null || !exclude.Contains(upgrade.id))) { any = true; break; }
                if (!any) continue;
                RaritySettings rarity = flow.config.economy.rarities[i]; double weight = Math.Max(0, Mathf.Lerp(rarity.initialWeight, rarity.finalWeight, t));
                rarities.Add(i); weights.Add(weight); total += weight;
            }
            if (rarities.Count == 0)
            {
                if (exclude != null) return Generate(forcedRarity);
                if (forcedRarity >= 0) { flow.Notify("Reward pool exhausted at this rarity; using another eligible rarity."); return Generate(); }
                return null;
            }
            double roll = flow.random.Value() * total; int selected = rarities[rarities.Count - 1];
            for (int i = 0; i < rarities.Count; i++) { roll -= weights[i]; if (roll < 0) { selected = rarities[i]; break; } }
            List<UpgradeData> eligible = new List<UpgradeData>();
            foreach (UpgradeData upgrade in flow.config.upgrades) if (Eligible(upgrade, selected) && (exclude == null || !exclude.Contains(upgrade.id))) eligible.Add(upgrade);
            UpgradeData choice = eligible[flow.random.Range(eligible.Count)];
            return new Offer { upgradeId = choice.id, rarity = selected, element = choice.chooseElement ? (Element)flow.random.Range(4) : Element.Neutral };
        }
        public void NewVisit()
        {
            flow.run.rerolls = flow.run.visitPurchases = 0;
            while (flow.run.offers.Count < flow.config.economy.offerCount) flow.run.offers.Add(null);
            Refresh();
        }
        private void Refresh()
        { for (int i = 0; i < flow.run.offers.Count; i++) if (flow.run.offers[i] == null || !flow.run.offers[i].locked) flow.run.offers[i] = Generate(); }
        public bool Buy(int index)
        {
            if (!flow.CityReady || flow.run.bossOffers.Count > 0 || index < 0 || index >= flow.run.offers.Count) return false;
            Offer offer = flow.run.offers[index]; if (offer == null || string.IsNullOrEmpty(offer.upgradeId)) return false;
            UpgradeData upgrade = flow.config.Upgrade(offer.upgradeId);
            if (!Eligible(upgrade, offer.rarity)) return false;
            long price = Price(offer); if (flow.run.gold < price) return false;
            Spend(price); Apply(offer); flow.run.visitPurchases++; flow.run.offers[index] = null;
            flow.SaveCheckpoint(); return true;
        }
        private void Spend(long price) { flow.run.gold -= price; flow.run.metrics.goldSpent += price; if (flow.run.endless) flow.run.endlessMetrics.goldSpent += price; }
        private void Apply(Offer offer)
        {
            double fraction = flow.wall.Fraction;
            flow.run.purchases.Add(new Purchase { upgradeId = offer.upgradeId, rarity = offer.rarity, element = offer.element });
            flow.run.metrics.purchases++; if (flow.run.endless) flow.run.endlessMetrics.purchases++;
            flow.stats.Rebuild(flow.run); flow.wall.PreserveFraction(fraction);
        }
        public void ToggleLock(int index)
        {
            if (!flow.CityReady || index < 0 || index >= flow.run.offers.Count) return;
            Offer offer = flow.run.offers[index]; if (offer == null || string.IsNullOrEmpty(offer.upgradeId)) return;
            offer.locked = !offer.locked; flow.SaveCheckpoint();
        }
        public bool Reroll()
        {
            if (!CanReroll) return false;
            bool available = false; foreach (Offer offer in flow.run.offers) if (offer == null || !offer.locked) available = true;
            long price = RerollPrice(); if (!available || flow.run.gold < price) return false;
            Spend(price); flow.run.rerolls++; Refresh(); flow.SaveCheckpoint(); return true;
        }
        public bool Repair(bool full)
        {
            if (!flow.CityReady) return false;
            double desired = Math.Min(1 - flow.wall.Fraction, full ? 1 : flow.config.economy.repairButtonFraction);
            double unitPrice = flow.config.economy.repairGoldPerPercent * 100;
            double affordable = unitPrice > 0 ? flow.run.gold / unitPrice : desired;
            double fraction = Math.Min(desired, affordable);
            if (fraction <= 0) return false;
            long price = (long)Math.Ceiling(fraction * unitPrice - 1e-9);
            if (price > flow.run.gold) return false;
            Spend(price); flow.wall.Repair(flow.stats.MaximumWall * fraction); flow.SaveCheckpoint(); return true;
        }
        public void MakeBossReward(int bossIndex)
        {
            flow.run.bossOffers.Clear(); HashSet<string> used = new HashSet<string>();
            int rarity = flow.config.economy.bossRewardRarities[Math.Min(bossIndex, flow.config.economy.bossRewardRarities.Length - 1)];
            for (int i = 0; i < flow.config.economy.bossChoiceCount; i++) { Offer offer = Generate(rarity, used); if (offer != null) { used.Add(offer.upgradeId); flow.run.bossOffers.Add(offer); } }
        }
        public void ChooseBoss(int index)
        {
            if (!flow.CityReady || index < 0 || index >= flow.run.bossOffers.Count) return;
            Apply(flow.run.bossOffers[index]); flow.run.bossOffers.Clear(); flow.SaveCheckpoint();
        }
        public long Reward(WaveData wave, int kills, int scheduled, int[] grades)
        {
            EconomySettings e = flow.config.economy;
            double budget = wave.rewardOverride >= 0 ? wave.rewardOverride : e.baseBudget + e.budgetPerWave * (flow.run.wave - 1);
            double completion = budget * e.completionShare;
            double kill = budget * e.killShare * (scheduled == 0 ? 1 : (double)kills / scheduled);
            double wall = budget * e.wallShare * flow.wall.Fraction;
            double accuracy = (grades[0] + grades[1] * e.goodAccuracyWeight) / Math.Max(1, grades[0] + grades[1] + grades[2]);
            double rhythm = budget * e.rhythmShare * accuracy;
            double interest = e.interestEnabled ? flow.run.gold * e.interestFraction : 0;
            long reward = (long)Math.Round((completion + kill + wall + rhythm) * Math.Max(0, 1 + flow.stats.Get(Stat.Gold)) + interest, MidpointRounding.AwayFromZero);
            flow.run.rewardBreakdown = $"Completion {completion:0} + kills {kill:0} + wall {wall:0} + rhythm {rhythm:0}; after bonuses: {reward} G";
            flow.run.gold += reward; flow.run.metrics.goldEarned += reward; if (flow.run.endless) flow.run.endlessMetrics.goldEarned += reward;
            return reward;
        }
        public string Description(Offer offer)
        {
            if (offer == null || string.IsNullOrEmpty(offer.upgradeId)) return "Sold — refresh to restock";
            UpgradeData upgrade = flow.config.Upgrade(offer.upgradeId);
            StringBuilder result = new StringBuilder(upgrade.displayName);
            result.Append(" · ").Append(flow.config.economy.rarities[offer.rarity].name);
            if (upgrade.chooseElement) result.Append(" · ").Append(offer.element);
            foreach (Modifier modifier in upgrade.modifiers)
            {
                double amount = PlayerStats.Amount(flow.config, upgrade, modifier, offer.rarity);
                result.Append('\n').Append(PlayerStats.Display(modifier.stat, amount));
            }
            return result.ToString();
        }
    }
}

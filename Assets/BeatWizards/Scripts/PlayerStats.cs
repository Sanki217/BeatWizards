using System;
using System.Text;
using UnityEngine;
namespace BeatWizards
{
    public sealed class PlayerStats : MonoBehaviour
    {
        [SerializeField] public GameConfig config;
        private readonly double[] values = new double[Enum.GetValues(typeof(Stat)).Length];
        private readonly double[] elementBonuses = new double[4];
        public MageData Mage { get; private set; }
        public double Get(Stat stat) => values[(int)stat];
        public double[] Snapshot() => (double[])values.Clone();
        public double[] ElementSnapshot() => (double[])elementBonuses.Clone();
        public static string Display(Stat stat, double amount)
        {
            string[] labels = { "All damage", "Single damage", "Area damage", "Ultimate damage", "Spell radius",
                "Single cooldown", "Area cooldown", "Utility cooldown", "Fire damage", "Burn spread radius",
                "Water damage", "Ice Barrier strength", "Wind damage", "Wind knockback", "Earth damage", "Stone Wall duration",
                "Burn damage", "Burn duration", "Freeze slow strength", "Freeze duration", "Shock amplification", "Shock duration",
                "Stun duration", "Reaction damage", "Perfect damage", "Good damage", "Timing window width", "Streak bonus",
                "Overdrive duration", "Ultimate charge gain", "Wall maximum HP", "Wall damage reduction", "Wall regeneration", "Gold earned", "Shop discount",
                "Other elements' damage", "Offbeat damage", "All regular cooldowns", "Direct spell damage" };
            if (stat == Stat.SingleCooldown || stat == Stat.AreaCooldown || stat == Stat.UtilityCooldown || stat == Stat.AllCooldown) amount = -amount;
            string units = stat == Stat.WallReduction ? " points" : stat == Stat.Regeneration ? " max HP/beat" : "";
            return labels[(int)stat] + " " + amount.ToString("+0.##%;-0.##%") + units;
        }
        public static double Amount(GameConfig config, UpgradeData upgrade, Modifier modifier, int rarity)
            => modifier.amount * (upgrade.fixedTradeoff ? 1 : config.economy.rarities[rarity].multiplier);
        public void Rebuild(RunData run)
        {
            Array.Clear(values, 0, values.Length); Array.Clear(elementBonuses, 0, elementBonuses.Length);
            Mage = config.Mage(run.mageId);
            foreach (Purchase purchase in run.purchases)
            {
                UpgradeData upgrade = config.Upgrade(purchase.upgradeId);
                if (upgrade == null) continue;
                foreach (Modifier modifier in upgrade.modifiers)
                {
                    double amount = Amount(config, upgrade, modifier, purchase.rarity);
                    if (upgrade.chooseElement && modifier.stat == Stat.Damage) elementBonuses[(int)purchase.element] += amount;
                    else if (modifier.stat == Stat.OtherElementDamage)
                    { for (int i = 0; i < 4; i++) if (i != (int)purchase.element) elementBonuses[i] += amount; }
                    else values[(int)modifier.stat] += amount;
                }
            }
            if (Mage.weakElement != Element.Neutral) elementBonuses[(int)Mage.weakElement] += Mage.weakness;
            values[(int)Stat.WallHealth] += Mage.wallHealthBonus;
        }
        public double MaximumWall => Math.Max(config.combat.minimumWallHp, config.combat.wallMaxHp * (1 + Get(Stat.WallHealth)));
        public double Cooldown(Category category, bool overdrive)
        {
            double baseBeats = category == Category.Single ? config.rhythm.singleCooldownBeats : category == Category.Area ? config.rhythm.areaCooldownBeats : config.rhythm.utilityCooldownBeats;
            Stat stat = category == Category.Single ? Stat.SingleCooldown : category == Category.Area ? Stat.AreaCooldown : Stat.UtilityCooldown;
            double reduction = Math.Clamp(Get(stat) + Get(Stat.AllCooldown), 0, config.rhythm.maximumCooldownReduction);
            return Math.Max(config.rhythm.minimumCooldownBeats, baseBeats * (1 - reduction)) * (overdrive ? config.rhythm.overdriveCooldown : 1);
        }
        public string Summary()
        {
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < values.Length; i++) if (values[i] != 0) result.Append(Display((Stat)i, values[i])).Append("   ");
            for (int i = 0; i < 4; i++) if (elementBonuses[i] != 0) result.Append((Element)i).Append(": ").Append(elementBonuses[i].ToString("+0.##%;-0.##%")).Append("   ");
            return result.Length == 0 ? "No purchased modifiers yet." : result.ToString();
        }
    }
    public sealed class CastContext
    {
        public Element element;
        public Category category;
        public bool ultimate;
        public double rhythmMultiplier, chargeMultiplier;
        public double[] stats, elements;
        public MageData mage;
        public double Value(Stat stat) => stats[(int)stat];
        public double Additive(Element hitElement, DamageSource source)
        {
            Stat elemental = hitElement == Element.Fire ? Stat.FireDamage : hitElement == Element.Water ? Stat.WaterDamage : hitElement == Element.Wind ? Stat.WindDamage : Stat.EarthDamage;
            double amount = Value(Stat.Damage) + (hitElement == Element.Neutral ? 0 : Value(elemental) + elements[(int)hitElement]);
            if (category == Category.Single) amount += Value(Stat.SingleDamage);
            if (category == Category.Area) amount += Value(Stat.AreaDamage);
            if (ultimate) amount += Value(Stat.UltimateDamage);
            if (source == DamageSource.Direct) amount += Value(Stat.DirectDamage);
            if (source == DamageSource.Reaction) amount += Value(Stat.ReactionDamage);
            if (source == DamageSource.Status && hitElement == Element.Fire) amount += Value(Stat.BurnDamage);
            return Math.Max(0, 1 + amount);
        }
    }
}

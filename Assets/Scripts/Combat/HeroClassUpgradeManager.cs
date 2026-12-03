using System;
using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Interfaces;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// OOP Interface IUpgradeable Implementation (Class-Wide Upgrade Node):
    /// Represents the permanent upgrade tier for an entire Hero class (e.g. all Paladins or all Archers).
    /// Stored inside HeroClassUpgradeManager's Dictionary&lt;HeroClassType, HeroClassUpgrade&gt;.
    /// </summary>
    public sealed class HeroClassUpgrade : IUpgradeable
    {
        public HeroClassType HeroType { get; }
        public string DisplayName { get; }
        public Color ThemeColor { get; }
        public int Level { get; private set; } = 1;
        public int MaxLevel { get; } = 10;

        private readonly int baseCost;
        private readonly EconomyManager economy;
        private readonly Action<HeroClassType, int> onUpgradedCallback;

        public HeroClassUpgrade(
            HeroClassType heroType,
            string displayName,
            Color themeColor,
            int baseUpgradeCost,
            EconomyManager economyManager,
            Action<HeroClassType, int> onUpgraded)
        {
            HeroType = heroType;
            DisplayName = displayName;
            ThemeColor = themeColor;
            baseCost = baseUpgradeCost;
            economy = economyManager;
            onUpgradedCallback = onUpgraded;
        }

        public void Reset() => Level = 1;

        public int GetUpgradeCost()
        {
            return Mathf.RoundToInt(baseCost * Mathf.Pow(1.48f, Level - 1));
        }

        public bool CanUpgrade()
        {
            return Level < MaxLevel && economy != null && economy.CanAfford(GetUpgradeCost());
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade()) return false;
            if (!economy.TrySpendCoins(GetUpgradeCost())) return false;

            Level++;
            onUpgradedCallback?.Invoke(HeroType, Level);
            return true;
        }

        public void ForceFreeLevelUp()
        {
            if (Level >= MaxLevel) return;
            Level++;
            onUpgradedCallback?.Invoke(HeroType, Level);
        }

        public string GetUpgradeSummary()
        {
            if (Level >= MaxLevel) return "CLASS MAX LEVEL";
            GetBeforeAfterStats(out float curPower, out float nextPower, out float curSpd, out float nextSpd, out float curHp, out float nextHp, out float curRng, out float nextRng);
            string pLbl = HeroType == HeroClassType.Healer ? "HEAL" : (HeroType == HeroClassType.Engineer ? "REP" : "DMG");
            return
                $"Lv.{Level} -> Lv.{Level + 1} (All {DisplayName}s):\n" +
                $"{pLbl} {curPower:0}-><color=#65B891>{nextPower:0}</color>  SPD {curSpd:0.00}-><color=#65B891>{nextSpd:0.00}</color>\n" +
                $"HP {curHp:0}-><color=#65B891>{nextHp:0}</color>  RNG {curRng:0.0}-><color=#65B891>{nextRng:0.0}m</color>";
        }

        public string GetCompactShopBeforeAfter()
        {
            if (Level >= MaxLevel) return "<color=#65B891>MAX LEVEL</color>";
            GetBeforeAfterStats(out float curPower, out float nextPower, out _, out _, out float curHp, out float nextHp, out _, out _);
            string pLbl = HeroType == HeroClassType.Healer ? "HEAL" : (HeroType == HeroClassType.Engineer ? "REP" : "DMG");
            return $"{pLbl} {curPower:0}-><color=#65B891>{nextPower:0}</color>  HP {curHp:0}-><color=#65B891>{nextHp:0}</color>";
        }

        public void GetBeforeAfterStats(
            out float curPower, out float nextPower,
            out float curSpd, out float nextSpd,
            out float curHp, out float nextHp,
            out float curRng, out float nextRng)
        {
            (float power, float spd, float hp, float rng) = GetBaseStatsForClass(HeroType);
            for (int lv = 1; lv < Level; lv++)
            {
                StepStatsForClass(HeroType, ref power, ref spd, ref hp, ref rng);
            }

            curPower = power;
            curSpd = spd;
            curHp = hp;
            curRng = rng;

            StepStatsForClass(HeroType, ref power, ref spd, ref hp, ref rng);
            nextPower = power;
            nextSpd = spd;
            nextHp = hp;
            nextRng = rng;
        }

        private static (float power, float spd, float hp, float rng) GetBaseStatsForClass(HeroClassType type)
        {
            return type switch
            {
                HeroClassType.Paladin => (24f, 1.15f, 220f, 1.95f),
                HeroClassType.Frost => (20f, 1.25f, 165f, 2.25f),
                HeroClassType.Archer => (14f, 2.20f, 65f, 5.80f),
                HeroClassType.Mage => (22f, 0.95f, 70f, 4.90f),
                HeroClassType.Lightning => (18f, 1.15f, 65f, 5.20f),
                HeroClassType.Healer => (12f, 0.68f, 65f, 3.60f),
                _ => (10f, 0.62f, 75f, 3.20f) // Engineer
            };
        }

        private static void StepStatsForClass(HeroClassType type, ref float power, ref float spd, ref float hp, ref float rng)
        {
            if (type == HeroClassType.Healer)
            {
                power = Mathf.Round(power * 1.12f + 1.5f);
                spd *= 1.05f;
                rng += 0.12f;
                hp = Mathf.Round(hp * 1.08f + 4f);
            }
            else if (type == HeroClassType.Engineer)
            {
                power = Mathf.Round(power * 1.12f + 1.5f);
                spd *= 1.05f;
                rng += 0.12f;
                hp = Mathf.Round(hp * 1.08f + 5f);
            }
            else
            {
                power = Mathf.Round(power * 1.28f + 3f);
                spd *= 1.10f;
                rng += 0.28f;
                hp = Mathf.Round(hp * 1.09f + 6f);
                if (type == HeroClassType.Paladin) hp += 18f;
                else if (type == HeroClassType.Frost) hp += 12f;
            }
        }
    }

    /// <summary>
    /// Data Structure Implementation: Dictionary&lt;HeroClassType, HeroClassUpgrade&gt; + Observer Events
    /// Manages shared class-wide upgrades so upgrading a class strengthens ALL deployed AND future Heroes of that class.
    /// </summary>
    public class HeroClassUpgradeManager
    {
        private readonly Dictionary<HeroClassType, HeroClassUpgrade> upgrades = new Dictionary<HeroClassType, HeroClassUpgrade>();
        private readonly List<HeroClassUpgrade> orderedList = new List<HeroClassUpgrade>();

        public IReadOnlyList<HeroClassUpgrade> AllClassUpgrades => orderedList;
        public event Action<HeroClassType, int> OnClassUpgraded;

        public void Initialize(EconomyManager economy)
        {
            upgrades.Clear();
            orderedList.Clear();

            Register(HeroClassType.Paladin,   "Bastion Vanguard", BastionPalette.HeroPaladin,   45, economy);
            Register(HeroClassType.Frost,     "Frost Knight",     BastionPalette.HeroFrost,     48, economy);
            Register(HeroClassType.Archer,    "Lumina Ranger",    BastionPalette.HeroArcher,    40, economy);
            Register(HeroClassType.Mage,      "Chroma Painter",   BastionPalette.HeroMage,      50, economy);
            Register(HeroClassType.Lightning, "Clairvoyant",      BastionPalette.HeroLightning, 55, economy);
            Register(HeroClassType.Healer,    "Lumina Cleric",    BastionPalette.HeroHealer,    48, economy);
            Register(HeroClassType.Engineer,  "Bastion Artisan",  BastionPalette.HeroEngineer,  50, economy);
        }

        private void Register(HeroClassType type, string name, Color color, int baseCost, EconomyManager economy)
        {
            var node = new HeroClassUpgrade(type, name, color, baseCost, economy, (t, lvl) => OnClassUpgraded?.Invoke(t, lvl));
            upgrades[type] = node;
            orderedList.Add(node);
        }

        public void ResetAll()
        {
            for (int i = 0; i < orderedList.Count; i++) orderedList[i].Reset();
        }

        public HeroClassUpgrade GetClassUpgrade(HeroClassType type)
        {
            return upgrades[type];
        }

        public int GetClassLevel(HeroClassType type)
        {
            return upgrades.TryGetValue(type, out HeroClassUpgrade node) ? node.Level : 1;
        }
    }
}

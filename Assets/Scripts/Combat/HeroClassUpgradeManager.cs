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
            if (HeroType == HeroClassType.Healer)
                return $"All {DisplayName}s: +12% HEAL, +5% SPD, +8% HP";
            if (HeroType == HeroClassType.Engineer)
                return $"All {DisplayName}s: +12% REPAIR, +5% SPD, +8% HP";
            return $"All {DisplayName}s: +24% DMG, +10% SPD, +9% HP";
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

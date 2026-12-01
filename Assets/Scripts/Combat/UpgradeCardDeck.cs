using System;
using System.Collections.Generic;
using BastionCore.Core;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// OOP Polymorphic Post-Wave Relic / Upgrade Card:
    /// After every wave, 3 random cards are drafted from UpgradeCardDeck for the player to choose 1!
    /// Uses Action&lt;GameManager&gt; delegate (GI161 Week 5) + List Fisher-Yates Shuffle.
    /// </summary>
    public sealed class UpgradeCardData
    {
        public string Title { get; }
        public string CategoryTag { get; }
        public string Description { get; }
        public Color AccentColor { get; }
        private readonly Action<GameManager> effectAction;

        public UpgradeCardData(string title, string category, string description, Color accent, Action<GameManager> effect)
        {
            Title = title;
            CategoryTag = category;
            Description = description;
            AccentColor = accent;
            effectAction = effect;
        }

        public void Apply(GameManager gm)
        {
            effectAction?.Invoke(gm);
        }
    }

    public class UpgradeCardDeck
    {
        private readonly List<UpgradeCardData> pool = new List<UpgradeCardData>();
        private readonly List<UpgradeCardData> currentDraft = new List<UpgradeCardData>();
        private readonly System.Random rng = new System.Random();

        public IReadOnlyList<UpgradeCardData> CurrentDraft => currentDraft;

        public UpgradeCardDeck()
        {
            pool.Add(new UpgradeCardData(
                "Gilded Caliber",
                "TOWER RELIC",
                "Main Monolith gains +22% Attack Damage permanently.",
                BastionPalette.TowerPrimary,
                gm => gm.Tower.ApplyRelicDamageBonus(1.22f, 4f)));

            pool.Add(new UpgradeCardData(
                "Expedition Cadence",
                "HASTE RELIC",
                "Main Monolith & all deployed Heroes fire +15% faster.",
                BastionPalette.HeroArcher,
                gm => gm.ApplyGlobalFireRateRelic(1.15f)));

            pool.Add(new UpgradeCardData(
                "Lumina Restoration",
                "VITALITY RELIC",
                "Gain +55 Max Core HP and restore 45% of Core Health.",
                BastionPalette.SuccessGreen,
                gm => gm.Tower.ApplyRelicHealthBonus(55f, 0.45f)));

            pool.Add(new UpgradeCardData(
                "Paintress Tithe",
                "FORTUNE RELIC",
                "Receive +75 Gold immediately and +20% future kill Coins.",
                BastionPalette.GoldAccent,
                gm =>
                {
                    gm.Economy.AddCoinMultiplier(0.20f);
                    gm.Economy.AddCoins(75);
                }));

            pool.Add(new UpgradeCardData(
                "Chiaroscuro Sight",
                "RANGE RELIC",
                "Main Monolith & all deployed Heroes gain +0.8m Attack Range.",
                BastionPalette.HeroFrost,
                gm => gm.ApplyGlobalRangeRelic(0.8f)));

            pool.Add(new UpgradeCardData(
                "Expeditioner Oath",
                "HERO RELIC",
                "Promote ALL placed Heroes by +1 Level (or +85g if none).",
                BastionPalette.HeroLightning,
                gm => gm.PromoteAllHeroesOrGrantGold(85)));

            pool.Add(new UpgradeCardData(
                "Crimson Overdrive",
                "OFFENSE RELIC",
                "All deployed Heroes & Monolith gain +18% Attack Damage.",
                BastionPalette.HeroMage,
                gm => gm.ApplyGlobalDamageRelic(1.18f)));
        }

        public IReadOnlyList<UpgradeCardData> DrawThreeCards()
        {
            List<UpgradeCardData> working = new List<UpgradeCardData>(pool);
            for (int i = working.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (working[i], working[j]) = (working[j], working[i]);
            }

            currentDraft.Clear();
            for (int i = 0; i < Math.Min(3, working.Count); i++)
            {
                currentDraft.Add(working[i]);
            }
            return currentDraft;
        }
    }
}

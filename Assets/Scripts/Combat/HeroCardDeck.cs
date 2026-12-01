using System;
using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Factories;
using UnityEngine;

namespace BastionCore.Combat
{
    public enum HeroClassType
    {
        Paladin,
        Archer,
        Mage,
        Lightning,
        Frost,
        Healer,
        Engineer
    }

    /// <summary>
    /// Immutable Hero Card specification drawn during combat from HeroCardDeck.
    /// Carries its own GoF HeroFactory creator (no switch-case needed when deploying!).
    /// </summary>
    public sealed class HeroCardData
    {
        public HeroClassType HeroType { get; }
        public string CardTitle { get; }
        public string RoleTag { get; }
        public string AbilityDescription { get; }
        public int CoinCost { get; }
        public Color ThemeColor { get; }
        public float BaseDamage { get; }
        public float BaseFireRate { get; }
        public float BaseRange { get; }
        public HeroFactory Factory { get; }

        public HeroCardData(
            HeroClassType type,
            string title,
            string roleTag,
            string desc,
            int cost,
            Color color,
            float dmg,
            float spd,
            float rng,
            HeroFactory factory)
        {
            HeroType = type;
            CardTitle = title;
            RoleTag = roleTag;
            AbilityDescription = desc;
            CoinCost = cost;
            ThemeColor = color;
            BaseDamage = dmg;
            BaseFireRate = spd;
            BaseRange = rng;
            Factory = factory;
        }
    }

    /// <summary>
    /// Data Structure Implementation: List&lt;HeroCardData&gt; + Fisher-Yates Shuffle
    /// Draws 3 random Hero Cards available for live deployment during waves.
    /// </summary>
    public class HeroCardDeck
    {
        private readonly List<HeroCardData> masterPool = new List<HeroCardData>();
        private readonly List<HeroCardData> currentOffer = new List<HeroCardData>();
        private readonly System.Random rng = new System.Random();

        public IReadOnlyList<HeroCardData> CurrentOffer => currentOffer;

        public HeroCardDeck()
        {
            HeroFactory[] factories =
            {
                new PaladinHeroFactory(),
                new ArcherHeroFactory(),
                new MageHeroFactory(),
                new LightningHeroFactory(),
                new FrostHeroFactory(),
                new HealerHeroFactory(),
                new EngineerHeroFactory()
            };

            for (int i = 0; i < factories.Length; i++)
            {
                masterPool.Add(factories[i].CreateCardData());
            }
        }

        public IReadOnlyList<HeroCardData> DrawRandomOffer(int count = 3)
        {
            List<HeroCardData> working = new List<HeroCardData>(masterPool);
            for (int i = working.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (working[i], working[j]) = (working[j], working[i]);
            }

            currentOffer.Clear();
            int take = Math.Min(count, working.Count);
            for (int i = 0; i < take; i++)
            {
                currentOffer.Add(working[i]);
            }
            return currentOffer;
        }

        public HeroCardData DrawSingleReplacement(HeroClassType avoidType)
        {
            List<HeroCardData> candidates = new List<HeroCardData>();
            for (int i = 0; i < masterPool.Count; i++)
            {
                if (masterPool[i].HeroType != avoidType) candidates.Add(masterPool[i]);
            }
            return candidates.Count > 0 ? candidates[rng.Next(candidates.Count)] : masterPool[0];
        }

        public void ReplaceOfferSlot(int slotIndex, HeroCardData replacement)
        {
            if (slotIndex >= 0 && slotIndex < currentOffer.Count)
            {
                currentOffer[slotIndex] = replacement;
            }
        }
    }
}

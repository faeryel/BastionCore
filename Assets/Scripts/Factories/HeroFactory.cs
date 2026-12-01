using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Factories
{
    /// <summary>
    /// GoF Factory Method Pattern (Abstract Creator — aligned with GI161 Week 9):
    /// Eliminates monolithic switch-case instantiation by delegating concrete HeroBase creation
    /// to dedicated Concrete Factory subclasses.
    /// </summary>
    public abstract class HeroFactory
    {
        public abstract HeroCardData CreateCardData();
        protected abstract HeroBase AddConcreteHeroComponent(GameObject heroGo);

        /// <summary>
        /// Template method combining Factory Method creation with uniform dependency binding.
        /// </summary>
        public HeroBase SpawnHero(
            HeroCardData data,
            Vector3 position,
            WaveManager waves,
            ObjectPoolManager pools,
            EconomyManager economy,
            ProceduralAudioManager audio,
            FloatingTextManager floatingText)
        {
            var heroGo = new GameObject($"Hero_{data.HeroType}");
            heroGo.transform.position = position;

            HeroBase hero = AddConcreteHeroComponent(heroGo);
            hero.BindSystems(waves, pools, economy, audio, floatingText);
            hero.InitializeHero(data);
            return hero;
        }
    }

    public sealed class ArcherHeroFactory : HeroFactory
    {
        public override HeroCardData CreateCardData() => new HeroCardData(
            HeroClassType.Archer,
            "Lumina Ranger",
            "FAST DPS",
            "Rapid Lumina arrows with long reach.",
            45,
            BastionPalette.HeroArcher,
            14f, 2.2f, 5.8f,
            this);

        protected override HeroBase AddConcreteHeroComponent(GameObject heroGo) => heroGo.AddComponent<ArcherHero>();
    }

    public sealed class MageHeroFactory : HeroFactory
    {
        public override HeroCardData CreateCardData() => new HeroCardData(
            HeroClassType.Mage,
            "Chroma Painter",
            "AOE SPLASH",
            "Hurls gilded ember orbs that burst in AoE.",
            65,
            BastionPalette.HeroMage,
            22f, 0.95f, 4.9f,
            this);

        protected override HeroBase AddConcreteHeroComponent(GameObject heroGo) => heroGo.AddComponent<MageHero>();
    }

    public sealed class LightningHeroFactory : HeroFactory
    {
        public override HeroCardData CreateCardData() => new HeroCardData(
            HeroClassType.Lightning,
            "Clairvoyant",
            "CHAIN ZAP",
            "Arcs chroma lightning across 3 enemies.",
            75,
            BastionPalette.HeroLightning,
            18f, 1.15f, 5.2f,
            this);

        protected override HeroBase AddConcreteHeroComponent(GameObject heroGo) => heroGo.AddComponent<LightningHero>();
    }

    public sealed class FrostHeroFactory : HeroFactory
    {
        public override HeroCardData CreateCardData() => new HeroCardData(
            HeroClassType.Frost,
            "Frost Knight",
            "FROST TANK",
            "Armored shield knight firing chilling ice lances.",
            55,
            BastionPalette.HeroFrost,
            12f, 1.35f, 5.0f,
            this);

        protected override HeroBase AddConcreteHeroComponent(GameObject heroGo) => heroGo.AddComponent<FrostHero>();
    }

    public sealed class HealerHeroFactory : HeroFactory
    {
        public override HeroCardData CreateCardData() => new HeroCardData(
            HeroClassType.Healer,
            "Lumina Cleric",
            "HEALER",
            "Heals wounded Heroes & Monolith via IHealable aura.",
            60,
            BastionPalette.HeroHealer,
            18f, 1.05f, 5.6f,
            this);

        protected override HeroBase AddConcreteHeroComponent(GameObject heroGo) => heroGo.AddComponent<HealerHero>();
    }
}

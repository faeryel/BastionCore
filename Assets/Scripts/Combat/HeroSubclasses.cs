using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// OOP Abstract Hero Base Class inheriting DefenderBase.
    /// Manages shared Hero visuals (level badge, breathing idle, turret pivot) while forcing
    /// each Hero subclass to implement its own polymorphic PerformAttack behavior.
    /// </summary>
    public abstract class HeroBase : DefenderBase
    {
        protected HeroCardData cardData;
        protected TextMeshPro levelBadge;
        private float idlePhase;

        public HeroCardData CardData => cardData;
        public override string DisplayName => cardData != null ? cardData.CardTitle : GetType().Name;
        public override Color AccentColor => cardData != null ? cardData.ThemeColor : BastionPalette.TowerPrimary;

        public virtual void InitializeHero(HeroCardData data)
        {
            cardData = data;
            damage = data.BaseDamage;
            fireRate = data.BaseFireRate;
            attackRange = data.BaseRange;
            baseUpgradeCost = Mathf.RoundToInt(data.CoinCost * 0.7f);
            level = 1;
            maxLevel = 8;
            idlePhase = Random.Range(0f, Mathf.PI * 2f);

            BuildHeroVisuals();
            UpdateLevelBadge();
        }

        protected abstract Sprite CreateHeroSprite();

        protected virtual void BuildHeroVisuals()
        {
            var bodyGo = new GameObject("VisualBody");
            bodyGo.transform.SetParent(transform, false);
            bodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = CreateHeroSprite();
            bodyRenderer.sortingOrder = 12;
            bodyGo.transform.localScale = Vector3.one * 1.1f;

            var pivotGo = new GameObject("TurretPivot");
            pivotGo.transform.SetParent(transform, false);
            turretPivot = pivotGo.transform;

            // Clean world-space Lv badge beneath the Hero
            var badgeGo = new GameObject("LevelBadge");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, -0.66f, 0f);
            levelBadge = badgeGo.AddComponent<TextMeshPro>();
            levelBadge.alignment = TextAlignmentOptions.Center;
            levelBadge.fontSize = 2.6f;
            levelBadge.fontStyle = FontStyles.Bold;
            levelBadge.color = BastionPalette.GoldAccent;
            levelBadge.sortingOrder = 30;
            levelBadge.rectTransform.sizeDelta = new Vector2(2.2f, 0.6f);
        }

        protected override void Update()
        {
            idlePhase += Time.unscaledDeltaTime * 3.2f;
            if (bodyRenderer != null)
            {
                float scaleBoost = 1.08f + (level - 1) * 0.04f;
                float bob = 1f + Mathf.Sin(idlePhase) * 0.03f;
                bodyRenderer.transform.localScale = new Vector3(scaleBoost * bob, scaleBoost / bob, 1f);
                if (turretPivot != null)
                {
                    bodyRenderer.flipX = turretPivot.right.x < 0f;
                }
            }

            base.Update();
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            UpdateLevelBadge();
        }

        protected void UpdateLevelBadge()
        {
            if (levelBadge != null)
            {
                levelBadge.text = $"Lv.{level}";
            }
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 1 (Polymorphism): Rapid high-velocity single-target Archer.
    /// </summary>
    public class ArcherHero : HeroBase
    {
        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Archer", BastionPalette.HeroArcher, BastionPalette.TowerSecondary);

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.35f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                damage, 15.5f, ProjectileKind.ArcherArrow);
            audioManager?.PlayArcherShot();
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 2 (Polymorphism): Launches exploding AoE Arcane Fire Orbs.
    /// </summary>
    public class MageHero : HeroBase
    {
        private float splashRadius = 1.65f;

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Mage", BastionPalette.HeroMage, BastionPalette.GoldAccent);

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.35f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                damage, 8.8f, ProjectileKind.MageOrb, splashRadius);
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            splashRadius += 0.14f;
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 3 (Polymorphism): Instant Chain Lightning bouncing across nearby enemies!
    /// </summary>
    public class LightningHero : HeroBase
    {
        private int maxChainTargets = 3;
        private float chainRadius = 3.2f;

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Lightning", BastionPalette.HeroLightning, BastionPalette.TowerSecondary);

        protected override void PerformAttack(EnemyBase target)
        {
            if (target == null || !target.IsAlive) return;

            List<EnemyBase> chained = new List<EnemyBase> { target };
            List<Vector3> points = new List<Vector3> { transform.position, target.transform.position };

            EnemyBase current = target;
            for (int bounce = 1; bounce < maxChainTargets; bounce++)
            {
                EnemyBase next = FindNearestUnchained(current.transform.position, chained);
                if (next == null) break;
                chained.Add(next);
                points.Add(next.transform.position);
                current = next;
            }

            // Apply falling chain damage (100%, 80%, 65%, ...)
            float mult = 1f;
            for (int i = 0; i < chained.Count; i++)
            {
                if (chained[i] != null && chained[i].IsAlive)
                {
                    chained[i].TakeDamage(Mathf.Round(damage * mult));
                }
                mult *= 0.80f;
            }

            GameObject beamGo = poolManager.Spawn(LightningBeamEffect.PoolKey, Vector3.zero, Quaternion.identity);
            beamGo.GetComponent<LightningBeamEffect>().Play(poolManager, points);
            audioManager?.PlayLightning();
        }

        private EnemyBase FindNearestUnchained(Vector3 fromPos, List<EnemyBase> visited)
        {
            EnemyBase best = null;
            float bestSqr = chainRadius * chainRadius;
            var enemies = waveManager.ActiveEnemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase candidate = enemies[i];
                if (candidate == null || !candidate.IsAlive || visited.Contains(candidate)) continue;
                float sqr = ((Vector2)candidate.transform.position - (Vector2)fromPos).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }
            return best;
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            if (level % 2 == 1) maxChainTargets++;
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 4 (Polymorphism): Fires Frost Shards that deal damage and slow targets by 45%.
    /// </summary>
    public class FrostHero : HeroBase
    {
        private float slowFactor = 0.55f;
        private float slowDuration = 2.4f;

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary);

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.35f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                damage, 11.5f, ProjectileKind.FrostShard, 0f, slowFactor, slowDuration);
            audioManager?.PlayFrost();
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            slowDuration += 0.25f;
            slowFactor = Mathf.Max(0.35f, slowFactor - 0.03f);
        }
    }
}

using System;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using BastionCore.Strategies;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// OOP Abstraction, Inheritance & Strategy Pattern:
    /// Abstract base class for both MainTower and all HeroBase subclasses.
    /// Implements IUpgradeable and delegates target selection to ITargetingStrategy.
    /// Subclasses override PerformAttack(EnemyBase target) to define polymorphic combat attacks.
    /// </summary>
    public abstract class DefenderBase : MonoBehaviour, IUpgradeable
    {
        protected float damage = 12f;
        protected float fireRate = 1.4f;
        protected float attackRange = 4.5f;
        protected int level = 1;
        protected int maxLevel = 10;
        protected int baseUpgradeCost = 35;

        protected float attackCooldown;
        protected ITargetingStrategy targetingStrategy;
        protected int strategyIndex;

        protected WaveManager waveManager;
        protected ObjectPoolManager poolManager;
        protected EconomyManager economyManager;
        protected ProceduralAudioManager audioManager;
        protected FloatingTextManager floatingText;

        protected Transform turretPivot;
        protected SpriteRenderer bodyRenderer;

        private static readonly ITargetingStrategy[] AvailableStrategies =
        {
            new ClosestTargetStrategy(),
            new StrongestTargetStrategy(),
            new LowestHpTargetStrategy()
        };

        public abstract string DisplayName { get; }
        public abstract Color AccentColor { get; }
        public int Level => level;
        public int MaxLevel => maxLevel;
        public float Damage => damage;
        public float FireRate => fireRate;
        public float AttackRange => attackRange;
        public ITargetingStrategy TargetingStrategy => targetingStrategy;

        public event Action<DefenderBase> OnUpgraded;

        protected virtual void Awake()
        {
            strategyIndex = 0;
            targetingStrategy = AvailableStrategies[strategyIndex];
        }

        public void BindSystems(
            WaveManager waves,
            ObjectPoolManager pool,
            EconomyManager economy,
            ProceduralAudioManager audio,
            FloatingTextManager textMgr)
        {
            waveManager = waves;
            poolManager = pool;
            economyManager = economy;
            audioManager = audio;
            floatingText = textMgr;
        }

        protected virtual void Update()
        {
            if (waveManager == null || !CanAttackNow()) return;

            attackCooldown -= Time.deltaTime;

            // Hook for support subclasses (e.g., HealerHero healing wounded allies via IHealable)
            if (attackCooldown <= 0f && TryPerformSupportAction())
            {
                attackCooldown = 1f / Mathf.Max(0.15f, fireRate);
                return;
            }

            EnemyBase target = targetingStrategy.SelectTarget(transform.position, attackRange, waveManager.ActiveEnemies);

            if (target != null)
            {
                AimAt(target.transform.position);
                if (attackCooldown <= 0f)
                {
                    PerformAttack(target);
                    attackCooldown = 1f / Mathf.Max(0.15f, fireRate);
                }
            }
        }

        protected virtual bool TryPerformSupportAction() => false;

        protected virtual bool CanAttackNow() => waveManager.IsWaveInProgress;

        protected void AimAt(Vector3 worldPos)
        {
            if (turretPivot == null) return;
            Vector2 dir = (Vector2)(worldPos - turretPivot.position);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            turretPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>
        /// Abstract polymorphic combat method overridden by MainTower and each Hero subclass.
        /// </summary>
        protected abstract void PerformAttack(EnemyBase target);

        public void CycleTargetingStrategy()
        {
            strategyIndex = (strategyIndex + 1) % AvailableStrategies.Length;
            targetingStrategy = AvailableStrategies[strategyIndex];
            floatingText?.Show(transform.position + Vector3.up * 0.6f, $"Target: {targetingStrategy.StrategyName}", AccentColor, 2.8f, 0.85f);
        }

        public virtual int GetUpgradeCost()
        {
            return Mathf.RoundToInt(baseUpgradeCost * Mathf.Pow(1.45f, level - 1));
        }

        public virtual bool CanUpgrade()
        {
            return level < maxLevel && economyManager != null && economyManager.CanAfford(GetUpgradeCost());
        }

        public virtual bool TryUpgrade()
        {
            if (!CanUpgrade()) return false;

            int cost = GetUpgradeCost();
            if (!economyManager.TrySpendCoins(cost)) return false;

            level++;
            ApplyUpgradeBonuses();
            audioManager?.PlayUpgrade();
            floatingText?.Show(transform.position + Vector3.up * 0.7f, $"LV.{level}!", BastionPalette.GoldAccent, 3.4f, 0.9f);
            OnUpgraded?.Invoke(this);
            return true;
        }

        protected virtual void ApplyUpgradeBonuses()
        {
            damage = Mathf.Round(damage * 1.28f + 3f);
            fireRate *= 1.10f;
            attackRange += 0.28f;
        }

        public void ApplyStatRelic(float damageMult, float fireRateMult, float flatRangeBonus)
        {
            damage = Mathf.Round(damage * damageMult);
            fireRate *= fireRateMult;
            attackRange += flatRangeBonus;
            OnUpgraded?.Invoke(this);
        }

        public void ForceFreeLevelUp()
        {
            if (level >= maxLevel) return;
            level++;
            ApplyUpgradeBonuses();
            floatingText?.Show(transform.position + Vector3.up * 0.7f, $"ASCENDED LV.{level}!", BastionPalette.GoldAccent, 3.3f, 0.9f);
            OnUpgraded?.Invoke(this);
        }

        public virtual string GetUpgradeSummary()
        {
            if (level >= maxLevel) return "MAX LEVEL";
            return $"DMG {damage:0} -> {Mathf.Round(damage * 1.28f + 3f):0} | SPD {fireRate:0.0}/s | RNG {attackRange:0.0}";
        }
    }
}

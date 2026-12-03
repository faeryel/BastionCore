using System;
using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Combat
{
    public enum TowerStatType
    {
        Damage,
        FireRate,
        Range,
        MaxHealth
    }

    public class TowerUpgradeStat
    {
        public string Label { get; }
        public int StatLevel { get; private set; }
        public int MaxStatLevel { get; }
        public int BaseCost { get; }
        public float CostGrowth { get; }

        public TowerUpgradeStat(string label, int baseCost, float costGrowth = 1.42f, int maxStatLevel = 15)
        {
            Label = label;
            BaseCost = baseCost;
            CostGrowth = costGrowth;
            MaxStatLevel = maxStatLevel;
            StatLevel = 1;
        }

        public int GetCost() => Mathf.RoundToInt(BaseCost * Mathf.Pow(CostGrowth, StatLevel - 1));
        public bool IsMaxed => StatLevel >= MaxStatLevel;
        public void Increment() { if (!IsMaxed) StatLevel++; }
        public void Reset() => StatLevel = 1;
    }

    /// <summary>
    /// Central Bastion Tower:
    /// Inherits DefenderBase (auto-attack + IUpgradeable + ITargetingStrategy) and implements IDamageable.
    /// Uses Data Structure Dictionary&lt;TowerStatType, TowerUpgradeStat&gt; for modular stat upgrades.
    /// </summary>
    public class MainTower : DefenderBase, IDamageable, IHealable
    {
        private readonly Dictionary<TowerStatType, TowerUpgradeStat> upgradeStats = new Dictionary<TowerStatType, TowerUpgradeStat>();

        private float currentHealth = 150f;
        private float maxHealth = 150f;
        private float hitFlashTimer;
        private CameraFeedback cameraFeedback;
        private Transform coreCrystal;

        public float CollisionRadius => 0.85f;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f;
        public bool NeedsHealing => IsAlive && currentHealth < maxHealth - 0.5f;
        public override string DisplayName => "BASTION CORE";
        public override Color AccentColor => BastionPalette.TowerPrimary;

        public event Action<float, float> OnHealthChanged;
        public event Action OnTowerDestroyed;
        public event Action OnStatsChanged;

        protected override void Awake()
        {
            base.Awake();
            InitStatDictionary();
            BuildVisuals();
        }

        public void SetCameraFeedback(CameraFeedback camFeedback)
        {
            cameraFeedback = camFeedback;
        }

        private void InitStatDictionary()
        {
            upgradeStats[TowerStatType.Damage] = new TowerUpgradeStat("Attack DMG", 25, 1.40f);
            upgradeStats[TowerStatType.FireRate] = new TowerUpgradeStat("Attack SPD", 30, 1.45f);
            upgradeStats[TowerStatType.Range] = new TowerUpgradeStat("Attack RNG", 25, 1.38f);
            upgradeStats[TowerStatType.MaxHealth] = new TowerUpgradeStat("Max HP + Heal", 25, 1.35f);
        }

        public void ResetTower()
        {
            foreach (var stat in upgradeStats.Values)
            {
                stat.Reset();
            }

            level = 1;
            damage = 16f;
            fireRate = 1.5f;
            attackRange = 5.4f;
            maxHealth = 150f;
            currentHealth = maxHealth;
            attackCooldown = 0f;
            hitFlashTimer = 0f;

            if (bodyRenderer != null) bodyRenderer.color = Color.white;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnStatsChanged?.Invoke();
        }

        private void BuildVisuals()
        {
            bodyRenderer = gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = ProceduralSpriteFactory.GetMainTowerSprite();
            bodyRenderer.sortingOrder = 8;
            transform.localScale = Vector3.one * 1.15f;

            // Subtle rotating lumina sparkle halo in center
            var coreGo = new GameObject("CoreLuminaHalo");
            coreGo.transform.SetParent(transform, false);
            coreCrystal = coreGo.transform;
            var coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = ProceduralSpriteFactory.GetPixelRing("TowerHalo", 32, BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.65f), 0.80f, 0.96f);
            coreSr.sortingOrder = 9;
            coreGo.transform.localScale = Vector3.one * 0.75f;

            // Rotating gilded pixel-art barrel
            var pivotGo = new GameObject("TurretPivot");
            pivotGo.transform.SetParent(transform, false);
            turretPivot = pivotGo.transform;

            var barrelGo = new GameObject("Barrel");
            barrelGo.transform.SetParent(turretPivot, false);
            barrelGo.transform.localPosition = new Vector3(0.42f, 0f, 0f);
            var barrelSr = barrelGo.AddComponent<SpriteRenderer>();
            barrelSr.sprite = ProceduralSpriteFactory.GetTowerBarrelSprite();
            barrelSr.sortingOrder = 11;
            barrelGo.transform.localScale = Vector3.one * 0.85f;
        }

        public void ApplyRelicDamageBonus(float mult, float flatAdd)
        {
            damage = Mathf.Round(damage * mult + flatAdd);
            OnStatsChanged?.Invoke();
        }

        public void ApplyRelicHealthBonus(float extraMaxHp, float healFraction)
        {
            maxHealth += extraMaxHp;
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * healFraction);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnStatsChanged?.Invoke();
        }

        protected override void Update()
        {
            if (coreCrystal != null)
            {
                coreCrystal.Rotate(0f, 0f, 35f * Time.unscaledDeltaTime);
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                bodyRenderer.color = hitFlashTimer > 0f ? BastionPalette.DangerRed : Color.white;
            }

            if (IsAlive)
            {
                base.Update();
            }
        }

        protected override void PerformAttack(EnemyBase target)
        {
            if (poolManager == null || target == null) return;

            Vector3 spawnPos = turretPivot != null
                ? turretPivot.position + turretPivot.right * 0.65f
                : transform.position;

            GameObject projGo = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            projGo.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                damage, 12.5f, ProjectileKind.TowerBolt);

            audioManager?.PlayTowerShot();
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            hitFlashTimer = 0.14f;
            cameraFeedback?.Shake(0.18f, 0.22f);
            audioManager?.PlayTowerHit();
            floatingText?.Show(transform.position + Vector3.up * 0.9f, $"-{Mathf.RoundToInt(amount)}", BastionPalette.DangerRed, 3.3f, 0.75f);

            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (!IsAlive)
            {
                OnTowerDestroyed?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public TowerUpgradeStat GetStatInfo(TowerStatType statType)
        {
            return upgradeStats[statType];
        }

        public (string before, string after) GetStatBeforeAfter(TowerStatType statType)
        {
            TowerUpgradeStat stat = upgradeStats[statType];
            int nextLv = stat.StatLevel + 1;
            return statType switch
            {
                TowerStatType.Damage => ($"{damage:0}", $"{Mathf.Round(damage + 6f + nextLv * 1.5f):0}"),
                TowerStatType.FireRate => ($"{fireRate:0.0}/s", $"{fireRate + 0.25f:0.0}/s"),
                TowerStatType.Range => ($"{attackRange:0.0}m", $"{attackRange + 0.55f:0.0}m"),
                _ => ($"{maxHealth:0}", $"{maxHealth + 45f:0}")
            };
        }

        public bool TryUpgradeStat(TowerStatType statType)
        {
            if (!upgradeStats.TryGetValue(statType, out TowerUpgradeStat stat)) return false;
            if (stat.IsMaxed || economyManager == null) return false;

            int cost = stat.GetCost();
            if (!economyManager.TrySpendCoins(cost)) return false;

            stat.Increment();
            level++;

            switch (statType)
            {
                case TowerStatType.Damage:
                    damage = Mathf.Round(damage + 6f + stat.StatLevel * 1.5f);
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"DMG {damage:0}!", BastionPalette.TowerPrimary, 3.3f, 0.85f);
                    break;
                case TowerStatType.FireRate:
                    fireRate += 0.25f;
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"SPD {fireRate:0.0}/s!", BastionPalette.TowerPrimary, 3.3f, 0.85f);
                    break;
                case TowerStatType.Range:
                    attackRange += 0.55f;
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"RNG {attackRange:0.0}!", BastionPalette.TowerPrimary, 3.3f, 0.85f);
                    break;
                case TowerStatType.MaxHealth:
                    maxHealth += 45f;
                    currentHealth = Mathf.Min(maxHealth, currentHealth + 65f);
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"+45 MAX HP!", BastionPalette.SuccessGreen, 3.3f, 0.85f);
                    break;
            }

            audioManager?.PlayUpgrade();
            OnStatsChanged?.Invoke();
            return true;
        }
    }
}

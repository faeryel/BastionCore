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
        MaxHealth,
        Armor,
        Regen,
        Fortify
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

    // Central Bastion Monolith: Non-combat sanctuary core (implements IDamageable & IHealable). Heroes defend it.
    public class MainTower : DefenderBase, IDamageable, IHealable
    {
        private readonly Dictionary<TowerStatType, TowerUpgradeStat> upgradeStats = new Dictionary<TowerStatType, TowerUpgradeStat>();

        private float currentHealth = 150f;
        private float maxHealth = 150f;
        private float armorReduction = 0f;
        private float regenPerSecond = 0f;
        private float hitFlashTimer;
        private CameraFeedback cameraFeedback;
        private Transform coreCrystal;

        public float CollisionRadius => 0.85f;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float ArmorReduction => armorReduction;
        public float RegenPerSecond => regenPerSecond;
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
            upgradeStats[TowerStatType.MaxHealth] = new TowerUpgradeStat("Max HP + Heal", 25, 1.35f);
            upgradeStats[TowerStatType.Armor] = new TowerUpgradeStat("Bastion Armor", 30, 1.42f, 12);
            upgradeStats[TowerStatType.Regen] = new TowerUpgradeStat("Core Regen", 28, 1.40f);
            upgradeStats[TowerStatType.Fortify] = new TowerUpgradeStat("Sanctuary Repair", 22, 1.25f, 20);
        }

        public void ResetTower()
        {
            foreach (var stat in upgradeStats.Values)
            {
                stat.Reset();
            }

            level = 1;
            damage = 0f;
            fireRate = 0f;
            attackRange = 0f;
            maxHealth = 150f;
            currentHealth = maxHealth;
            armorReduction = 0f;
            regenPerSecond = 0f;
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
        }

        public void ApplyRelicArmorBonus(float extraArmor, float extraMaxHp)
        {
            armorReduction = Mathf.Clamp(armorReduction + extraArmor, 0f, 0.65f);
            if (extraMaxHp > 0f)
            {
                maxHealth += extraMaxHp;
                currentHealth = Mathf.Min(maxHealth, currentHealth + extraMaxHp);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }
            OnStatsChanged?.Invoke();
        }

        public void ApplyRelicRegenBonus(float extraRegen, float healFraction)
        {
            regenPerSecond += extraRegen;
            if (healFraction > 0f)
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * healFraction);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }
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

            // Passive Monolith HP regeneration (no auto-attack)
            if (IsAlive && regenPerSecond > 0f && currentHealth < maxHealth)
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth + regenPerSecond * Time.deltaTime);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }
        }

        protected override void PerformAttack(EnemyBase target)
        {
            // Monolith is a non-combat sanctuary core and does not fire projectiles.
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            float mitigated = amount * (1f - armorReduction);
            currentHealth = Mathf.Max(0f, currentHealth - mitigated);
            hitFlashTimer = 0.14f;
            cameraFeedback?.Shake(0.18f, 0.22f);
            audioManager?.PlayTowerHit();
            floatingText?.Show(transform.position + Vector3.up * 0.9f, $"-{Mathf.RoundToInt(mitigated)}", BastionPalette.DangerRed, 3.3f, 0.75f);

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
            return statType switch
            {
                TowerStatType.MaxHealth => ($"{maxHealth:0}", $"{maxHealth + 45f:0}"),
                TowerStatType.Armor => ($"{Mathf.RoundToInt(armorReduction * 100f)}%", $"{Mathf.RoundToInt(Mathf.Min(0.65f, armorReduction + 0.05f) * 100f)}%"),
                TowerStatType.Regen => ($"{regenPerSecond:0.0}/s", $"{regenPerSecond + 1.5f:0.0}/s"),
                _ => ($"{Mathf.CeilToInt(currentHealth)}/{maxHealth:0}", $"{Mathf.CeilToInt(Mathf.Min(maxHealth + 15f, currentHealth + 110f))}/{maxHealth + 15f:0}")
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
                case TowerStatType.MaxHealth:
                    maxHealth += 45f;
                    currentHealth = Mathf.Min(maxHealth, currentHealth + 65f);
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"+45 MAX HP!", BastionPalette.SuccessGreen, 3.3f, 0.85f);
                    break;
                case TowerStatType.Armor:
                    armorReduction = Mathf.Clamp(armorReduction + 0.05f, 0f, 0.65f);
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"ARMOR {Mathf.RoundToInt(armorReduction * 100f)}%!", BastionPalette.TowerPrimary, 3.3f, 0.85f);
                    break;
                case TowerStatType.Regen:
                    regenPerSecond += 1.5f;
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"REGEN {regenPerSecond:0.0}/s!", BastionPalette.SuccessGreen, 3.3f, 0.85f);
                    break;
                case TowerStatType.Fortify:
                    maxHealth += 15f;
                    currentHealth = Mathf.Min(maxHealth, currentHealth + 110f);
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                    floatingText?.Show(transform.position + Vector3.up * 1.0f, $"REPAIRED +110 HP!", BastionPalette.SuccessGreen, 3.3f, 0.85f);
                    break;
            }

            audioManager?.PlayUpgrade();
            OnStatsChanged?.Invoke();
            return true;
        }
    }
}

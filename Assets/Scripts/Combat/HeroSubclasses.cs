using System;
using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// OOP Multiple Interface Implementation (GI161 Week 3):
    /// HeroBase inherits DefenderBase (IUpgradeable) AND implements IDamageable!
    /// Heroes can be deployed anywhere on the battlefield, walk autonomously to engage/kite enemies,
    /// move to player right-click waypoints, and take damage from monsters.
    /// </summary>
    public abstract class HeroBase : DefenderBase, IDamageable
    {
        protected HeroCardData cardData;
        protected TextMeshPro levelBadge;
        protected GameObject hpBarRoot;
        protected Transform hpBarFill;

        protected float maxHealth = 95f;
        protected float currentHealth = 95f;
        protected float moveSpeed = 2.35f;
        protected float collisionRadius = 0.42f;

        private Vector3 moveDestination;
        private bool hasManualOrder;
        private float idlePhase;
        private float hitFlashTimer;
        private Vector3 lastPosition;

        public HeroCardData CardData => cardData;
        public override string DisplayName => cardData != null ? cardData.CardTitle : GetType().Name;
        public override Color AccentColor => cardData != null ? cardData.ThemeColor : BastionPalette.TowerPrimary;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f;
        public float CollisionRadius => collisionRadius;

        public event Action<HeroBase> OnHeroDefeated;
        public event Action<HeroBase> OnHeroHealthChanged;

        public virtual void InitializeHero(HeroCardData data)
        {
            cardData = data;
            damage = data.BaseDamage;
            fireRate = data.BaseFireRate;
            attackRange = data.BaseRange;
            baseUpgradeCost = Mathf.RoundToInt(data.CoinCost * 0.7f);
            level = 1;
            maxLevel = 8;

            ConfigureHeroVitals();
            currentHealth = maxHealth;
            moveDestination = transform.position;
            hasManualOrder = false;
            lastPosition = transform.position;
            idlePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            BuildHeroVisuals();
            UpdateLevelBadge();
            UpdateHealthBar();
        }

        protected virtual void ConfigureHeroVitals()
        {
            maxHealth = 100f;
            moveSpeed = 2.4f;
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

            // World-space Hero HP Bar above head
            hpBarRoot = new GameObject("HeroHpBar");
            hpBarRoot.transform.SetParent(transform, false);
            hpBarRoot.transform.localPosition = new Vector3(0f, 0.74f, 0f);

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(hpBarRoot.transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            bgSr.color = BastionPalette.OutlineDark;
            bgSr.sortingOrder = 27;
            bgGo.transform.localScale = new Vector3(0.84f, 0.12f, 1f);

            var fillPivot = new GameObject("FillPivot");
            fillPivot.transform.SetParent(hpBarRoot.transform, false);
            fillPivot.transform.localPosition = new Vector3(-0.39f, 0f, 0f);
            hpBarFill = fillPivot.transform;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillPivot.transform, false);
            fillGo.transform.localPosition = new Vector3(0.39f, 0f, 0f);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            fillSr.color = BastionPalette.SuccessGreen;
            fillSr.sortingOrder = 28;
            fillGo.transform.localScale = new Vector3(0.78f, 0.075f, 1f);

            // Clean world-space Lv badge beneath Hero
            var badgeGo = new GameObject("LevelBadge");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, -0.66f, 0f);
            levelBadge = badgeGo.AddComponent<TextMeshPro>();
            levelBadge.alignment = TextAlignmentOptions.Center;
            levelBadge.fontSize = 2.5f;
            levelBadge.fontStyle = FontStyles.Bold;
            levelBadge.color = BastionPalette.GoldAccent;
            levelBadge.sortingOrder = 30;
            levelBadge.rectTransform.sizeDelta = new Vector2(2.2f, 0.6f);
        }

        /// <summary>
        /// Commands this Hero to walk to a player-chosen battlefield destination (Right-Click move).
        /// </summary>
        public void CommandMoveTo(Vector3 targetPos)
        {
            moveDestination = ClampToArena(targetPos);
            hasManualOrder = true;
            floatingText?.Show(moveDestination + Vector3.up * 0.25f, "MOVE", AccentColor, 2.3f, 0.45f);
        }

        public void HealPercent(float fraction)
        {
            if (!IsAlive) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * fraction);
            UpdateHealthBar();
            OnHeroHealthChanged?.Invoke(this);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            hitFlashTimer = 0.12f;
            UpdateHealthBar();
            OnHeroHealthChanged?.Invoke(this);

            floatingText?.Show(transform.position + Vector3.up * 0.45f, $"-{Mathf.RoundToInt(amount)}", BastionPalette.DangerRed, 2.7f, 0.55f);

            if (!IsAlive)
            {
                floatingText?.Show(transform.position + Vector3.up * 0.6f, $"{DisplayName} FALLEN!", BastionPalette.DangerRed, 3.2f, 1.0f);
                OnHeroDefeated?.Invoke(this);
                Destroy(gameObject);
            }
        }

        protected override void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= dt;
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = hitFlashTimer > 0f ? BastionPalette.DangerRed : Color.white;
                }
            }

            UpdateMovement(dt);

            // Walk / idle squash-and-stretch animation
            float moved = Vector3.Distance(transform.position, lastPosition);
            bool isWalking = moved > 0.002f;
            lastPosition = transform.position;

            idlePhase += Time.unscaledDeltaTime * (isWalking ? 12f : 3.2f);
            if (bodyRenderer != null)
            {
                float scaleBoost = 1.08f + (level - 1) * 0.04f;
                float bob = 1f + Mathf.Sin(idlePhase) * (isWalking ? 0.065f : 0.03f);
                bodyRenderer.transform.localScale = new Vector3(scaleBoost * bob, scaleBoost / bob, 1f);
                if (!isWalking && turretPivot != null)
                {
                    bodyRenderer.flipX = turretPivot.right.x < 0f;
                }
            }

            base.Update();
        }

        private void UpdateMovement(float dt)
        {
            if (dt <= 0f) return;

            // 1. Player right-click move order takes priority
            if (hasManualOrder)
            {
                Vector3 toDest = moveDestination - transform.position;
                float dist = toDest.magnitude;
                if (dist <= 0.12f)
                {
                    transform.position = moveDestination;
                    hasManualOrder = false;
                }
                else
                {
                    Vector3 step = toDest.normalized * Mathf.Min(dist, moveSpeed * 1.35f * dt);
                    transform.position = ClampToArena(transform.position + step);
                    if (bodyRenderer != null && Mathf.Abs(step.x) > 0.001f)
                        bodyRenderer.flipX = step.x < 0f;
                }
                return;
            }

            // 2. Autonomous tactical combat movement (engage within range or gently kite away from melee threat)
            if (waveManager == null || !waveManager.IsWaveInProgress) return;

            EnemyBase nearest = FindNearestEnemy();
            if (nearest == null) return;

            Vector2 toEnemy = (Vector2)(nearest.transform.position - transform.position);
            float distToEnemy = toEnemy.magnitude;

            Vector2 desiredVelocity = Vector2.zero;
            float kiteDist = Mathf.Max(1.35f, attackRange * 0.36f);

            if (distToEnemy < kiteDist)
            {
                // Backpedal / strafe slightly to kite pursuing monsters
                Vector2 away = (-toEnemy).normalized;
                Vector2 tangent = new Vector2(-away.y, away.x) * 0.45f;
                desiredVelocity = (away + tangent).normalized * (moveSpeed * 0.72f);
            }
            else if (distToEnemy > attackRange * 0.92f)
            {
                // Walk closer to bring targets into attack range
                desiredVelocity = toEnemy.normalized * (moveSpeed * 0.85f);
            }

            if (desiredVelocity.sqrMagnitude > 0.001f)
            {
                Vector3 nextPos = ClampToArena(transform.position + (Vector3)(desiredVelocity * dt));
                transform.position = nextPos;
                if (bodyRenderer != null && Mathf.Abs(desiredVelocity.x) > 0.05f)
                    bodyRenderer.flipX = desiredVelocity.x < 0f;
            }
        }

        private EnemyBase FindNearestEnemy()
        {
            EnemyBase best = null;
            float bestSqr = float.MaxValue;
            var enemies = waveManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase e = enemies[i];
                if (e == null || !e.IsAlive) continue;
                float sqr = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = e;
                }
            }
            return best;
        }

        public static Vector3 ClampToArena(Vector3 pos)
        {
            pos.z = 0f;
            // Keep outside the Main Tower core body
            float distFromCenter = pos.magnitude;
            const float minTowerClearance = 1.45f;
            if (distFromCenter < minTowerClearance)
            {
                pos = (distFromCenter > 0.01f ? pos.normalized : Vector3.right) * minTowerClearance;
            }

            // Keep inside visible playable battlefield bounds
            pos.x = Mathf.Clamp(pos.x, -9.2f, 9.2f);
            pos.y = Mathf.Clamp(pos.y, -4.6f, 5.6f);
            return pos;
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            maxHealth = Mathf.Round(maxHealth * 1.22f + 15f);
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.45f);
            UpdateLevelBadge();
            UpdateHealthBar();
            OnHeroHealthChanged?.Invoke(this);
        }

        protected void UpdateLevelBadge()
        {
            if (levelBadge != null) levelBadge.text = $"Lv.{level}";
        }

        protected void UpdateHealthBar()
        {
            if (hpBarRoot == null || hpBarFill == null) return;
            float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            hpBarRoot.SetActive(ratio > 0f);
            hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
        }
    }

    public class ArcherHero : HeroBase
    {
        protected override void ConfigureHeroVitals()
        {
            maxHealth = 90f;
            moveSpeed = 2.75f;
        }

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

    public class MageHero : HeroBase
    {
        private float splashRadius = 1.65f;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 100f;
            moveSpeed = 2.25f;
        }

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

    public class LightningHero : HeroBase
    {
        private int maxChainTargets = 3;
        private float chainRadius = 3.2f;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 95f;
            moveSpeed = 2.45f;
        }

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

    public class FrostHero : HeroBase
    {
        private float slowFactor = 0.55f;
        private float slowDuration = 2.4f;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 135f; // Sturdy frontline porcelain warden!
            moveSpeed = 2.15f;
        }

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

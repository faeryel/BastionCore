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
    /// HeroBase inherits DefenderBase (IUpgradeable) AND implements both IDamageable and IHealable!
    /// Heroes can be deployed anywhere in the forest clearing, walk/kite dynamically,
    /// receive damage from monsters, and be healed by HealerHero via IHealable.
    /// </summary>
    public abstract class HeroBase : DefenderBase, IDamageable, IHealable
    {
        protected HeroCardData cardData;
        protected TextMeshPro levelBadge;
        protected GameObject hpBarRoot;
        protected Transform hpBarFill;

        protected float maxHealth = 95f;
        protected float currentHealth = 95f;
        protected float moveSpeed = 2.35f;
        protected float collisionRadius = 0.45f;

        protected Vector3 moveDestination;
        protected bool hasManualOrder;
        private float idlePhase;
        private float hitFlashTimer;
        private Vector3 lastPosition;
        private LineRenderer synergyTether;
        private float synergyCheckTimer;

        public const float SynergyRadius = 2.65f;
        public HeroCardData CardData => cardData;
        public override string DisplayName => cardData != null ? cardData.CardTitle : GetType().Name;
        public override Color AccentColor => cardData != null ? cardData.ThemeColor : BastionPalette.TowerPrimary;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f;
        public bool NeedsHealing => IsAlive && currentHealth < maxHealth - 0.5f;
        public float CollisionRadius => collisionRadius;
        public bool HasChromaBurnSynergy { get; private set; }
        public bool HasFrostShatterSynergy { get; private set; }
        public bool HasBulwarkSynergy { get; private set; }
        public string ActiveSynergySummary { get; private set; } = "";

        public int GetSellRefund() => cardData != null ? Mathf.Max(15, Mathf.RoundToInt(cardData.CoinCost * 0.70f)) : 30;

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
            bodyGo.transform.localScale = Vector3.one;

            var pivotGo = new GameObject("TurretPivot");
            pivotGo.transform.SetParent(transform, false);
            turretPivot = pivotGo.transform;

            // Compact world-space Hero HP Bar above head
            hpBarRoot = new GameObject("HeroHpBar");
            hpBarRoot.transform.SetParent(transform, false);
            hpBarRoot.transform.localPosition = new Vector3(0f, 0.78f, 0f);

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(hpBarRoot.transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            bgSr.color = BastionPalette.OutlineDark;
            bgSr.sortingOrder = 27;
            bgGo.transform.localScale = new Vector3(0.72f, 0.10f, 1f);

            var fillPivot = new GameObject("FillPivot");
            fillPivot.transform.SetParent(hpBarRoot.transform, false);
            fillPivot.transform.localPosition = new Vector3(-0.33f, 0f, 0f);
            hpBarFill = fillPivot.transform;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillPivot.transform, false);
            fillGo.transform.localPosition = new Vector3(0.33f, 0f, 0f);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            fillSr.color = BastionPalette.SuccessGreen;
            fillSr.sortingOrder = 28;
            fillGo.transform.localScale = new Vector3(0.66f, 0.065f, 1f);

            // Compact world-space Lv badge beneath Hero
            var badgeGo = new GameObject("LevelBadge");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, -0.74f, 0f);
            levelBadge = badgeGo.AddComponent<TextMeshPro>();
            levelBadge.alignment = TextAlignmentOptions.Center;
            levelBadge.fontSize = 2.0f;
            levelBadge.fontStyle = FontStyles.Bold;
            levelBadge.color = BastionPalette.GoldAccent;
            levelBadge.sortingOrder = 30;
            levelBadge.rectTransform.sizeDelta = new Vector2(2.0f, 0.5f);

            // Subtle glowing Synergy Combo Tether line (visible when paired with a nearby ally!)
            var tetherGo = new GameObject("SynergyTether");
            tetherGo.transform.SetParent(transform, false);
            synergyTether = tetherGo.AddComponent<LineRenderer>();
            synergyTether.useWorldSpace = true;
            synergyTether.positionCount = 2;
            synergyTether.startWidth = 0.055f;
            synergyTether.endWidth = 0.055f;
            synergyTether.sortingOrder = 9;
            synergyTether.material = new Material(Shader.Find("Sprites/Default"));
            synergyTether.enabled = false;
        }

        /// <summary>
        /// Syncs this Hero's stats to its shared Class Level (called on spawn and whenever the Class upgrades!).
        /// </summary>
        public void SyncToClassLevel(int targetLevel, bool showPopup = false)
        {
            while (level < targetLevel && level < maxLevel)
            {
                level++;
                ApplyUpgradeBonuses();
            }
            UpdateLevelBadge();
            UpdateHealthBar();
            if (showPopup)
            {
                floatingText?.Show(transform.position + Vector3.up * 0.7f, $"CLASS LV.{level}!", BastionPalette.GoldAccent, 3.0f, 0.85f);
            }
        }

        public void CommandMoveTo(Vector3 targetPos)
        {
            moveDestination = ClampToArena(targetPos);
            hasManualOrder = true;
            floatingText?.Show(moveDestination + Vector3.up * 0.25f, "MOVE", AccentColor, 2.3f, 0.45f);
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            UpdateHealthBar();
            OnHeroHealthChanged?.Invoke(this);
        }

        public void HealPercent(float fraction)
        {
            Heal(maxHealth * fraction);
        }

        public virtual void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            if (HasBulwarkSynergy) amount = Mathf.Max(1f, amount * 0.85f);

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            hitFlashTimer = 0.12f;
            UpdateHealthBar();
            OnHeroHealthChanged?.Invoke(this);

            floatingText?.Show(transform.position + Vector3.up * 0.55f, $"-{Mathf.RoundToInt(amount)}", BastionPalette.DangerRed, 2.7f, 0.55f);

            if (!IsAlive)
            {
                floatingText?.Show(transform.position + Vector3.up * 0.7f, $"{DisplayName} FALLEN!", BastionPalette.DangerRed, 3.2f, 1.0f);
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
            UpdateSynergyCombos(dt);

            float moved = Vector3.Distance(transform.position, lastPosition);
            bool isWalking = moved > 0.002f;
            lastPosition = transform.position;

            idlePhase += Time.unscaledDeltaTime * (isWalking ? 12f : 3.2f);
            if (bodyRenderer != null)
            {
                float scaleBoost = 1.0f + (level - 1) * 0.018f;
                float bob = 1f + Mathf.Sin(idlePhase) * (isWalking ? 0.055f : 0.025f);
                bodyRenderer.transform.localScale = new Vector3(scaleBoost * bob, scaleBoost / bob, 1f);
                if (!isWalking && turretPivot != null)
                {
                    bodyRenderer.flipX = turretPivot.right.x < 0f;
                }
            }

            base.Update();
        }

        protected virtual void UpdateMovement(float dt)
        {
            if (dt <= 0f) return;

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

            if (waveManager == null || !waveManager.IsWaveInProgress) return;

            EnemyBase nearest = FindNearestEnemy();
            if (nearest == null) return;

            Vector2 toEnemy = (Vector2)(nearest.transform.position - transform.position);
            float distToEnemy = toEnemy.magnitude;

            Vector2 desiredVelocity = Vector2.zero;
            if (IsMeleeInterceptor)
            {
                // Melee Tanks/Bruisers aggressively charge forward to intercept monsters before they reach allies!
                float desiredEngage = Mathf.Max(0.85f, attackRange * 0.55f);
                if (distToEnemy > desiredEngage)
                {
                    desiredVelocity = toEnemy.normalized * moveSpeed;
                }
            }
            else
            {
                float kiteDist = Mathf.Max(1.55f, attackRange * 0.36f);
                if (distToEnemy < kiteDist)
                {
                    Vector2 away = (-toEnemy).normalized;
                    Vector2 tangent = new Vector2(-away.y, away.x) * 0.45f;
                    desiredVelocity = (away + tangent).normalized * (moveSpeed * 0.72f);
                }
                else if (distToEnemy > attackRange * 0.92f)
                {
                    desiredVelocity = toEnemy.normalized * (moveSpeed * 0.85f);
                }
            }

            if (desiredVelocity.sqrMagnitude > 0.001f)
            {
                transform.position = ClampToArena(transform.position + (Vector3)(desiredVelocity * dt));
                if (bodyRenderer != null && Mathf.Abs(desiredVelocity.x) > 0.05f)
                    bodyRenderer.flipX = desiredVelocity.x < 0f;
            }
        }

        protected virtual bool IsMeleeInterceptor => false;

        protected EnemyBase FindNearestEnemy()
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
            float distFromCenter = pos.magnitude;
            const float minTowerClearance = 1.55f;
            if (distFromCenter < minTowerClearance)
            {
                pos = (distFromCenter > 0.01f ? pos.normalized : Vector3.right) * minTowerClearance;
            }

            pos.x = Mathf.Clamp(pos.x, -8.8f, 8.8f);
            pos.y = Mathf.Clamp(pos.y, -4.4f, 5.2f);
            return pos;
        }

        public virtual string GetLiveUpgradeBeforeAfter()
        {
            if (level >= maxLevel) return "CLASS MAX LEVEL";
            float nextDmg = Mathf.Round(damage * 1.28f + 3f);
            float nextSpd = fireRate * 1.10f;
            float nextRng = attackRange + 0.28f;
            float nextHp = Mathf.Round(maxHealth * 1.09f + 6f);
            if (this is PaladinHero) nextHp += 18f;
            else if (this is FrostHero) nextHp += 12f;

            return
                $"NEXT LV.{level} -> {level + 1} (ALL {DisplayName.ToUpper()}S):\n" +
                $"DMG {damage:0}-><color=#65B891>{nextDmg:0}</color>  •  SPD {fireRate:0.00}-><color=#65B891>{nextSpd:0.00}/s</color>\n" +
                $"HP {maxHealth:0}-><color=#65B891>{nextHp:0}</color>  •  RNG {attackRange:0.0}-><color=#65B891>{nextRng:0.0}m</color>";
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            // Flattened HP scaling (+9% + 6 HP/lvl) so Heroes stay killable in late waves (Wave 30-40+)
            maxHealth = Mathf.Round(maxHealth * 1.09f + 6f);
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.25f);
            UpdateLevelBadge();
            UpdateHealthBar();
            NotifyHealthChanged();
        }

        protected void UpdateLevelBadge()
        {
            if (levelBadge != null) levelBadge.text = $"Lv.{level}";
        }

        protected void NotifyHealthChanged() => OnHeroHealthChanged?.Invoke(this);

        protected void UpdateHealthBar()
        {
            if (hpBarRoot == null || hpBarFill == null) return;
            float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            hpBarRoot.SetActive(ratio > 0f);
            hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
        }

        /// <summary>
        /// Proximity Hero Synergy Combo System:
        /// - Chroma Infusion (Chroma Painter + nearby Attacker): +20% DMG & attacks inflict BURN DoT!
        /// - Frost Shatter (Frost Knight + Ranger/Clairvoyant/Chroma): +25% bonus DMG vs Slowed foes!
        /// - Bastion Bulwark (Bastion Vanguard + Cleric/Artisan): +15% bonus Armor!
        /// </summary>
        protected void UpdateSynergyCombos(float dt)
        {
            synergyCheckTimer -= dt;
            if (synergyCheckTimer > 0f) return;
            synergyCheckTimer = 0.20f;

            HasChromaBurnSynergy = false;
            HasFrostShatterSynergy = false;
            HasBulwarkSynergy = false;
            ActiveSynergySummary = "";

            if (waveManager == null || cardData == null)
            {
                if (synergyTether != null) synergyTether.enabled = false;
                return;
            }

            var allies = waveManager.GetActiveHeroes();
            HeroBase tetherPartner = null;
            Color tetherColor = BastionPalette.GoldAccent;
            HeroClassType myType = cardData.HeroType;
            bool iAmAttacker = myType != HeroClassType.Healer && myType != HeroClassType.Engineer;

            for (int i = 0; i < allies.Count; i++)
            {
                HeroBase ally = allies[i];
                if (ally == null || ally == this || !ally.IsAlive || ally.CardData == null) continue;
                if (Vector2.Distance(transform.position, ally.transform.position) > SynergyRadius) continue;

                HeroClassType allyType = ally.CardData.HeroType;

                // 1. Chroma Infusion: Chroma Painter paired with any Attacker
                if ((myType == HeroClassType.Mage && allyType != HeroClassType.Healer && allyType != HeroClassType.Engineer && allyType != HeroClassType.Mage)
                    || (iAmAttacker && myType != HeroClassType.Mage && allyType == HeroClassType.Mage))
                {
                    HasChromaBurnSynergy = true;
                    tetherPartner = ally;
                    tetherColor = BastionPalette.HeroMage;
                }

                // 2. Frost Shatter: Frost Knight paired with Ranger / Clairvoyant / Chroma Painter
                if ((myType == HeroClassType.Frost && (allyType == HeroClassType.Archer || allyType == HeroClassType.Lightning || allyType == HeroClassType.Mage))
                    || ((myType == HeroClassType.Archer || myType == HeroClassType.Lightning || myType == HeroClassType.Mage) && allyType == HeroClassType.Frost))
                {
                    HasFrostShatterSynergy = true;
                    if (tetherPartner == null) { tetherPartner = ally; tetherColor = BastionPalette.HeroFrost; }
                }

                // 3. Bastion Bulwark: Vanguard paired with Cleric or Artisan
                if (myType == HeroClassType.Paladin && (allyType == HeroClassType.Healer || allyType == HeroClassType.Engineer))
                {
                    HasBulwarkSynergy = true;
                    if (tetherPartner == null) { tetherPartner = ally; tetherColor = BastionPalette.SuccessGreen; }
                }
            }

            if (HasChromaBurnSynergy) ActiveSynergySummary = "CHROMA BURN (+20% DMG + Burn)";
            else if (HasFrostShatterSynergy) ActiveSynergySummary = "FROST SHATTER (+25% vs Slow)";
            else if (HasBulwarkSynergy) ActiveSynergySummary = "BASTION BULWARK (+15% Armor)";

            if (synergyTether != null)
            {
                if (tetherPartner != null)
                {
                    synergyTether.enabled = true;
                    synergyTether.SetPosition(0, transform.position);
                    synergyTether.SetPosition(1, tetherPartner.transform.position);
                    Color c = BastionPalette.WithAlpha(tetherColor, 0.52f);
                    synergyTether.startColor = c;
                    synergyTether.endColor = c;
                }
                else
                {
                    synergyTether.enabled = false;
                }
            }
        }

        protected float GetSynergyDamage(float baseDmg) => HasChromaBurnSynergy ? baseDmg * 1.20f : baseDmg;
        protected float GetSynergyBurnDps() => HasChromaBurnSynergy ? Mathf.Max(8f, damage * 0.45f) : 0f;
        protected float GetSynergyBurnDuration() => HasChromaBurnSynergy ? 2.5f : 0f;
        protected float GetSynergyShatterMult() => HasFrostShatterSynergy ? 1.25f : 1f;

        protected void ApplyDirectSynergyHit(EnemyBase enemy, float baseDmg)
        {
            if (enemy == null || !enemy.IsAlive) return;
            float dmg = GetSynergyDamage(baseDmg);
            if (HasFrostShatterSynergy && enemy.IsSlowed) dmg *= 1.25f;
            enemy.TakeDamage(Mathf.Round(dmg));
            if (HasChromaBurnSynergy && enemy.IsAlive)
            {
                enemy.ApplyBurn(GetSynergyBurnDps(), GetSynergyBurnDuration());
            }
        }
    }

    public class ArcherHero : HeroBase
    {
        protected override void ConfigureHeroVitals()
        {
            maxHealth = 65f;
            moveSpeed = 2.75f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Archer", BastionPalette.HeroArcher, BastionPalette.TowerSecondary);

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.45f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                GetSynergyDamage(damage), 15.5f, ProjectileKind.ArcherArrow,
                0f, 1f, 0f, GetSynergyBurnDps(), GetSynergyBurnDuration(), GetSynergyShatterMult());
            audioManager?.PlayArcherShot();
        }
    }

    public class MageHero : HeroBase
    {
        private float splashRadius = 1.65f;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 70f;
            moveSpeed = 2.25f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Mage", BastionPalette.HeroMage, BastionPalette.GoldAccent);

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.45f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                GetSynergyDamage(damage), 8.8f, ProjectileKind.MageOrb, splashRadius,
                1f, 0f, GetSynergyBurnDps(), GetSynergyBurnDuration(), GetSynergyShatterMult());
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
            maxHealth = 65f;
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
                    ApplyDirectSynergyHit(chained[i], damage * mult);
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
    /// Concrete Hero Subclass 4 (Melee Frost Bruiser — 310 HP + 15% Frost Armor):
    /// Charges enemies and sweeps a crystalline Frost Halberd cleave that damages & slows all nearby enemies by 45%!
    /// </summary>
    public class FrostHero : HeroBase
    {
        private const float FrostArmor = 0.10f;
        private float slowFactor = 0.55f;
        private float slowDuration = 2.6f;

        protected override bool IsMeleeInterceptor => true;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 165f;
            moveSpeed = 2.55f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary);

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(Mathf.Max(1f, amount * (1f - FrostArmor)));
        }

        protected override void PerformAttack(EnemyBase target)
        {
            if (waveManager == null || target == null) return;
            Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            if (bodyRenderer != null) bodyRenderer.flipX = dir.x < 0f;

            // Melee Ice Halberd Cleave hits all enemies within melee sweep radius
            float cleaveRadius = attackRange + 0.35f;
            List<EnemyBase> hits = new List<EnemyBase>();
            var enemies = waveManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase e = enemies[i];
                if (e != null && e.IsAlive && Vector2.Distance(transform.position, e.transform.position) <= cleaveRadius)
                {
                    hits.Add(e);
                }
            }

            for (int i = 0; i < hits.Count; i++)
            {
                ApplyDirectSynergyHit(hits[i], damage);
                if (hits[i].IsAlive) hits[i].ApplySlow(slowFactor, slowDuration);
            }

            if (poolManager != null && poolManager.HasPool(MeleeSlashEffect.PoolKey))
            {
                GameObject slash = poolManager.Spawn(MeleeSlashEffect.PoolKey, transform.position, Quaternion.identity);
                slash.GetComponent<MeleeSlashEffect>().Play(poolManager, transform.position, dir, attackRange, BastionPalette.HeroFrost, Color.white, "Slash_Frost");
            }
            audioManager?.PlayFrost();
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            maxHealth += 12f;
            currentHealth = Mathf.Min(maxHealth, currentHealth + 12f);
            slowDuration += 0.25f;
            slowFactor = Mathf.Max(0.35f, slowFactor - 0.03f);
            UpdateHealthBar();
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 6 (TRUE MELEE SHIELD TANK — aligned with GI161 Week 3 Paladin Lab!):
    /// Balanced 220 Base HP + 18% Shield Armor Reduction + Aggressive Melee Intercept + Wide Sword Cleave with Knockback.
    /// </summary>
    public class PaladinHero : HeroBase
    {
        private const float ShieldArmorReduction = 0.18f;

        protected override bool IsMeleeInterceptor => true;

        protected override void ConfigureHeroVitals()
        {
            maxHealth = 220f;
            moveSpeed = 2.65f;
            collisionRadius = 0.52f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Paladin", BastionPalette.HeroPaladin, BastionPalette.TowerSecondary);

        public override void TakeDamage(float amount)
        {
            float blocked = Mathf.Max(1f, amount * (1f - ShieldArmorReduction));
            base.TakeDamage(blocked);
        }

        protected override void PerformAttack(EnemyBase target)
        {
            if (waveManager == null || target == null) return;
            Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            if (bodyRenderer != null) bodyRenderer.flipX = dir.x < 0f;

            // Wide Melee Greatsword Cleave + gentle knockback to hold the frontline!
            float cleaveRadius = attackRange + 0.45f;
            List<EnemyBase> hits = new List<EnemyBase>();
            var enemies = waveManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase e = enemies[i];
                if (e != null && e.IsAlive && Vector2.Distance(transform.position, e.transform.position) <= cleaveRadius)
                {
                    hits.Add(e);
                }
            }

            for (int i = 0; i < hits.Count; i++)
            {
                EnemyBase hit = hits[i];
                ApplyDirectSynergyHit(hit, damage);
                // Knock non-boss monsters back slightly to protect backline
                if (!(hit is BossEnemy) && hit.IsAlive)
                {
                    Vector2 push = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
                    hit.transform.position += (Vector3)(push * 0.48f);
                }
            }

            if (poolManager != null && poolManager.HasPool(MeleeSlashEffect.PoolKey))
            {
                GameObject slash = poolManager.Spawn(MeleeSlashEffect.PoolKey, transform.position, Quaternion.identity);
                slash.GetComponent<MeleeSlashEffect>().Play(poolManager, transform.position, dir, attackRange, BastionPalette.GoldAccent, Color.white, "Slash_Paladin");
            }
            audioManager?.PlayTowerShot();
        }

        protected override void ApplyUpgradeBonuses()
        {
            base.ApplyUpgradeBonuses();
            maxHealth += 18f;
            currentHealth = Mathf.Min(maxHealth, currentHealth + 25f);
            UpdateHealthBar();
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 5 (Polymorphism + IHealable Interface from GI161 Week 3):
    /// Balanced Lumina Cleric heals wounded HeroBase allies within its 3.6m aura (does NOT repair the Monolith Base).
    /// When all nearby Heroes are at full HP, fires a modest radiant bolt at incoming enemies.
    /// </summary>
    public class HealerHero : HeroBase
    {
        protected override void ConfigureHeroVitals()
        {
            maxHealth = 65f;
            moveSpeed = 2.40f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Healer", BastionPalette.HeroHealer, BastionPalette.TowerSecondary);

        protected override bool TryPerformSupportAction()
        {
            if (waveManager == null) return false;

            IHealable mostWounded = null;
            Vector3 woundedPos = Vector3.zero;
            float lowestRatio = 0.995f;
            float sqrRange = attackRange * attackRange;

            // Heals wounded Heroes ONLY (cannot infinitely repair the Monolith — use Gadgets to protect your base!)
            var heroes = waveManager.GetActiveHeroes();
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroBase h = heroes[i];
                if (h == null || !h.NeedsHealing) continue;
                float sqr = ((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr <= sqrRange)
                {
                    float ratio = h.CurrentHealth / Mathf.Max(1f, h.MaxHealth);
                    if (ratio < lowestRatio)
                    {
                        lowestRatio = ratio;
                        mostWounded = h;
                        woundedPos = h.transform.position;
                    }
                }
            }

            if (mostWounded == null) return false;

            float healAmount = Mathf.Round(damage * 0.90f);
            mostWounded.Heal(healAmount);
            floatingText?.Show(woundedPos + Vector3.up * 0.7f, $"+{healAmount:0} HP", BastionPalette.HeroHealer, 2.8f, 0.70f);

            if (poolManager != null && poolManager.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ringGo = poolManager.Spawn(ExplosionRingEffect.PoolKey, woundedPos, Quaternion.identity);
                ringGo.GetComponent<ExplosionRingEffect>().Play(poolManager, 0.90f, BastionPalette.HeroHealer);
            }

            audioManager?.PlayCoin();
            return true;
        }

        public override string GetLiveUpgradeBeforeAfter()
        {
            if (level >= maxLevel) return "CLASS MAX LEVEL";
            float nextHeal = Mathf.Round(damage * 1.12f + 1.5f);
            float nextSpd = fireRate * 1.05f;
            float nextRng = attackRange + 0.12f;
            float nextHp = Mathf.Round(maxHealth * 1.08f + 4f);
            return
                $"NEXT LV.{level} -> {level + 1} (ALL {DisplayName.ToUpper()}S):\n" +
                $"HEAL {damage:0}-><color=#65B891>{nextHeal:0}</color>  •  SPD {fireRate:0.00}-><color=#65B891>{nextSpd:0.00}/s</color>\n" +
                $"HP {maxHealth:0}-><color=#65B891>{nextHp:0}</color>  •  RNG {attackRange:0.0}-><color=#65B891>{nextRng:0.0}m</color>";
        }

        protected override void ApplyUpgradeBonuses()
        {
            // Nerfed Healer scaling: modest +12% heal, +5% speed, +8% HP so stacked Healers don't grant immortality!
            damage = Mathf.Round(damage * 1.12f + 1.5f);
            fireRate *= 1.05f;
            attackRange += 0.12f;
            maxHealth = Mathf.Round(maxHealth * 1.08f + 4f);
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.25f);
            UpdateLevelBadge();
            UpdateHealthBar();
            NotifyHealthChanged();
        }

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.45f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                Mathf.Round(damage * 0.55f), 11.5f, ProjectileKind.TowerBolt);
            audioManager?.PlayFrost();
        }
    }

    /// <summary>
    /// Concrete Hero Subclass 7 (Dedicated Tower Repair Class — Interface Segregation with IHealable):
    /// Bastion Artisan repairs the Main Monolith Tower (MainTower : IHealable) while HealerHero mends Heroes!
    /// Automatically walks back into repair range when the Monolith is damaged (unless manually ordered).
    /// </summary>
    public class EngineerHero : HeroBase
    {
        protected override void ConfigureHeroVitals()
        {
            maxHealth = 75f;
            moveSpeed = 2.45f;
        }

        protected override Sprite CreateHeroSprite() =>
            ProceduralSpriteFactory.GetHeroSprite("Engineer", BastionPalette.HeroEngineer, BastionPalette.TowerSecondary);

        protected override void UpdateMovement(float dt)
        {
            // When Monolith is damaged and no manual Right-Click order is active, walk back to repair the Monolith!
            if (!hasManualOrder && waveManager != null && waveManager.Tower != null && waveManager.Tower.NeedsHealing)
            {
                Vector3 towerPos = waveManager.Tower.transform.position;
                Vector2 toTower = (Vector2)(towerPos - transform.position);
                float dist = toTower.magnitude;
                float desiredDist = Mathf.Max(1.95f, attackRange * 0.72f);
                if (dist > desiredDist)
                {
                    Vector2 step = toTower.normalized * (moveSpeed * dt);
                    transform.position = ClampToArena(transform.position + (Vector3)step);
                    if (bodyRenderer != null && Mathf.Abs(step.x) > 0.001f)
                        bodyRenderer.flipX = step.x < 0f;
                    return;
                }
            }

            base.UpdateMovement(dt);
        }

        protected override bool TryPerformSupportAction()
        {
            if (waveManager == null) return false;
            MainTower tower = waveManager.Tower;
            if (tower == null || !tower.NeedsHealing) return false;

            float dist = Vector2.Distance(transform.position, tower.transform.position);
            if (dist > attackRange + tower.CollisionRadius * 0.5f) return false;

            float repairAmount = Mathf.Round(damage);
            tower.Heal(repairAmount);
            floatingText?.Show(tower.transform.position + Vector3.up * 0.9f, $"+{repairAmount:0} REPAIR", BastionPalette.HeroEngineer, 2.9f, 0.75f);

            if (poolManager != null && poolManager.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ringGo = poolManager.Spawn(ExplosionRingEffect.PoolKey, tower.transform.position, Quaternion.identity);
                ringGo.GetComponent<ExplosionRingEffect>().Play(poolManager, 1.35f, BastionPalette.HeroEngineer);
            }

            audioManager?.PlayUpgrade();
            return true;
        }

        public override string GetLiveUpgradeBeforeAfter()
        {
            if (level >= maxLevel) return "CLASS MAX LEVEL";
            float nextRep = Mathf.Round(damage * 1.12f + 1.5f);
            float nextSpd = fireRate * 1.05f;
            float nextRng = attackRange + 0.12f;
            float nextHp = Mathf.Round(maxHealth * 1.08f + 5f);
            return
                $"NEXT LV.{level} -> {level + 1} (ALL {DisplayName.ToUpper()}S):\n" +
                $"REP {damage:0}-><color=#65B891>{nextRep:0}</color>  •  SPD {fireRate:0.00}-><color=#65B891>{nextSpd:0.00}/s</color>\n" +
                $"HP {maxHealth:0}-><color=#65B891>{nextHp:0}</color>  •  RNG {attackRange:0.0}-><color=#65B891>{nextRng:0.0}m</color>";
        }

        protected override void ApplyUpgradeBonuses()
        {
            // Balanced scaling (+12% repair, +5% speed, +8% HP) so Monolith stays defendable yet never immortal
            damage = Mathf.Round(damage * 1.12f + 1.5f);
            fireRate *= 1.05f;
            attackRange += 0.12f;
            maxHealth = Mathf.Round(maxHealth * 1.08f + 5f);
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.25f);
            UpdateLevelBadge();
            UpdateHealthBar();
            NotifyHealthChanged();
        }

        protected override void PerformAttack(EnemyBase target)
        {
            Vector3 spawnPos = turretPivot.position + turretPivot.right * 0.45f;
            GameObject proj = poolManager.Spawn(Projectile.PoolKey, spawnPos, Quaternion.identity);
            proj.GetComponent<Projectile>().Launch(
                poolManager, waveManager, audioManager, target,
                Mathf.Round(damage * 0.75f), 11.0f, ProjectileKind.TowerBolt);
            audioManager?.PlayTowerShot();
        }
    }
}

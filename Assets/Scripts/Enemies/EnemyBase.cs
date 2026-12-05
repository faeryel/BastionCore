using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Enemies
{
    /// <summary>
    /// OOP Abstraction, Encapsulation & Polymorphism:
    /// Abstract base class for all monsters implementing IDamageable.
    /// Prioritizes targeting & attacking living HeroBase units FIRST via IDamageable,
    /// then targets MainTower once no Heroes remain.
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        protected float currentHealth;
        protected float maxHealth;
        protected float baseMoveSpeed;
        protected float towerDamage;
        protected float heroMeleeCooldown = 0.85f;
        protected int coinReward;
        protected float hitRadius = 0.45f;

        protected SpriteRenderer bodyRenderer;
        protected Color baseTint = Color.white;
        protected Transform hpBarFill;
        protected GameObject hpBarRoot;

        protected MainTower targetTower;
        protected WaveManager waveManager;
        protected FloatingTextManager floatingText;
        protected ProceduralAudioManager audioManager;

        private float slowFactor = 1f;
        private float slowTimer;
        private float stunTimer;
        private float burnTimer;
        private float burnDps;
        private float burnTickAccum;
        private float hitFlashTimer;
        private float attackTimer;
        private float spawnAge;
        private Vector3 baseScale = Vector3.one;

        public abstract EnemyType EnemyKind { get; }
        public string PoolKey => $"Enemy_{EnemyKind}";
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f;
        public bool IsSlowed => slowTimer > 0f;
        public bool IsBurning => burnTimer > 0f;
        public bool IsStunned => stunTimer > 0f;
        public float HitRadius => hitRadius;
        public int CoinReward => coinReward;

        protected virtual void Awake()
        {
            EnsureVisuals();
        }

        public virtual void SetupReferences(MainTower tower, WaveManager manager, FloatingTextManager textMgr, ProceduralAudioManager audioMgr)
        {
            targetTower = tower;
            waveManager = manager;
            floatingText = textMgr;
            audioManager = audioMgr;
        }

        public virtual void Initialize(float healthMultiplier, float speedMultiplier, int waveNumber)
        {
            ConfigureBaseStats(waveNumber);
            maxHealth = Mathf.Round(maxHealth * healthMultiplier);
            currentHealth = maxHealth;
            // Scale monster damage nonlinearly in late waves (Wave 20–40+) so Heroes & Monolith face real danger!
            float lateDmgScale = 1f + Mathf.Pow(Mathf.Max(0, waveNumber - 5) / 12f, 1.45f) * 0.65f;
            towerDamage = Mathf.Round(towerDamage * lateDmgScale);
            baseMoveSpeed *= speedMultiplier;
            slowFactor = 1f;
            slowTimer = 0f;
            stunTimer = 0f;
            hitFlashTimer = 0f;
            attackTimer = 0f;
            spawnAge = 0f;

            EnsureVisuals();
            bodyRenderer.color = baseTint;
            bodyRenderer.transform.localScale = baseScale;
            transform.localScale = Vector3.one;
            UpdateHealthBar();
        }

        protected abstract void ConfigureBaseStats(int waveNumber);
        protected abstract Sprite CreateBodySprite();
        protected virtual float VisualScale => 1.0f;
        protected virtual float HpBarOffsetY => 0.65f;

        protected void EnsureVisuals()
        {
            if (bodyRenderer != null) return;

            var bodyGo = new GameObject("VisualBody");
            bodyGo.transform.SetParent(transform, false);
            bodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = CreateBodySprite();
            bodyRenderer.sortingOrder = 10;
            baseTint = Color.white;
            baseScale = Vector3.one * VisualScale;
            bodyGo.transform.localScale = baseScale;

            hpBarRoot = new GameObject("HpBar");
            hpBarRoot.transform.SetParent(transform, false);
            hpBarRoot.transform.localPosition = new Vector3(0f, HpBarOffsetY, 0f);

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(hpBarRoot.transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            bgSr.color = BastionPalette.OutlineDark;
            bgSr.sortingOrder = 25;
            bgGo.transform.localScale = new Vector3(0.76f, 0.11f, 1f);

            var fillPivot = new GameObject("FillPivot");
            fillPivot.transform.SetParent(hpBarRoot.transform, false);
            fillPivot.transform.localPosition = new Vector3(-0.35f, 0f, 0f);
            hpBarFill = fillPivot.transform;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillPivot.transform, false);
            fillGo.transform.localPosition = new Vector3(0.35f, 0f, 0f);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            fillSr.color = BastionPalette.DangerRed;
            fillSr.sortingOrder = 26;
            fillGo.transform.localScale = new Vector3(0.70f, 0.065f, 1f);
        }

        protected virtual void Update()
        {
            if (!IsAlive || targetTower == null || !targetTower.IsAlive) return;

            float dt = Time.deltaTime;
            spawnAge += dt;
            if (attackTimer > 0f) attackTimer -= dt;

            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                if (slowTimer <= 0f) slowFactor = 1f;
            }

            if (burnTimer > 0f)
            {
                burnTimer -= dt;
                burnTickAccum += dt;
                if (burnTickAccum >= 0.5f)
                {
                    burnTickAccum -= 0.5f;
                    float tickDmg = burnDps * 0.5f;
                    currentHealth = Mathf.Max(0f, currentHealth - tickDmg);
                    UpdateHealthBar();
                    floatingText?.Show(transform.position + Vector3.up * 0.25f, $"BURN {Mathf.RoundToInt(tickDmg)}", BastionPalette.HeroMage, 2.3f, 0.45f);
                    if (!IsAlive)
                    {
                        OnDefeated();
                        return;
                    }
                }
            }

            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                bodyRenderer.color = hitFlashTimer > 0f ? BastionPalette.HitFlash : BastionPalette.HeroLightning;
                if (hitFlashTimer > 0f) hitFlashTimer -= dt;
                return;
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= dt;
                bodyRenderer.color = hitFlashTimer > 0f
                    ? BastionPalette.HitFlash
                    : (slowTimer > 0f ? BastionPalette.SlowTint : baseTint);
            }
            else if (slowTimer > 0f)
            {
                bodyRenderer.color = BastionPalette.SlowTint;
            }
            else
            {
                bodyRenderer.color = baseTint;
            }

            float bob = 1f + Mathf.Sin(spawnAge * 7f) * 0.035f;
            bodyRenderer.transform.localScale = new Vector3(baseScale.x * bob, baseScale.y / bob, 1f);

            // Priority Target Acquisition:
            // 1. Active Taunt Beacon within taunt radius (pulls monsters off the Monolith!)
            // 2. Point-blank blocking Hero in melee collision range (only if Hero physically blocks them)
            // 3. Main Monolith Tower (default objective — player must use Gadgets & DPS to protect base!)
            IDamageable priorityTarget = AcquirePriorityTarget(out Vector3 targetPos, out float targetRadius, out bool isNonTowerTarget);
            if (priorityTarget == null || !priorityTarget.IsAlive) return;

            float distToTarget = Vector2.Distance(transform.position, targetPos);
            float engageDist = targetRadius + hitRadius;

            if (distToTarget > engageDist)
            {
                MoveBehavior(dt, targetPos);
            }
            else
            {
                if (isNonTowerTarget)
                {
                    OnAttackHero(priorityTarget, dt);
                }
                else
                {
                    OnReachTower(targetTower, dt);
                }
            }
        }

        protected float CurrentMoveSpeed => stunTimer > 0f ? 0f : baseMoveSpeed * slowFactor;

        public void ApplyStun(float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            stunTimer = Mathf.Max(stunTimer, duration);
            floatingText?.Show(transform.position + Vector3.up * 0.65f, "STUN!", BastionPalette.HeroLightning, 2.6f, 0.65f);
        }

        /// <summary>
        /// OOP Interface Polymorphism:
        /// 1. Active TauntBeacon (IDamageable) overrides aggro so players can pull waves off the Monolith.
        /// 2. Blocking HeroBase (IDamageable) ONLY if already in point-blank melee contact.
        /// 3. MainTower (default target).
        /// </summary>
        protected IDamageable AcquirePriorityTarget(out Vector3 targetPos, out float targetRadius, out bool isNonTowerTarget)
        {
            if (waveManager != null)
            {
                TauntBeacon beacon = waveManager.FindActiveTauntBeacon(transform.position);
                if (beacon != null && beacon.IsAlive)
                {
                    targetPos = beacon.transform.position;
                    targetRadius = beacon.CollisionRadius;
                    isNonTowerTarget = true;
                    return beacon;
                }

                // Only engage a Hero if the Hero is physically blocking in close melee contact
                var heroes = waveManager.GetActiveHeroes();
                HeroBase blockingHero = null;
                float bestSqr = float.MaxValue;

                for (int i = 0; i < heroes.Count; i++)
                {
                    HeroBase h = heroes[i];
                    if (h == null || !h.IsAlive || !h.gameObject.activeInHierarchy) continue;
                    float engageRange = h.CollisionRadius + hitRadius + 0.35f;
                    float sqr = ((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude;
                    if (sqr <= engageRange * engageRange && sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        blockingHero = h;
                    }
                }

                if (blockingHero != null)
                {
                    targetPos = blockingHero.transform.position;
                    targetRadius = blockingHero.CollisionRadius;
                    isNonTowerTarget = true;
                    return blockingHero;
                }
            }

            targetPos = targetTower.transform.position;
            targetRadius = targetTower.CollisionRadius;
            isNonTowerTarget = false;
            return targetTower;
        }

        protected virtual void MoveBehavior(float dt, Vector3 targetPos)
        {
            Vector2 dir = ((Vector2)targetPos - (Vector2)transform.position).normalized;
            transform.position += (Vector3)(dir * (CurrentMoveSpeed * dt));
            bodyRenderer.flipX = dir.x < 0f;
        }

        /// <summary>
        /// Polymorphic melee strike against a living Hero via IDamageable.
        /// </summary>
        protected virtual void OnAttackHero(IDamageable hero, float dt)
        {
            if (attackTimer > 0f) return;
            attackTimer = heroMeleeCooldown;
            hero.TakeDamage(towerDamage);
            audioManager?.PlayTowerHit();
        }

        protected virtual void OnReachTower(MainTower tower, float dt)
        {
            tower.TakeDamage(towerDamage);
            waveManager?.NotifyEnemyReachedTower(this);
        }

        public virtual void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            hitFlashTimer = 0.09f;
            UpdateHealthBar();

            floatingText?.Show(transform.position, Mathf.RoundToInt(amount).ToString(), BastionPalette.TextPrimary, 2.7f, 0.55f);

            if (!IsAlive)
            {
                OnDefeated();
            }
        }

        public void ApplySlow(float factor, float duration)
        {
            slowFactor = Mathf.Min(slowFactor, Mathf.Clamp(factor, 0.25f, 1f));
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyBurn(float dps, float duration)
        {
            burnDps = Mathf.Max(burnDps, dps);
            burnTimer = Mathf.Max(burnTimer, duration);
        }

        protected virtual void OnDefeated()
        {
            floatingText?.Show(transform.position + Vector3.up * 0.35f, $"+{coinReward}g", BastionPalette.GoldAccent, 3.0f, 0.75f);
            audioManager?.PlayCoin();
            waveManager?.NotifyEnemyKilled(this);
        }

        protected void UpdateHealthBar()
        {
            if (hpBarRoot == null || hpBarFill == null) return;
            float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            hpBarRoot.SetActive(ratio < 0.999f && ratio > 0f);
            hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
        }
    }
}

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
        private float hitFlashTimer;
        private float attackTimer;
        private float spawnAge;
        private Vector3 baseScale = Vector3.one;

        public abstract EnemyType EnemyKind { get; }
        public string PoolKey => $"Enemy_{EnemyKind}";
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f;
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
            baseMoveSpeed *= speedMultiplier;
            slowFactor = 1f;
            slowTimer = 0f;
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

            // Priority Target Acquisition: Heroes FIRST, MainTower SECOND!
            IDamageable priorityTarget = AcquirePriorityTarget(out Vector3 targetPos, out float targetRadius, out bool isHeroTarget);
            if (priorityTarget == null || !priorityTarget.IsAlive) return;

            float distToTarget = Vector2.Distance(transform.position, targetPos);
            float engageDist = targetRadius + hitRadius;

            if (distToTarget > engageDist)
            {
                MoveBehavior(dt, targetPos);
            }
            else
            {
                if (isHeroTarget)
                {
                    OnAttackHero(priorityTarget, dt);
                }
                else
                {
                    OnReachTower(targetTower, dt);
                }
            }
        }

        protected float CurrentMoveSpeed => baseMoveSpeed * slowFactor;

        /// <summary>
        /// OOP Interface Polymorphism:
        /// Returns the nearest living HeroBase as IDamageable FIRST; falls back to MainTower if no Heroes are alive.
        /// </summary>
        protected IDamageable AcquirePriorityTarget(out Vector3 targetPos, out float targetRadius, out bool isHeroTarget)
        {
            if (waveManager != null)
            {
                var heroes = waveManager.GetActiveHeroes();
                HeroBase closestHero = null;
                float bestSqr = float.MaxValue;

                for (int i = 0; i < heroes.Count; i++)
                {
                    HeroBase h = heroes[i];
                    if (h == null || !h.IsAlive || !h.gameObject.activeInHierarchy) continue;
                    float sqr = ((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        closestHero = h;
                    }
                }

                if (closestHero != null)
                {
                    targetPos = closestHero.transform.position;
                    targetRadius = closestHero.CollisionRadius;
                    isHeroTarget = true;
                    return closestHero;
                }
            }

            targetPos = targetTower.transform.position;
            targetRadius = targetTower.CollisionRadius;
            isHeroTarget = false;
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

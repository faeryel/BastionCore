using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Enemies
{
    public class GruntEnemy : EnemyBase
    {
        public override EnemyType EnemyKind => EnemyType.Grunt;
        protected override float VisualScale => 0.92f;
        protected override float HpBarOffsetY => 0.85f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 32f + waveNumber * 9f;
            baseMoveSpeed = 1.65f + Mathf.Min(waveNumber * 0.04f, 1.2f);
            towerDamage = 8f + waveNumber * 1.2f;
            heroMeleeCooldown = 0.85f;
            coinReward = 11 + waveNumber / 2;
            hitRadius = 0.36f;
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Grunt");
    }

    public class RunnerEnemy : EnemyBase
    {
        private float weavePhase;

        public override EnemyType EnemyKind => EnemyType.Runner;
        protected override float VisualScale => 0.90f;
        protected override float HpBarOffsetY => 0.82f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 20f + waveNumber * 5.5f;
            baseMoveSpeed = 2.65f + Mathf.Min(waveNumber * 0.06f, 1.6f);
            towerDamage = 6f + waveNumber * 0.9f;
            heroMeleeCooldown = 0.65f;
            coinReward = 14 + waveNumber / 2;
            hitRadius = 0.30f;
            weavePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Runner");

        protected override void MoveBehavior(float dt, Vector3 targetPos)
        {
            Vector2 toTarget = ((Vector2)targetPos - (Vector2)transform.position).normalized;
            Vector2 perp = new Vector2(-toTarget.y, toTarget.x);
            weavePhase += dt * 7.5f;
            Vector2 velocity = (toTarget + perp * (Mathf.Sin(weavePhase) * 0.45f)).normalized * CurrentMoveSpeed;
            transform.position += (Vector3)(velocity * dt);
            bodyRenderer.flipX = velocity.x < 0f;
        }
    }

    public class TankEnemy : EnemyBase
    {
        private const float ArmorReduction = 0.30f;

        public override EnemyType EnemyKind => EnemyType.Tank;
        protected override float VisualScale => 1.05f;
        protected override float HpBarOffsetY => 1.15f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 95f + waveNumber * 26f;
            baseMoveSpeed = 1.05f + Mathf.Min(waveNumber * 0.02f, 0.55f);
            towerDamage = 18f + waveNumber * 2.2f;
            heroMeleeCooldown = 1.15f;
            coinReward = 26 + waveNumber;
            hitRadius = 0.50f;
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Tank");

        public override void TakeDamage(float amount)
        {
            float mitigated = Mathf.Max(1f, amount * (1f - ArmorReduction));
            base.TakeDamage(mitigated);
        }
    }

    public class BossEnemy : EnemyBase
    {
        private float summonTimer;
        private float slamTimer;
        private int bossWave;
        private const float SummonCooldown = 5.5f;
        private const float SlamCooldown = 1.15f;

        public override EnemyType EnemyKind => EnemyType.Boss;
        protected override float VisualScale => 1.0f;
        protected override float HpBarOffsetY => 1.55f;
        public string BossTitle => $"WAVE {bossWave} — FALLEN FOREST MONARCH";

        protected override void ConfigureBaseStats(int waveNumber)
        {
            bossWave = waveNumber;
            maxHealth = 420f + waveNumber * 85f;
            baseMoveSpeed = 0.85f + Mathf.Min(waveNumber * 0.012f, 0.4f);
            towerDamage = 24f + waveNumber * 2.5f;
            heroMeleeCooldown = 1.05f;
            coinReward = 150 + waveNumber * 12;
            hitRadius = 0.85f;
            summonTimer = 3.0f;
            slamTimer = 0f;
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Boss");

        protected override void Update()
        {
            if (IsAlive && !IsStunned && waveManager != null && waveManager.IsWaveInProgress)
            {
                summonTimer -= Time.deltaTime;
                if (summonTimer <= 0f)
                {
                    summonTimer = SummonCooldown;
                    waveManager.SpawnBossMinions(transform.position, 2);
                    floatingText?.Show(transform.position + Vector3.up * 1.1f, "SUMMON!", BastionPalette.BossCrown, 3.4f, 0.9f);
                }
            }
            base.Update();
        }

        protected override void OnAttackHero(IDamageable hero, float dt)
        {
            slamTimer -= dt;
            if (slamTimer <= 0f)
            {
                slamTimer = SlamCooldown;
                hero.TakeDamage(towerDamage);
                floatingText?.Show(transform.position + Vector3.up * 0.9f, "PAINTRESS STRIKE!", BastionPalette.DangerRed, 3.4f, 0.8f);
            }
        }

        protected override void OnReachTower(MainTower tower, float dt)
        {
            slamTimer -= dt;
            if (slamTimer <= 0f)
            {
                slamTimer = SlamCooldown;
                tower.TakeDamage(towerDamage);
                floatingText?.Show(tower.transform.position + Vector3.up * 0.9f, "PAINTRESS SLAM!", BastionPalette.DangerRed, 3.6f, 0.85f);
            }
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            waveManager?.NotifyBossHealthChanged(this);
        }

        protected override void OnDefeated()
        {
            floatingText?.Show(transform.position + Vector3.up * 0.9f, $"BOSS SLAIN! +{coinReward}g", BastionPalette.GoldAccent, 4.0f, 1.3f);
            waveManager?.NotifyBossDefeated(this);
            base.OnDefeated();
        }
    }
}

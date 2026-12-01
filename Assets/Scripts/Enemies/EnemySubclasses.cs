using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Enemies
{
    /// <summary>
    /// Concrete Enemy Subclass 1: Chiaroscuro Nevron Fiend (balanced melee rusher).
    /// </summary>
    public class GruntEnemy : EnemyBase
    {
        public override EnemyType EnemyKind => EnemyType.Grunt;
        protected override float VisualScale => 1.0f;
        protected override float HpBarOffsetY => 0.65f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 32f + waveNumber * 9f;
            baseMoveSpeed = 1.65f + Mathf.Min(waveNumber * 0.04f, 1.2f);
            towerDamage = 8f + waveNumber * 1.2f;
            coinReward = 11 + waveNumber / 2;
            hitRadius = 0.36f;
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Grunt");
    }

    /// <summary>
    /// Concrete Enemy Subclass 2: Gilded Wraith Runner (fast evasive sine-wave weave).
    /// </summary>
    public class RunnerEnemy : EnemyBase
    {
        private float weavePhase;

        public override EnemyType EnemyKind => EnemyType.Runner;
        protected override float VisualScale => 0.95f;
        protected override float HpBarOffsetY => 0.62f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 20f + waveNumber * 5.5f;
            baseMoveSpeed = 2.65f + Mathf.Min(waveNumber * 0.06f, 1.6f);
            towerDamage = 6f + waveNumber * 0.9f;
            coinReward = 14 + waveNumber / 2;
            hitRadius = 0.30f;
            weavePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Runner");

        protected override void MoveBehavior(float dt)
        {
            Vector2 toTower = ((Vector2)targetTower.transform.position - (Vector2)transform.position).normalized;
            Vector2 perp = new Vector2(-toTower.y, toTower.x);
            weavePhase += dt * 7.5f;
            Vector2 velocity = (toTower + perp * (Mathf.Sin(weavePhase) * 0.45f)).normalized * CurrentMoveSpeed;
            transform.position += (Vector3)(velocity * dt);
            bodyRenderer.flipX = velocity.x < 0f;
        }
    }

    /// <summary>
    /// Concrete Enemy Subclass 3: Obsidian Monolith Tank (overrides TakeDamage with 30% armor mitigation).
    /// </summary>
    public class TankEnemy : EnemyBase
    {
        private const float ArmorReduction = 0.30f;

        public override EnemyType EnemyKind => EnemyType.Tank;
        protected override float VisualScale => 1.25f;
        protected override float HpBarOffsetY => 0.80f;

        protected override void ConfigureBaseStats(int waveNumber)
        {
            maxHealth = 95f + waveNumber * 26f;
            baseMoveSpeed = 1.05f + Mathf.Min(waveNumber * 0.02f, 0.55f);
            towerDamage = 18f + waveNumber * 2.2f;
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

    /// <summary>
    /// Concrete Enemy Subclass 4: Paintress Sovereign Boss (spawns every 10 waves!).
    /// Overrides MoveBehavior (summons Nevron minions), TakeDamage (Boss HP bar), and OnReachTower (siege slams).
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        private float summonTimer;
        private float slamTimer;
        private int bossWave;
        private const float SummonCooldown = 5.5f;
        private const float SlamCooldown = 1.15f;

        public override EnemyType EnemyKind => EnemyType.Boss;
        protected override float VisualScale => 1.55f;
        protected override float HpBarOffsetY => 1.25f;
        public string BossTitle => $"WAVE {bossWave} — PAINTRESS SOVEREIGN";

        protected override void ConfigureBaseStats(int waveNumber)
        {
            bossWave = waveNumber;
            maxHealth = 420f + waveNumber * 85f;
            baseMoveSpeed = 0.85f + Mathf.Min(waveNumber * 0.012f, 0.4f);
            towerDamage = 24f + waveNumber * 2.5f;
            coinReward = 150 + waveNumber * 12;
            hitRadius = 0.85f;
            summonTimer = 3.0f;
            slamTimer = 0f;
        }

        protected override Sprite CreateBodySprite() => ProceduralSpriteFactory.GetEnemySprite("Boss");

        protected override void MoveBehavior(float dt)
        {
            float distToTower = Vector2.Distance(transform.position, targetTower.transform.position);
            if (distToTower > targetTower.CollisionRadius + hitRadius * 0.95f)
            {
                Vector2 dir = ((Vector2)targetTower.transform.position - (Vector2)transform.position).normalized;
                transform.position += (Vector3)(dir * (CurrentMoveSpeed * dt));
                bodyRenderer.flipX = dir.x < 0f;
            }

            summonTimer -= dt;
            if (summonTimer <= 0f)
            {
                summonTimer = SummonCooldown;
                waveManager?.SpawnBossMinions(transform.position, 2);
                floatingText?.Show(transform.position + Vector3.up * 1.1f, "SUMMON!", BastionPalette.BossCrown, 3.4f, 0.9f);
            }
        }

        protected override void OnReachTower(Combat.MainTower tower, float dt)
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

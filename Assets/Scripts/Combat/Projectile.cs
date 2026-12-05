using System.Collections.Generic;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Combat
{
    public enum ProjectileKind
    {
        TowerBolt,
        ArcherArrow,
        MageOrb,
        FrostShard
    }

    /// <summary>
    /// Pooled combat projectile supporting Single-Target, AoE Splash (Mage), and Slow Debuff (Frost).
    /// Recycled via ObjectPoolManager (Dictionary&lt;string, Queue&lt;GameObject&gt;&gt;).
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public const string PoolKey = "CombatProjectile";

        private ObjectPoolManager poolManager;
        private WaveManager waveManager;
        private ProceduralAudioManager audioManager;
        private SpriteRenderer spriteRenderer;

        private EnemyBase target;
        private Vector3 lastTargetPos;
        private float damage;
        private float speed;
        private float splashRadius;
        private float slowFactor;
        private float slowDuration;
        private float burnDps;
        private float burnDuration;
        private float shatterMult;
        private float lifetime;
        private ProjectileKind kind;

        private void Awake()
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 20;
        }

        public void Launch(
            ObjectPoolManager pool,
            WaveManager waves,
            ProceduralAudioManager audio,
            EnemyBase targetEnemy,
            float dmg,
            float moveSpeed,
            ProjectileKind projKind,
            float aoeRadius = 0f,
            float slowAmt = 1f,
            float slowDur = 0f,
            float chromaBurnDps = 0f,
            float chromaBurnDur = 0f,
            float frostShatterMult = 1f)
        {
            poolManager = pool;
            waveManager = waves;
            audioManager = audio;
            target = targetEnemy;
            lastTargetPos = targetEnemy != null ? targetEnemy.transform.position : transform.position + Vector3.right;
            damage = dmg;
            speed = moveSpeed;
            kind = projKind;
            splashRadius = aoeRadius;
            slowFactor = slowAmt;
            slowDuration = slowDur;
            burnDps = chromaBurnDps;
            burnDuration = chromaBurnDur;
            shatterMult = frostShatterMult;
            lifetime = 3.5f;

            ApplyVisualStyle(projKind);
        }

        private void ApplyVisualStyle(ProjectileKind projKind)
        {
            switch (projKind)
            {
                case ProjectileKind.ArcherArrow:
                    spriteRenderer.sprite = ProceduralSpriteFactory.GetProjectileSprite("Arrow", BastionPalette.HeroArcher, BastionPalette.TowerSecondary);
                    transform.localScale = Vector3.one * 0.9f;
                    break;
                case ProjectileKind.MageOrb:
                    spriteRenderer.sprite = ProceduralSpriteFactory.GetProjectileSprite("MageOrb", BastionPalette.HeroMage, BastionPalette.GoldAccent);
                    transform.localScale = Vector3.one * 0.95f;
                    break;
                case ProjectileKind.FrostShard:
                    spriteRenderer.sprite = ProceduralSpriteFactory.GetProjectileSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary);
                    transform.localScale = Vector3.one * 0.95f;
                    break;
                default:
                    spriteRenderer.sprite = ProceduralSpriteFactory.GetProjectileSprite("TowerBolt", BastionPalette.TowerCore, BastionPalette.TowerSecondary);
                    transform.localScale = Vector3.one * 0.85f;
                    break;
            }
            spriteRenderer.color = Color.white;
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Despawn();
                return;
            }

            if (target != null && target.IsAlive && target.gameObject.activeInHierarchy)
            {
                lastTargetPos = target.transform.position;
            }

            Vector3 toTarget = lastTargetPos - transform.position;
            float dist = toTarget.magnitude;
            float step = speed * Time.deltaTime;

            if (dist > 0.001f)
            {
                float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (dist <= step + 0.18f)
            {
                OnImpact(lastTargetPos);
                Despawn();
                return;
            }

            transform.position += toTarget.normalized * step;
        }

        private void OnImpact(Vector3 impactPos)
        {
            if (splashRadius > 0.05f && waveManager != null)
            {
                // AoE splash damage (MageHero)
                var enemies = waveManager.ActiveEnemies;
                // Copy snapshot since TakeDamage may remove dead enemies from ActiveEnemies
                List<EnemyBase> hits = new List<EnemyBase>();
                float sqrRad = splashRadius * splashRadius;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyBase e = enemies[i];
                    if (e != null && e.IsAlive && ((Vector2)e.transform.position - (Vector2)impactPos).sqrMagnitude <= sqrRad)
                    {
                        hits.Add(e);
                    }
                }
                for (int i = 0; i < hits.Count; i++)
                {
                    float finalDmg = (shatterMult > 1.01f && hits[i].IsSlowed) ? damage * shatterMult : damage;
                    hits[i].TakeDamage(finalDmg);
                    if (slowDuration > 0f) hits[i].ApplySlow(slowFactor, slowDuration);
                    if (burnDuration > 0f && hits[i].IsAlive) hits[i].ApplyBurn(burnDps, burnDuration);
                }

                SpawnSplashRing(impactPos, splashRadius);
                audioManager?.PlayMageExplosion();
            }
            else if (target != null && target.IsAlive && target.gameObject.activeInHierarchy)
            {
                float finalDmg = (shatterMult > 1.01f && target.IsSlowed) ? damage * shatterMult : damage;
                target.TakeDamage(finalDmg);
                if (slowDuration > 0f)
                {
                    target.ApplySlow(slowFactor, slowDuration);
                }
                if (burnDuration > 0f && target.IsAlive)
                {
                    target.ApplyBurn(burnDps, burnDuration);
                }
            }
        }

        private void SpawnSplashRing(Vector3 pos, float radius)
        {
            if (poolManager == null) return;
            GameObject ringGo = poolManager.Spawn(ExplosionRingEffect.PoolKey, pos, Quaternion.identity);
            ringGo.GetComponent<ExplosionRingEffect>().Play(poolManager, radius, BastionPalette.HeroMage);
        }

        private void Despawn()
        {
            target = null;
            if (poolManager != null)
            {
                poolManager.Despawn(PoolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Pooled expanding AoE ring feedback for MageHero explosions.
    /// </summary>
    public class ExplosionRingEffect : MonoBehaviour
    {
        public const string PoolKey = "ExplosionRing";
        private ObjectPoolManager poolManager;
        private SpriteRenderer sr;
        private float elapsed;
        private float duration = 0.28f;
        private float targetDiameter;
        private Color baseColor;

        private void Awake()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetPixelRing("AoE_Ring_PA", 64, Color.white, 0.78f, 0.98f);
            sr.sortingOrder = 18;
        }

        public void Play(ObjectPoolManager pool, float radius, Color tint)
        {
            poolManager = pool;
            targetDiameter = radius * 2f;
            baseColor = tint;
            elapsed = 0f;
            transform.localScale = Vector3.one * 0.2f;
            sr.color = tint;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.one * Mathf.Lerp(0.25f, targetDiameter, ease);
            sr.color = BastionPalette.WithAlpha(baseColor, (1f - t) * 0.85f);

            if (elapsed >= duration)
            {
                poolManager.Despawn(PoolKey, gameObject);
            }
        }
    }

    /// <summary>
    /// Pooled jagged chain-lightning visual rendered with LineRenderer for LightningHero.
    /// </summary>
    public class LightningBeamEffect : MonoBehaviour
    {
        public const string PoolKey = "LightningBeam";
        private ObjectPoolManager poolManager;
        private LineRenderer line;
        private float elapsed;
        private float duration = 0.18f;

        private void Awake()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.startWidth = 0.14f;
            line.endWidth = 0.08f;
            line.sortingOrder = 22;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            line.material = new Material(shader);
            line.startColor = BastionPalette.HeroLightning;
            line.endColor = BastionPalette.TowerSecondary;
        }

        public void Play(ObjectPoolManager pool, List<Vector3> chainPoints)
        {
            poolManager = pool;
            elapsed = 0f;

            // Subdivide each segment with slight jagged offsets for electric feel
            List<Vector3> jagged = new List<Vector3>();
            for (int i = 0; i < chainPoints.Count - 1; i++)
            {
                Vector3 a = chainPoints[i];
                Vector3 b = chainPoints[i + 1];
                jagged.Add(a);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 perp = Vector3.Cross((b - a).normalized, Vector3.forward);
                jagged.Add(mid + perp * Random.Range(-0.22f, 0.22f));
            }
            if (chainPoints.Count > 0) jagged.Add(chainPoints[chainPoints.Count - 1]);

            line.positionCount = jagged.Count;
            for (int i = 0; i < jagged.Count; i++)
            {
                line.SetPosition(i, jagged[i]);
            }
            line.startColor = BastionPalette.HeroLightning;
            line.endColor = BastionPalette.TowerSecondary;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / duration);
            line.startColor = BastionPalette.WithAlpha(BastionPalette.HeroLightning, alpha);
            line.endColor = BastionPalette.WithAlpha(BastionPalette.TowerSecondary, alpha);

            if (elapsed >= duration)
            {
                poolManager.Despawn(PoolKey, gameObject);
            }
        }
    }

    /// <summary>
    /// Pooled crisp crescent sword/halberd cleave arc for Melee Heroes (PaladinHero & FrostHero).
    /// </summary>
    public class MeleeSlashEffect : MonoBehaviour
    {
        public const string PoolKey = "MeleeSlash";
        private ObjectPoolManager poolManager;
        private SpriteRenderer sr;
        private float elapsed;
        private float duration = 0.20f;
        private Color baseColor;

        private void Awake()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 23;
        }

        public void Play(ObjectPoolManager pool, Vector3 origin, Vector2 direction, float range, Color outerColor, Color coreColor, string spriteKey)
        {
            poolManager = pool;
            elapsed = 0f;
            baseColor = Color.white;
            sr.sprite = ProceduralSpriteFactory.GetMeleeSlashSprite(spriteKey, outerColor, coreColor);
            sr.color = baseColor;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.position = origin + (Vector3)(direction.normalized * (range * 0.45f));
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = Vector3.one * Mathf.Max(1.1f, range * 0.95f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            sr.color = BastionPalette.WithAlpha(baseColor, 1f - t * t);
            transform.localScale += Vector3.one * (Time.deltaTime * 1.4f);

            if (elapsed >= duration)
            {
                poolManager.Despawn(PoolKey, gameObject);
            }
        }
    }
}

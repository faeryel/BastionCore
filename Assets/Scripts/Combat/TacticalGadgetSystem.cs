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
    public enum GadgetType
    {
        Bomb,
        Frost,
        Stun,
        Taunt
    }

    /// <summary>
    /// Deployable Taunt Beacon spawned by TauntGadget:
    /// Implements IDamageable so monsters forced to aggro the beacon can attack and destroy it,
    /// pulling pressure away from the Main Monolith during critical waves!
    /// </summary>
    public class TauntBeacon : MonoBehaviour, IDamageable
    {
        private float currentHealth;
        private float maxHealth;
        private float remainingLifetime;
        private float tauntRadius;
        private float pulseTimer;

        private Transform hpBarFill;
        private GameObject hpBarRoot;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer ringRenderer;
        private ObjectPoolManager poolManager;
        private FloatingTextManager floatingText;
        private Action<TauntBeacon> onExpired;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => currentHealth > 0f && remainingLifetime > 0f;
        public float TauntRadius => tauntRadius;
        public float CollisionRadius => 0.45f;

        public void Initialize(
            float hp,
            float duration,
            float radius,
            ObjectPoolManager pools,
            FloatingTextManager textMgr,
            Action<TauntBeacon> expiredCallback)
        {
            maxHealth = hp;
            currentHealth = hp;
            remainingLifetime = duration;
            tauntRadius = radius;
            poolManager = pools;
            floatingText = textMgr;
            onExpired = expiredCallback;
            pulseTimer = 0.25f;

            BuildVisuals();
            UpdateHealthBar();
        }

        private void BuildVisuals()
        {
            var bodyGo = new GameObject("BeaconBody");
            bodyGo.transform.SetParent(transform, false);
            bodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = ProceduralSpriteFactory.GetTauntBeaconSprite();
            bodyRenderer.sortingOrder = 13;

            var ringGo = new GameObject("TauntAura");
            ringGo.transform.SetParent(transform, false);
            ringRenderer = ringGo.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = ProceduralSpriteFactory.GetPixelRing("TauntAuraRing", 64, BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.38f), 0.90f, 0.99f);
            ringRenderer.sortingOrder = 4;
            ringGo.transform.localScale = Vector3.one * (tauntRadius * 2f);

            hpBarRoot = new GameObject("BeaconHpBar");
            hpBarRoot.transform.SetParent(transform, false);
            hpBarRoot.transform.localPosition = new Vector3(0f, 0.72f, 0f);

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(hpBarRoot.transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            bgSr.color = BastionPalette.OutlineDark;
            bgSr.sortingOrder = 27;
            bgGo.transform.localScale = new Vector3(0.76f, 0.10f, 1f);

            var fillPivot = new GameObject("FillPivot");
            fillPivot.transform.SetParent(hpBarRoot.transform, false);
            fillPivot.transform.localPosition = new Vector3(-0.35f, 0f, 0f);
            hpBarFill = fillPivot.transform;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillPivot.transform, false);
            fillGo.transform.localPosition = new Vector3(0.35f, 0f, 0f);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            fillSr.color = BastionPalette.GoldAccent;
            fillSr.sortingOrder = 28;
            fillGo.transform.localScale = new Vector3(0.70f, 0.065f, 1f);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            UpdateHealthBar();
            if (currentHealth <= 0f)
            {
                Expire();
            }
        }

        private void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            remainingLifetime -= dt;
            pulseTimer -= dt;

            if (bodyRenderer != null)
            {
                float bob = 1f + Mathf.Sin(Time.time * 8f) * 0.05f;
                bodyRenderer.transform.localScale = new Vector3(bob, 1f / bob, 1f);
            }

            if (pulseTimer <= 0f)
            {
                pulseTimer = 1.15f;
                if (poolManager != null && poolManager.HasPool(ExplosionRingEffect.PoolKey))
                {
                    GameObject ringGo = poolManager.Spawn(ExplosionRingEffect.PoolKey, transform.position, Quaternion.identity);
                    ringGo.GetComponent<ExplosionRingEffect>().Play(poolManager, tauntRadius * 0.65f, BastionPalette.GoldAccent);
                }
            }

            if (remainingLifetime <= 0f)
            {
                Expire();
            }
        }

        private void Expire()
        {
            remainingLifetime = 0f;
            currentHealth = 0f;
            floatingText?.Show(transform.position + Vector3.up * 0.5f, "TAUNT ENDED", BastionPalette.TextMuted, 2.3f, 0.65f);
            onExpired?.Invoke(this);
            Destroy(gameObject);
        }

        private void UpdateHealthBar()
        {
            if (hpBarFill == null) return;
            float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
        }
    }

    /// <summary>
    /// OOP Polymorphism & Command Pattern (GI161):
    /// Abstract TacticalGadget base class; concrete subclasses override Execute() to deliver
    /// Bomb AoE, Frost Freeze, Stun Pulse, and Taunt Beacon battlefield abilities.
    /// </summary>
    public abstract class TacticalGadget
    {
        public abstract GadgetType Kind { get; }
        public abstract string DisplayName { get; }
        public abstract string ShortName { get; }
        public abstract string HotkeyLabel { get; }
        public abstract string Description { get; }
        public abstract int CoinCost { get; }
        public abstract float EffectRadius { get; }
        public abstract Color AccentColor { get; }

        public int Charges { get; private set; }
        public int MaxCharges { get; } = 5;

        public bool HasCharges => Charges > 0;
        public bool CanBuy(EconomyManager economy) => Charges < MaxCharges && economy != null && economy.CanAfford(CoinCost);

        public void SetCharges(int amount) => Charges = Mathf.Clamp(amount, 0, MaxCharges);
        public void AddCharge(int delta = 1) => Charges = Mathf.Clamp(Charges + delta, 0, MaxCharges);

        public bool TryPurchase(EconomyManager economy)
        {
            if (!CanBuy(economy)) return false;
            if (!economy.TrySpendCoins(CoinCost)) return false;
            Charges++;
            return true;
        }

        public bool TryConsumeAndExecute(
            Vector3 targetPos,
            WaveManager waves,
            ObjectPoolManager pools,
            ProceduralAudioManager audio,
            FloatingTextManager floatingText,
            CameraFeedback cameraFeedback)
        {
            if (!HasCharges) return false;
            Charges--;
            Execute(targetPos, waves, pools, audio, floatingText, cameraFeedback);
            return true;
        }

        protected abstract void Execute(
            Vector3 targetPos,
            WaveManager waves,
            ObjectPoolManager pools,
            ProceduralAudioManager audio,
            FloatingTextManager floatingText,
            CameraFeedback cameraFeedback);
    }

    public sealed class BombGadget : TacticalGadget
    {
        public override GadgetType Kind => GadgetType.Bomb;
        public override string DisplayName => "Arcane Bomb";
        public override string ShortName => "BOMB";
        public override string HotkeyLabel => "Q";
        public override string Description => "Heavy wave-scaled AoE blast + knockback.";
        public override int CoinCost => 35;
        public override float EffectRadius => 2.65f;
        public override Color AccentColor => BastionPalette.HeroMage;

        protected override void Execute(
            Vector3 targetPos, WaveManager waves, ObjectPoolManager pools,
            ProceduralAudioManager audio, FloatingTextManager floatingText, CameraFeedback cameraFeedback)
        {
            int wave = Mathf.Max(1, waves.CurrentWave);
            float dmg = 75f + wave * 18f;
            var snapshot = new List<EnemyBase>(waves.ActiveEnemies);

            int hitCount = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase e = snapshot[i];
                if (e == null || !e.IsAlive) continue;
                float dist = Vector2.Distance(targetPos, e.transform.position);
                if (dist <= EffectRadius)
                {
                    e.TakeDamage(dmg);
                    if (e.IsAlive && !(e is BossEnemy))
                    {
                        Vector2 push = ((Vector2)e.transform.position - (Vector2)targetPos);
                        push = push.sqrMagnitude > 0.001f ? push.normalized : Vector2.up;
                        e.transform.position += (Vector3)(push * 0.95f);
                    }
                    hitCount++;
                }
            }

            if (pools != null && pools.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ring = pools.Spawn(ExplosionRingEffect.PoolKey, targetPos, Quaternion.identity);
                ring.GetComponent<ExplosionRingEffect>().Play(pools, EffectRadius, AccentColor);
            }

            floatingText?.Show(targetPos + Vector3.up * 0.55f, hitCount > 0 ? $"BOOM! x{hitCount}" : "BOOM!", AccentColor, 3.6f, 0.9f);
            audio?.PlayMageExplosion();
            cameraFeedback?.Shake(0.24f, 0.38f);
        }
    }

    public sealed class FrostGadget : TacticalGadget
    {
        public override GadgetType Kind => GadgetType.Frost;
        public override string DisplayName => "Frost Nova";
        public override string ShortName => "FROST";
        public override string HotkeyLabel => "W";
        public override string Description => "80% Freeze Slow for 4.5s in a wide zone.";
        public override int CoinCost => 30;
        public override float EffectRadius => 3.35f;
        public override Color AccentColor => BastionPalette.HeroFrost;

        protected override void Execute(
            Vector3 targetPos, WaveManager waves, ObjectPoolManager pools,
            ProceduralAudioManager audio, FloatingTextManager floatingText, CameraFeedback cameraFeedback)
        {
            int wave = Mathf.Max(1, waves.CurrentWave);
            float dmg = 18f + wave * 4f;
            var snapshot = new List<EnemyBase>(waves.ActiveEnemies);

            int hitCount = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase e = snapshot[i];
                if (e == null || !e.IsAlive) continue;
                if (Vector2.Distance(targetPos, e.transform.position) <= EffectRadius)
                {
                    e.ApplySlow(0.20f, 4.5f);
                    e.TakeDamage(dmg);
                    hitCount++;
                }
            }

            if (pools != null && pools.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ring = pools.Spawn(ExplosionRingEffect.PoolKey, targetPos, Quaternion.identity);
                ring.GetComponent<ExplosionRingEffect>().Play(pools, EffectRadius, AccentColor);
            }

            floatingText?.Show(targetPos + Vector3.up * 0.55f, hitCount > 0 ? $"FROZEN! x{hitCount}" : "FROST NOVA!", AccentColor, 3.4f, 0.9f);
            audio?.PlayFrost();
        }
    }

    public sealed class StunGadget : TacticalGadget
    {
        public override GadgetType Kind => GadgetType.Stun;
        public override string DisplayName => "Stun Pulse";
        public override string ShortName => "STUN";
        public override string HotkeyLabel => "E";
        public override string Description => "Hard-stuns all monsters for 2.8s (Boss 1.2s).";
        public override int CoinCost => 40;
        public override float EffectRadius => 2.85f;
        public override Color AccentColor => BastionPalette.HeroLightning;

        protected override void Execute(
            Vector3 targetPos, WaveManager waves, ObjectPoolManager pools,
            ProceduralAudioManager audio, FloatingTextManager floatingText, CameraFeedback cameraFeedback)
        {
            var snapshot = new List<EnemyBase>(waves.ActiveEnemies);
            int hitCount = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase e = snapshot[i];
                if (e == null || !e.IsAlive) continue;
                if (Vector2.Distance(targetPos, e.transform.position) <= EffectRadius)
                {
                    float dur = e is BossEnemy ? 1.25f : 2.85f;
                    e.ApplyStun(dur);
                    hitCount++;
                }
            }

            if (pools != null && pools.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ring = pools.Spawn(ExplosionRingEffect.PoolKey, targetPos, Quaternion.identity);
                ring.GetComponent<ExplosionRingEffect>().Play(pools, EffectRadius, AccentColor);
            }

            floatingText?.Show(targetPos + Vector3.up * 0.55f, hitCount > 0 ? $"STUNNED! x{hitCount}" : "STUN PULSE!", AccentColor, 3.5f, 0.9f);
            audio?.PlayLightning();
            cameraFeedback?.Shake(0.16f, 0.24f);
        }
    }

    public sealed class TauntGadget : TacticalGadget
    {
        public override GadgetType Kind => GadgetType.Taunt;
        public override string DisplayName => "Taunt Beacon";
        public override string ShortName => "TAUNT";
        public override string HotkeyLabel => "T";
        public override string Description => "Plants a 6s decoy pulling monsters off your Monolith!";
        public override int CoinCost => 35;
        public override float EffectRadius => 4.85f;
        public override Color AccentColor => BastionPalette.GoldAccent;

        protected override void Execute(
            Vector3 targetPos, WaveManager waves, ObjectPoolManager pools,
            ProceduralAudioManager audio, FloatingTextManager floatingText, CameraFeedback cameraFeedback)
        {
            int wave = Mathf.Max(1, waves.CurrentWave);
            float beaconHp = 190f + wave * 28f;
            waves.SpawnTauntBeacon(targetPos, beaconHp, 6.0f, EffectRadius);

            if (pools != null && pools.HasPool(ExplosionRingEffect.PoolKey))
            {
                GameObject ring = pools.Spawn(ExplosionRingEffect.PoolKey, targetPos, Quaternion.identity);
                ring.GetComponent<ExplosionRingEffect>().Play(pools, EffectRadius * 0.75f, AccentColor);
            }

            floatingText?.Show(targetPos + Vector3.up * 0.65f, "TAUNT BEACON!", AccentColor, 3.5f, 0.95f);
            audio?.PlayUpgrade();
        }
    }

    /// <summary>
    /// Data Structure: Dictionary&lt;GadgetType, TacticalGadget&gt; + Observer Event.
    /// Manages player gadget inventory, purchases in Post-Wave Shop, and live combat execution.
    /// </summary>
    public class TacticalGadgetManager
    {
        private readonly Dictionary<GadgetType, TacticalGadget> gadgets = new Dictionary<GadgetType, TacticalGadget>();
        private readonly List<TacticalGadget> orderedGadgets = new List<TacticalGadget>();

        public IReadOnlyList<TacticalGadget> AllGadgets => orderedGadgets;
        public event Action OnGadgetsChanged;

        public void Initialize()
        {
            gadgets.Clear();
            orderedGadgets.Clear();

            Register(new BombGadget());
            Register(new FrostGadget());
            Register(new StunGadget());
            Register(new TauntGadget());
        }

        private void Register(TacticalGadget gadget)
        {
            gadgets[gadget.Kind] = gadget;
            orderedGadgets.Add(gadget);
        }

        public void ResetForNewRun()
        {
            if (gadgets.Count == 0) Initialize();
            // Give players 1 Bomb + 1 Taunt starter charges so they can immediately test tactical play on Wave 1!
            gadgets[GadgetType.Bomb].SetCharges(1);
            gadgets[GadgetType.Frost].SetCharges(0);
            gadgets[GadgetType.Stun].SetCharges(0);
            gadgets[GadgetType.Taunt].SetCharges(1);
            OnGadgetsChanged?.Invoke();
        }

        public TacticalGadget GetGadget(GadgetType kind)
        {
            if (gadgets.Count == 0) Initialize();
            return gadgets[kind];
        }

        public bool TryBuyGadget(GadgetType kind, EconomyManager economy)
        {
            if (!gadgets.TryGetValue(kind, out TacticalGadget g)) return false;
            if (!g.TryPurchase(economy)) return false;
            OnGadgetsChanged?.Invoke();
            return true;
        }

        public bool TryUseGadget(
            GadgetType kind,
            Vector3 worldPos,
            WaveManager waves,
            ObjectPoolManager pools,
            ProceduralAudioManager audio,
            FloatingTextManager floatingText,
            CameraFeedback cameraFeedback)
        {
            if (!gadgets.TryGetValue(kind, out TacticalGadget g)) return false;
            if (!g.TryConsumeAndExecute(worldPos, waves, pools, audio, floatingText, cameraFeedback)) return false;
            OnGadgetsChanged?.Invoke();
            return true;
        }
    }
}

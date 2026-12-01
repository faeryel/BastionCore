using System;
using System.Collections.Generic;
using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Enemies
{
    /// <summary>
    /// Data Structure Core:
    /// Uses Queue&lt;EnemySpawnEntry&gt; (FIFO) to schedule and dequeue enemy waves dynamically,
    /// and List&lt;EnemyBase&gt; to track living enemies for defender targeting strategies.
    /// Every 10th wave enqueues a BossEnemy!
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        private readonly Queue<EnemySpawnEntry> spawnQueue = new Queue<EnemySpawnEntry>();
        private readonly List<EnemyBase> activeEnemies = new List<EnemyBase>();
        private readonly List<TauntBeacon> activeTauntBeacons = new List<TauntBeacon>();
        private Func<IReadOnlyList<HeroBase>> heroRosterProvider;
        private static readonly List<HeroBase> EmptyHeroes = new List<HeroBase>();

        private ObjectPoolManager poolManager;
        private EconomyManager economyManager;
        private MainTower mainTower;
        private FloatingTextManager floatingText;
        private ProceduralAudioManager audioManager;
        private CameraFeedback cameraFeedback;

        private int currentWave;
        private int totalEnemiesInCurrentWave;
        private float spawnTimer;
        private bool waveInProgress;
        private float spawnRadius = 8.8f;
        private BossEnemy activeBoss;

        public int CurrentWave => currentWave;
        public bool IsWaveInProgress => waveInProgress;
        public int RemainingToSpawn => spawnQueue.Count;
        public int ActiveEnemyCount => activeEnemies.Count;
        public int TotalRemainingInWave => spawnQueue.Count + activeEnemies.Count;
        public int TotalEnemiesInCurrentWave => Mathf.Max(1, totalEnemiesInCurrentWave);
        public IReadOnlyList<EnemyBase> ActiveEnemies => activeEnemies;
        public BossEnemy ActiveBoss => activeBoss;
        public MainTower Tower => mainTower;

        public void BindHeroRosterProvider(Func<IReadOnlyList<HeroBase>> provider)
        {
            heroRosterProvider = provider;
        }

        public IReadOnlyList<HeroBase> GetActiveHeroes()
        {
            return heroRosterProvider != null ? heroRosterProvider() : EmptyHeroes;
        }

        public TauntBeacon SpawnTauntBeacon(Vector3 position, float hp, float duration, float radius)
        {
            var go = new GameObject("TauntBeacon");
            go.transform.position = HeroBase.ClampToArena(position);
            var beacon = go.AddComponent<TauntBeacon>();
            beacon.Initialize(hp, duration, radius, poolManager, floatingText, b => activeTauntBeacons.Remove(b));
            activeTauntBeacons.Add(beacon);
            return beacon;
        }

        public TauntBeacon FindActiveTauntBeacon(Vector3 enemyPosition)
        {
            TauntBeacon best = null;
            float bestDist = float.MaxValue;
            for (int i = activeTauntBeacons.Count - 1; i >= 0; i--)
            {
                TauntBeacon b = activeTauntBeacons[i];
                if (b == null || !b.IsAlive)
                {
                    activeTauntBeacons.RemoveAt(i);
                    continue;
                }
                float d = Vector2.Distance(enemyPosition, b.transform.position);
                if (d <= b.TauntRadius && d < bestDist)
                {
                    bestDist = d;
                    best = b;
                }
            }
            return best;
        }

        public void ClearTauntBeacons()
        {
            for (int i = activeTauntBeacons.Count - 1; i >= 0; i--)
            {
                if (activeTauntBeacons[i] != null) Destroy(activeTauntBeacons[i].gameObject);
            }
            activeTauntBeacons.Clear();
        }

        public event Action<int, bool> OnWaveStarted;
        public event Action<int> OnWaveCompleted;
        public event Action<int> OnRemainingEnemiesChanged;
        public event Action<BossEnemy> OnBossSpawned;
        public event Action<BossEnemy> OnBossHealthChanged;
        public event Action OnBossDefeated;

        public void Initialize(
            ObjectPoolManager pool,
            EconomyManager economy,
            MainTower tower,
            FloatingTextManager textMgr,
            ProceduralAudioManager audioMgr,
            CameraFeedback camFeedback,
            float arenaSpawnRadius = 8.8f)
        {
            poolManager = pool;
            economyManager = economy;
            mainTower = tower;
            floatingText = textMgr;
            audioManager = audioMgr;
            cameraFeedback = camFeedback;
            spawnRadius = arenaSpawnRadius;

            RegisterEnemyPools();
        }

        private void RegisterEnemyPools()
        {
            poolManager.RegisterPool("Enemy_Grunt", () => CreateEnemyInstance<GruntEnemy>("GruntEnemy"), 16);
            poolManager.RegisterPool("Enemy_Runner", () => CreateEnemyInstance<RunnerEnemy>("RunnerEnemy"), 12);
            poolManager.RegisterPool("Enemy_Tank", () => CreateEnemyInstance<TankEnemy>("TankEnemy"), 8);
            poolManager.RegisterPool("Enemy_Boss", () => CreateEnemyInstance<BossEnemy>("BossEnemy"), 2);
        }

        private GameObject CreateEnemyInstance<T>(string name) where T : EnemyBase
        {
            var go = new GameObject(name);
            var enemy = go.AddComponent<T>();
            enemy.SetupReferences(mainTower, this, floatingText, audioManager);
            return go;
        }

        public void ResetAllWaves()
        {
            ClearActiveEnemies();
            ClearTauntBeacons();
            spawnQueue.Clear();
            currentWave = 0;
            waveInProgress = false;
            activeBoss = null;
            OnBossDefeated?.Invoke();
            OnRemainingEnemiesChanged?.Invoke(0);
        }

        public void ClearActiveEnemies()
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyBase enemy = activeEnemies[i];
                if (enemy != null)
                {
                    poolManager.Despawn(enemy.PoolKey, enemy.gameObject);
                }
            }
            activeEnemies.Clear();
            activeBoss = null;
        }

        public void StartNextWave()
        {
            if (waveInProgress) return;

            currentWave++;
            bool isBossWave = (currentWave % 10 == 0);
            BuildWaveQueue(currentWave, isBossWave);
            totalEnemiesInCurrentWave = spawnQueue.Count;

            waveInProgress = true;
            spawnTimer = 0.35f;

            OnWaveStarted?.Invoke(currentWave, isBossWave);
            OnRemainingEnemiesChanged?.Invoke(TotalRemainingInWave);

            if (isBossWave)
            {
                audioManager?.PlayBossWarning();
                cameraFeedback?.Shake(0.28f, 0.45f);
            }
        }

        /// <summary>
        /// Populates Queue&lt;EnemySpawnEntry&gt; with progressive wave composition and scaling.
        /// Every 10 waves spawns a BossEnemy with guards.
        /// </summary>
        private void BuildWaveQueue(int wave, bool isBossWave)
        {
            spawnQueue.Clear();

            float hpMult = 1f + (wave - 1) * 0.14f + Mathf.Pow(wave / 10f, 1.35f) * 0.25f;
            float spdMult = 1f + Mathf.Min((wave - 1) * 0.02f, 0.55f);
            int totalEnemies = 6 + wave * 3;
            float baseInterval = Mathf.Max(0.28f, 1.05f - wave * 0.032f);

            if (isBossWave)
            {
                // Spawn Boss early with dramatic entrance, followed by escort wave
                spawnQueue.Enqueue(new EnemySpawnEntry(EnemyType.Boss, 0.6f, hpMult, spdMult));
                totalEnemies = Mathf.Max(8, totalEnemies / 2);
            }

            for (int i = 0; i < totalEnemies; i++)
            {
                EnemyType chosen = PickEnemyTypeForWave(wave, i);
                float jitterDelay = baseInterval * UnityEngine.Random.Range(0.75f, 1.25f);
                spawnQueue.Enqueue(new EnemySpawnEntry(chosen, jitterDelay, hpMult, spdMult));
            }
        }

        private EnemyType PickEnemyTypeForWave(int wave, int index)
        {
            float roll = UnityEngine.Random.value;

            if (wave >= 4 && roll < Mathf.Min(0.18f + (wave - 4) * 0.02f, 0.32f))
                return EnemyType.Tank;

            if (wave >= 2 && roll < Mathf.Min(0.42f + (wave - 2) * 0.03f, 0.62f))
                return EnemyType.Runner;

            return EnemyType.Grunt;
        }

        private void Update()
        {
            if (!waveInProgress) return;

            if (spawnQueue.Count > 0)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    EnemySpawnEntry next = spawnQueue.Dequeue();
                    SpawnEnemy(next, GetRandomPerimeterPosition());
                    spawnTimer = next.Delay;
                }
            }
            else if (activeEnemies.Count == 0)
            {
                waveInProgress = false;
                economyManager?.UpdateBestWave(currentWave);
                int waveClearBonus = 20 + currentWave * 5;
                economyManager?.AddCoins(waveClearBonus);
                floatingText?.Show(Vector3.up * 1.4f, $"WAVE CLEAR! +{waveClearBonus}g", BastionPalette.SuccessGreen, 3.6f, 1.15f);
                OnWaveCompleted?.Invoke(currentWave);
            }
        }

        public void SpawnBossMinions(Vector3 bossPos, int count)
        {
            if (!waveInProgress) return;
            float hpMult = 1f + (currentWave - 1) * 0.10f;
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 1.25f;
                SpawnEnemy(new EnemySpawnEntry(EnemyType.Grunt, 0f, hpMult, 1.1f), bossPos + (Vector3)offset);
            }
        }

        private void SpawnEnemy(EnemySpawnEntry entry, Vector3 spawnPos)
        {
            string poolKey = $"Enemy_{entry.Type}";
            GameObject go = poolManager.Spawn(poolKey, spawnPos, Quaternion.identity);
            var enemy = go.GetComponent<EnemyBase>();
            enemy.SetupReferences(mainTower, this, floatingText, audioManager);
            enemy.Initialize(entry.HealthMultiplier, entry.SpeedMultiplier, currentWave);

            activeEnemies.Add(enemy);
            OnRemainingEnemiesChanged?.Invoke(TotalRemainingInWave);

            if (enemy is BossEnemy boss)
            {
                activeBoss = boss;
                OnBossSpawned?.Invoke(boss);
            }
        }

        private Vector3 GetRandomPerimeterPosition()
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            // Slightly elliptical to match 16:9 aspect ratio so enemies enter smoothly from all edges
            float x = Mathf.Cos(angle) * (spawnRadius * 1.38f);
            float y = Mathf.Sin(angle) * (spawnRadius * 0.88f);
            return new Vector3(x, y, 0f);
        }

        public void NotifyEnemyKilled(EnemyBase enemy)
        {
            if (activeEnemies.Remove(enemy))
            {
                economyManager?.AddKillCoins(enemy.CoinReward);
                economyManager?.RecordKill();
                poolManager.Despawn(enemy.PoolKey, enemy.gameObject);
                OnRemainingEnemiesChanged?.Invoke(TotalRemainingInWave);
            }
        }

        public void NotifyEnemyReachedTower(EnemyBase enemy)
        {
            if (activeEnemies.Remove(enemy))
            {
                poolManager.Despawn(enemy.PoolKey, enemy.gameObject);
                OnRemainingEnemiesChanged?.Invoke(TotalRemainingInWave);
            }
        }

        public void NotifyBossHealthChanged(BossEnemy boss)
        {
            OnBossHealthChanged?.Invoke(boss);
        }

        public void NotifyBossDefeated(BossEnemy boss)
        {
            if (activeBoss == boss)
            {
                activeBoss = null;
                cameraFeedback?.Shake(0.32f, 0.4f);
                OnBossDefeated?.Invoke();
            }
        }
    }
}

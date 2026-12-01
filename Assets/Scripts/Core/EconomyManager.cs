using System;
using UnityEngine;

namespace BastionCore.Core
{
    /// <summary>
    /// OOP Encapsulation & Observer Pattern:
    /// Encapsulates player coins, total kills, and high score persistence.
    /// Notifies UI listeners through C# events without coupling to UI classes.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        private const string BestWavePrefKey = "BastionCore_BestWave";

        private int coins;
        private int totalKills;
        private int bestWave;
        private float coinMultiplier = 1f;

        public int Coins => coins;
        public int TotalKills => totalKills;
        public int BestWave => bestWave;
        public float CoinMultiplier => coinMultiplier;

        public event Action<int> OnCoinsChanged;
        public event Action<int> OnKillsChanged;
        public event Action<int> OnBestWaveChanged;

        private void Awake()
        {
            bestWave = PlayerPrefs.GetInt(BestWavePrefKey, 0);
        }

        public void ResetRun(int startingCoins = 95)
        {
            coins = Mathf.Max(0, startingCoins);
            totalKills = 0;
            coinMultiplier = 1f;
            OnCoinsChanged?.Invoke(coins);
            OnKillsChanged?.Invoke(totalKills);
            OnBestWaveChanged?.Invoke(bestWave);
        }

        public void AddCoinMultiplier(float bonus)
        {
            coinMultiplier += Mathf.Max(0f, bonus);
        }

        public int AddKillCoins(int baseAmount)
        {
            int total = Mathf.RoundToInt(baseAmount * coinMultiplier);
            AddCoins(total);
            return total;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            coins += amount;
            OnCoinsChanged?.Invoke(coins);
        }

        public bool CanAfford(int cost)
        {
            return coins >= cost;
        }

        public bool TrySpendCoins(int cost)
        {
            if (cost < 0 || coins < cost) return false;
            coins -= cost;
            OnCoinsChanged?.Invoke(coins);
            return true;
        }

        public void RecordKill()
        {
            totalKills++;
            OnKillsChanged?.Invoke(totalKills);
        }

        public void UpdateBestWave(int waveReached)
        {
            if (waveReached > bestWave)
            {
                bestWave = waveReached;
                PlayerPrefs.SetInt(BestWavePrefKey, bestWave);
                PlayerPrefs.Save();
                OnBestWaveChanged?.Invoke(bestWave);
            }
        }
    }
}

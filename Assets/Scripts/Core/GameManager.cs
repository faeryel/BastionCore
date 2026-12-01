using System;
using System.Collections.Generic;
using BastionCore.Combat;
using BastionCore.Enemies;
using BastionCore.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BastionCore.Core
{
    /// <summary>
    /// Central Game Loop Controller & State Machine:
    /// - Starts Wave 1 immediately upon beginning an expedition (no pre-wave shop).
    /// - During WaveCombat: players draw & deploy random Hero Cards LIVE with Coins via GoF HeroFactory.
    /// - After each Wave: enters Post-Wave Expedition Shop (UpgradePhase) with 3 random Upgrade Cards
    ///   (choose 1 free Relic) + Coin Shop for Main Tower & placed Hero upgrades.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const int RerollCost = 15;
        public const int HeroSlotCount = 8;
        public const float HeroRingRadius = 2.65f;

        private GameState currentState = GameState.Title;
        private GameState stateBeforePause = GameState.WaveCombat;
        private float combatTimeScale = 1f;

        private EconomyManager economyManager;
        private ObjectPoolManager poolManager;
        private WaveManager waveManager;
        private MainTower mainTower;
        private ArenaRenderer arenaRenderer;
        private FloatingTextManager floatingText;
        private ProceduralAudioManager audioManager;
        private CameraFeedback cameraFeedback;

        private readonly HeroCardDeck heroCardDeck = new HeroCardDeck();
        private readonly UpgradeCardDeck upgradeCardDeck = new UpgradeCardDeck();
        private readonly List<HeroSlot> heroSlots = new List<HeroSlot>();

        private int selectedCardIndex = -1;
        private int pickedRelicIndex = -1;
        private DefenderBase selectedDefender;

        public GameState CurrentState => currentState;
        public float CombatTimeScale => combatTimeScale;
        public MainTower Tower => mainTower;
        public WaveManager Waves => waveManager;
        public EconomyManager Economy => economyManager;
        public ObjectPoolManager Pools => poolManager;
        public ProceduralAudioManager Audio => audioManager;
        public IReadOnlyList<HeroCardData> CurrentCardOffer => heroCardDeck.CurrentOffer;
        public IReadOnlyList<UpgradeCardData> CurrentPostWaveCards => upgradeCardDeck.CurrentDraft;
        public int SelectedCardIndex => selectedCardIndex;
        public int PickedRelicIndex => pickedRelicIndex;
        public bool HasPickedRelic => pickedRelicIndex >= 0;
        public DefenderBase SelectedDefender => selectedDefender;
        public IReadOnlyList<HeroSlot> HeroSlots => heroSlots;

        public event Action<GameState> OnStateChanged;
        public event Action OnCardOfferChanged;
        public event Action OnPostWaveCardsChanged;
        public event Action<DefenderBase> OnSelectedDefenderChanged;
        public event Action<string> OnBannerMessage;

        public void Initialize(
            EconomyManager economy,
            ObjectPoolManager pool,
            WaveManager waves,
            MainTower tower,
            ArenaRenderer arena,
            FloatingTextManager textMgr,
            ProceduralAudioManager audioMgr,
            CameraFeedback camFeedback)
        {
            economyManager = economy;
            poolManager = pool;
            waveManager = waves;
            mainTower = tower;
            arenaRenderer = arena;
            floatingText = textMgr;
            audioManager = audioMgr;
            cameraFeedback = camFeedback;

            CreateHeroSlots();

            waveManager.OnWaveCompleted += HandleWaveCompleted;
            waveManager.OnWaveStarted += HandleWaveStarted;
            mainTower.OnTowerDestroyed += HandleTowerDestroyed;

            EnterTitleState();
        }

        private void CreateHeroSlots()
        {
            var container = new GameObject("HeroSlots").transform;
            container.SetParent(transform, false);

            for (int i = 0; i < HeroSlotCount; i++)
            {
                float angle = (i * 360f / HeroSlotCount) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * HeroRingRadius, Mathf.Sin(angle) * HeroRingRadius, 0f);
                var slotGo = new GameObject($"HeroSlot_{i}");
                slotGo.transform.SetParent(container, false);
                var slot = slotGo.AddComponent<HeroSlot>();
                slot.Initialize(i, pos);
                heroSlots.Add(slot);
            }
        }

        public void EnterTitleState()
        {
            CancelCardSelection();
            SelectDefender(null);
            waveManager.ResetAllWaves();
            ClearAllHeroes();
            mainTower.ResetTower();
            economyManager.ResetRun(95);
            pickedRelicIndex = -1;

            combatTimeScale = 1f;
            Time.timeScale = 1f;
            cameraFeedback?.SetTitleIdle(true);
            SetState(GameState.Title);
        }

        /// <summary>
        /// Immediately starts Wave 1 combat with 3 random Hero Cards ready at the bottom bar!
        /// </summary>
        public void StartNewRun()
        {
            CancelCardSelection();
            waveManager.ResetAllWaves();
            ClearAllHeroes();
            mainTower.ResetTower();
            economyManager.ResetRun(95);
            pickedRelicIndex = -1;

            combatTimeScale = 1f;
            Time.timeScale = 1f;
            cameraFeedback?.SetTitleIdle(false);

            RefreshHeroCards(freeDraw: true);
            SelectDefender(null);
            SetState(GameState.WaveCombat);
            waveManager.StartNextWave();
        }

        public void StartNextWave()
        {
            if (currentState != GameState.UpgradePhase) return;

            CancelCardSelection();
            pickedRelicIndex = -1;
            Time.timeScale = combatTimeScale;
            SetState(GameState.WaveCombat);
            waveManager.StartNextWave();
        }

        public void TogglePause()
        {
            if (currentState == GameState.WaveCombat || currentState == GameState.UpgradePhase)
            {
                stateBeforePause = currentState;
                Time.timeScale = 0f;
                SetState(GameState.Paused);
            }
            else if (currentState == GameState.Paused)
            {
                Time.timeScale = stateBeforePause == GameState.WaveCombat ? combatTimeScale : 1f;
                SetState(stateBeforePause);
            }
        }

        public void ToggleSpeed()
        {
            combatTimeScale = combatTimeScale < 1.5f ? 2f : 1f;
            if (currentState == GameState.WaveCombat)
            {
                Time.timeScale = combatTimeScale;
            }
        }

        public bool RefreshHeroCards(bool freeDraw)
        {
            if (!freeDraw)
            {
                if (currentState != GameState.WaveCombat && currentState != GameState.UpgradePhase) return false;
                if (!economyManager.TrySpendCoins(RerollCost))
                {
                    floatingText?.Show(Vector3.up * 1.2f, "NOT ENOUGH GOLD!", BastionPalette.DangerRed, 3.0f, 0.8f);
                    return false;
                }
                audioManager?.PlayCoin();
            }

            CancelCardSelection();
            heroCardDeck.DrawRandomOffer(3);
            OnCardOfferChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Allows selecting a random Hero Card LIVE during WaveCombat to deploy onto any open slot!
        /// </summary>
        public void SelectHeroCard(int cardIndex)
        {
            if (currentState != GameState.WaveCombat) return;
            if (cardIndex < 0 || cardIndex >= heroCardDeck.CurrentOffer.Count) return;

            if (selectedCardIndex == cardIndex)
            {
                CancelCardSelection();
                return;
            }

            HeroCardData card = heroCardDeck.CurrentOffer[cardIndex];
            if (!economyManager.CanAfford(card.CoinCost))
            {
                floatingText?.Show(Vector3.up * 1.1f, $"NEED {card.CoinCost}g!", BastionPalette.DangerRed, 3.0f, 0.8f);
                return;
            }

            if (!HasEmptyHeroSlot())
            {
                floatingText?.Show(Vector3.up * 1.1f, "ALL SLOTS OCCUPIED!", BastionPalette.DangerRed, 3.0f, 0.8f);
                return;
            }

            selectedCardIndex = cardIndex;
            HighlightEmptySlots(true, card.ThemeColor);
            OnCardOfferChanged?.Invoke();
            OnBannerMessage?.Invoke($"CLICK ANY GLOWING PEDESTAL TO SUMMON {card.CardTitle.ToUpper()}");
        }

        public void CancelCardSelection()
        {
            if (selectedCardIndex == -1) return;
            selectedCardIndex = -1;
            HighlightEmptySlots(false, BastionPalette.GoldAccent);
            OnCardOfferChanged?.Invoke();
        }

        /// <summary>
        /// Deploys the selected Hero Card using its GoF HeroFactory (no switch-case!),
        /// and immediately draws a fresh random Hero Card into that hand slot.
        /// </summary>
        public bool TryPlaceSelectedHeroAtSlot(HeroSlot slot)
        {
            if (slot == null || slot.IsOccupied || selectedCardIndex < 0) return false;
            if (selectedCardIndex >= heroCardDeck.CurrentOffer.Count) return false;

            HeroCardData card = heroCardDeck.CurrentOffer[selectedCardIndex];
            if (!economyManager.TrySpendCoins(card.CoinCost)) return false;

            HeroBase hero = card.Factory.SpawnHero(
                card, slot.transform.position,
                waveManager, poolManager, economyManager, audioManager, floatingText);
            slot.AssignHero(hero);

            // Replace deployed card with a fresh random Hero Card so the player can keep summoning during combat
            HeroCardData replacement = heroCardDeck.DrawSingleReplacement(card.HeroType);
            heroCardDeck.ReplaceOfferSlot(selectedCardIndex, replacement);

            selectedCardIndex = -1;
            HighlightEmptySlots(false, BastionPalette.GoldAccent);

            audioManager?.PlayUpgrade();
            floatingText?.Show(slot.transform.position + Vector3.up * 0.65f, $"{card.CardTitle}!", card.ThemeColor, 3.2f, 0.95f);

            SelectDefender(hero);
            OnCardOfferChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Claims 1 of the 3 random Post-Wave Upgrade Cards (Relic Draft) after clearing a Wave.
        /// </summary>
        public bool PickPostWaveCard(int index)
        {
            if (currentState != GameState.UpgradePhase || HasPickedRelic) return false;
            if (index < 0 || index >= upgradeCardDeck.CurrentDraft.Count) return false;

            pickedRelicIndex = index;
            UpgradeCardData chosen = upgradeCardDeck.CurrentDraft[index];
            chosen.Apply(this);

            audioManager?.PlayUpgrade();
            floatingText?.Show(Vector3.up * 1.4f, $"RELIC: {chosen.Title.ToUpper()}!", chosen.AccentColor, 3.5f, 1.1f);
            RefreshSelectedRangeRing();
            OnPostWaveCardsChanged?.Invoke();
            return true;
        }

        public void ApplyGlobalFireRateRelic(float mult)
        {
            mainTower.ApplyStatRelic(1f, mult, 0f);
            foreach (HeroBase hero in GetPlacedHeroes()) hero.ApplyStatRelic(1f, mult, 0f);
        }

        public void ApplyGlobalDamageRelic(float mult)
        {
            mainTower.ApplyStatRelic(mult, 1f, 0f);
            foreach (HeroBase hero in GetPlacedHeroes()) hero.ApplyStatRelic(mult, 1f, 0f);
        }

        public void ApplyGlobalRangeRelic(float flatBonus)
        {
            mainTower.ApplyStatRelic(1f, 1f, flatBonus);
            foreach (HeroBase hero in GetPlacedHeroes()) hero.ApplyStatRelic(1f, 1f, flatBonus);
        }

        public void PromoteAllHeroesOrGrantGold(int fallbackGold)
        {
            var placed = GetPlacedHeroes();
            if (placed.Count == 0)
            {
                economyManager.AddCoins(fallbackGold);
                return;
            }
            for (int i = 0; i < placed.Count; i++) placed[i].ForceFreeLevelUp();
        }

        public List<HeroBase> GetPlacedHeroes()
        {
            List<HeroBase> list = new List<HeroBase>();
            for (int i = 0; i < heroSlots.Count; i++)
            {
                if (heroSlots[i].IsOccupied) list.Add(heroSlots[i].PlacedHero);
            }
            return list;
        }

        public void SelectDefender(DefenderBase defender)
        {
            selectedDefender = defender;
            if (defender != null)
            {
                arenaRenderer?.ShowRangeIndicator(defender.transform.position, defender.AttackRange, defender.AccentColor);
            }
            else
            {
                arenaRenderer?.HideRangeIndicator();
            }
            OnSelectedDefenderChanged?.Invoke(selectedDefender);
        }

        public void RefreshSelectedRangeRing()
        {
            if (selectedDefender != null)
            {
                arenaRenderer?.ShowRangeIndicator(selectedDefender.transform.position, selectedDefender.AttackRange, selectedDefender.AccentColor);
            }
        }

        private void HandleWaveStarted(int wave, bool isBossWave)
        {
            if (isBossWave)
                OnBannerMessage?.Invoke($"WARNING: WAVE {wave} — PAINTRESS SOVEREIGN APPROACHES!");
            else
                OnBannerMessage?.Invoke($"WAVE {wave} — DEFEND THE MONOLITH • DEPLOY HEROES BELOW");
        }

        private void HandleWaveCompleted(int wave)
        {
            if (currentState != GameState.WaveCombat) return;

            CancelCardSelection();
            SelectDefender(null);
            mainTower.Heal(mainTower.MaxHealth * 0.08f);

            Time.timeScale = 1f;
            pickedRelicIndex = -1;
            upgradeCardDeck.DrawThreeCards();
            heroCardDeck.DrawRandomOffer(3);

            SetState(GameState.UpgradePhase);
            OnPostWaveCardsChanged?.Invoke();
            OnCardOfferChanged?.Invoke();
        }

        private void HandleTowerDestroyed()
        {
            CancelCardSelection();
            economyManager.UpdateBestWave(waveManager.CurrentWave);
            audioManager?.PlayGameOver();
            cameraFeedback?.Shake(0.4f, 0.55f);
            Time.timeScale = 1f;
            SetState(GameState.GameOver);
        }

        private void Update()
        {
            HandleKeyboardShortcuts();
            HandleWorldPointerClick();
        }

        private void HandleKeyboardShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (selectedCardIndex >= 0) CancelCardSelection();
                else if (currentState == GameState.WaveCombat || currentState == GameState.UpgradePhase || currentState == GameState.Paused)
                    TogglePause();
            }

            if (currentState == GameState.Title && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                StartNewRun();
            }
        }

        private void HandleWorldPointerClick()
        {
            if (currentState != GameState.WaveCombat) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.wasPressedThisFrame && selectedCardIndex >= 0)
            {
                CancelCardSelection();
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame) return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 world3 = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            Vector2 worldPos = new Vector2(world3.x, world3.y);

            for (int i = 0; i < heroSlots.Count; i++)
            {
                HeroSlot slot = heroSlots[i];
                if (Vector2.Distance(worldPos, slot.transform.position) <= 0.78f)
                {
                    if (selectedCardIndex >= 0 && !slot.IsOccupied)
                    {
                        TryPlaceSelectedHeroAtSlot(slot);
                        return;
                    }
                    if (slot.IsOccupied)
                    {
                        SelectDefender(slot.PlacedHero);
                        return;
                    }
                }
            }

            if (Vector2.Distance(worldPos, mainTower.transform.position) <= mainTower.CollisionRadius + 0.4f)
            {
                SelectDefender(mainTower);
                return;
            }

            if (selectedCardIndex >= 0) CancelCardSelection();
            else SelectDefender(null);
        }

        private bool HasEmptyHeroSlot()
        {
            for (int i = 0; i < heroSlots.Count; i++)
                if (!heroSlots[i].IsOccupied) return true;
            return false;
        }

        private void HighlightEmptySlots(bool active, Color color)
        {
            for (int i = 0; i < heroSlots.Count; i++)
                heroSlots[i].SetPlacementHighlight(active, color);
        }

        private void ClearAllHeroes()
        {
            for (int i = 0; i < heroSlots.Count; i++)
                heroSlots[i].ClearHero();
        }

        private void SetState(GameState next)
        {
            currentState = next;
            OnStateChanged?.Invoke(currentState);
        }
    }
}

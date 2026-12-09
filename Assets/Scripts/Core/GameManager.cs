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
    // Central Game Loop Controller & State Machine: - Starts Wave 1 immediately upon beginning an expedition.
    public class GameManager : MonoBehaviour
    {
        public const int RerollCost = 15;
        public const int MaxActiveHeroes = 10;
        public const int MaxPerHeroClass = 2;
        public const int PerkWaveInterval = 5;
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
        private readonly HeroClassUpgradeManager classUpgradeManager = new HeroClassUpgradeManager();
        private readonly TacticalGadgetManager gadgetManager = new TacticalGadgetManager();
        private readonly List<HeroBase> activeHeroes = new List<HeroBase>();

        private SpriteRenderer placementGhost;
        private int selectedCardIndex = -1;
        private GadgetType? armedGadget;
        private int pickedRelicIndex = -1;
        private bool isPerkWaveAvailable;
        private float wavePrepCountdown;
        private int lastCountdownSec;
        private DefenderBase selectedDefender;

        public GameState CurrentState => currentState;
        public bool IsWavePrepActive => wavePrepCountdown > 0f;
        public float WavePrepRemaining => wavePrepCountdown;
        public float CombatTimeScale => combatTimeScale;
        public MainTower Tower => mainTower;
        public WaveManager Waves => waveManager;
        public EconomyManager Economy => economyManager;
        public ObjectPoolManager Pools => poolManager;
        public ProceduralAudioManager Audio => audioManager;
        public IReadOnlyList<HeroCardData> CurrentCardOffer => heroCardDeck.CurrentOffer;
        public IReadOnlyList<UpgradeCardData> CurrentPostWaveCards => upgradeCardDeck.CurrentDraft;
        public IReadOnlyList<HeroBase> ActiveHeroes => activeHeroes;
        public HeroClassUpgradeManager ClassUpgrades => classUpgradeManager;
        public TacticalGadgetManager Gadgets => gadgetManager;
        public int SelectedCardIndex => selectedCardIndex;
        public GadgetType? ArmedGadget => armedGadget;
        public int PickedRelicIndex => pickedRelicIndex;
        public bool IsPerkWaveAvailable => isPerkWaveAvailable;
        public bool HasPickedRelic => pickedRelicIndex >= 0;
        public DefenderBase SelectedDefender => selectedDefender;

        public event Action<GameState> OnStateChanged;
        public event Action OnCardOfferChanged;
        public event Action OnPostWaveCardsChanged;
        public event Action OnActiveHeroesChanged;
        public event Action<DefenderBase> OnSelectedDefenderChanged;
        public event Action<string> OnBannerMessage;
        public event Action<float> OnSpeedChanged;
        public event Action OnGadgetSelectionChanged;
        public event Action<float> OnWavePrepChanged;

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

            waveManager.BindHeroRosterProvider(() => activeHeroes);
            classUpgradeManager.Initialize(economyManager);
            classUpgradeManager.OnClassUpgraded += HandleHeroClassUpgraded;
            gadgetManager.Initialize();
            BuildPlacementGhost();

            waveManager.OnWaveCompleted += HandleWaveCompleted;
            waveManager.OnWaveStarted += HandleWaveStarted;
            mainTower.OnTowerDestroyed += HandleTowerDestroyed;

            EnterTitleState();
        }

        private void BuildPlacementGhost()
        {
            var ghostGo = new GameObject("HeroPlacementGhost");
            ghostGo.transform.SetParent(transform, false);
            placementGhost = ghostGo.AddComponent<SpriteRenderer>();
            placementGhost.sortingOrder = 24;
            ghostGo.transform.localScale = Vector3.one * 1.1f;
            ghostGo.SetActive(false);
        }

        public void EnterTitleState()
        {
            CancelCardSelection();
            CancelArmedGadget();
            SelectDefender(null);
            waveManager.ResetAllWaves();
            ClearAllHeroes();
            classUpgradeManager.ResetAll();
            gadgetManager.ResetForNewRun();
            mainTower.ResetTower();
            economyManager.ResetRun(95);
            pickedRelicIndex = -1;
            isPerkWaveAvailable = false;

            combatTimeScale = 1f;
            Time.timeScale = 1f;
            cameraFeedback?.SetTitleIdle(true);
            SetState(GameState.Title);
        }

        public void StartNewRun()
        {
            CancelCardSelection();
            CancelArmedGadget();
            waveManager.ResetAllWaves();
            ClearAllHeroes();
            classUpgradeManager.ResetAll();
            gadgetManager.ResetForNewRun();
            mainTower.ResetTower();
            economyManager.ResetRun(95);
            pickedRelicIndex = -1;
            isPerkWaveAvailable = false;

            combatTimeScale = 1f;
            Time.timeScale = 1f;
            cameraFeedback?.SetTitleIdle(false);

            RefreshHeroCards(freeDraw: true);
            SelectDefender(null);
            audioManager?.EnsureBgmPlaying();
            SetState(GameState.WaveCombat);

            // 4-second preparation countdown so players can inspect cards & deploy initial Heroes.
            wavePrepCountdown = 4.0f;
            lastCountdownSec = 4;
            OnWavePrepChanged?.Invoke(wavePrepCountdown);
            OnBannerMessage?.Invoke("PREPARE FOR WAVE 1 — DEPLOY HEROES NOW!  [SPACE TO START IMMEDIATELY]");
        }

        public void SkipWavePrepCountdown()
        {
            if (wavePrepCountdown <= 0f) return;
            wavePrepCountdown = 0f;
            OnWavePrepChanged?.Invoke(0f);
            audioManager?.PlayCountdownTick(finalGo: true);
            waveManager.StartNextWave();
        }

        public void StartNextWave()
        {
            if (currentState != GameState.UpgradePhase) return;

            CancelCardSelection();
            pickedRelicIndex = -1;
            isPerkWaveAvailable = false;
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
            OnSpeedChanged?.Invoke(combatTimeScale);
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

            if (activeHeroes.Count >= MaxActiveHeroes)
            {
                floatingText?.Show(Vector3.up * 1.1f, $"MAX {MaxActiveHeroes} HEROES!", BastionPalette.DangerRed, 3.0f, 0.8f);
                return;
            }

            if (CountDeployedOfClass(card.HeroType) >= MaxPerHeroClass)
            {
                floatingText?.Show(Vector3.up * 1.1f, $"MAX {MaxPerHeroClass}x {card.CardTitle.ToUpper()}!", BastionPalette.DangerRed, 3.0f, 0.85f);
                return;
            }

            CancelArmedGadget();
            selectedCardIndex = cardIndex;
            ShowPlacementGhost(card);
            OnCardOfferChanged?.Invoke();
            OnBannerMessage?.Invoke($"CLICK ANYWHERE ON THE ARENA TO DEPLOY {card.CardTitle.ToUpper()}");
        }

        public void CancelCardSelection()
        {
            if (selectedCardIndex == -1) return;
            selectedCardIndex = -1;
            HidePlacementGhost();
            RefreshSelectedRangeRing();
            OnCardOfferChanged?.Invoke();
        }

        public void ArmGadget(GadgetType kind)
        {
            if (currentState != GameState.WaveCombat) return;

            if (armedGadget.HasValue && armedGadget.Value == kind)
            {
                CancelArmedGadget();
                return;
            }

            TacticalGadget g = gadgetManager.GetGadget(kind);
            if (!g.HasCharges)
            {
                floatingText?.Show(Vector3.up * 1.15f, $"NO {g.ShortName} — BUY IN SHOP!", BastionPalette.DangerRed, 3.0f, 0.85f);
                return;
            }

            CancelCardSelection();
            armedGadget = kind;
            OnGadgetSelectionChanged?.Invoke();
            OnBannerMessage?.Invoke($"ARMED {g.DisplayName.ToUpper()} — CLICK TARGET ZONE ON ARENA (ESC TO CANCEL)");
        }

        public void CancelArmedGadget()
        {
            if (!armedGadget.HasValue) return;
            armedGadget = null;
            RefreshSelectedRangeRing();
            OnGadgetSelectionChanged?.Invoke();
        }

        public bool TryUseArmedGadgetAt(Vector3 worldPos)
        {
            if (!armedGadget.HasValue) return false;
            GadgetType kind = armedGadget.Value;
            Vector3 clamped = new Vector3(Mathf.Clamp(worldPos.x, -8.8f, 8.8f), Mathf.Clamp(worldPos.y, -4.4f, 5.2f), 0f);
            bool ok = gadgetManager.TryUseGadget(kind, clamped, waveManager, poolManager, audioManager, floatingText, cameraFeedback);
            armedGadget = null;
            RefreshSelectedRangeRing();
            OnGadgetSelectionChanged?.Invoke();
            return ok;
        }

        public bool TryBuyGadget(GadgetType kind)
        {
            bool ok = gadgetManager.TryBuyGadget(kind, economyManager);
            if (ok) audioManager?.PlayCoin();
            return ok;
        }

        // Free Hero Placement ANYWHERE in the battlefield. Uses GoF HeroFactory (zero switch-case).
        public bool TryDeploySelectedHeroAt(Vector3 worldPosition)
        {
            if (selectedCardIndex < 0 || selectedCardIndex >= heroCardDeck.CurrentOffer.Count) return false;
            if (activeHeroes.Count >= MaxActiveHeroes) return false;

            HeroCardData card = heroCardDeck.CurrentOffer[selectedCardIndex];
            if (CountDeployedOfClass(card.HeroType) >= MaxPerHeroClass) return false;
            if (!economyManager.TrySpendCoins(card.CoinCost)) return false;

            Vector3 safePos = HeroBase.ClampToArena(worldPosition);
            HeroBase hero = card.Factory.SpawnHero(
                card, safePos,
                waveManager, poolManager, economyManager, audioManager, floatingText);

            // Automatically apply the permanent Class Level to every newly deployed Hero.
            int classLvl = classUpgradeManager.GetClassLevel(card.HeroType);
            if (classLvl > 1) hero.SyncToClassLevel(classLvl, showPopup: false);

            hero.OnHeroDefeated += HandleHeroDefeated;
            activeHeroes.Add(hero);

            // Replace deployed card with a fresh random Hero Card
            HeroCardData replacement = heroCardDeck.DrawSingleReplacement(card.HeroType);
            heroCardDeck.ReplaceOfferSlot(selectedCardIndex, replacement);

            selectedCardIndex = -1;
            HidePlacementGhost();

            audioManager?.PlayUpgrade();
            floatingText?.Show(safePos + Vector3.up * 0.65f, $"{card.CardTitle}!", card.ThemeColor, 3.2f, 0.95f);

            SelectDefender(hero);
            OnActiveHeroesChanged?.Invoke();
            OnCardOfferChanged?.Invoke();
            return true;
        }

        private void HandleHeroDefeated(HeroBase hero)
        {
            activeHeroes.Remove(hero);
            if (selectedDefender == hero)
            {
                SelectDefender(null);
            }
            // Loud clear feedback when a Hero dies.
            audioManager?.PlayHeroDeath();
            cameraFeedback?.Shake(0.22f, 0.32f);
            OnBannerMessage?.Invoke($"HERO FALLEN: {hero.DisplayName.ToUpper()}!  ({activeHeroes.Count}/{MaxActiveHeroes} HEROES LEFT)");
            OnActiveHeroesChanged?.Invoke();
        }

        // Sells/dismisses a deployed Hero for 70% of its deployment Gold so players can swap team comps.
        public bool SellHero(HeroBase hero)
        {
            if (hero == null || !activeHeroes.Contains(hero)) return false;

            int refund = hero.GetSellRefund();
            Vector3 pos = hero.transform.position;
            string name = hero.DisplayName;

            activeHeroes.Remove(hero);
            if (selectedDefender == hero)
            {
                SelectDefender(null);
            }

            hero.OnHeroDefeated -= HandleHeroDefeated;
            Destroy(hero.gameObject);

            economyManager.AddCoins(refund);
            audioManager?.PlaySellHero();
            floatingText?.Show(pos + Vector3.up * 0.55f, $"+{refund}g SOLD!", BastionPalette.GoldAccent, 3.2f, 0.95f);
            OnBannerMessage?.Invoke($"SOLD {name.ToUpper()} FOR +{refund}g");
            OnActiveHeroesChanged?.Invoke();
            return true;
        }

        // Claims 1 of the 3 random Expedition Perks (available every 5 waves: Wave 5, 10, 15,..).
        public bool PickPostWaveCard(int index)
        {
            if (currentState != GameState.UpgradePhase || !isPerkWaveAvailable || HasPickedRelic) return false;
            if (index < 0 || index >= upgradeCardDeck.CurrentDraft.Count) return false;

            pickedRelicIndex = index;
            UpgradeCardData chosen = upgradeCardDeck.CurrentDraft[index];
            chosen.Apply(this);

            audioManager?.PlayUpgrade();
            floatingText?.Show(Vector3.up * 1.4f, $"PERK: {chosen.Title.ToUpper()}!", chosen.AccentColor, 3.5f, 1.1f);
            RefreshSelectedRangeRing();
            OnPostWaveCardsChanged?.Invoke();
            return true;
        }

        public void ApplyGlobalFireRateRelic(float mult)
        {
            mainTower.ApplyStatRelic(1f, mult, 0f);
            for (int i = 0; i < activeHeroes.Count; i++) activeHeroes[i].ApplyStatRelic(1f, mult, 0f);
        }

        public void ApplyGlobalDamageRelic(float mult)
        {
            mainTower.ApplyStatRelic(mult, 1f, 0f);
            for (int i = 0; i < activeHeroes.Count; i++) activeHeroes[i].ApplyStatRelic(mult, 1f, 0f);
        }

        public void ApplyGlobalRangeRelic(float flatBonus)
        {
            mainTower.ApplyStatRelic(1f, 1f, flatBonus);
            for (int i = 0; i < activeHeroes.Count; i++) activeHeroes[i].ApplyStatRelic(1f, 1f, flatBonus);
        }

        public void GrantAllGadgetCharges(int amount)
        {
            var all = gadgetManager.AllGadgets;
            for (int i = 0; i < all.Count; i++)
            {
                all[i].AddCharge(amount);
            }
            OnGadgetSelectionChanged?.Invoke();
        }

        public void HealAllHeroesFull()
        {
            for (int i = 0; i < activeHeroes.Count; i++)
            {
                if (activeHeroes[i] != null && activeHeroes[i].IsAlive)
                {
                    activeHeroes[i].HealPercent(1f);
                }
            }
        }

        private void HandleHeroClassUpgraded(HeroClassType heroType, int newLevel)
        {
            audioManager?.PlayUpgrade();
            for (int i = 0; i < activeHeroes.Count; i++)
            {
                HeroBase h = activeHeroes[i];
                if (h != null && h.IsAlive && h.CardData.HeroType == heroType)
                {
                    h.SyncToClassLevel(newLevel, showPopup: true);
                }
            }
            RefreshSelectedRangeRing();
            OnActiveHeroesChanged?.Invoke();
        }

        public int CountDeployedOfClass(HeroClassType heroType)
        {
            int count = 0;
            for (int i = 0; i < activeHeroes.Count; i++)
            {
                if (activeHeroes[i] != null && activeHeroes[i].IsAlive && activeHeroes[i].CardData.HeroType == heroType)
                    count++;
            }
            return count;
        }

        public void PromoteAllHeroesOrGrantGold(int fallbackGold)
        {
            var allClasses = classUpgradeManager.AllClassUpgrades;
            bool promotedAny = false;
            for (int i = 0; i < allClasses.Count; i++)
            {
                if (CountDeployedOfClass(allClasses[i].HeroType) > 0)
                {
                    allClasses[i].ForceFreeLevelUp();
                    promotedAny = true;
                }
            }
            if (!promotedAny)
            {
                economyManager.AddCoins(fallbackGold);
            }
        }

        public List<HeroBase> GetPlacedHeroes()
        {
            return new List<HeroBase>(activeHeroes);
        }

        public void SelectDefender(DefenderBase defender)
        {
            selectedDefender = defender;
            RefreshSelectedRangeRing();
            OnSelectedDefenderChanged?.Invoke(selectedDefender);
        }

        public void RefreshSelectedRangeRing()
        {
            if (selectedCardIndex >= 0) return; // Placement ghost owns range ring while deploying
            if (selectedDefender != null && selectedDefender.gameObject != null && selectedDefender.AttackRange > 0.05f)
            {
                arenaRenderer?.ShowRangeIndicator(selectedDefender.transform.position, selectedDefender.AttackRange, selectedDefender.AccentColor);
            }
            else
            {
                arenaRenderer?.HideRangeIndicator();
            }
        }

        private void HandleWaveStarted(int wave, bool isBossWave)
        {
            if (isBossWave)
                OnBannerMessage?.Invoke($"WARNING: WAVE {wave} — PAINTRESS SOVEREIGN APPROACHES!");
            else
                OnBannerMessage?.Invoke($"WAVE {wave} — DEPLOY HEROES ANYWHERE • RIGHT-CLICK TO MOVE SELECTED HERO");
        }

        private void HandleWaveCompleted(int wave)
        {
            if (currentState != GameState.WaveCombat) return;

            CancelCardSelection();
            CancelArmedGadget();
            SelectDefender(null);
            waveManager.ClearTauntBeacons();

            // Modest camp recovery (+4% Monolith, +20% Heroes) so damage & Gadgets stay meaningful.
            mainTower.Heal(mainTower.MaxHealth * 0.04f);
            for (int i = 0; i < activeHeroes.Count; i++)
            {
                if (activeHeroes[i] != null && activeHeroes[i].IsAlive)
                {
                    activeHeroes[i].HealPercent(0.20f);
                }
            }

            Time.timeScale = 1f;
            pickedRelicIndex = -1;

            // Perks are randomly drafted ONLY every 5 waves (Wave 5, 10, 15,..)
            isPerkWaveAvailable = (wave > 0 && wave % PerkWaveInterval == 0);
            if (isPerkWaveAvailable)
            {
                upgradeCardDeck.DrawThreeCards();
            }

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
            if (currentState == GameState.WaveCombat && wavePrepCountdown > 0f)
            {
                wavePrepCountdown -= Time.unscaledDeltaTime;
                int sec = Mathf.CeilToInt(wavePrepCountdown);
                if (sec < lastCountdownSec && sec > 0)
                {
                    lastCountdownSec = sec;
                    audioManager?.PlayCountdownTick(finalGo: false);
                }
                OnWavePrepChanged?.Invoke(Mathf.Max(0f, wavePrepCountdown));
                if (wavePrepCountdown <= 0f)
                {
                    wavePrepCountdown = 0f;
                    audioManager?.PlayCountdownTick(finalGo: true);
                    waveManager.StartNextWave();
                }
            }

            HandleKeyboardShortcuts();
            UpdatePlacementGhostCursor();
            HandleWorldPointerInput();

            // Keep range indicator synced as walking Heroes move.
            if (selectedCardIndex < 0 && !armedGadget.HasValue && selectedDefender != null && selectedDefender.gameObject != null && selectedDefender.AttackRange > 0.05f)
            {
                arenaRenderer?.ShowRangeIndicator(selectedDefender.transform.position, selectedDefender.AttackRange, selectedDefender.AccentColor);
            }
        }

        private void ShowPlacementGhost(HeroCardData card)
        {
            if (placementGhost == null) return;
            placementGhost.sprite = card.HeroType switch
            {
                HeroClassType.Paladin => ProceduralSpriteFactory.GetHeroSprite("Paladin", BastionPalette.HeroPaladin, BastionPalette.TowerSecondary),
                HeroClassType.Archer => ProceduralSpriteFactory.GetHeroSprite("Archer", BastionPalette.HeroArcher, BastionPalette.TowerSecondary),
                HeroClassType.Mage => ProceduralSpriteFactory.GetHeroSprite("Mage", BastionPalette.HeroMage, BastionPalette.GoldAccent),
                HeroClassType.Lightning => ProceduralSpriteFactory.GetHeroSprite("Lightning", BastionPalette.HeroLightning, BastionPalette.TowerSecondary),
                HeroClassType.Healer => ProceduralSpriteFactory.GetHeroSprite("Healer", BastionPalette.HeroHealer, BastionPalette.TowerSecondary),
                HeroClassType.Engineer => ProceduralSpriteFactory.GetHeroSprite("Engineer", BastionPalette.HeroEngineer, BastionPalette.TowerSecondary),
                _ => ProceduralSpriteFactory.GetHeroSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary)
            };
            placementGhost.color = BastionPalette.WithAlpha(Color.white, 0.72f);
            placementGhost.gameObject.SetActive(true);
        }

        private void HidePlacementGhost()
        {
            if (placementGhost != null) placementGhost.gameObject.SetActive(false);
        }

        private void UpdatePlacementGhostCursor()
        {
            var mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null) return;

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 world3 = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));

            if (armedGadget.HasValue)
            {
                Vector3 clamped = new Vector3(Mathf.Clamp(world3.x, -8.8f, 8.8f), Mathf.Clamp(world3.y, -4.4f, 5.2f), 0f);
                TacticalGadget g = gadgetManager.GetGadget(armedGadget.Value);
                arenaRenderer?.ShowRangeIndicator(clamped, g.EffectRadius, g.AccentColor);
                return;
            }

            if (selectedCardIndex < 0 || placementGhost == null || !placementGhost.gameObject.activeSelf) return;

            Vector3 safePos = HeroBase.ClampToArena(world3);
            placementGhost.transform.position = safePos;

            HeroCardData card = heroCardDeck.CurrentOffer[selectedCardIndex];
            arenaRenderer?.ShowRangeIndicator(safePos, card.BaseRange, card.ThemeColor);
        }

        private void HandleKeyboardShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (armedGadget.HasValue) CancelArmedGadget();
                else if (selectedCardIndex >= 0) CancelCardSelection();
                else if (selectedDefender != null && currentState == GameState.WaveCombat) SelectDefender(null);
                else if (currentState == GameState.WaveCombat || currentState == GameState.UpgradePhase || currentState == GameState.Paused)
                    TogglePause();
            }

            if (kb.pKey.wasPressedThisFrame && (currentState == GameState.WaveCombat || currentState == GameState.UpgradePhase || currentState == GameState.Paused))
            {
                TogglePause();
            }

            if (currentState == GameState.Title && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                StartNewRun();
                return;
            }

            if (currentState == GameState.UpgradePhase && isPerkWaveAvailable && !HasPickedRelic)
            {
                if (kb.digit1Key.wasPressedThisFrame) PickPostWaveCard(0);
                else if (kb.digit2Key.wasPressedThisFrame) PickPostWaveCard(1);
                else if (kb.digit3Key.wasPressedThisFrame) PickPostWaveCard(2);
                return;
            }

            if (currentState == GameState.WaveCombat)
            {
                if (wavePrepCountdown > 0f && kb.spaceKey.wasPressedThisFrame)
                {
                    SkipWavePrepCountdown();
                    return;
                }
                if (kb.digit1Key.wasPressedThisFrame) SelectHeroCard(0);
                else if (kb.digit2Key.wasPressedThisFrame) SelectHeroCard(1);
                else if (kb.digit3Key.wasPressedThisFrame) SelectHeroCard(2);
                else if (kb.qKey.wasPressedThisFrame) ArmGadget(GadgetType.Bomb);
                else if (kb.wKey.wasPressedThisFrame) ArmGadget(GadgetType.Frost);
                else if (kb.eKey.wasPressedThisFrame) ArmGadget(GadgetType.Stun);
                else if (kb.tKey.wasPressedThisFrame) ArmGadget(GadgetType.Taunt);
                else if (kb.rKey.wasPressedThisFrame) RefreshHeroCards(freeDraw: false);
                else if (kb.fKey.wasPressedThisFrame) ToggleSpeed();
            }
        }

        private void HandleWorldPointerInput()
        {
            if (currentState != GameState.WaveCombat) return;

            var mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null) return;

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 world3 = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            Vector2 worldPos = new Vector2(world3.x, world3.y);

            // Right-Click: cancel Gadget / Hero Card placement OR command selected Hero to WALK.
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (armedGadget.HasValue)
                {
                    CancelArmedGadget();
                    return;
                }

                if (selectedCardIndex >= 0)
                {
                    CancelCardSelection();
                    return;
                }

                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

                if (selectedDefender is HeroBase selectedHero && selectedHero.IsAlive)
                {
                    selectedHero.CommandMoveTo(world3);
                }
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            // 0. If a Tactical Gadget is armed, detonate / deploy it at cursor.
            if (armedGadget.HasValue)
            {
                TryUseArmedGadgetAt(world3);
                return;
            }

            // 1. If a Hero Card is selected, deploy freely ANYWHERE on the battlefield.
            if (selectedCardIndex >= 0)
            {
                TryDeploySelectedHeroAt(world3);
                return;
            }

            // 2. Check clicking any living Hero to select & inspect / command walk
            for (int i = 0; i < activeHeroes.Count; i++)
            {
                HeroBase hero = activeHeroes[i];
                if (hero != null && hero.IsAlive && Vector2.Distance(worldPos, hero.transform.position) <= 0.72f)
                {
                    SelectDefender(hero);
                    return;
                }
            }

            // 3. Check Main Tower click
            if (Vector2.Distance(worldPos, mainTower.transform.position) <= mainTower.CollisionRadius + 0.4f)
            {
                SelectDefender(mainTower);
                return;
            }

            SelectDefender(null);
        }

        private void ClearAllHeroes()
        {
            for (int i = activeHeroes.Count - 1; i >= 0; i--)
            {
                if (activeHeroes[i] != null)
                {
                    Destroy(activeHeroes[i].gameObject);
                }
            }
            activeHeroes.Clear();
            OnActiveHeroesChanged?.Invoke();
        }

        private void SetState(GameState next)
        {
            currentState = next;
            OnStateChanged?.Invoke(currentState);
        }
    }
}

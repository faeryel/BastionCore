using System.Collections.Generic;
using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BastionCore.UI
{
    // GI241 HCI & UX/UI Redesign for Bastion Core: - Gestalt 3-Zone Top HUD:
    public class BastionUIController : MonoBehaviour
    {
        private GameManager gameManager;
        private Canvas canvas;

        // Top HUD (3-Zone Gestalt Layout)
        private GameObject hudRoot;
        private TextMeshProUGUI waveText;
        private Image waveProgressFill;
        private TextMeshProUGUI remainingText;
        private TextMeshProUGUI coinsText;
        private TextMeshProUGUI killsText;
        private TextMeshProUGUI towerHpText;
        private Image towerHpFill;
        private TextMeshProUGUI squadCapText;
        private TextMeshProUGUI speedBtnLabel;
        private GameObject oopTelemetryRoot;
        private TextMeshProUGUI oopTelemetryText;
        private bool showOopTelemetry;

        // Banner & Boss Bar
        private GameObject bannerPanel;
        private TextMeshProUGUI bannerText;
        private float bannerTimer;

        private GameObject bossBarRoot;
        private TextMeshProUGUI bossNameText;
        private Image bossHpFill;

        // Live In-Combat Hero Card Hand + Tactical Gadget Belt (bottom, visible ONLY during WaveCombat)
        private GameObject combatHeroBar;
        private GameObject combatGadgetBar;
        private TextMeshProUGUI handHeaderText;
        private Button cancelPlacementBtn;
        private readonly List<HeroCardSlotUI> heroCardUIs = new List<HeroCardSlotUI>();
        private readonly List<GadgetBeltSlotUI> gadgetBeltUIs = new List<GadgetBeltSlotUI>();
        private Button rerollBtn;
        private TextMeshProUGUI rerollLabel;

        // Post-Wave Shop Modal (Dynamic height: compact on normal waves, expanded on every 5th Perk wave)
        private GameObject postWaveShopModal;
        private RectTransform shopModalRect;
        private RectTransform gadgetShopRect;
        private RectTransform towerShopRect;
        private RectTransform heroShopRect;
        private TextMeshProUGUI shopHeaderTitle;
        private TextMeshProUGUI shopCoinsText;
        private GameObject perkDraftPopupModal;
        private CanvasGroup perkPopupCanvasGroup;
        private Coroutine perkPopupAnimCoroutine;
        private TextMeshProUGUI perkPopupHeaderText;
        private TextMeshProUGUI perkPopupSubtitleText;
        private GameObject nextPerkNoticeBar;
        private TextMeshProUGUI nextPerkNoticeText;
        private readonly List<Image> perkMilestoneDots = new List<Image>();
        private readonly List<TextMeshProUGUI> perkMilestoneDotLabels = new List<TextMeshProUGUI>();
        private readonly List<RelicCardUI> relicCardUIs = new List<RelicCardUI>();
        private Button shopTabMonolithBtn;
        private Button shopTabHeroesBtn;
        private Image shopTabMonolithBg;
        private Image shopTabHeroesBg;
        private int activeShopTab; // 0 = Monolith & Gadgets, 1 = Hero Classes
        private TextMeshProUGUI bgmBtnLabel;
        private GameObject prepCountdownPanel;
        private TextMeshProUGUI prepCountdownText;
        private Button inspectorSellBtn;
        private TextMeshProUGUI inspectorSellLabel;
        private readonly List<ShopGadgetCardUI> shopGadgetCards = new List<ShopGadgetCardUI>();
        private readonly Dictionary<TowerStatType, Button> towerStatButtons = new Dictionary<TowerStatType, Button>();
        private readonly Dictionary<TowerStatType, TextMeshProUGUI> towerStatLabels = new Dictionary<TowerStatType, TextMeshProUGUI>();
        private readonly List<ShopHeroRowUI> shopHeroRows = new List<ShopHeroRowUI>();
        private Button nextWaveBtn;
        private TextMeshProUGUI nextWaveLabel;

        // Left Squad Roster Panel (during WaveCombat: shows every deployed Hero + live HP + click to select.)
        private GameObject squadRosterPanel;
        private RectTransform squadRosterRect;
        private TextMeshProUGUI squadRosterHeader;
        private TextMeshProUGUI squadRosterEmptyHint;
        private readonly List<SquadRosterRowUI> squadRosterRows = new List<SquadRosterRowUI>();

        // Right Inspector (during WaveCombat when clicking Hero or MainTower)
        private GameObject inspectorPanel;
        private Image inspectorPortrait;
        private TextMeshProUGUI inspectorTitle;
        private TextMeshProUGUI inspectorRoleTag;
        private Image inspectorHpFill;
        private TextMeshProUGUI inspectorHpText;
        private TextMeshProUGUI inspectorStats;
        private TextMeshProUGUI inspectorNextSummary;
        private Button inspectorUpgradeBtn;
        private TextMeshProUGUI inspectorUpgradeLabel;
        private Button inspectorStrategyBtn;
        private TextMeshProUGUI inspectorStrategyLabel;

        // Screens & Modals
        private GameObject titleScreen;
        private TextMeshProUGUI titlePromptText;
        private TextMeshProUGUI titleBestWaveText;
        private GameObject pauseScreen;
        private TextMeshProUGUI pauseTelemetryBtnLabel;
        private GameObject gameOverScreen;
        private TextMeshProUGUI gameOverStatsText;
        private GameObject helpModal;

        // Transition Fade
        private Image fadeOverlay;
        private float fadeAlpha;

        private class HeroCardSlotUI
        {
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image BgImage;
            public Image HeaderStrip;
            public Image Portrait;
            public TextMeshProUGUI HotkeyBadge;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI RoleTag;
            public TextMeshProUGUI Stats;
            public TextMeshProUGUI Cost;
            public Button Button;
            public Outline Border;
        }

        private class RelicCardUI
        {
            public GameObject Root;
            public Image BgImage;
            public Image AccentBar;
            public Image EmblemDiamond;
            public Image CtaBg;
            public TextMeshProUGUI Category;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Desc;
            public TextMeshProUGUI ActionLabel;
            public Button Button;
            public Outline Border;
        }

        private class ShopHeroRowUI
        {
            public GameObject Root;
            public CanvasGroup Group;
            public Button Button;
            public TextMeshProUGUI Label;
            public Image Portrait;
            public Image RoleStrip;
        }

        private class GadgetBeltSlotUI
        {
            public GadgetType Kind;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image BgImage;
            public Image Strip;
            public TextMeshProUGUI Hotkey;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Count;
            public Button Button;
            public Outline Border;
        }

        private class ShopGadgetCardUI
        {
            public GadgetType Kind;
            public CanvasGroup Group;
            public Button Button;
            public TextMeshProUGUI Label;
        }

        private class SquadRosterRowUI
        {
            public GameObject Root;
            public Image BgImage;
            public Image RoleStrip;
            public Image Portrait;
            public TextMeshProUGUI NameText;
            public Image HpFill;
            public TextMeshProUGUI HpText;
            public Button Button;
            public Outline Border;
            public HeroBase BoundHero;
        }

        public void Initialize(GameManager gm, Camera uiCamera)
        {
            gameManager = gm;
            BuildCanvas(uiCamera);
            BuildHUD();
            BuildBossBar();
            BuildBanner();
            BuildCombatHeroBar();
            BuildPostWaveShopModal();
            BuildPerkDraftPopupModal();
            BuildSquadRosterPanel();
            BuildInspectorPanel();
            BuildTitleScreen();
            BuildPauseScreen();
            BuildGameOverScreen();
            BuildHelpModal();
            BuildFadeOverlay();

            SubscribeEvents();
            HandleStateChanged(gameManager.CurrentState);
        }

        private void BuildCanvas(Camera uiCamera)
        {
            var canvasGo = new GameObject("BastionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildHUD()
        {
            hudRoot = new GameObject("HUDRoot", typeof(RectTransform));
            hudRoot.transform.SetParent(canvas.transform, false);
            UIHelper.StretchFull(hudRoot.GetComponent<RectTransform>());

            // Top HUD Bar (Gestalt 3-Zone Architecture: Wave Status | Core & Squad | Gold & Quick Actions)
            var topBar = UIHelper.CreatePanel(
                hudRoot.transform, "TopBar", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.94f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(18f, -86f), new Vector2(-18f, -12f));

            // --- ZONE 1 (LEFT): Wave Number + Live Wave Progress Bar + Milestone Info ---
            waveText = UIHelper.CreateText(topBar, "WaveText", "WAVE 1", 26f, BastionPalette.PersonaWhite, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(waveText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 15f), new Vector2(170f, 30f), new Vector2(0f, 0.5f));

            // Mini Wave Progress Bar (Octalysis Accomplishment + H1 Visibility of System Status)
            var waveProgBg = UIHelper.CreatePanel(topBar, "WaveProgBg", BastionPalette.OutlineDark, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(166f, 9f), new Vector2(360f, 21f), ornateFrame: false);
            UIHelper.AddBorder(waveProgBg.gameObject, BastionPalette.PanelBorder, 1f);
            var waveProgFillRt = UIHelper.CreatePanel(waveProgBg, "Fill", BastionPalette.GoldAccent, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f), ornateFrame: false);
            waveProgressFill = waveProgFillRt.GetComponent<Image>();
            waveProgressFill.type = Image.Type.Filled;
            waveProgressFill.fillMethod = Image.FillMethod.Horizontal;
            waveProgressFill.fillAmount = 0f;

            remainingText = UIHelper.CreateText(topBar, "RemainingText", "MONSTERS: 0 / 9  •  PERK W5  •  BOSS W10", 14f, BastionPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            remainingText.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(remainingText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, -18f), new Vector2(520f, 20f), new Vector2(0f, 0.5f));

            // --- ZONE 2 (CENTER): Monolith HP Bar + Squad Capacity Pill ---
            var hpBg = UIHelper.CreatePanel(topBar, "TowerHpBg", BastionPalette.OutlineDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -15f), new Vector2(130f, 17f), ornateFrame: false);
            UIHelper.AddBorder(hpBg.gameObject, BastionPalette.GoldAccent, 1.5f);

            var hpFillRt = UIHelper.CreatePanel(hpBg, "Fill", BastionPalette.TowerCore, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f), ornateFrame: false);
            towerHpFill = hpFillRt.GetComponent<Image>();
            towerHpFill.type = Image.Type.Filled;
            towerHpFill.fillMethod = Image.FillMethod.Horizontal;
            towerHpFill.fillAmount = 1f;

            towerHpText = UIHelper.CreateText(hpBg, "HpLabel", "MONOLITH HP: 150 / 150", 16f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(towerHpText.rectTransform);

            var squadBg = UIHelper.CreatePanel(topBar, "SquadCapBg", BastionPalette.PanelCardBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(142f, -15f), new Vector2(288f, 17f), ornateFrame: false);
            UIHelper.AddBorder(squadBg.gameObject, BastionPalette.HeroArcher, 1.2f);
            squadCapText = UIHelper.CreateText(squadBg, "SquadLabel", "HEROES: 0 / 10", 15f, BastionPalette.HeroArcher, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(squadCapText.rectTransform);

            // --- ZONE 3 (RIGHT): Gold + Slain + [BGM] + [F] Speed + [?] Help + [P] Pause ---
            coinsText = UIHelper.CreateText(topBar, "CoinsText", "95g", 26f, BastionPalette.PersonaWhite, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(coinsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-416f, 11f), new Vector2(160f, 30f), new Vector2(1f, 0.5f));

            killsText = UIHelper.CreateText(topBar, "KillsText", "SLAIN: 0", 14f, BastionPalette.TextMuted, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(killsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-416f, -15f), new Vector2(160f, 20f), new Vector2(1f, 0.5f));

            var bgmBtn = UIHelper.CreateButton(topBar, "BgmBtn", "BGM: ON", BastionPalette.PanelCardBg, BastionPalette.SuccessGreen, 14f, out bgmBtnLabel);
            SetAnchored(bgmBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-304f, 0f), new Vector2(96f, 44f), new Vector2(1f, 0.5f));
            bgmBtn.onClick.AddListener(() =>
            {
                gameManager.Audio?.ToggleBgm();
                bool on = gameManager.Audio == null || gameManager.Audio.IsBgmEnabled;
                bgmBtnLabel.text = on ? "BGM: ON" : "BGM: OFF";
                bgmBtnLabel.color = on ? BastionPalette.SuccessGreen : BastionPalette.TextMuted;
            });

            var speedBtn = UIHelper.CreateButton(topBar, "SpeedBtn", "1x [F]", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 16f, out speedBtnLabel);
            SetAnchored(speedBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-194f, 0f), new Vector2(102f, 44f), new Vector2(1f, 0.5f));
            speedBtn.onClick.AddListener(() => gameManager.ToggleSpeed());

            var helpBtn = UIHelper.CreateButton(topBar, "HelpBtn", "?", BastionPalette.PanelCardBg, BastionPalette.TowerSecondary, 20f, out _);
            SetAnchored(helpBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-134f, 0f), new Vector2(48f, 44f), new Vector2(1f, 0.5f));
            helpBtn.onClick.AddListener(ToggleHelpModal);

            var pauseBtn = UIHelper.CreateButton(topBar, "PauseBtn", "PAUSE", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 16f, out _);
            SetAnchored(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(106f, 44f), new Vector2(1f, 0.5f));
            pauseBtn.onClick.AddListener(() => gameManager.TogglePause());

            // 4-Second Wave Prep Countdown centered on screen (lets player deploy initial Heroes before Wave 1 spawns)
            var prepRt = UIHelper.CreatePanel(
                hudRoot.transform, "WavePrepCountdown", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.88f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-240f, -112f), new Vector2(240f, 112f));
            prepRt.GetComponent<Image>().raycastTarget = false;
            prepCountdownPanel = prepRt.gameObject;

            var prepLabel = UIHelper.CreateText(prepRt, "PrepHeader", "WAVE 1 INCOMING  •  DEPLOY YOUR HEROES!", 17f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(prepLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), new Vector2(-24f, 26f), new Vector2(0.5f, 0.5f));

            prepCountdownText = UIHelper.CreateText(prepRt, "PrepText", "4", 78f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(prepCountdownText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 8f), new Vector2(-24f, 88f), new Vector2(0.5f, 0.5f));
            UIHelper.AddHardShadow(prepCountdownText.gameObject, BastionPalette.OutlineDark, 3f, -3f);

            var skipPrepBtn = UIHelper.CreateButton(prepRt, "StartNowBtn", "START NOW  [SPACE]", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 15f, out _);
            SetAnchored(skipPrepBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(210f, 40f), new Vector2(0.5f, 0.5f));
            skipPrepBtn.onClick.AddListener(() => gameManager.SkipWavePrepCountdown());
            prepCountdownPanel.SetActive(false);

            // GI161 OOP / Data Structures Telemetry Pill (H8 Minimalist: hidden by default, toggle via [F1] or Pause Menu)
            var dsPanel = UIHelper.CreatePanel(
                hudRoot.transform, "DataStructBadge", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.88f),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -126f), new Vector2(580f, -94f));
            oopTelemetryRoot = dsPanel.gameObject;
            oopTelemetryText = UIHelper.CreateText(dsPanel, "Telemetry", "[F1] SpawnQueue: 0 | Active: 0 | Pool(Dict<Queue>): 0", 14f, BastionPalette.TowerSecondary, TextAlignmentOptions.Left, FontStyles.Bold);
            oopTelemetryText.textWrappingMode = TextWrappingModes.NoWrap;
            UIHelper.StretchFull(oopTelemetryText.rectTransform, 14f, 4f);
            oopTelemetryRoot.SetActive(showOopTelemetry);
        }

        private void BuildBossBar()
        {
            bossBarRoot = UIHelper.CreatePanel(
                hudRoot.transform, "BossBar", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-340f, -158f), new Vector2(340f, -96f)).gameObject;

            bossNameText = UIHelper.CreateText(bossBarRoot.transform, "BossName", "WAVE 10 — FALLEN FOREST MONARCH", 18f, BastionPalette.BossCrown, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(bossNameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -17f), new Vector2(640f, 24f), new Vector2(0.5f, 0.5f));

            var fillBg = UIHelper.CreatePanel(bossBarRoot.transform, "FillBg", BastionPalette.OutlineDark, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 10f), new Vector2(-16f, 28f), ornateFrame: false);
            var fillRt = UIHelper.CreatePanel(fillBg, "Fill", BastionPalette.EnemyBoss, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f), ornateFrame: false);
            bossHpFill = fillRt.GetComponent<Image>();
            bossHpFill.type = Image.Type.Filled;
            bossHpFill.fillMethod = Image.FillMethod.Horizontal;
            bossHpFill.fillAmount = 1f;

            bossBarRoot.SetActive(false);
        }

        private void BuildBanner()
        {
            bannerPanel = UIHelper.CreatePanel(
                hudRoot.transform, "StatusBanner", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-420f, -210f), new Vector2(420f, -166f)).gameObject;

            bannerText = UIHelper.CreateText(bannerPanel.transform, "BannerText", "", 17f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(bannerText.rectTransform, 14f, 4f);
            bannerPanel.SetActive(false);
        }

        // Bottom Hero Card Dock active DURING WaveCombat:
        private void BuildCombatHeroBar()
        {
            // Left Bottom Panel: Hero Card Deck (-780 to +210)
            combatHeroBar = UIHelper.CreatePanel(
                hudRoot.transform, "CombatHeroHand", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.95f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-780f, 20f), new Vector2(210f, 184f)).gameObject;

            handHeaderText = UIHelper.CreateText(
                combatHeroBar.transform, "HandHeader",
                "HERO DECK  •  [1][2][3] DEPLOY ANYWHERE  •  RIGHT-CLICK ARENA TO WALK HERO",
                14f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            handHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(handHeaderText.rectTransform, new Vector2(0f, 1f), new Vector2(0.84f, 1f), new Vector2(18f, -18f), new Vector2(0f, 22f), new Vector2(0f, 0.5f));

            // Explicit CANCEL button shown during Hero Placement OR Armed Gadget Mode (H3: User Control & Freedom)
            cancelPlacementBtn = UIHelper.CreateButton(combatHeroBar.transform, "CancelDeployBtn", "CANCEL [ESC]", BastionPalette.DangerRed, BastionPalette.TextPrimary, 13f, out _);
            SetAnchored(cancelPlacementBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -18f), new Vector2(142f, 24f), new Vector2(1f, 0.5f));
            cancelPlacementBtn.onClick.AddListener(() =>
            {
                gameManager.CancelCardSelection();
                gameManager.CancelArmedGadget();
            });
            cancelPlacementBtn.gameObject.SetActive(false);

            rerollBtn = UIHelper.CreateButton(combatHeroBar.transform, "RerollBtn", $"REROLL [R]\n{GameManager.RerollCost}g", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 15f, out rerollLabel);
            var rrRt = rerollBtn.GetComponent<RectTransform>();
            rrRt.anchorMin = new Vector2(1f, 0f);
            rrRt.anchorMax = new Vector2(1f, 1f);
            rrRt.offsetMin = new Vector2(-132f, 14f);
            rrRt.offsetMax = new Vector2(-12f, -36f);
            rerollBtn.onClick.AddListener(() => gameManager.RefreshHeroCards(freeDraw: false));

            var cardsContainer = new GameObject("CardsContainer", typeof(RectTransform));
            cardsContainer.transform.SetParent(combatHeroBar.transform, false);
            var ccRt = cardsContainer.GetComponent<RectTransform>();
            ccRt.anchorMin = Vector2.zero;
            ccRt.anchorMax = Vector2.one;
            ccRt.offsetMin = new Vector2(10f, 14f);
            ccRt.offsetMax = new Vector2(-140f, -34f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var cardRoot = UIHelper.CreatePanel(ccRt, $"LiveHeroCard_{i}", BastionPalette.PanelCardBg, new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f), new Vector2(5f, 0f), new Vector2(-5f, 0f), ornateFrame: true);
                var cg = cardRoot.gameObject.AddComponent<CanvasGroup>();
                Outline border = UIHelper.AddBorder(cardRoot.gameObject, BastionPalette.PanelBorder, 1.2f);
                var btn = cardRoot.gameObject.AddComponent<Button>();
                var snap = cardRoot.gameObject.AddComponent<PersonaButtonSnap>();
                snap.HoverScale = 1.03f;
                snap.HoverTiltZ = 0f;
                btn.onClick.AddListener(() => gameManager.SelectHeroCard(idx));

                var strip = UIHelper.CreatePanel(cardRoot, "Strip", BastionPalette.HeroArcher, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -7f), new Vector2(-4f, -2f), ornateFrame: false).GetComponent<Image>();

                // Hotkey Badge [1] [2] [3] (H6 & H7)
                var hkBg = UIHelper.CreatePanel(cardRoot, "HotkeyBg", BastionPalette.OutlineDark, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -30f), new Vector2(30f, -10f), ornateFrame: false);
                var hkTxt = UIHelper.CreateText(hkBg, "Hk", $"{i + 1}", 13f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(hkTxt.rectTransform);

                var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                portraitGo.transform.SetParent(cardRoot, false);
                var pRt = portraitGo.GetComponent<RectTransform>();
                SetAnchored(pRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -8f), new Vector2(52f, 52f), new Vector2(0.5f, 0.5f));
                var portraitImg = portraitGo.GetComponent<Image>();
                portraitImg.preserveAspect = true;
                portraitImg.raycastTarget = false;

                var title = UIHelper.CreateText(cardRoot, "Title", "Lumina Ranger", 15f, BastionPalette.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
                title.textWrappingMode = TextWrappingModes.NoWrap;
                SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(72f, -24f), new Vector2(-80f, 22f), new Vector2(0f, 0.5f));

                var role = UIHelper.CreateText(cardRoot, "Role", "[FAST DPS] • Lv.1", 11.5f, BastionPalette.HeroArcher, TextAlignmentOptions.Left, FontStyles.Bold);
                role.textWrappingMode = TextWrappingModes.NoWrap;
                SetAnchored(role.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(72f, -44f), new Vector2(-80f, 18f), new Vector2(0f, 0.5f));

                var stats = UIHelper.CreateText(cardRoot, "Stats", "DMG 14 • SPD 2.2", 11.5f, BastionPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                stats.textWrappingMode = TextWrappingModes.NoWrap;
                SetAnchored(stats.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(72f, 20f), new Vector2(0f, 18f), new Vector2(0f, 0.5f));

                var cost = UIHelper.CreateText(cardRoot, "Cost", "45g", 17f, BastionPalette.GoldAccent, TextAlignmentOptions.Right, FontStyles.Bold);
                cost.textWrappingMode = TextWrappingModes.NoWrap;
                SetAnchored(cost.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 20f), new Vector2(92f, 22f), new Vector2(1f, 0.5f));

                heroCardUIs.Add(new HeroCardSlotUI
                {
                    Root = cardRoot.gameObject,
                    Rect = cardRoot,
                    Group = cg,
                    BgImage = cardRoot.GetComponent<Image>(),
                    HeaderStrip = strip,
                    Portrait = portraitImg,
                    HotkeyBadge = hkTxt,
                    Title = title,
                    RoleTag = role,
                    Stats = stats,
                    Cost = cost,
                    Button = btn,
                    Border = border
                });
            }

            // Right Bottom Panel: Tactical Gadget Belt (+226 to +780)
            combatGadgetBar = UIHelper.CreatePanel(
                hudRoot.transform, "CombatGadgetBelt", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.95f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(226f, 20f), new Vector2(780f, 184f)).gameObject;

            var gHeader = UIHelper.CreateText(
                combatGadgetBar.transform, "GadgetHeader",
                "TACTICAL GADGETS  •  [Q][W][E][T] TO SAVE MONOLITH",
                14f, BastionPalette.TowerSecondary, TextAlignmentOptions.Left, FontStyles.Bold);
            gHeader.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(gHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -18f), new Vector2(-32f, 22f), new Vector2(0f, 0.5f));

            var gContainer = new GameObject("GadgetContainer", typeof(RectTransform));
            gContainer.transform.SetParent(combatGadgetBar.transform, false);
            var gcRt = gContainer.GetComponent<RectTransform>();
            gcRt.anchorMin = Vector2.zero;
            gcRt.anchorMax = Vector2.one;
            gcRt.offsetMin = new Vector2(10f, 14f);
            gcRt.offsetMax = new Vector2(-10f, -34f);

            var allGadgets = gameManager.Gadgets.AllGadgets;
            for (int i = 0; i < allGadgets.Count; i++)
            {
                TacticalGadget g = allGadgets[i];
                GadgetType kind = g.Kind;
                var slotRt = UIHelper.CreatePanel(gcRt, $"GadgetSlot_{kind}", BastionPalette.PanelCardBg, new Vector2(i / 4f, 0f), new Vector2((i + 1) / 4f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f), ornateFrame: true);
                var cg = slotRt.gameObject.AddComponent<CanvasGroup>();
                Outline border = UIHelper.AddBorder(slotRt.gameObject, g.AccentColor, 1.2f);
                var btn = slotRt.gameObject.AddComponent<Button>();
                var snap = slotRt.gameObject.AddComponent<PersonaButtonSnap>();
                snap.HoverScale = 1.03f;
                snap.HoverTiltZ = 0f;
                btn.onClick.AddListener(() => gameManager.ArmGadget(kind));

                var strip = UIHelper.CreatePanel(slotRt, "Strip", g.AccentColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -7f), new Vector2(-4f, -2f), ornateFrame: false).GetComponent<Image>();

                var hkBg = UIHelper.CreatePanel(slotRt, "HotkeyBg", BastionPalette.OutlineDark, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -32f), new Vector2(34f, -10f), ornateFrame: false);
                var hkTxt = UIHelper.CreateText(hkBg, "Hk", g.HotkeyLabel, 13f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(hkTxt.rectTransform);

                Sprite gIcon = UIHelper.GetGadgetIcon(kind);
                if (gIcon != null)
                {
                    var iconGo = new GameObject("GadgetIcon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(slotRt, false);
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = gIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    SetAnchored(iconImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(6f, -38f), new Vector2(46f, 46f), new Vector2(0.5f, 0.5f));
                }

                var nameTxt = UIHelper.CreateText(slotRt, "Name", g.ShortName, 14f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(nameTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 40f), new Vector2(-10f, 20f), new Vector2(0.5f, 0.5f));

                var countTxt = UIHelper.CreateText(slotRt, "Count", "x1", 16f, g.AccentColor, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(countTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-10f, 22f), new Vector2(0.5f, 0.5f));

                gadgetBeltUIs.Add(new GadgetBeltSlotUI
                {
                    Kind = kind,
                    Rect = slotRt,
                    Group = cg,
                    BgImage = slotRt.GetComponent<Image>(),
                    Strip = strip,
                    Hotkey = hkTxt,
                    Name = nameTxt,
                    Count = countTxt,
                    Button = btn,
                    Border = border
                });
            }
        }

        // Dynamic Post-Wave Expedition Camp & Shop Modal:
        private void BuildPostWaveShopModal()
        {
            postWaveShopModal = UIHelper.CreatePanel(
                hudRoot.transform, "PostWaveShopScrim", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.80f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            shopModalRect = UIHelper.CreatePanel(
                postWaveShopModal.transform, "ExpeditionShopModal", BastionPalette.PanelBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-720f, -395f), new Vector2(720f, 385f));

            // Header bar
            shopHeaderTitle = UIHelper.CreateText(shopModalRect, "ShopTitle", "WAVE 1 CLEARED  —  EXPEDITION CAMP & SHOP", 28f, BastionPalette.PersonaWhite, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(shopHeaderTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(28f, -34f), new Vector2(0f, 38f), new Vector2(0f, 0.5f));

            shopCoinsText = UIHelper.CreateText(shopModalRect, "ShopCoins", "GOLD: 150g", 26f, BastionPalette.PersonaWhite, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(shopCoinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -34f), new Vector2(280f, 36f), new Vector2(1f, 0.5f));

            // Compact 5-Wave Perk Milestone Bar (always visible at top of Expedition Camp & Shop)
            var noticeRt = UIHelper.CreatePanel(shopModalRect, "NextPerkNoticeBar", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.88f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -158f), new Vector2(-24f, -66f));
            nextPerkNoticeBar = noticeRt.gameObject;

            nextPerkNoticeText = UIHelper.CreateText(noticeRt, "NoticeText", "PERK MILESTONE PROGRESS  •  ALL HEROES HEALED +40%", 17f, BastionPalette.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(nextPerkNoticeText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.72f, 0.5f), new Vector2(22f, 0f), new Vector2(0f, 56f), new Vector2(0f, 0.5f));

            // 5 visual progress pips on right side of notice bar (Octalysis Core Drive 2)
            for (int d = 0; d < GameManager.PerkWaveInterval; d++)
            {
                var dotRt = UIHelper.CreatePanel(noticeRt, $"PerkDot_{d}", BastionPalette.PanelCardBg, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-280f + d * 52f, -14f), new Vector2(-242f + d * 52f, 14f), ornateFrame: false);
                UIHelper.AddBorder(dotRt.gameObject, BastionPalette.GoldDark, 1.5f);
                var dotLbl = UIHelper.CreateText(dotRt, "DotLbl", d == 4 ? "W5" : $"{d + 1}", 13f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(dotLbl.rectTransform);
                perkMilestoneDots.Add(dotRt.GetComponent<Image>());
                perkMilestoneDotLabels.Add(dotLbl);
            }

            // Clean 2-Tab Bar to reduce visual overload: [ MONOLITH & GADGETS ] | [ HERO CLASSES (7) ]
            shopTabMonolithBtn = UIHelper.CreateButton(shopModalRect, "TabMonolithBtn", "MONOLITH & GADGETS", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 16f, out _);
            shopTabMonolithBg = shopTabMonolithBtn.GetComponent<Image>();
            var t0Rt = shopTabMonolithBtn.GetComponent<RectTransform>();
            t0Rt.anchorMin = new Vector2(0f, 1f);
            t0Rt.anchorMax = new Vector2(0.5f, 1f);
            t0Rt.offsetMin = new Vector2(24f, -214f);
            t0Rt.offsetMax = new Vector2(-8f, -170f);
            shopTabMonolithBtn.onClick.AddListener(() => SetShopTab(0));

            shopTabHeroesBtn = UIHelper.CreateButton(shopModalRect, "TabHeroesBtn", "HERO CLASSES (7)", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 16f, out _);
            shopTabHeroesBg = shopTabHeroesBtn.GetComponent<Image>();
            var t1Rt = shopTabHeroesBtn.GetComponent<RectTransform>();
            t1Rt.anchorMin = new Vector2(0.5f, 1f);
            t1Rt.anchorMax = new Vector2(1f, 1f);
            t1Rt.offsetMin = new Vector2(8f, -214f);
            t1Rt.offsetMax = new Vector2(-24f, -170f);
            shopTabHeroesBtn.onClick.AddListener(() => SetShopTab(1));

            // TAB 0A: TACTICAL GADGETS SHOP (Spacious full-width)
            gadgetShopRect = UIHelper.CreatePanel(shopModalRect, "GadgetsShop", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.88f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -340f), new Vector2(-24f, -226f));
            var gShopHeader = UIHelper.CreateText(gadgetShopRect, "Header", "TACTICAL GADGETS SHOP  (BUY EVERY WAVE — USE [Q][W][E][T] TO PROTECT THE MONOLITH)", 14.5f, BastionPalette.PersonaWhite, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(gShopHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -18f), new Vector2(-32f, 22f), new Vector2(0f, 0.5f));

            var allGadgets = gameManager.Gadgets.AllGadgets;
            for (int i = 0; i < allGadgets.Count; i++)
            {
                TacticalGadget g = allGadgets[i];
                GadgetType kind = g.Kind;
                Button btn = UIHelper.CreateButton(gadgetShopRect, $"BuyGadget_{kind}", "", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 13.5f, out TextMeshProUGUI lbl);
                var cg = btn.gameObject.AddComponent<CanvasGroup>();
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i * 0.25f, 0f);
                rt.anchorMax = new Vector2((i + 1) * 0.25f, 0.72f);
                rt.offsetMin = new Vector2(10f, 8f);
                rt.offsetMax = new Vector2(-10f, -2f);

                UIHelper.CreatePanel(btn.transform, "Strip", g.AccentColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 4f), new Vector2(7f, -4f), ornateFrame: false);
                Sprite shopGIcon = UIHelper.GetGadgetIcon(kind);
                if (shopGIcon != null)
                {
                    var iconGo = new GameObject("ShopGadgetIcon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(btn.transform, false);
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = shopGIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    SetAnchored(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(40f, 40f), new Vector2(0.5f, 0.5f));
                    lbl.alignment = TextAlignmentOptions.Left;
                    lbl.rectTransform.offsetMin = new Vector2(60f, 2f);
                    lbl.rectTransform.offsetMax = new Vector2(-10f, -2f);
                }
                else
                {
                    lbl.alignment = TextAlignmentOptions.Left;
                    lbl.rectTransform.offsetMin = new Vector2(16f, 2f);
                    lbl.rectTransform.offsetMax = new Vector2(-10f, -2f);
                }

                btn.onClick.AddListener(() =>
                {
                    if (gameManager.TryBuyGadget(kind))
                    {
                        RefreshAllUI();
                    }
                });

                shopGadgetCards.Add(new ShopGadgetCardUI
                {
                    Kind = kind,
                    Group = cg,
                    Button = btn,
                    Label = lbl
                });
            }

            // TAB 0B: MAIN MONOLITH UPGRADE SHOP (Spacious full-width 2x2 grid)
            towerShopRect = UIHelper.CreatePanel(shopModalRect, "MonolithShop", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.88f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 92f), new Vector2(-24f, -354f));
            var tHeader = UIHelper.CreateText(towerShopRect, "Header", "MONOLITH UPGRADES  (GOLD)", 16f, BastionPalette.TowerPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(tHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -20f), new Vector2(-32f, 24f), new Vector2(0f, 0.5f));

            TowerStatType[] statTypes = { TowerStatType.MaxHealth, TowerStatType.Armor, TowerStatType.Regen, TowerStatType.Fortify };
            for (int i = 0; i < statTypes.Length; i++)
            {
                TowerStatType st = statTypes[i];
                int col = i % 2;
                int row = i / 2;

                Button btn = UIHelper.CreateButton(towerShopRect, $"ShopTower_{st}", st.ToString(), BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 16f, out TextMeshProUGUI lbl);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(col * 0.5f, (1 - row) * 0.42f);
                rt.anchorMax = new Vector2((col + 1) * 0.5f, (2 - row) * 0.42f);
                rt.offsetMin = new Vector2(12f, 12f);
                rt.offsetMax = new Vector2(-12f, -4f);

                btn.onClick.AddListener(() =>
                {
                    if (gameManager.Tower.TryUpgradeStat(st))
                    {
                        RefreshAllUI();
                    }
                });

                towerStatButtons[st] = btn;
                towerStatLabels[st] = lbl;
            }

            // TAB 1: CLASS-WIDE HERO UPGRADES (Spacious full-width 2x4 grid — no clutter.)
            heroShopRect = UIHelper.CreatePanel(shopModalRect, "HeroesShop", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.88f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 92f), new Vector2(-24f, -226f));
            var hHeader = UIHelper.CreateText(heroShopRect, "Header", "CLASS UPGRADES  (UPGRADES EVERY UNIT OF CLASS)", 15f, BastionPalette.HeroArcher, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(hHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -18f), new Vector2(-32f, 22f), new Vector2(0f, 0.5f));

            var allClasses = gameManager.ClassUpgrades.AllClassUpgrades;
            int totalRows = Mathf.CeilToInt(allClasses.Count / 2f);
            float rowBand = 0.86f / Mathf.Max(1, totalRows);
            for (int i = 0; i < allClasses.Count; i++)
            {
                HeroClassType classType = allClasses[i].HeroType;
                int col = i % 2;
                int row = i / 2;

                Button btn = UIHelper.CreateButton(heroShopRect, $"ShopClass_{classType}", "", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 11.8f, out TextMeshProUGUI lbl);
                var cg = btn.gameObject.AddComponent<CanvasGroup>();
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(col * 0.5f, (totalRows - 1 - row) * rowBand);
                rt.anchorMax = new Vector2((col + 1) * 0.5f, (totalRows - row) * rowBand);
                rt.offsetMin = new Vector2(9f, 5f);
                rt.offsetMax = new Vector2(-9f, -2f);

                var strip = UIHelper.CreatePanel(btn.transform, "RoleStrip", GetClassColor(classType), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 3f), new Vector2(7f, -3f), ornateFrame: false).GetComponent<Image>();

                var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(btn.transform, false);
                var pRt = pGo.GetComponent<RectTransform>();
                SetAnchored(pRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(34f, 34f), new Vector2(0.5f, 0.5f));
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = GetHeroPortrait(classType);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                lbl.alignment = TextAlignmentOptions.Left;
                lbl.rectTransform.offsetMin = new Vector2(52f, 2f);

                btn.onClick.AddListener(() =>
                {
                    IUpgradeable classUpg = gameManager.ClassUpgrades.GetClassUpgrade(classType);
                    if (classUpg.TryUpgrade())
                    {
                        RefreshAllUI();
                    }
                });

                shopHeroRows.Add(new ShopHeroRowUI
                {
                    Root = btn.gameObject,
                    Group = cg,
                    Button = btn,
                    Label = lbl,
                    Portrait = pImg,
                    RoleStrip = strip
                });
            }

            // Bottom CTA: Begin Next Wave
            nextWaveBtn = UIHelper.CreateButton(shopModalRect, "NextWaveBtn", "BEGIN WAVE 2", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 25f, out nextWaveLabel);
            SetAnchored(nextWaveBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(440f, 58f), new Vector2(0.5f, 0.5f));
            nextWaveBtn.onClick.AddListener(() =>
            {
                TriggerFade();
                gameManager.StartNextWave();
            });

            postWaveShopModal.SetActive(false);
            SetShopTab(0);
        }

        private void SetShopTab(int tab)
        {
            activeShopTab = tab;
            bool isMonolith = tab == 0;
            if (gadgetShopRect != null) gadgetShopRect.gameObject.SetActive(isMonolith);
            if (towerShopRect != null) towerShopRect.gameObject.SetActive(isMonolith);
            if (heroShopRect != null) heroShopRect.gameObject.SetActive(!isMonolith);

            if (shopTabMonolithBg != null)
            {
                shopTabMonolithBg.color = isMonolith ? BastionPalette.GoldAccent : BastionPalette.PanelCardBg;
                var txt = shopTabMonolithBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.color = isMonolith ? BastionPalette.OutlineDark : BastionPalette.TextMuted;
            }
            if (shopTabHeroesBg != null)
            {
                shopTabHeroesBg.color = !isMonolith ? BastionPalette.GoldAccent : BastionPalette.PanelCardBg;
                var txt = shopTabHeroesBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.color = !isMonolith ? BastionPalette.OutlineDark : BastionPalette.TextMuted;
            }
        }

        // Dedicated Every-5-Waves Perk Draft Popup Modal (UI / Slay the Spire Tarot Card Style): Pops up automatically after Wave 5, 10, 15..
        private void BuildPerkDraftPopupModal()
        {
            perkDraftPopupModal = UIHelper.CreatePanel(
                hudRoot.transform, "PerkDraftPopupScrim", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.88f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;
            perkPopupCanvasGroup = perkDraftPopupModal.AddComponent<CanvasGroup>();

            // Optional Gilded Art Deco Crest crowning the popup
            Sprite crestSprite = UIHelper.GetTitleCrest();
            if (crestSprite != null)
            {
                var crestGo = new GameObject("PerkPopupCrest", typeof(RectTransform), typeof(Image));
                crestGo.transform.SetParent(perkDraftPopupModal.transform, false);
                var crestImg = crestGo.GetComponent<Image>();
                crestImg.sprite = crestSprite;
                crestImg.preserveAspect = true;
                crestImg.raycastTarget = false;
                SetAnchored(crestImg.rectTransform, new Vector2(0.5f, 0.875f), new Vector2(0.5f, 0.875f), Vector2.zero, new Vector2(560f, 82f), new Vector2(0.5f, 0.5f));
            }

            perkPopupHeaderText = UIHelper.CreateText(
                perkDraftPopupModal.transform, "PerkPopupHeader",
                "WAVE 5 MILESTONE  —  CHOOSE AN EXPEDITION PERK",
                36f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(perkPopupHeaderText.rectTransform, new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f), Vector2.zero, new Vector2(1200f, 52f), new Vector2(0.5f, 0.5f));
            UIHelper.AddHardShadow(perkPopupHeaderText.gameObject, BastionPalette.OutlineDark, 2f, -2f);

            perkPopupSubtitleText = UIHelper.CreateText(
                perkDraftPopupModal.transform, "PerkPopupSubtitle",
                "SELECT 1 OF 3 RANDOM RELIC CARDS (FREE)  •  CLICK A CARD OR PRESS [1] [2] [3]",
                17f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(perkPopupSubtitleText.rectTransform, new Vector2(0.5f, 0.745f), new Vector2(0.5f, 0.745f), Vector2.zero, new Vector2(1050f, 28f), new Vector2(0.5f, 0.5f));

            // 3 Large Vertical Art Deco Relic Cards side-by-side
            float[] cardXOffsets = { -380f, 0f, 380f };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var cardRt = UIHelper.CreatePanel(
                    perkDraftPopupModal.transform, $"PerkPopupCard_{i}", BastionPalette.PanelBg,
                    new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f),
                    new Vector2(cardXOffsets[i] - 170f, -220f), new Vector2(cardXOffsets[i] + 170f, 220f), ornateFrame: true);

                Outline border = UIHelper.AddBorder(cardRt.gameObject, BastionPalette.GoldAccent, 1.8f);
                var btn = cardRt.gameObject.AddComponent<Button>();
                var snap = cardRt.gameObject.AddComponent<PersonaButtonSnap>();
                snap.HoverScale = 1.045f;
                snap.HoverTiltZ = 0f;
                btn.onClick.AddListener(() => gameManager.PickPostWaveCard(idx));

                // Top glowing accent bar
                var accentBar = UIHelper.CreatePanel(cardRt, "AccentBar", BastionPalette.GoldAccent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -14f), new Vector2(-8f, -6f), ornateFrame: false).GetComponent<Image>();

                // Hotkey badge [1] [2] [3]
                var hkBg = UIHelper.CreatePanel(cardRt, "HotkeyBadge", BastionPalette.OutlineDark, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -54f), new Vector2(54f, -22f), ornateFrame: false);
                UIHelper.AddBorder(hkBg.gameObject, BastionPalette.GoldDark, 1.2f);
                var hkTxt = UIHelper.CreateText(hkBg, "Hk", $"{i + 1}", 16f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(hkTxt.rectTransform);

                // Category tag
                var cat = UIHelper.CreateText(cardRt, "Category", "TOWER RELIC", 14.5f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(cat.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -40f), new Vector2(-40f, 24f), new Vector2(0.5f, 0.5f));

                // Decorative Art Deco Arcane Diamond Emblem
                var emblemOuter = UIHelper.CreatePanel(cardRt, "EmblemOuter", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-34f, -146f), new Vector2(34f, -78f), ornateFrame: false);
                emblemOuter.localRotation = Quaternion.Euler(0f, 0f, 45f);
                UIHelper.AddBorder(emblemOuter.gameObject, BastionPalette.GoldAccent, 2f);

                var emblemInner = UIHelper.CreatePanel(emblemOuter, "EmblemInner", BastionPalette.GoldAccent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -18f), new Vector2(18f, 18f), ornateFrame: false).GetComponent<Image>();

                // Card Title
                var title = UIHelper.CreateText(cardRt, "Title", "Gilded Caliber", 26f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -196f), new Vector2(-32f, 36f), new Vector2(0.5f, 0.5f));

                // Subtle gold divider rule
                UIHelper.CreatePanel(cardRt, "Divider", BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.55f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-95f, -222f), new Vector2(95f, -220f), ornateFrame: false);

                // Description
                var desc = UIHelper.CreateText(cardRt, "Desc", "Main Monolith gains +22% DMG.", 17.5f, BastionPalette.TextPrimary, TextAlignmentOptions.Center);
                desc.textWrappingMode = TextWrappingModes.Normal;
                SetAnchored(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -58f), new Vector2(-44f, 112f), new Vector2(0.5f, 0.5f));

                // Bottom Gilded Claim CTA Bar
                var ctaBgRt = UIHelper.CreatePanel(cardRt, "ClaimCtaBg", BastionPalette.GoldAccent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 20f), new Vector2(-22f, 66f), ornateFrame: true);
                var actionLbl = UIHelper.CreateText(ctaBgRt, "Action", "CLAIM PERK", 17f, BastionPalette.OutlineDark, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(actionLbl.rectTransform);

                relicCardUIs.Add(new RelicCardUI
                {
                    Root = cardRt.gameObject,
                    BgImage = cardRt.GetComponent<Image>(),
                    AccentBar = accentBar,
                    EmblemDiamond = emblemInner,
                    CtaBg = ctaBgRt.GetComponent<Image>(),
                    Category = cat,
                    Title = title,
                    Desc = desc,
                    ActionLabel = actionLbl,
                    Button = btn,
                    Border = border
                });
            }

            perkDraftPopupModal.SetActive(false);
        }

        private void TriggerPerkPopupAnimation()
        {
            if (!gameObject.activeInHierarchy || perkDraftPopupModal == null) return;
            if (perkPopupAnimCoroutine != null) StopCoroutine(perkPopupAnimCoroutine);
            perkPopupAnimCoroutine = StartCoroutine(AnimatePerkPopupRoutine());
        }

        private System.Collections.IEnumerator AnimatePerkPopupRoutine()
        {
            if (perkPopupCanvasGroup != null) perkPopupCanvasGroup.alpha = 0f;
            for (int i = 0; i < relicCardUIs.Count; i++)
            {
                if (relicCardUIs[i].Root != null)
                    relicCardUIs[i].Root.transform.localScale = Vector3.one * 0.72f;
            }

            float elapsed = 0f;
            const float totalDuration = 0.44f;
            while (elapsed < totalDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (perkPopupCanvasGroup != null)
                    perkPopupCanvasGroup.alpha = Mathf.Clamp01(elapsed / 0.16f);

                for (int i = 0; i < relicCardUIs.Count; i++)
                {
                    if (relicCardUIs[i].Root == null) continue;
                    float delay = i * 0.08f;
                    float t = Mathf.Clamp01((elapsed - delay) / 0.24f);
                    // Snappy spring overshoot curve (0.72 -> 1.05 -> 1.00)
                    float ease = t < 0.7f
                        ? Mathf.Lerp(0.72f, 1.05f, t / 0.7f)
                        : Mathf.Lerp(1.05f, 1.00f, (t - 0.7f) / 0.3f);
                    relicCardUIs[i].Root.transform.localScale = Vector3.one * ease;
                }
                yield return null;
            }

            if (perkPopupCanvasGroup != null) perkPopupCanvasGroup.alpha = 1f;
            for (int i = 0; i < relicCardUIs.Count; i++)
            {
                if (relicCardUIs[i].Root != null)
                    relicCardUIs[i].Root.transform.localScale = Vector3.one;
            }
            perkPopupAnimCoroutine = null;
        }

        // Left-side Squad Roster Panel (visible during WaveCombat): Displays all currently deployed Heroes with portraits, Class Level, and live HP bars.
        private void BuildSquadRosterPanel()
        {
            squadRosterRect = UIHelper.CreatePanel(
                hudRoot.transform, "SquadRosterPanel", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.92f),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -228f), new Vector2(262f, -134f));
            squadRosterPanel = squadRosterRect.gameObject;

            squadRosterHeader = UIHelper.CreateText(squadRosterRect, "RosterHeader", "MY HEROES  (0 / 10)", 14.5f, BastionPalette.PersonaWhite, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(squadRosterHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -20f), new Vector2(-28f, 22f), new Vector2(0f, 0.5f));

            squadRosterEmptyHint = UIHelper.CreateText(squadRosterRect, "EmptyHint", "No Heroes deployed.\nPress [1][2][3] below!", 13f, BastionPalette.TextMuted, TextAlignmentOptions.Center);
            SetAnchored(squadRosterEmptyHint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(-24f, 44f), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < GameManager.MaxActiveHeroes; i++)
            {
                int rowIdx = i;
                float topY = -40f - i * 52f;
                var rowRt = UIHelper.CreatePanel(
                    squadRosterRect, $"RosterRow_{i}", BastionPalette.PanelCardBg,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(10f, topY - 46f), new Vector2(-10f, topY), ornateFrame: false);

                Outline border = UIHelper.AddBorder(rowRt.gameObject, BastionPalette.PanelBorder, 1.2f);
                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (rowIdx < squadRosterRows.Count && squadRosterRows[rowIdx].BoundHero != null && squadRosterRows[rowIdx].BoundHero.IsAlive)
                    {
                        gameManager.SelectDefender(squadRosterRows[rowIdx].BoundHero);
                    }
                });

                var strip = UIHelper.CreatePanel(rowRt, "Strip", BastionPalette.HeroArcher, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 2f), new Vector2(4f, -2f), ornateFrame: false).GetComponent<Image>();

                var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(rowRt, false);
                var pRt = pGo.GetComponent<RectTransform>();
                SetAnchored(pRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(32f, 32f), new Vector2(0.5f, 0.5f));
                var pImg = pGo.GetComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                var nameTxt = UIHelper.CreateText(rowRt, "Name", "Bastion Vanguard Lv.1", 12.5f, BastionPalette.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
                nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                SetAnchored(nameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(46f, -13f), new Vector2(-52f, 18f), new Vector2(0f, 0.5f));

                var hpBg = UIHelper.CreatePanel(rowRt, "HpBg", BastionPalette.OutlineDark, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(46f, 7f), new Vector2(-8f, 20f), ornateFrame: false);
                var hpFillRt = UIHelper.CreatePanel(hpBg, "Fill", BastionPalette.SuccessGreen, Vector2.zero, Vector2.one, new Vector2(1.5f, 1.5f), new Vector2(-1.5f, -1.5f), ornateFrame: false);
                var hpFillImg = hpFillRt.GetComponent<Image>();
                hpFillImg.type = Image.Type.Filled;
                hpFillImg.fillMethod = Image.FillMethod.Horizontal;
                hpFillImg.fillAmount = 1f;

                var hpTxt = UIHelper.CreateText(hpBg, "HpTxt", "220/220", 10.5f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                UIHelper.StretchFull(hpTxt.rectTransform);

                rowRt.gameObject.SetActive(false);

                squadRosterRows.Add(new SquadRosterRowUI
                {
                    Root = rowRt.gameObject,
                    BgImage = rowRt.GetComponent<Image>(),
                    RoleStrip = strip,
                    Portrait = pImg,
                    NameText = nameTxt,
                    HpFill = hpFillImg,
                    HpText = hpTxt,
                    Button = btn,
                    Border = border
                });
            }

            squadRosterPanel.SetActive(false);
        }

        private void BuildInspectorPanel()
        {
            inspectorPanel = UIHelper.CreatePanel(
                hudRoot.transform, "DefenderInspector", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.95f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-362f, -188f), new Vector2(-18f, 212f)).gameObject;

            // Portrait
            var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(inspectorPanel.transform, false);
            var pRt = pGo.GetComponent<RectTransform>();
            SetAnchored(pRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -38f), new Vector2(46f, 46f), new Vector2(0.5f, 0.5f));
            inspectorPortrait = pGo.GetComponent<Image>();
            inspectorPortrait.preserveAspect = true;
            inspectorPortrait.raycastTarget = false;

            // Close [X] button (H3: User Control & Freedom)
            var closeBtn = UIHelper.CreateButton(inspectorPanel.transform, "CloseInspectorBtn", "X", BastionPalette.PanelCardBg, BastionPalette.TextMuted, 15f, out _);
            SetAnchored(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(30f, 30f), new Vector2(0.5f, 0.5f));
            closeBtn.onClick.AddListener(() => gameManager.SelectDefender(null));

            inspectorTitle = UIHelper.CreateText(inspectorPanel.transform, "Title", "Bastion Vanguard", 18f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            inspectorTitle.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(inspectorTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(66f, -26f), new Vector2(-106f, 24f), new Vector2(0f, 0.5f));

            inspectorRoleTag = UIHelper.CreateText(inspectorPanel.transform, "RoleTag", "[MELEE TANK]  •  Lv.2", 13f, BastionPalette.TowerSecondary, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(inspectorRoleTag.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(66f, -47f), new Vector2(-84f, 18f), new Vector2(0f, 0.5f));

            // Visual HP Bar inside Inspector (H1)
            var hpBg = UIHelper.CreatePanel(inspectorPanel.transform, "UnitHpBg", BastionPalette.OutlineDark, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -92f), new Vector2(-16f, -70f), ornateFrame: false);
            UIHelper.AddBorder(hpBg.gameObject, BastionPalette.PanelBorder, 1f);
            var hpFillRt = UIHelper.CreatePanel(hpBg, "Fill", BastionPalette.SuccessGreen, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f), ornateFrame: false);
            inspectorHpFill = hpFillRt.GetComponent<Image>();
            inspectorHpFill.type = Image.Type.Filled;
            inspectorHpFill.fillMethod = Image.FillMethod.Horizontal;
            inspectorHpFill.fillAmount = 1f;

            inspectorHpText = UIHelper.CreateText(hpBg, "HpTxt", "HP 420 / 420", 13f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(inspectorHpText.rectTransform);

            inspectorStats = UIHelper.CreateText(inspectorPanel.transform, "Stats", "", 14f, BastionPalette.TextPrimary, TextAlignmentOptions.TopLeft);
            SetAnchored(inspectorStats.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -124f), new Vector2(-32f, 44f), new Vector2(0f, 0.5f));

            inspectorNextSummary = UIHelper.CreateText(inspectorPanel.transform, "NextSummary", "", 12.5f, BastionPalette.TextPrimary, TextAlignmentOptions.TopLeft);
            SetAnchored(inspectorNextSummary.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -184f), new Vector2(-32f, 74f), new Vector2(0f, 0.5f));

            inspectorStrategyBtn = UIHelper.CreateButton(inspectorPanel.transform, "StrategyBtn", "TARGET: CLOSEST", BastionPalette.PanelCardBg, BastionPalette.TowerSecondary, 13.5f, out inspectorStrategyLabel);
            SetAnchored(inspectorStrategyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 122f), new Vector2(-32f, 36f), new Vector2(0f, 0.5f));
            inspectorStrategyBtn.onClick.AddListener(() =>
            {
                if (gameManager.SelectedDefender != null)
                {
                    gameManager.SelectedDefender.CycleTargetingStrategy();
                    RefreshInspector();
                }
            });

            inspectorUpgradeBtn = UIHelper.CreateButton(inspectorPanel.transform, "UpgradeHeroBtn", "UPGRADE ALL", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 14f, out inspectorUpgradeLabel);
            SetAnchored(inspectorUpgradeBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 76f), new Vector2(-32f, 40f), new Vector2(0f, 0.5f));
            inspectorUpgradeBtn.onClick.AddListener(() =>
            {
                if (gameManager.SelectedDefender is HeroBase selectedHero)
                {
                    IUpgradeable classUpg = gameManager.ClassUpgrades.GetClassUpgrade(selectedHero.CardData.HeroType);
                    if (classUpg.TryUpgrade())
                    {
                        RefreshAllUI();
                    }
                }
            });

            inspectorSellBtn = UIHelper.CreateButton(inspectorPanel.transform, "SellHeroBtn", "SELL HERO (+35g)", BastionPalette.WithAlpha(BastionPalette.DangerRed, 0.85f), BastionPalette.TextPrimary, 13.5f, out inspectorSellLabel);
            SetAnchored(inspectorSellBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 28f), new Vector2(-32f, 36f), new Vector2(0f, 0.5f));
            inspectorSellBtn.onClick.AddListener(() =>
            {
                if (gameManager.SelectedDefender is HeroBase selectedHero)
                {
                    gameManager.SellHero(selectedHero);
                }
            });

            inspectorPanel.SetActive(false);
        }

        private void BuildTitleScreen()
        {
            titleScreen = UIHelper.CreatePanel(canvas.transform, "TitleScreen", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.50f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            // 1. Top Prestige Game Logo (auto-loads transparent PNG Resources/UI/ui_game_logo)
            Texture2D logoTex = Resources.Load<Texture2D>("UI/ui_game_logo");
            if (logoTex != null)
            {
                logoTex.filterMode = FilterMode.Bilinear;
                var logoGo = new GameObject("GameLogoImage", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(titleScreen.transform, false);
                var logoImg = logoGo.GetComponent<Image>();
                logoImg.sprite = Sprite.Create(logoTex, new Rect(0, 0, logoTex.width, logoTex.height), new Vector2(0.5f, 0.5f), 100f);
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
                SetAnchored(logoImg.rectTransform, new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f), Vector2.zero, new Vector2(980f, 322f), new Vector2(0.5f, 0.5f));
            }
            else
            {
                Sprite crestSprite = UIHelper.GetTitleCrest();
                if (crestSprite != null)
                {
                    var crestGo = new GameObject("TitleCrest", typeof(RectTransform), typeof(Image));
                    crestGo.transform.SetParent(titleScreen.transform, false);
                    var crestImg = crestGo.GetComponent<Image>();
                    crestImg.sprite = crestSprite;
                    crestImg.preserveAspect = true;
                    crestImg.raycastTarget = false;
                    SetAnchored(crestImg.rectTransform, new Vector2(0.5f, 0.895f), new Vector2(0.5f, 0.895f), Vector2.zero, new Vector2(680f, 92f), new Vector2(0.5f, 0.5f));
                }
                else
                {
                    UIHelper.CreatePanel(titleScreen.transform, "TopGoldRule", BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.72f), new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), new Vector2(-280f, -1f), new Vector2(280f, 1f), ornateFrame: false);
                }

                var titleTmp = UIHelper.CreateText(titleScreen.transform, "GameTitle", "BASTION CORE", 96f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(titleTmp.rectTransform, new Vector2(0.5f, 0.795f), new Vector2(0.5f, 0.795f), Vector2.zero, new Vector2(1150f, 114f), new Vector2(0.5f, 0.5f));
                UIHelper.AddHardShadow(titleTmp.gameObject, BastionPalette.OutlineDark, 3f, -3f);

                UIHelper.CreatePanel(titleScreen.transform, "BotGoldRule", BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.75f), new Vector2(0.5f, 0.725f), new Vector2(0.5f, 0.725f), new Vector2(-260f, -1f), new Vector2(260f, 1f), ornateFrame: false);

                var subtitle = UIHelper.CreateText(titleScreen.transform, "Subtitle", "EXPEDITION 33 INSPIRED  •  ENDLESS TACTICAL TOWER DEFENSE", 19f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.690f), new Vector2(0.5f, 0.690f), Vector2.zero, new Vector2(1100f, 30f), new Vector2(0.5f, 0.5f));
            }

            // Record Badge Pill
            var bestPill = UIHelper.CreatePanel(titleScreen.transform, "BestWavePill", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.88f), new Vector2(0.5f, 0.632f), new Vector2(0.5f, 0.632f), new Vector2(-210f, -18f), new Vector2(210f, 18f), ornateFrame: true);
            titleBestWaveText = UIHelper.CreateText(bestPill, "BestWave", "NEW EXPEDITION READY", 16f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(titleBestWaveText.rectTransform, 12f, 2f);

            // 2. Main Menu Action Buttons (Primary Gold CTA + Secondary Row: Guide & BGM Toggle)
            var playBtn = UIHelper.CreateButton(titleScreen.transform, "PlayButton", "BEGIN EXPEDITION", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 28f, out _);
            SetAnchored(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.365f), new Vector2(0.5f, 0.365f), Vector2.zero, new Vector2(420f, 68f), new Vector2(0.5f, 0.5f));
            playBtn.onClick.AddListener(() =>
            {
                TriggerFade();
                gameManager.StartNewRun();
            });

            var guideBtn = UIHelper.CreateButton(titleScreen.transform, "HowToPlayBtn", "HOW TO PLAY  [H]", BastionPalette.PanelBg, BastionPalette.TextPrimary, 17.5f, out _);
            SetAnchored(guideBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.270f), new Vector2(0.5f, 0.270f), new Vector2(-108f, 0f), new Vector2(204f, 46f), new Vector2(0.5f, 0.5f));
            guideBtn.onClick.AddListener(ToggleHelpModal);

            var titleBgmBtn = UIHelper.CreateButton(titleScreen.transform, "TitleBgmBtn", "MUSIC: ON", BastionPalette.PanelBg, BastionPalette.SuccessGreen, 17.5f, out TextMeshProUGUI titleBgmLbl);
            SetAnchored(titleBgmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.270f), new Vector2(0.5f, 0.270f), new Vector2(108f, 0f), new Vector2(204f, 46f), new Vector2(0.5f, 0.5f));
            titleBgmBtn.onClick.AddListener(() =>
            {
                gameManager.Audio?.ToggleBgm();
                bool on = gameManager.Audio == null || gameManager.Audio.IsBgmEnabled;
                titleBgmLbl.text = on ? "MUSIC: ON" : "MUSIC: OFF";
                titleBgmLbl.color = on ? BastionPalette.SuccessGreen : BastionPalette.TextMuted;
                if (bgmBtnLabel != null)
                {
                    bgmBtnLabel.text = on ? "BGM: ON" : "BGM: OFF";
                    bgmBtnLabel.color = on ? BastionPalette.SuccessGreen : BastionPalette.TextMuted;
                }
            });

            // 3. 7-Class Expedition Hero Showcase Strip
            var showcaseBar = UIHelper.CreatePanel(titleScreen.transform, "HeroShowcaseStrip", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.86f), new Vector2(0.5f, 0.145f), new Vector2(0.5f, 0.145f), new Vector2(-560f, -46f), new Vector2(560f, 46f), ornateFrame: true);
            HeroClassType[] showcaseOrder =
            {
                HeroClassType.Paladin, HeroClassType.Frost, HeroClassType.Archer,
                HeroClassType.Mage, HeroClassType.Lightning, HeroClassType.Healer, HeroClassType.Engineer
            };
            string[] shortNames = { "Vanguard", "Frostblade", "Marksman", "Painter", "Arcanist", "Mender", "Artisan" };
            for (int i = 0; i < showcaseOrder.Length; i++)
            {
                float x0 = i / (float)showcaseOrder.Length;
                float x1 = (i + 1) / (float)showcaseOrder.Length;
                var cell = UIHelper.CreatePanel(showcaseBar, $"Showcase_{showcaseOrder[i]}", BastionPalette.WithAlpha(BastionPalette.PanelCardBg, 0.72f), new Vector2(x0, 0f), new Vector2(x1, 1f), new Vector2(5f, 8f), new Vector2(-5f, -8f), ornateFrame: false);
                UIHelper.CreatePanel(cell, "TopAccent", GetClassColor(showcaseOrder[i]), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), Vector2.zero, ornateFrame: false);

                var pGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(cell, false);
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = GetHeroPortrait(showcaseOrder[i]);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                SetAnchored(pImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -29f), new Vector2(44f, 44f), new Vector2(0.5f, 0.5f));

                var nLbl = UIHelper.CreateText(cell, "Name", shortNames[i], 12.5f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(nLbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-6f, 18f), new Vector2(0.5f, 0.5f));
            }

            // 4. Bottom Feature & Controls Footer Strip
            var footer = UIHelper.CreatePanel(titleScreen.transform, "TitleFooter", BastionPalette.WithAlpha(BastionPalette.OutlineDark, 0.84f), new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 38f), ornateFrame: false);
            titlePromptText = UIHelper.CreateText(footer, "Prompt", "PRESS [SPACE] TO BEGIN  •  7 CLASSES (MAX 2/CLASS)  •  14 PERKS (EVERY 5 WAVES)  •  4 GADGETS  •  HERO SYNERGY COMBOS", 14f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(titlePromptText.rectTransform, 16f, 2f);
        }

        private void BuildPauseScreen()
        {
            pauseScreen = UIHelper.CreatePanel(canvas.transform, "PauseScreen", BastionPalette.ScrimDark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var card = UIHelper.CreatePanel(pauseScreen.transform, "PauseCard", BastionPalette.PanelBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-250f, -260f), new Vector2(250f, 260f));

            var heading = UIHelper.CreateText(card, "Heading", "PAUSED", 38f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(400f, 48f), new Vector2(0.5f, 0.5f));

            var sfxLbl = UIHelper.CreateText(card, "SfxLabel", "SFX VOLUME", 16f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(sfxLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(360f, 22f), new Vector2(0.5f, 0.5f));

            var sliderGo = new GameObject("SfxSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(card, false);
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            SetAnchored(sliderRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(330f, 26f), new Vector2(0.5f, 0.5f));

            UIHelper.CreatePanel(sliderRt, "Bg", BastionPalette.OutlineDark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false);
            var fillArea = UIHelper.CreatePanel(sliderRt, "FillArea", Color.clear, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), ornateFrame: false);
            var fillImg = UIHelper.CreatePanel(fillArea, "Fill", BastionPalette.TowerCore, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false);
            var handleArea = UIHelper.CreatePanel(sliderRt, "HandleArea", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false);
            var handleImg = UIHelper.CreatePanel(handleArea, "Handle", BastionPalette.GoldAccent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -14f), new Vector2(10f, 14f), ornateFrame: false);

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fillImg;
            slider.handleRect = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = gameManager.Audio != null ? gameManager.Audio.SfxVolume : 0.7f;
            slider.onValueChanged.AddListener(v => gameManager.Audio?.SetSfxVolume(v));

            var resumeBtn = UIHelper.CreateButton(card, "ResumeBtn", "RESUME  [ESC]", BastionPalette.SuccessGreen, BastionPalette.OutlineDark, 22f, out _);
            SetAnchored(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 294f), new Vector2(340f, 52f), new Vector2(0.5f, 0.5f));
            resumeBtn.onClick.AddListener(() => gameManager.TogglePause());

            var guideBtn = UIHelper.CreateButton(card, "GuideBtn", "HOW TO PLAY  [H]", BastionPalette.PanelCardBg, BastionPalette.TowerSecondary, 18f, out _);
            SetAnchored(guideBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 232f), new Vector2(340f, 46f), new Vector2(0.5f, 0.5f));
            guideBtn.onClick.AddListener(ToggleHelpModal);

            var dsBtn = UIHelper.CreateButton(card, "TelemetryBtn", "OOP TELEMETRY [F1]: OFF", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 16f, out pauseTelemetryBtnLabel);
            SetAnchored(dsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 174f), new Vector2(340f, 44f), new Vector2(0.5f, 0.5f));
            dsBtn.onClick.AddListener(ToggleOopTelemetry);

            var restartBtn = UIHelper.CreateButton(card, "RestartBtn", "RESTART EXPEDITION", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 18f, out _);
            SetAnchored(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(340f, 46f), new Vector2(0.5f, 0.5f));
            restartBtn.onClick.AddListener(() => { TriggerFade(); gameManager.StartNewRun(); });

            var titleBtn = UIHelper.CreateButton(card, "TitleBtn", "TITLE SCREEN", BastionPalette.PanelCardBg, BastionPalette.TextMuted, 17f, out _);
            SetAnchored(titleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(340f, 44f), new Vector2(0.5f, 0.5f));
            titleBtn.onClick.AddListener(() => { TriggerFade(); gameManager.EnterTitleState(); });

            pauseScreen.SetActive(false);
        }

        private void BuildGameOverScreen()
        {
            gameOverScreen = UIHelper.CreatePanel(canvas.transform, "GameOverScreen", BastionPalette.ScrimDark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var card = UIHelper.CreatePanel(gameOverScreen.transform, "GameOverCard", BastionPalette.PanelBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -210f), new Vector2(300f, 210f));

            var heading = UIHelper.CreateText(card, "Heading", "MONOLITH SHATTERED", 40f, BastionPalette.DangerRed, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(540f, 54f), new Vector2(0.5f, 0.5f));

            gameOverStatsText = UIHelper.CreateText(card, "RunStats", "", 24f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(gameOverStatsText.rectTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(520f, 130f), new Vector2(0.5f, 0.5f));

            var retryBtn = UIHelper.CreateButton(card, "RetryBtn", "NEW EXPEDITION", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 24f, out _);
            SetAnchored(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(340f, 56f), new Vector2(0.5f, 0.5f));
            retryBtn.onClick.AddListener(() => { TriggerFade(); gameManager.StartNewRun(); });

            var titleBtn = UIHelper.CreateButton(card, "TitleBtn", "TITLE SCREEN", BastionPalette.PanelCardBg, BastionPalette.TextMuted, 18f, out _);
            SetAnchored(titleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(340f, 46f), new Vector2(0.5f, 0.5f));
            titleBtn.onClick.AddListener(() => { TriggerFade(); gameManager.EnterTitleState(); });

            gameOverScreen.SetActive(false);
        }

        // Built-in Quick Guide Modal (H10: Help & Documentation + Week 5 User-Centred Design Onboarding).
        private void BuildHelpModal()
        {
            helpModal = UIHelper.CreatePanel(canvas.transform, "HelpModalScrim", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var card = UIHelper.CreatePanel(helpModal.transform, "HelpCard", BastionPalette.PanelBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560f, -320f), new Vector2(560f, 320f));

            var heading = UIHelper.CreateText(card, "Heading", "HOW TO PLAY  —  EXPEDITION FIELD GUIDE", 30f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0.85f, 1f), new Vector2(28f, -38f), new Vector2(0f, 38f), new Vector2(0f, 0.5f));

            var closeX = UIHelper.CreateButton(card, "CloseHelpX", "X", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 18f, out _);
            SetAnchored(closeX.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -38f), new Vector2(40f, 40f), new Vector2(0.5f, 0.5f));
            closeX.onClick.AddListener(ToggleHelpModal);

            (string Title, Color Accent, string Body)[] tips =
            {
                ("1. SUMMON HEROES ANYWHERE", BastionPalette.HeroArcher,
                 "Press [1][2][3] or click a Hero Card, then click ANYWHERE in the clearing to deploy. Press [R] to Reroll (15g). Right-click the arena to walk a selected Hero."),
                ("2. PROTECT THE MONOLITH WITH GADGETS", BastionPalette.GoldAccent,
                 "Monsters march straight for the MONOLITH BASE! Use Tactical Gadgets ([Q] Bomb, [W] Frost, [E] Stun, [T] Taunt Beacon) at the right moment to stop them!"),
                ("3. SHOP EVERY WAVE & CLASS UPGRADES", BastionPalette.HeroPaladin,
                 "After every wave, buy Gadget charges (Bomb / Frost / Stun / Taunt), upgrade the Monolith, or upgrade an entire HERO CLASS (levels up ALL units of that class!)."),
                ("4. MILESTONES & CONTROLS", BastionPalette.EnemyBoss,
                 "Every 5 Waves: draft 1 of 3 FREE Random Perks.\nEvery 10 Waves: Fallen Forest Monarch Boss!\nKeys: [1-3] Heroes • [Q/W/E/T] Gadgets • [R] Reroll • [F] 1x/2x • [F1] OOP Stats")
            };

            for (int i = 0; i < tips.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var box = UIHelper.CreatePanel(card, $"GuideCard_{i}", BastionPalette.PanelCardBg, new Vector2(col * 0.5f, 0.17f + (1 - row) * 0.34f), new Vector2((col + 1) * 0.5f, 0.17f + (2 - row) * 0.34f), new Vector2(22f, 10f), new Vector2(-22f, -10f));
                UIHelper.CreatePanel(box, "Bar", tips[i].Accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -7f), new Vector2(-4f, -2f), ornateFrame: false);

                var t = UIHelper.CreateText(box, "Title", tips[i].Title, 18f, tips[i].Accent, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchored(t.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -28f), new Vector2(-32f, 26f), new Vector2(0f, 0.5f));

                var b = UIHelper.CreateText(box, "Body", tips[i].Body, 15f, BastionPalette.TextPrimary, TextAlignmentOptions.TopLeft);
                b.textWrappingMode = TextWrappingModes.Normal;
                SetAnchored(b.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-32f, -64f), new Vector2(0.5f, 0.5f));
            }

            var okBtn = UIHelper.CreateButton(card, "GotItBtn", "GOT IT  —  BACK TO GAME", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 22f, out _);
            SetAnchored(okBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(360f, 54f), new Vector2(0.5f, 0.5f));
            okBtn.onClick.AddListener(ToggleHelpModal);

            helpModal.SetActive(false);
        }

        public void ToggleHelpModal()
        {
            if (helpModal == null) return;
            helpModal.SetActive(!helpModal.activeSelf);
        }

        public void ToggleOopTelemetry()
        {
            showOopTelemetry = !showOopTelemetry;
            if (oopTelemetryRoot != null) oopTelemetryRoot.SetActive(showOopTelemetry);
            if (pauseTelemetryBtnLabel != null)
                pauseTelemetryBtnLabel.text = showOopTelemetry ? "OOP TELEMETRY [F1]: ON" : "OOP TELEMETRY [F1]: OFF";
        }

        private void BuildFadeOverlay()
        {
            var rt = UIHelper.CreatePanel(canvas.transform, "TransitionFade", BastionPalette.WithAlpha(BastionPalette.OutlineDark, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false);
            fadeOverlay = rt.GetComponent<Image>();
            fadeOverlay.raycastTarget = false;
        }

        private void TriggerFade()
        {
            fadeAlpha = 0.85f;
            if (fadeOverlay != null) fadeOverlay.color = BastionPalette.WithAlpha(BastionPalette.OutlineDark, fadeAlpha);
        }

        private void SubscribeEvents()
        {
            gameManager.OnStateChanged += HandleStateChanged;
            gameManager.OnCardOfferChanged += RefreshHeroCardsUI;
            gameManager.OnPostWaveCardsChanged += RefreshPostWaveShopUI;
            gameManager.OnActiveHeroesChanged += RefreshAllUI;
            gameManager.OnSelectedDefenderChanged += _ => { RefreshInspector(); RefreshSquadRosterUI(); };
            gameManager.OnBannerMessage += ShowBanner;
            gameManager.OnSpeedChanged += spd => { if (speedBtnLabel != null) speedBtnLabel.text = $"{spd:0}x [F]"; };
            gameManager.OnGadgetSelectionChanged += RefreshHeroCardsUI;
            gameManager.OnWavePrepChanged += HandleWavePrepChanged;
            gameManager.Gadgets.OnGadgetsChanged += RefreshAllUI;

            gameManager.Economy.OnCoinsChanged += _ => RefreshEconomyAndButtons();
            gameManager.Economy.OnKillsChanged += k => { if (killsText != null) killsText.text = $"SLAIN: {k}"; };
            gameManager.Tower.OnHealthChanged += HandleTowerHealthChanged;
            gameManager.Tower.OnStatsChanged += RefreshAllUI;

            gameManager.Waves.OnWaveStarted += (_, _) => RefreshWaveHeader();
            gameManager.Waves.OnRemainingEnemiesChanged += _ => RefreshWaveHeader();
            gameManager.Waves.OnBossSpawned += HandleBossSpawned;
            gameManager.Waves.OnBossHealthChanged += HandleBossHealthChanged;
            gameManager.Waves.OnBossDefeated += () => { if (bossBarRoot != null) bossBarRoot.SetActive(false); };
        }

        private void HandleStateChanged(GameState state)
        {
            if (helpModal != null && state != GameState.Title) helpModal.SetActive(false);

            titleScreen.SetActive(state == GameState.Title);
            hudRoot.SetActive(state != GameState.Title);
            pauseScreen.SetActive(state == GameState.Paused);
            gameOverScreen.SetActive(state == GameState.GameOver);

            combatHeroBar.SetActive(state == GameState.WaveCombat);
            if (combatGadgetBar != null) combatGadgetBar.SetActive(state == GameState.WaveCombat);
            if (squadRosterPanel != null) squadRosterPanel.SetActive(state == GameState.WaveCombat);

            bool showPerkPopup = state == GameState.UpgradePhase && gameManager.IsPerkWaveAvailable && !gameManager.HasPickedRelic;
            bool wasPopupOpen = perkDraftPopupModal != null && perkDraftPopupModal.activeSelf;
            if (perkDraftPopupModal != null)
            {
                perkDraftPopupModal.SetActive(showPerkPopup);
                if (showPerkPopup && !wasPopupOpen) TriggerPerkPopupAnimation();
            }
            postWaveShopModal.SetActive(state == GameState.UpgradePhase && !showPerkPopup);
            if (prepCountdownPanel != null && state != GameState.WaveCombat) prepCountdownPanel.SetActive(false);

            if (state == GameState.Title)
            {
                int best = gameManager.Economy.BestWave;
                titleBestWaveText.text = best > 0
                    ? $"HIGHEST EXPEDITION: WAVE {best}"
                    : "DEFEND THE MONOLITH  •  DEPLOY WALKING HEROES  •  UPGRADE ENTIRE CLASSES";
            }
            else if (state == GameState.GameOver)
            {
                gameOverStatsText.text =
                    $"WAVE REACHED:  <color=#76C7C0>{gameManager.Waves.CurrentWave}</color>\n" +
                    $"BEST RECORD:  <color=#E6BD68>{gameManager.Economy.BestWave}</color>\n" +
                    $"MONSTERS SLAIN:  <color=#E36D4B>{gameManager.Economy.TotalKills}</color>";
            }

            RefreshAllUI();
        }

        private void HandleTowerHealthChanged(float current, float max)
        {
            if (towerHpFill == null || towerHpText == null) return;
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            towerHpFill.fillAmount = ratio;
            towerHpFill.color = ratio > 0.35f ? BastionPalette.TowerCore : BastionPalette.DangerRed;
            towerHpText.text = $"MONOLITH HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleBossSpawned(BossEnemy boss)
        {
            bossBarRoot.SetActive(true);
            bossNameText.text = boss.BossTitle;
            bossHpFill.fillAmount = 1f;
        }

        private void HandleBossHealthChanged(BossEnemy boss)
        {
            if (bossBarRoot == null || boss == null) return;
            bossHpFill.fillAmount = boss.MaxHealth > 0f ? Mathf.Clamp01(boss.CurrentHealth / boss.MaxHealth) : 0f;
        }

        private void ShowBanner(string message)
        {
            if (bannerPanel == null || bannerText == null) return;
            bannerText.text = message;
            bannerPanel.SetActive(true);
            bannerTimer = 3.0f;
        }

        private void RefreshAllUI()
        {
            RefreshWaveHeader();
            RefreshEconomyAndButtons();
            HandleTowerHealthChanged(gameManager.Tower.CurrentHealth, gameManager.Tower.MaxHealth);
            RefreshHeroCardsUI();
            RefreshPostWaveShopUI();
            RefreshSquadRosterUI();
            RefreshInspector();
            if (killsText != null) killsText.text = $"SLAIN: {gameManager.Economy.TotalKills}";
            if (speedBtnLabel != null) speedBtnLabel.text = $"{gameManager.CombatTimeScale:0}x [F]";
            if (squadCapText != null)
            {
                int activeCount = gameManager.ActiveHeroes.Count;
                bool atCap = activeCount >= GameManager.MaxActiveHeroes;
                squadCapText.text = $"HEROES: {activeCount} / {GameManager.MaxActiveHeroes}";
                squadCapText.color = atCap ? BastionPalette.GoldAccent : BastionPalette.HeroArcher;
            }
        }

        private void RefreshWaveHeader()
        {
            int curWave = gameManager.Waves.CurrentWave;
            waveText.text = $"WAVE {Mathf.Max(1, curWave)}";

            int nextPerkWave = ((curWave / GameManager.PerkWaveInterval) + 1) * GameManager.PerkWaveInterval;
            int nextBossWave = ((curWave / 10) + 1) * 10;

            if (gameManager.Waves.IsWaveInProgress)
            {
                int total = gameManager.Waves.TotalEnemiesInCurrentWave;
                int remaining = gameManager.Waves.TotalRemainingInWave;
                float progress = Mathf.Clamp01(1f - (remaining / (float)total));
                if (waveProgressFill != null) waveProgressFill.fillAmount = progress;
                remainingText.text = $"MONSTERS LEFT: {remaining} / {total}  •  PERK W{nextPerkWave}  •  BOSS W{nextBossWave}";
            }
            else
            {
                if (waveProgressFill != null) waveProgressFill.fillAmount = 1f;
                remainingText.text = $"CAMP SHOP  •  NEXT PERK: W{nextPerkWave}  •  NEXT BOSS: W{nextBossWave}";
            }
        }

        private void RefreshEconomyAndButtons()
        {
            if (coinsText != null) coinsText.text = $"{gameManager.Economy.Coins}g";
            if (shopCoinsText != null) shopCoinsText.text = $"GOLD: {gameManager.Economy.Coins}g";

            if (rerollBtn != null)
            {
                bool canReroll = gameManager.Economy.CanAfford(GameManager.RerollCost);
                rerollBtn.interactable = canReroll;
                rerollLabel.text = canReroll ? $"REROLL [R]\n{GameManager.RerollCost}g" : $"REROLL [R]\nNEED {GameManager.RerollCost}g";
                rerollLabel.color = canReroll ? BastionPalette.GoldAccent : BastionPalette.TextMuted;
            }

            RefreshHeroCardsUI();
            RefreshPostWaveShopUI();
            RefreshSquadRosterUI();
            RefreshInspector();
        }

        private void RefreshHeroCardsUI()
        {
            var offer = gameManager.CurrentCardOffer;
            bool isPlacing = gameManager.SelectedCardIndex >= 0 && gameManager.SelectedCardIndex < offer.Count;
            bool isGadgetArmed = gameManager.ArmedGadget.HasValue;
            bool atHeroCap = gameManager.ActiveHeroes.Count >= GameManager.MaxActiveHeroes;

            if (handHeaderText != null)
            {
                if (isGadgetArmed)
                {
                    TacticalGadget g = gameManager.Gadgets.GetGadget(gameManager.ArmedGadget.Value);
                    handHeaderText.text = $"ARMED [{g.HotkeyLabel}] {g.DisplayName.ToUpper()}  —  CLICK TARGET AREA ON THE FOREST";
                    handHeaderText.color = g.AccentColor;
                }
                else if (isPlacing)
                {
                    HeroCardData sel = offer[gameManager.SelectedCardIndex];
                    handHeaderText.text = $"DEPLOYING {sel.CardTitle.ToUpper()}  —  CLICK ANYWHERE IN THE FOREST TO PLACE";
                    handHeaderText.color = BastionPalette.SuccessGreen;
                }
                else if (atHeroCap)
                {
                    handHeaderText.text = $"SQUAD FULL ({GameManager.MaxActiveHeroes}/{GameManager.MaxActiveHeroes})  •  CLICK HERO TO UPGRADE CLASS OR USE [Q/W/E/T] GADGETS";
                    handHeaderText.color = BastionPalette.DangerRed;
                }
                else
                {
                    handHeaderText.text = "HERO DECK  •  [1][2][3] DEPLOY ANYWHERE  •  RIGHT-CLICK ARENA TO WALK HERO";
                    handHeaderText.color = BastionPalette.GoldAccent;
                }
            }

            if (cancelPlacementBtn != null) cancelPlacementBtn.gameObject.SetActive(isPlacing || isGadgetArmed);

            RefreshGadgetBeltUI();

            for (int i = 0; i < heroCardUIs.Count; i++)
            {
                HeroCardSlotUI slot = heroCardUIs[i];
                if (i >= offer.Count)
                {
                    slot.Root.SetActive(false);
                    continue;
                }

                slot.Root.SetActive(true);
                HeroCardData card = offer[i];
                bool selected = gameManager.SelectedCardIndex == i;
                int classDeployed = gameManager.CountDeployedOfClass(card.HeroType);
                bool atClassCap = classDeployed >= GameManager.MaxPerHeroClass;
                bool affordable = gameManager.Economy.CanAfford(card.CoinCost) && !atHeroCap && !atClassCap;
                int classLv = gameManager.ClassUpgrades.GetClassLevel(card.HeroType);

                slot.HeaderStrip.color = card.ThemeColor;
                slot.Portrait.sprite = GetHeroPortrait(card.HeroType);
                slot.Title.text = $"{card.CardTitle} ({classDeployed}/{GameManager.MaxPerHeroClass})";
                slot.RoleTag.text = $"[{card.RoleTag}]  •  Lv.{classLv}";
                slot.RoleTag.color = card.ThemeColor;
                slot.Stats.text = card.HeroType == HeroClassType.Healer
                    ? $"HEAL {card.BaseDamage:0} • SPD {card.BaseFireRate:0.0}"
                    : card.HeroType == HeroClassType.Engineer
                        ? $"REPAIR {card.BaseDamage:0} • SPD {card.BaseFireRate:0.0}"
                        : $"DMG {card.BaseDamage:0} • SPD {card.BaseFireRate:0.0}";

                // Accessibility Week 6: Never rely on color alone — show explicit "NEED Xg" / "MAX 2/2" / "FULL" text + dim opacity
                if (atClassCap)
                {
                    slot.Cost.text = $"MAX {GameManager.MaxPerHeroClass}/{GameManager.MaxPerHeroClass}";
                    slot.Cost.color = BastionPalette.DangerRed;
                }
                else if (atHeroCap)
                {
                    slot.Cost.text = "FULL";
                    slot.Cost.color = BastionPalette.DangerRed;
                }
                else if (!affordable)
                {
                    slot.Cost.text = $"NEED {card.CoinCost}g";
                    slot.Cost.color = BastionPalette.DangerRed;
                }
                else
                {
                    slot.Cost.text = $"{card.CoinCost}g";
                    slot.Cost.color = BastionPalette.GoldAccent;
                }

                slot.Group.alpha = (affordable || selected) ? 1f : 0.62f;
                slot.BgImage.color = selected ? BastionPalette.ArenaStoneLight : BastionPalette.PanelCardBg;
                slot.Border.effectColor = selected ? BastionPalette.GoldAccent : (affordable ? card.ThemeColor : BastionPalette.PanelBorder);

                // Elevate selected card cleanly for clear tactile affordance (Interaction Design Week 4)
                float liftY = selected ? 10f : 0f;
                slot.Rect.offsetMin = new Vector2(5f, liftY);
                slot.Rect.offsetMax = new Vector2(-5f, liftY);
            }
        }

        private void RefreshGadgetBeltUI()
        {
            for (int i = 0; i < gadgetBeltUIs.Count; i++)
            {
                GadgetBeltSlotUI slot = gadgetBeltUIs[i];
                TacticalGadget g = gameManager.Gadgets.GetGadget(slot.Kind);
                bool armed = gameManager.ArmedGadget.HasValue && gameManager.ArmedGadget.Value == slot.Kind;
                bool hasCharges = g.HasCharges;

                slot.Count.text = hasCharges ? $"x{g.Charges}" : "EMPTY";
                slot.Count.color = hasCharges ? g.AccentColor : BastionPalette.TextMuted;
                slot.Group.alpha = (hasCharges || armed) ? 1f : 0.50f;
                slot.BgImage.color = armed ? BastionPalette.ArenaStoneLight : BastionPalette.PanelCardBg;
                slot.Border.effectColor = armed ? BastionPalette.GoldAccent : (hasCharges ? g.AccentColor : BastionPalette.PanelBorder);

                float liftY = armed ? 10f : 0f;
                slot.Rect.offsetMin = new Vector2(4f, liftY);
                slot.Rect.offsetMax = new Vector2(-4f, liftY);
            }
        }

        private void RefreshPostWaveShopUI()
        {
            if (postWaveShopModal == null || gameManager.CurrentState != GameState.UpgradePhase) return;

            int clearedWave = gameManager.Waves.CurrentWave;
            int nextWave = clearedWave + 1;
            shopHeaderTitle.text = $"WAVE {clearedWave} CLEARED  —  EXPEDITION CAMP & SHOP";
            shopCoinsText.text = $"GOLD: {gameManager.Economy.Coins}g";

            bool perkAvailable = gameManager.IsPerkWaveAvailable;
            bool picked = gameManager.HasPickedRelic;
            bool showPerkPopup = gameManager.CurrentState == GameState.UpgradePhase && perkAvailable && !picked;
            bool wasPopupOpen = perkDraftPopupModal != null && perkDraftPopupModal.activeSelf;

            if (perkDraftPopupModal != null)
            {
                perkDraftPopupModal.SetActive(showPerkPopup);
                if (showPerkPopup && !wasPopupOpen) TriggerPerkPopupAnimation();
            }
            if (gameManager.CurrentState == GameState.UpgradePhase)
            {
                postWaveShopModal.SetActive(!showPerkPopup);
            }

            // Always keep Expedition Shop cleanly sized & tabbed (no clutter.)
            nextPerkNoticeBar.SetActive(true);
            shopModalRect.offsetMin = new Vector2(-640f, -355f);
            shopModalRect.offsetMax = new Vector2(640f, 355f);
            SetShopTab(activeShopTab);

            // Update Tactical Gadgets Shop (always purchasable every wave.)
            for (int i = 0; i < shopGadgetCards.Count; i++)
            {
                ShopGadgetCardUI card = shopGadgetCards[i];
                TacticalGadget g = gameManager.Gadgets.GetGadget(card.Kind);
                bool isFull = g.Charges >= g.MaxCharges;
                bool canBuy = g.CanBuy(gameManager.Economy);
                card.Button.interactable = canBuy;
                card.Group.alpha = (canBuy || isFull) ? 1f : 0.65f;

                string buyLine = isFull
                    ? "<color=#65B891>MAX STOCK (5/5)</color>"
                    : canBuy
                        ? $"<color=#E6BD68>+1 Charge: {g.CoinCost}g</color>"
                        : $"<color=#D96459>Need {g.CoinCost}g</color>";

                card.Label.text = $"[{g.HotkeyLabel}] {g.DisplayName} <color=#76C7C0>(x{g.Charges})</color>\n{buyLine}";
            }

            int nextPerkWave = ((clearedWave / GameManager.PerkWaveInterval) + 1) * GameManager.PerkWaveInterval;
            int wavesUntilPerk = nextPerkWave - clearedWave;
            int stepInCycle = clearedWave % GameManager.PerkWaveInterval;

            if (perkAvailable && picked)
            {
                string claimedTitle = (gameManager.PickedRelicIndex >= 0 && gameManager.PickedRelicIndex < gameManager.CurrentPostWaveCards.Count)
                    ? gameManager.CurrentPostWaveCards[gameManager.PickedRelicIndex].Title.ToUpper()
                    : "EXPEDITION PERK";
                nextPerkNoticeText.text =
                    $"<color=#38D39F>WAVE {clearedWave} PERK CLAIMED: {claimedTitle}!</color>\n" +
                    $"<size=14><color=#B6B0A4>NEXT PERK POPUP AT WAVE {nextPerkWave}  •  STOCK GADGETS & UPGRADE MONOLITH / CLASSES BELOW</color></size>";
            }
            else
            {
                nextPerkNoticeText.text =
                    $"NEXT RANDOM PERK POPUP IN {wavesUntilPerk} WAVE{(wavesUntilPerk == 1 ? "" : "S")} (WAVE {nextPerkWave})\n" +
                    $"<size=14><color=#B6B0A4>SURVIVING HEROES HEALED +20%  •  STOCK GADGETS & UPGRADE MONOLITH / CLASSES BELOW</color></size>";
            }

            for (int d = 0; d < perkMilestoneDots.Count; d++)
            {
                bool filled = perkAvailable ? true : (d < stepInCycle);
                perkMilestoneDots[d].color = filled
                    ? BastionPalette.GoldAccent
                    : (d == perkMilestoneDots.Count - 1 ? BastionPalette.WithAlpha(BastionPalette.TowerPrimary, 0.35f) : BastionPalette.PanelCardBg);
                if (d < perkMilestoneDotLabels.Count)
                {
                    perkMilestoneDotLabels[d].text = d == perkMilestoneDots.Count - 1 ? $"W{(perkAvailable ? clearedWave : nextPerkWave)}" : $"{d + 1}";
                    perkMilestoneDotLabels[d].color = filled ? BastionPalette.OutlineDark : BastionPalette.TextPrimary;
                }
            }

            // Update Dedicated 3-Card Perk Draft Popup (shown automatically every 5 waves.)
            if (perkPopupHeaderText != null)
            {
                perkPopupHeaderText.text = $"WAVE {clearedWave} MILESTONE  —  CHOOSE AN EXPEDITION PERK";
            }

            var draft = gameManager.CurrentPostWaveCards;
            for (int i = 0; i < relicCardUIs.Count; i++)
            {
                RelicCardUI ui = relicCardUIs[i];
                if (!showPerkPopup || i >= draft.Count)
                {
                    ui.Root.SetActive(false);
                    continue;
                }

                ui.Root.SetActive(true);
                UpgradeCardData data = draft[i];

                ui.AccentBar.color = data.AccentColor;
                if (ui.EmblemDiamond != null) ui.EmblemDiamond.color = data.AccentColor;
                ui.Category.text = data.CategoryTag;
                ui.Category.color = data.AccentColor;
                ui.Title.text = data.Title;
                ui.Desc.text = data.Description;
                ui.Button.interactable = true;
                ui.ActionLabel.text = $"CLAIM PERK [{i + 1}]";
                ui.ActionLabel.color = BastionPalette.OutlineDark;
                if (ui.CtaBg != null) ui.CtaBg.color = data.AccentColor;
                ui.BgImage.color = BastionPalette.WithAlpha(BastionPalette.PanelCardBg, 0.97f);
                ui.Border.effectColor = data.AccentColor;
            }

            // 2. Update Main Monolith 4-Stat Shop Buttons (with exact Before -> After preview.)
            foreach (var kvp in towerStatButtons)
            {
                TowerStatType st = kvp.Key;
                TowerUpgradeStat info = gameManager.Tower.GetStatInfo(st);
                int cost = info.GetCost();
                bool canBuy = !info.IsMaxed && gameManager.Economy.CanAfford(cost);
                kvp.Value.interactable = canBuy;

                (string beforeVal, string afterVal) = gameManager.Tower.GetStatBeforeAfter(st);
                string costTag = canBuy ? $"<color=#E6BD68>{cost}g</color>" : $"<color=#D96459>Need {cost}g</color>";
                string healExtra = st == TowerStatType.MaxHealth ? " (+65)" : "";

                towerStatLabels[st].text = info.IsMaxed
                    ? $"{info.Label} (MAX)\n<color=#65B891>{beforeVal}</color>"
                    : $"{info.Label}  Lv.{info.StatLevel} -> <color=#65B891>{info.StatLevel + 1}</color>\n{beforeVal} -> <color=#65B891>{afterVal}</color>{healExtra}  •  {costTag}";
            }

            // 3. Update All 7 Class-Wide Upgrade Shop Buttons (with exact Before -> After preview.)
            var allClasses = gameManager.ClassUpgrades.AllClassUpgrades;
            for (int i = 0; i < shopHeroRows.Count; i++)
            {
                ShopHeroRowUI row = shopHeroRows[i];
                if (i >= allClasses.Count)
                {
                    row.Root.SetActive(false);
                    continue;
                }

                row.Root.SetActive(true);
                HeroClassUpgrade classUpg = allClasses[i];
                int deployedCount = gameManager.CountDeployedOfClass(classUpg.HeroType);
                int cost = classUpg.GetUpgradeCost();
                bool canBuy = classUpg.CanUpgrade();
                bool isMax = classUpg.Level >= classUpg.MaxLevel;

                row.Button.interactable = canBuy;
                row.Group.alpha = (canBuy || isMax) ? 1f : 0.65f;

                string countTag = deployedCount > 0 ? $" <color=#76C7C0>(x{deployedCount})</color>" : "";
                string lvTag = isMax ? "MAX" : $"Lv.{classUpg.Level}->{classUpg.Level + 1}";
                string costTag = isMax
                    ? ""
                    : canBuy
                        ? $" • <color=#E6BD68>{cost}g</color>"
                        : $" • <color=#D96459>{cost}g</color>";

                row.Label.text = $"{classUpg.DisplayName} <color=#E6BD68>{lvTag}</color>{countTag}\n{classUpg.GetCompactShopBeforeAfter()}{costTag}";
            }

            // 4. Next Wave CTA
            bool nextIsBoss = (nextWave % 10 == 0);
            nextWaveLabel.text = nextIsBoss ? $"FACE WAVE {nextWave} BOSS" : $"BEGIN WAVE {nextWave}";
            nextWaveBtn.GetComponent<Image>().color = nextIsBoss ? BastionPalette.PersonaRed : BastionPalette.GoldAccent;
            nextWaveLabel.color = nextIsBoss ? BastionPalette.TextPrimary : BastionPalette.OutlineDark;
        }

        private void RefreshSquadRosterUI()
        {
            if (squadRosterPanel == null) return;
            var heroes = gameManager.ActiveHeroes;
            int count = heroes.Count;

            if (squadRosterHeader != null)
            {
                squadRosterHeader.text = $"MY HEROES  ({count} / {GameManager.MaxActiveHeroes})";
            }

            if (squadRosterEmptyHint != null)
            {
                squadRosterEmptyHint.gameObject.SetActive(count == 0);
            }

            // Dynamic compact height anchored from top-left (-134px) so it never overlaps Top Bar or Bottom Deck.
            float panelHeight = count == 0 ? 94f : 48f + count * 52f;
            squadRosterRect.offsetMin = new Vector2(18f, -134f - panelHeight);
            squadRosterRect.offsetMax = new Vector2(262f, -134f);

            for (int i = 0; i < squadRosterRows.Count; i++)
            {
                SquadRosterRowUI row = squadRosterRows[i];
                if (i >= count || heroes[i] == null || !heroes[i].IsAlive)
                {
                    row.BoundHero = null;
                    row.Root.SetActive(false);
                    continue;
                }

                HeroBase hero = heroes[i];
                row.BoundHero = hero;
                row.Root.SetActive(true);

                bool isSelected = gameManager.SelectedDefender == hero;
                row.RoleStrip.color = hero.CardData.ThemeColor;
                row.Portrait.sprite = GetHeroPortrait(hero.CardData.HeroType);
                row.NameText.text = $"{hero.DisplayName}  <color=#E6BD68>Lv.{hero.Level}</color>";
                row.BgImage.color = isSelected ? BastionPalette.ArenaStoneLight : BastionPalette.PanelCardBg;
                row.Border.effectColor = isSelected ? BastionPalette.GoldAccent : BastionPalette.PanelBorder;

                UpdateRosterRowHp(row, hero);
            }
        }

        private static void UpdateRosterRowHp(SquadRosterRowUI row, HeroBase hero)
        {
            float ratio = hero.MaxHealth > 0f ? Mathf.Clamp01(hero.CurrentHealth / hero.MaxHealth) : 0f;
            row.HpFill.fillAmount = ratio;
            row.HpFill.color = ratio > 0.35f ? BastionPalette.SuccessGreen : BastionPalette.DangerRed;
            row.HpText.text = $"{Mathf.CeilToInt(hero.CurrentHealth)}/{Mathf.CeilToInt(hero.MaxHealth)}";
        }

        private void HandleWavePrepChanged(float remaining)
        {
            if (prepCountdownPanel == null || prepCountdownText == null) return;
            bool show = gameManager.CurrentState == GameState.WaveCombat && remaining > 0.01f;
            prepCountdownPanel.SetActive(show);
            if (show)
            {
                int sec = Mathf.CeilToInt(remaining);
                prepCountdownText.text = $"{sec}";
            }
        }

        private void RefreshInspector()
        {
            DefenderBase def = gameManager.SelectedDefender;
            if (def == null || gameManager.CurrentState != GameState.WaveCombat)
            {
                inspectorPanel.SetActive(false);
                return;
            }

            inspectorPanel.SetActive(true);
            inspectorTitle.text = def.DisplayName;
            inspectorTitle.color = def.AccentColor;

            bool isHero = def is HeroBase;
            inspectorUpgradeBtn.gameObject.SetActive(isHero);
            if (inspectorSellBtn != null) inspectorSellBtn.gameObject.SetActive(isHero);

            if (def is HeroBase heroDef)
            {
                inspectorPortrait.sprite = GetHeroPortrait(heroDef.CardData.HeroType);
                inspectorRoleTag.text = $"[{heroDef.CardData.RoleTag}]  •  CLASS Lv.{heroDef.Level}";
                inspectorRoleTag.color = heroDef.CardData.ThemeColor;
                UpdateInspectorHealthBar(heroDef.CurrentHealth, heroDef.MaxHealth);

                inspectorStats.text =
                    $"DMG: {def.Damage:0}   •   SPD: {def.FireRate:0.00}/s\n" +
                    $"RANGE: {def.AttackRange:0.0}m   •   DEPLOYED: {gameManager.CountDeployedOfClass(heroDef.CardData.HeroType)}x";

                IUpgradeable classUpg = gameManager.ClassUpgrades.GetClassUpgrade(heroDef.CardData.HeroType);
                int deployed = gameManager.CountDeployedOfClass(heroDef.CardData.HeroType);
                bool canBuy = classUpg.CanUpgrade();
                string comboLine = !string.IsNullOrEmpty(heroDef.ActiveSynergySummary)
                    ? $"\n<color=#FF9F5A>COMBO: {heroDef.ActiveSynergySummary}</color>"
                    : "\n<color=#A69CB2>Combo: Stand near Chroma/Frost/Cleric</color>";
                inspectorNextSummary.text = heroDef.GetLiveUpgradeBeforeAfter() + comboLine;
                inspectorUpgradeBtn.interactable = canBuy;
                inspectorUpgradeLabel.text = classUpg.Level >= classUpg.MaxLevel
                    ? "CLASS MAX LEVEL"
                    : canBuy
                        ? $"UPGRADE ALL ({deployed}x) • {classUpg.GetUpgradeCost()}g"
                        : $"NEED {classUpg.GetUpgradeCost()}g (ALL {deployed}x)";
                if (inspectorSellLabel != null)
                {
                    inspectorSellLabel.text = $"SELL HERO (+{heroDef.GetSellRefund()}g)";
                }
            }
            else
            {
                inspectorPortrait.sprite = ProceduralSpriteFactory.GetMainTowerSprite();
                inspectorRoleTag.text = $"[SANCTUARY CORE]  •  Lv.{def.Level}";
                inspectorRoleTag.color = BastionPalette.TowerPrimary;
                UpdateInspectorHealthBar(gameManager.Tower.CurrentHealth, gameManager.Tower.MaxHealth);

                inspectorStats.text =
                    $"ARMOR: {Mathf.RoundToInt(gameManager.Tower.ArmorReduction * 100f)}%   •   REGEN: {gameManager.Tower.RegenPerSecond:0.0}/s\n" +
                    $"NON-COMBAT CORE  •  DEFENDED BY HEROES";
                inspectorNextSummary.text = "Fortify Monolith HP, Armor & Regen in the Post-Wave Camp Shop.";
            }

            if (inspectorStrategyBtn != null)
            {
                inspectorStrategyBtn.gameObject.SetActive(isHero);
            }
            if (isHero)
            {
                inspectorStrategyLabel.text = $"TARGET: {def.TargetingStrategy.StrategyName.ToUpper()}";
            }
        }

        private void UpdateInspectorHealthBar(float current, float max)
        {
            if (inspectorHpFill == null || inspectorHpText == null) return;
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            inspectorHpFill.fillAmount = ratio;
            inspectorHpFill.color = ratio > 0.35f ? BastionPalette.SuccessGreen : BastionPalette.DangerRed;
            inspectorHpText.text = $"HP  {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private static Color GetClassColor(HeroClassType heroType)
        {
            return heroType switch
            {
                HeroClassType.Paladin => BastionPalette.HeroPaladin,
                HeroClassType.Archer => BastionPalette.HeroArcher,
                HeroClassType.Mage => BastionPalette.HeroMage,
                HeroClassType.Lightning => BastionPalette.HeroLightning,
                HeroClassType.Healer => BastionPalette.HeroHealer,
                HeroClassType.Engineer => BastionPalette.HeroEngineer,
                _ => BastionPalette.HeroFrost
            };
        }

        private static Sprite GetHeroPortrait(HeroClassType heroType)
        {
            return heroType switch
            {
                HeroClassType.Paladin => ProceduralSpriteFactory.GetHeroSprite("Paladin", BastionPalette.HeroPaladin, BastionPalette.TowerSecondary),
                HeroClassType.Archer => ProceduralSpriteFactory.GetHeroSprite("Archer", BastionPalette.HeroArcher, BastionPalette.TowerSecondary),
                HeroClassType.Mage => ProceduralSpriteFactory.GetHeroSprite("Mage", BastionPalette.HeroMage, BastionPalette.GoldAccent),
                HeroClassType.Lightning => ProceduralSpriteFactory.GetHeroSprite("Lightning", BastionPalette.HeroLightning, BastionPalette.TowerSecondary),
                HeroClassType.Healer => ProceduralSpriteFactory.GetHeroSprite("Healer", BastionPalette.HeroHealer, BastionPalette.TowerSecondary),
                HeroClassType.Engineer => ProceduralSpriteFactory.GetHeroSprite("Engineer", BastionPalette.HeroEngineer, BastionPalette.TowerSecondary),
                _ => ProceduralSpriteFactory.GetHeroSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary)
            };
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) ToggleOopTelemetry();
                if (kb.hKey.wasPressedThisFrame) ToggleHelpModal();
            }

            if (fadeAlpha > 0f && fadeOverlay != null)
            {
                fadeAlpha = Mathf.Max(0f, fadeAlpha - Time.unscaledDeltaTime * 3.2f);
                fadeOverlay.color = BastionPalette.WithAlpha(BastionPalette.OutlineDark, fadeAlpha);
            }

            if (titlePromptText != null && titleScreen.activeSelf)
            {
                float alpha = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                titlePromptText.color = BastionPalette.WithAlpha(BastionPalette.TextPrimary, alpha);
            }

            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                if (bannerTimer <= 0f && bannerPanel != null) bannerPanel.SetActive(false);
            }

            if (showOopTelemetry && oopTelemetryText != null && hudRoot.activeSelf)
            {
                oopTelemetryText.text =
                    $"[F1] SpawnQueue: {gameManager.Waves.RemainingToSpawn}  |  Active: {gameManager.Waves.ActiveEnemyCount}  |  Pool(Dict<Queue>): {gameManager.Pools.GetTotalPooledCount()}";
            }

            if (squadRosterPanel != null && squadRosterPanel.activeSelf)
            {
                for (int i = 0; i < squadRosterRows.Count; i++)
                {
                    SquadRosterRowUI row = squadRosterRows[i];
                    if (row.Root.activeSelf && row.BoundHero != null && row.BoundHero.IsAlive)
                    {
                        UpdateRosterRowHp(row, row.BoundHero);
                    }
                }
            }

            if (inspectorPanel != null && inspectorPanel.activeSelf)
            {
                if (gameManager.SelectedDefender is HeroBase liveHero && liveHero.IsAlive)
                {
                    UpdateInspectorHealthBar(liveHero.CurrentHealth, liveHero.MaxHealth);
                }
                else if (gameManager.SelectedDefender == gameManager.Tower)
                {
                    UpdateInspectorHealthBar(gameManager.Tower.CurrentHealth, gameManager.Tower.MaxHealth);
                }
            }
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2 pivot)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
    }
}

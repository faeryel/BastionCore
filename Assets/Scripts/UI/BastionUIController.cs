using System.Collections.Generic;
using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Clair Obscur: Expedition 33 Pixel-Art UI Controller:
    /// - Title Screen over live petal-drifting monolith arena (immediately starts Wave 1).
    /// - During WaveCombat: sleek compact Random Hero Card Bar at bottom (with pixel-art portraits!)
    ///   so players can summon Heroes LIVE during combat, with generous bottom padding (zero clipping!).
    /// - After Wave Cleared (UpgradePhase): centered Ornate Post-Wave Expedition Shop modal featuring:
    ///   (1) 3 Random Upgrade Relic Cards (choose 1 free!),
    ///   (2) Main Tower 4-stat Coin Shop + Placed Heroes Quick-Upgrade Shop,
    ///   (3) Begin Next Wave button.
    /// </summary>
    public class BastionUIController : MonoBehaviour
    {
        private GameManager gameManager;
        private Canvas canvas;

        // Top HUD
        private GameObject hudRoot;
        private TextMeshProUGUI waveText;
        private TextMeshProUGUI remainingText;
        private TextMeshProUGUI coinsText;
        private TextMeshProUGUI killsText;
        private TextMeshProUGUI towerHpText;
        private Image towerHpFill;
        private TextMeshProUGUI speedBtnLabel;
        private TextMeshProUGUI oopTelemetryText;

        // Banner & Boss Bar
        private GameObject bannerPanel;
        private TextMeshProUGUI bannerText;
        private float bannerTimer;

        private GameObject bossBarRoot;
        private TextMeshProUGUI bossNameText;
        private Image bossHpFill;

        // Live In-Combat Hero Card Hand (bottom, visible ONLY during WaveCombat)
        private GameObject combatHeroBar;
        private readonly List<HeroCardSlotUI> heroCardUIs = new List<HeroCardSlotUI>();
        private Button rerollBtn;
        private TextMeshProUGUI rerollLabel;

        // Post-Wave Shop Modal (visible ONLY after finishing a Wave!)
        private GameObject postWaveShopModal;
        private TextMeshProUGUI shopHeaderTitle;
        private TextMeshProUGUI shopCoinsText;
        private GameObject relicAreaRoot;
        private GameObject nextPerkNoticeBar;
        private TextMeshProUGUI nextPerkNoticeText;
        private TextMeshProUGUI relicPromptText;
        private readonly List<RelicCardUI> relicCardUIs = new List<RelicCardUI>();
        private readonly Dictionary<TowerStatType, Button> towerStatButtons = new Dictionary<TowerStatType, Button>();
        private readonly Dictionary<TowerStatType, TextMeshProUGUI> towerStatLabels = new Dictionary<TowerStatType, TextMeshProUGUI>();
        private readonly List<ShopHeroRowUI> shopHeroRows = new List<ShopHeroRowUI>();
        private TextMeshProUGUI shopNoHeroesHint;
        private Button nextWaveBtn;
        private TextMeshProUGUI nextWaveLabel;

        // Right Inspector (during WaveCombat when clicking Hero or MainTower)
        private GameObject inspectorPanel;
        private TextMeshProUGUI inspectorTitle;
        private TextMeshProUGUI inspectorStats;
        private TextMeshProUGUI inspectorNextSummary;
        private Button inspectorUpgradeBtn;
        private TextMeshProUGUI inspectorUpgradeLabel;
        private Button inspectorStrategyBtn;
        private TextMeshProUGUI inspectorStrategyLabel;

        // Screens
        private GameObject titleScreen;
        private TextMeshProUGUI titlePromptText;
        private TextMeshProUGUI titleBestWaveText;
        private GameObject pauseScreen;
        private GameObject gameOverScreen;
        private TextMeshProUGUI gameOverStatsText;

        // Transition Fade
        private Image fadeOverlay;
        private float fadeAlpha;

        private class HeroCardSlotUI
        {
            public GameObject Root;
            public Image BgImage;
            public Image HeaderStrip;
            public Image Portrait;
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
            public Button Button;
            public TextMeshProUGUI Label;
            public Image Portrait;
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
            BuildInspectorPanel();
            BuildTitleScreen();
            BuildPauseScreen();
            BuildGameOverScreen();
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

            var topBar = UIHelper.CreatePanel(
                hudRoot.transform, "TopBar", BastionPalette.PanelBg,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -84f), new Vector2(-20f, -14f));

            waveText = UIHelper.CreateText(topBar, "WaveText", "WAVE 1", 28f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(waveText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 14f), new Vector2(360f, 34f), new Vector2(0f, 0.5f));

            remainingText = UIHelper.CreateText(topBar, "RemainingText", "NEVRONS LEFT: 0", 15f, BastionPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            remainingText.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(remainingText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, -18f), new Vector2(440f, 22f), new Vector2(0f, 0.5f));

            // Center Monolith HP Bar
            var hpBg = UIHelper.CreatePanel(topBar, "TowerHpBg", BastionPalette.OutlineDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, -16f), new Vector2(200f, 16f), ornateFrame: false);
            UIHelper.AddBorder(hpBg.gameObject, BastionPalette.GoldAccent, 1.5f);

            var hpFillRt = UIHelper.CreatePanel(hpBg, "Fill", BastionPalette.TowerCore, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f), ornateFrame: false);
            towerHpFill = hpFillRt.GetComponent<Image>();
            towerHpFill.type = Image.Type.Filled;
            towerHpFill.fillMethod = Image.FillMethod.Horizontal;
            towerHpFill.fillAmount = 1f;

            towerHpText = UIHelper.CreateText(hpBg, "HpLabel", "MONOLITH HP: 150 / 150", 17f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(towerHpText.rectTransform);

            // Coins & Kills
            coinsText = UIHelper.CreateText(topBar, "CoinsText", "95g", 28f, BastionPalette.GoldAccent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(coinsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-258f, 9f), new Vector2(180f, 32f), new Vector2(1f, 0.5f));

            killsText = UIHelper.CreateText(topBar, "KillsText", "SLAIN: 0", 15f, BastionPalette.TextMuted, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(killsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-258f, -16f), new Vector2(180f, 22f), new Vector2(1f, 0.5f));

            var speedBtn = UIHelper.CreateButton(topBar, "SpeedBtn", "1x", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 20f, out speedBtnLabel);
            SetAnchored(speedBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-132f, 0f), new Vector2(92f, 44f), new Vector2(1f, 0.5f));
            speedBtn.onClick.AddListener(() =>
            {
                gameManager.ToggleSpeed();
                speedBtnLabel.text = $"{gameManager.CombatTimeScale:0}x";
            });

            var pauseBtn = UIHelper.CreateButton(topBar, "PauseBtn", "PAUSE", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 17f, out _);
            SetAnchored(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(102f, 44f), new Vector2(1f, 0.5f));
            pauseBtn.onClick.AddListener(() => gameManager.TogglePause());

            // Live Data Structures Telemetry Pill
            var dsPanel = UIHelper.CreatePanel(
                hudRoot.transform, "DataStructBadge", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.85f),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -126f), new Vector2(560f, -92f));
            oopTelemetryText = UIHelper.CreateText(dsPanel, "Telemetry", "SpawnQueue: 0 | Active: 0 | Pool(Dict<Queue>): 0", 14f, BastionPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            oopTelemetryText.textWrappingMode = TextWrappingModes.NoWrap;
            UIHelper.StretchFull(oopTelemetryText.rectTransform, 14f, 4f);
        }

        private void BuildBossBar()
        {
            bossBarRoot = UIHelper.CreatePanel(
                hudRoot.transform, "BossBar", BastionPalette.PanelBg,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-340f, -156f), new Vector2(340f, -96f)).gameObject;

            bossNameText = UIHelper.CreateText(bossBarRoot.transform, "BossName", "WAVE 10 — PAINTRESS SOVEREIGN", 18f, BastionPalette.BossCrown, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(bossNameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(640f, 24f), new Vector2(0.5f, 0.5f));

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
                hudRoot.transform, "StatusBanner", BastionPalette.WithAlpha(BastionPalette.PanelBg, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-410f, -206f), new Vector2(410f, -164f)).gameObject;

            bannerText = UIHelper.CreateText(bannerPanel.transform, "BannerText", "", 18f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(bannerText.rectTransform, 14f, 4f);
            bannerPanel.SetActive(false);
        }

        /// <summary>
        /// Compact bottom Hero Hand active DURING WaveCombat so players can summon random Heroes live!
        /// Centered with generous bottom margin (24px) so it never clips on any aspect ratio.
        /// </summary>
        private void BuildCombatHeroBar()
        {
            combatHeroBar = UIHelper.CreatePanel(
                hudRoot.transform, "CombatHeroHand", BastionPalette.PanelBg,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-530f, 24f), new Vector2(530f, 178f)).gameObject;

            var header = UIHelper.CreateText(combatHeroBar.transform, "HandHeader", "HERO CARDS  •  CLICK CARD -> CLICK ANYWHERE TO DEPLOY  •  RIGHT-CLICK TO MOVE HERO", 14f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            header.textWrappingMode = TextWrappingModes.NoWrap;
            SetAnchored(header.rectTransform, new Vector2(0f, 1f), new Vector2(0.86f, 1f), new Vector2(16f, -17f), new Vector2(0f, 22f), new Vector2(0f, 0.5f));

            rerollBtn = UIHelper.CreateButton(combatHeroBar.transform, "RerollBtn", $"REROLL\n{GameManager.RerollCost}g", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 16f, out rerollLabel);
            var rrRt = rerollBtn.GetComponent<RectTransform>();
            rrRt.anchorMin = new Vector2(1f, 0f);
            rrRt.anchorMax = new Vector2(1f, 1f);
            rrRt.offsetMin = new Vector2(-132f, 14f);
            rrRt.offsetMax = new Vector2(-14f, -32f);
            rerollBtn.onClick.AddListener(() => gameManager.RefreshHeroCards(freeDraw: false));

            var cardsContainer = new GameObject("CardsContainer", typeof(RectTransform));
            cardsContainer.transform.SetParent(combatHeroBar.transform, false);
            var ccRt = cardsContainer.GetComponent<RectTransform>();
            ccRt.anchorMin = Vector2.zero;
            ccRt.anchorMax = Vector2.one;
            ccRt.offsetMin = new Vector2(12f, 12f);
            ccRt.offsetMax = new Vector2(-142f, -30f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var cardRoot = UIHelper.CreatePanel(ccRt, $"LiveHeroCard_{i}", BastionPalette.PanelCardBg, new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f), new Vector2(6f, 0f), new Vector2(-6f, 0f));
                Outline border = UIHelper.AddBorder(cardRoot.gameObject, BastionPalette.PanelBorder, 1.5f);
                var btn = cardRoot.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => gameManager.SelectHeroCard(idx));

                var strip = UIHelper.CreatePanel(cardRoot, "Strip", BastionPalette.HeroArcher, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -7f), new Vector2(-4f, -2f), ornateFrame: false).GetComponent<Image>();

                // Pixel-art Hero portrait on card
                var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                portraitGo.transform.SetParent(cardRoot, false);
                var pRt = portraitGo.GetComponent<RectTransform>();
                SetAnchored(pRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -2f), new Vector2(58f, 58f), new Vector2(0.5f, 0.5f));
                var portraitImg = portraitGo.GetComponent<Image>();
                portraitImg.preserveAspect = true;
                portraitImg.raycastTarget = false;

                var title = UIHelper.CreateText(cardRoot, "Title", "Lumina Ranger", 17f, BastionPalette.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(76f, -24f), new Vector2(-84f, 24f), new Vector2(0f, 0.5f));

                var role = UIHelper.CreateText(cardRoot, "Role", "FAST DPS", 12f, BastionPalette.HeroArcher, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchored(role.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(76f, -44f), new Vector2(-84f, 18f), new Vector2(0f, 0.5f));

                var stats = UIHelper.CreateText(cardRoot, "Stats", "DMG 14 • SPD 2.2", 12f, BastionPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchored(stats.rectTransform, new Vector2(0f, 0f), new Vector2(0.70f, 0f), new Vector2(76f, 20f), new Vector2(0f, 20f), new Vector2(0f, 0.5f));

                var cost = UIHelper.CreateText(cardRoot, "Cost", "45g", 20f, BastionPalette.GoldAccent, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchored(cost.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-12f, 22f), new Vector2(76f, 26f), new Vector2(1f, 0.5f));

                heroCardUIs.Add(new HeroCardSlotUI
                {
                    Root = cardRoot.gameObject,
                    BgImage = cardRoot.GetComponent<Image>(),
                    HeaderStrip = strip,
                    Portrait = portraitImg,
                    Title = title,
                    RoleTag = role,
                    Stats = stats,
                    Cost = cost,
                    Button = btn,
                    Border = border
                });
            }
        }

        /// <summary>
        /// Centered Ornate Post-Wave Expedition Shop Modal:
        /// Appears ONLY AFTER clearing a wave! Features 3 random Upgrade Relic Cards (pick 1 free)
        /// + Main Monolith Coin Shop + Deployed Heroes Quick-Upgrade Shop.
        /// </summary>
        private void BuildPostWaveShopModal()
        {
            postWaveShopModal = UIHelper.CreatePanel(
                hudRoot.transform, "PostWaveShopScrim", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var modal = UIHelper.CreatePanel(
                postWaveShopModal.transform, "ExpeditionShopModal", BastionPalette.PanelBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-720f, -400f), new Vector2(720f, 380f));

            // Header bar
            shopHeaderTitle = UIHelper.CreateText(modal, "ShopTitle", "WAVE 1 CLEARED  —  EXPEDITION CAMP & SHOP", 30f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(shopHeaderTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(28f, -34f), new Vector2(0f, 40f), new Vector2(0f, 0.5f));

            shopCoinsText = UIHelper.CreateText(modal, "ShopCoins", "GOLD: 150g", 26f, BastionPalette.GoldAccent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchored(shopCoinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -34f), new Vector2(280f, 36f), new Vector2(1f, 0.5f));

            // SECTION 1A: 3 RANDOM PERK CARDS (ONLY EVERY 5 WAVES: Wave 5, 10, 15...)
            var relicArea = UIHelper.CreatePanel(modal, "RelicDraftArea", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.85f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -338f), new Vector2(-24f, -66f));
            relicAreaRoot = relicArea.gameObject;

            relicPromptText = UIHelper.CreateText(relicArea, "RelicPrompt", "WAVE 5 MILESTONE  —  CHOOSE 1 OF 3 RANDOM EXPEDITION PERKS (FREE)", 17f, BastionPalette.TowerSecondary, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(relicPromptText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -20f), new Vector2(-32f, 26f), new Vector2(0f, 0.5f));

            // SECTION 1B: Notice bar on non-5th waves showing countdown to next Perk Draft
            var noticeRt = UIHelper.CreatePanel(modal, "NextPerkNoticeBar", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.85f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -180f), new Vector2(-24f, -72f));
            nextPerkNoticeBar = noticeRt.gameObject;
            nextPerkNoticeText = UIHelper.CreateText(noticeRt, "NoticeText", "NEXT RANDOM PERK DRAFT AT WAVE 5 (EVERY 5 WAVES)\nSPEND GOLD BELOW TO UPGRADE YOUR MONOLITH & SURVIVING HEROES", 20f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            UIHelper.StretchFull(nextPerkNoticeText.rectTransform, 24f, 12f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var cardRt = UIHelper.CreatePanel(relicArea, $"RelicCard_{i}", BastionPalette.PanelCardBg, new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 0.84f), new Vector2(12f, 14f), new Vector2(-12f, -4f));
                Outline border = UIHelper.AddBorder(cardRt.gameObject, BastionPalette.GoldDark, 2f);
                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => gameManager.PickPostWaveCard(idx));

                var accentBar = UIHelper.CreatePanel(cardRt, "Accent", BastionPalette.GoldAccent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -10f), new Vector2(-4f, -3f), ornateFrame: false).GetComponent<Image>();

                var cat = UIHelper.CreateText(cardRt, "Category", "TOWER RELIC", 13f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(cat.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), new Vector2(-24f, 20f), new Vector2(0.5f, 0.5f));

                var title = UIHelper.CreateText(cardRt, "Title", "Gilded Caliber", 23f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -60f), new Vector2(-24f, 32f), new Vector2(0.5f, 0.5f));

                var desc = UIHelper.CreateText(cardRt, "Desc", "Main Monolith gains +22% DMG.", 16f, BastionPalette.TextMuted, TextAlignmentOptions.Center);
                desc.textWrappingMode = TextWrappingModes.Normal;
                SetAnchored(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -8f), new Vector2(-34f, 70f), new Vector2(0.5f, 0.5f));

                var actionLbl = UIHelper.CreateText(cardRt, "Action", "[ CLICK TO CLAIM ]", 15f, BastionPalette.SuccessGreen, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(actionLbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 22f), new Vector2(-24f, 26f), new Vector2(0.5f, 0.5f));

                relicCardUIs.Add(new RelicCardUI
                {
                    Root = cardRt.gameObject,
                    BgImage = cardRt.GetComponent<Image>(),
                    AccentBar = accentBar,
                    Category = cat,
                    Title = title,
                    Desc = desc,
                    ActionLabel = actionLbl,
                    Button = btn,
                    Border = border
                });
            }

            // SECTION 2 (Bottom Left): MAIN MONOLITH UPGRADE SHOP (Coins)
            var towerShop = UIHelper.CreatePanel(modal, "MonolithShop", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.85f), new Vector2(0f, 0f), new Vector2(0.49f, 1f), new Vector2(24f, 92f), new Vector2(-8f, -352f));
            var tHeader = UIHelper.CreateText(towerShop, "Header", "MONOLITH SHOP  (UPGRADE WITH GOLD)", 16f, BastionPalette.TowerPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(tHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -20f), new Vector2(-32f, 24f), new Vector2(0f, 0.5f));

            TowerStatType[] statTypes = { TowerStatType.Damage, TowerStatType.FireRate, TowerStatType.Range, TowerStatType.MaxHealth };
            for (int i = 0; i < statTypes.Length; i++)
            {
                TowerStatType st = statTypes[i];
                int col = i % 2;
                int row = i / 2;

                Button btn = UIHelper.CreateButton(towerShop, $"ShopTower_{st}", st.ToString(), BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 16f, out TextMeshProUGUI lbl);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(col * 0.5f, (1 - row) * 0.41f);
                rt.anchorMax = new Vector2((col + 1) * 0.5f, (2 - row) * 0.41f);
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

            // SECTION 3 (Bottom Right): CLASS-WIDE UPGRADE SHOP (Dictionary<HeroClassType, HeroClassUpgrade> + IUpgradeable)
            var heroShop = UIHelper.CreatePanel(modal, "HeroesShop", BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.85f), new Vector2(0.51f, 0f), new Vector2(1f, 1f), new Vector2(8f, 92f), new Vector2(-24f, -352f));
            var hHeader = UIHelper.CreateText(heroShop, "Header", "CLASS UPGRADES  (UPGRADES ALL HEROES OF CLASS)", 15f, BastionPalette.HeroArcher, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(hHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -20f), new Vector2(-32f, 24f), new Vector2(0f, 0.5f));

            shopNoHeroesHint = UIHelper.CreateText(heroShop, "NoHeroesHint", "", 14f, BastionPalette.TextMuted, TextAlignmentOptions.Center);
            shopNoHeroesHint.gameObject.SetActive(false);

            // Clean 2 columns x 3 rows grid for all 6 Hero Classes!
            var allClasses = gameManager.ClassUpgrades.AllClassUpgrades;
            for (int i = 0; i < allClasses.Count; i++)
            {
                HeroClassType classType = allClasses[i].HeroType;
                int col = i % 2;
                int row = i / 2;

                Button btn = UIHelper.CreateButton(heroShop, $"ShopClass_{classType}", "", BastionPalette.PanelCardBg, BastionPalette.TextPrimary, 14f, out TextMeshProUGUI lbl);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(col * 0.5f, (2 - row) * 0.28f);
                rt.anchorMax = new Vector2((col + 1) * 0.5f, (3 - row) * 0.28f);
                rt.offsetMin = new Vector2(10f, 8f);
                rt.offsetMax = new Vector2(-10f, -2f);

                var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(btn.transform, false);
                var pRt = pGo.GetComponent<RectTransform>();
                SetAnchored(pRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(42f, 42f), new Vector2(0.5f, 0.5f));
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = GetHeroPortrait(classType);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                lbl.alignment = TextAlignmentOptions.Left;
                lbl.rectTransform.offsetMin = new Vector2(56f, 2f);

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
                    Button = btn,
                    Label = lbl,
                    Portrait = pImg
                });
            }

            // Bottom CTA: Begin Next Wave
            nextWaveBtn = UIHelper.CreateButton(modal, "NextWaveBtn", "BEGIN WAVE 2", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 26f, out nextWaveLabel);
            SetAnchored(nextWaveBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(440f, 60f), new Vector2(0.5f, 0.5f));
            nextWaveBtn.onClick.AddListener(() =>
            {
                TriggerFade();
                gameManager.StartNextWave();
            });

            postWaveShopModal.SetActive(false);
        }

        private void BuildInspectorPanel()
        {
            inspectorPanel = UIHelper.CreatePanel(
                hudRoot.transform, "DefenderInspector", BastionPalette.PanelBg,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-322f, -100f), new Vector2(-18f, 165f)).gameObject;

            inspectorTitle = UIHelper.CreateText(inspectorPanel.transform, "Title", "SELECTED UNIT", 20f, BastionPalette.GoldAccent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(inspectorTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -24f), new Vector2(-32f, 28f), new Vector2(0f, 0.5f));

            inspectorStats = UIHelper.CreateText(inspectorPanel.transform, "Stats", "", 15f, BastionPalette.TextPrimary, TextAlignmentOptions.TopLeft);
            SetAnchored(inspectorStats.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -72f), new Vector2(-32f, 64f), new Vector2(0f, 0.5f));

            inspectorNextSummary = UIHelper.CreateText(inspectorPanel.transform, "NextSummary", "", 13f, BastionPalette.TextMuted, TextAlignmentOptions.TopLeft);
            SetAnchored(inspectorNextSummary.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -124f), new Vector2(-32f, 36f), new Vector2(0f, 0.5f));

            inspectorStrategyBtn = UIHelper.CreateButton(inspectorPanel.transform, "StrategyBtn", "TARGET: CLOSEST", BastionPalette.PanelCardBg, BastionPalette.TowerSecondary, 15f, out inspectorStrategyLabel);
            SetAnchored(inspectorStrategyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 82f), new Vector2(-32f, 42f), new Vector2(0f, 0.5f));
            inspectorStrategyBtn.onClick.AddListener(() =>
            {
                if (gameManager.SelectedDefender != null)
                {
                    gameManager.SelectedDefender.CycleTargetingStrategy();
                    RefreshInspector();
                }
            });

            inspectorUpgradeBtn = UIHelper.CreateButton(inspectorPanel.transform, "UpgradeHeroBtn", "UPGRADE CLASS", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 16f, out inspectorUpgradeLabel);
            SetAnchored(inspectorUpgradeBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 30f), new Vector2(-32f, 44f), new Vector2(0f, 0.5f));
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

            inspectorPanel.SetActive(false);
        }

        private void BuildTitleScreen()
        {
            titleScreen = UIHelper.CreatePanel(canvas.transform, "TitleScreen", BastionPalette.WithAlpha(BastionPalette.ScrimDark, 0.45f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var titleTmp = UIHelper.CreateText(titleScreen.transform, "GameTitle", "BASTION CORE", 96f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(titleTmp.rectTransform, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1150f, 120f), new Vector2(0.5f, 0.5f));
            UIHelper.AddBorder(titleTmp.gameObject, BastionPalette.OutlineDark, 4f);

            var subtitle = UIHelper.CreateText(titleScreen.transform, "Subtitle", "CLAIR OBSCUR PIXEL EXPEDITION  •  LIVE HERO CARDS  •  BOSS EVERY 10 WAVES", 22f, BastionPalette.TowerSecondary, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1150f, 38f), new Vector2(0.5f, 0.5f));

            titleBestWaveText = UIHelper.CreateText(titleScreen.transform, "BestWave", "", 20f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(titleBestWaveText.rectTransform, new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f), Vector2.zero, new Vector2(680f, 32f), new Vector2(0.5f, 0.5f));

            var playBtn = UIHelper.CreateButton(titleScreen.transform, "PlayButton", "BEGIN EXPEDITION", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 30f, out _);
            SetAnchored(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.33f), new Vector2(0.5f, 0.33f), Vector2.zero, new Vector2(390f, 80f), new Vector2(0.5f, 0.5f));
            playBtn.onClick.AddListener(() =>
            {
                TriggerFade();
                gameManager.StartNewRun();
            });

            titlePromptText = UIHelper.CreateText(titleScreen.transform, "Prompt", "PRESS SPACE OR CLICK TO LAUNCH WAVE 1", 17f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(titlePromptText.rectTransform, new Vector2(0.5f, 0.23f), new Vector2(0.5f, 0.23f), Vector2.zero, new Vector2(720f, 32f), new Vector2(0.5f, 0.5f));
        }

        private void BuildPauseScreen()
        {
            pauseScreen = UIHelper.CreatePanel(canvas.transform, "PauseScreen", BastionPalette.ScrimDark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var card = UIHelper.CreatePanel(pauseScreen.transform, "PauseCard", BastionPalette.PanelBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -210f), new Vector2(240f, 210f));

            var heading = UIHelper.CreateText(card, "Heading", "PAUSED", 40f, BastionPalette.GoldAccent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(400f, 52f), new Vector2(0.5f, 0.5f));

            var sfxLbl = UIHelper.CreateText(card, "SfxLabel", "SFX VOLUME", 17f, BastionPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(sfxLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(360f, 24f), new Vector2(0.5f, 0.5f));

            var sliderGo = new GameObject("SfxSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(card, false);
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            SetAnchored(sliderRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(320f, 26f), new Vector2(0.5f, 0.5f));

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

            var resumeBtn = UIHelper.CreateButton(card, "ResumeBtn", "RESUME", BastionPalette.SuccessGreen, BastionPalette.OutlineDark, 24f, out _);
            SetAnchored(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 168f), new Vector2(320f, 54f), new Vector2(0.5f, 0.5f));
            resumeBtn.onClick.AddListener(() => gameManager.TogglePause());

            var restartBtn = UIHelper.CreateButton(card, "RestartBtn", "RESTART EXPEDITION", BastionPalette.PanelCardBg, BastionPalette.GoldAccent, 20f, out _);
            SetAnchored(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 102f), new Vector2(320f, 50f), new Vector2(0.5f, 0.5f));
            restartBtn.onClick.AddListener(() => { TriggerFade(); gameManager.StartNewRun(); });

            var titleBtn = UIHelper.CreateButton(card, "TitleBtn", "TITLE SCREEN", BastionPalette.PanelCardBg, BastionPalette.TextMuted, 19f, out _);
            SetAnchored(titleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 46f), new Vector2(0.5f, 0.5f));
            titleBtn.onClick.AddListener(() => { TriggerFade(); gameManager.EnterTitleState(); });

            pauseScreen.SetActive(false);
        }

        private void BuildGameOverScreen()
        {
            gameOverScreen = UIHelper.CreatePanel(canvas.transform, "GameOverScreen", BastionPalette.ScrimDark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ornateFrame: false).gameObject;

            var card = UIHelper.CreatePanel(gameOverScreen.transform, "GameOverCard", BastionPalette.PanelBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -210f), new Vector2(300f, 210f));

            var heading = UIHelper.CreateText(card, "Heading", "MONOLITH SHATTERED", 42f, BastionPalette.DangerRed, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(540f, 56f), new Vector2(0.5f, 0.5f));

            gameOverStatsText = UIHelper.CreateText(card, "RunStats", "", 24f, BastionPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(gameOverStatsText.rectTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(520f, 130f), new Vector2(0.5f, 0.5f));

            var retryBtn = UIHelper.CreateButton(card, "RetryBtn", "NEW EXPEDITION", BastionPalette.GoldAccent, BastionPalette.OutlineDark, 24f, out _);
            SetAnchored(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(340f, 58f), new Vector2(0.5f, 0.5f));
            retryBtn.onClick.AddListener(() => { TriggerFade(); gameManager.StartNewRun(); });

            var titleBtn = UIHelper.CreateButton(card, "TitleBtn", "TITLE SCREEN", BastionPalette.PanelCardBg, BastionPalette.TextMuted, 19f, out _);
            SetAnchored(titleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(340f, 46f), new Vector2(0.5f, 0.5f));
            titleBtn.onClick.AddListener(() => { TriggerFade(); gameManager.EnterTitleState(); });

            gameOverScreen.SetActive(false);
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
            gameManager.OnSelectedDefenderChanged += _ => RefreshInspector();
            gameManager.OnBannerMessage += ShowBanner;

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
            titleScreen.SetActive(state == GameState.Title);
            hudRoot.SetActive(state != GameState.Title);
            pauseScreen.SetActive(state == GameState.Paused);
            gameOverScreen.SetActive(state == GameState.GameOver);

            combatHeroBar.SetActive(state == GameState.WaveCombat);
            postWaveShopModal.SetActive(state == GameState.UpgradePhase);

            if (state == GameState.Title)
            {
                int best = gameManager.Economy.BestWave;
                titleBestWaveText.text = best > 0 ? $"HIGHEST EXPEDITION: WAVE {best}" : "HOLD THE MONOLITH AGAINST ENDLESS CHIAROSCURO WAVES";
            }
            else if (state == GameState.GameOver)
            {
                gameOverStatsText.text =
                    $"WAVE REACHED:  <color=#76C7C0>{gameManager.Waves.CurrentWave}</color>\n" +
                    $"BEST RECORD:  <color=#E6BD68>{gameManager.Economy.BestWave}</color>\n" +
                    $"NEVRONS SLAIN:  <color=#E36D4B>{gameManager.Economy.TotalKills}</color>";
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
            bannerTimer = 3.2f;
        }

        private void RefreshAllUI()
        {
            RefreshWaveHeader();
            RefreshEconomyAndButtons();
            HandleTowerHealthChanged(gameManager.Tower.CurrentHealth, gameManager.Tower.MaxHealth);
            RefreshHeroCardsUI();
            RefreshPostWaveShopUI();
            RefreshInspector();
            if (killsText != null) killsText.text = $"SLAIN: {gameManager.Economy.TotalKills}";
            if (speedBtnLabel != null) speedBtnLabel.text = $"{gameManager.CombatTimeScale:0}x";
        }

        private void RefreshWaveHeader()
        {
            int curWave = gameManager.Waves.CurrentWave;
            waveText.text = $"WAVE {Mathf.Max(1, curWave)}";

            int nextBossWave = ((curWave / 10) + 1) * 10;
            remainingText.text = gameManager.Waves.IsWaveInProgress
                ? $"NEVRONS LEFT: {gameManager.Waves.TotalRemainingInWave}  •  BOSS W{nextBossWave}"
                : $"CAMP SHOP  •  NEXT BOSS: WAVE {nextBossWave}";
        }

        private void RefreshEconomyAndButtons()
        {
            if (coinsText != null) coinsText.text = $"{gameManager.Economy.Coins}g";
            if (shopCoinsText != null) shopCoinsText.text = $"GOLD: {gameManager.Economy.Coins}g";

            if (rerollBtn != null)
            {
                rerollBtn.interactable = gameManager.Economy.CanAfford(GameManager.RerollCost);
            }

            RefreshHeroCardsUI();
            RefreshPostWaveShopUI();
            RefreshInspector();
        }

        private void RefreshHeroCardsUI()
        {
            var offer = gameManager.CurrentCardOffer;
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
                bool affordable = gameManager.Economy.CanAfford(card.CoinCost);

                slot.HeaderStrip.color = card.ThemeColor;
                slot.Portrait.sprite = GetHeroPortrait(card.HeroType);
                slot.Title.text = card.CardTitle;
                slot.RoleTag.text = card.RoleTag;
                slot.RoleTag.color = card.ThemeColor;
                slot.Stats.text = $"DMG {card.BaseDamage:0} • SPD {card.BaseFireRate:0.0}";
                slot.Cost.text = $"{card.CoinCost}g";
                slot.Cost.color = affordable ? BastionPalette.GoldAccent : BastionPalette.DangerRed;

                slot.BgImage.color = selected ? BastionPalette.ArenaStoneLight : BastionPalette.PanelCardBg;
                slot.Border.effectColor = selected ? BastionPalette.GoldAccent : (affordable ? card.ThemeColor : BastionPalette.PanelBorder);
            }
        }

        private void RefreshPostWaveShopUI()
        {
            if (postWaveShopModal == null || !postWaveShopModal.activeSelf) return;

            int clearedWave = gameManager.Waves.CurrentWave;
            int nextWave = clearedWave + 1;
            shopHeaderTitle.text = $"WAVE {clearedWave} CLEARED  —  EXPEDITION CAMP & SHOP";
            shopCoinsText.text = $"GOLD: {gameManager.Economy.Coins}g";

            bool perkAvailable = gameManager.IsPerkWaveAvailable;
            relicAreaRoot.SetActive(perkAvailable);
            nextPerkNoticeBar.SetActive(!perkAvailable);

            int nextPerkWave = ((clearedWave / GameManager.PerkWaveInterval) + 1) * GameManager.PerkWaveInterval;
            int wavesUntilPerk = nextPerkWave - clearedWave;
            if (!perkAvailable)
            {
                nextPerkNoticeText.text =
                    $"NEXT RANDOM PERK DRAFT IN {wavesUntilPerk} WAVE{(wavesUntilPerk == 1 ? "" : "S")} (WAVE {nextPerkWave})\n" +
                    $"<size=16>SPEND GOLD BELOW TO UPGRADE YOUR MONOLITH & SURVIVING HEROES (HEROES HEALED +40%)</size>";
            }

            bool picked = gameManager.HasPickedRelic;
            relicPromptText.text = picked
                ? "PERK CLAIMED! SPEND GOLD BELOW OR BEGIN THE NEXT WAVE"
                : $"WAVE {clearedWave} MILESTONE  —  CHOOSE 1 OF 3 RANDOM EXPEDITION PERKS (FREE)";
            relicPromptText.color = picked ? BastionPalette.SuccessGreen : BastionPalette.GoldAccent;

            // 1. Update 3 Random Perk Cards (when Wave % 5 == 0)
            var draft = gameManager.CurrentPostWaveCards;
            for (int i = 0; i < relicCardUIs.Count; i++)
            {
                RelicCardUI ui = relicCardUIs[i];
                if (!perkAvailable || i >= draft.Count)
                {
                    ui.Root.SetActive(false);
                    continue;
                }

                ui.Root.SetActive(true);
                UpgradeCardData data = draft[i];
                bool isThisPicked = gameManager.PickedRelicIndex == i;

                ui.AccentBar.color = data.AccentColor;
                ui.Category.text = data.CategoryTag;
                ui.Category.color = data.AccentColor;
                ui.Title.text = data.Title;
                ui.Desc.text = data.Description;
                ui.Button.interactable = !picked;

                if (isThisPicked)
                {
                    ui.ActionLabel.text = "RELIC CLAIMED";
                    ui.ActionLabel.color = BastionPalette.SuccessGreen;
                    ui.BgImage.color = BastionPalette.ArenaStoneLight;
                    ui.Border.effectColor = BastionPalette.SuccessGreen;
                }
                else if (picked)
                {
                    ui.ActionLabel.text = "—";
                    ui.ActionLabel.color = BastionPalette.TextMuted;
                    ui.BgImage.color = BastionPalette.WithAlpha(BastionPalette.ArenaFloor, 0.7f);
                    ui.Border.effectColor = BastionPalette.OutlineDark;
                }
                else
                {
                    ui.ActionLabel.text = "[ CLICK TO CHOOSE ]";
                    ui.ActionLabel.color = BastionPalette.GoldAccent;
                    ui.BgImage.color = BastionPalette.PanelCardBg;
                    ui.Border.effectColor = data.AccentColor;
                }
            }

            // 2. Update Main Monolith 4-Stat Shop Buttons
            foreach (var kvp in towerStatButtons)
            {
                TowerStatType st = kvp.Key;
                TowerUpgradeStat info = gameManager.Tower.GetStatInfo(st);
                int cost = info.GetCost();
                kvp.Value.interactable = !info.IsMaxed && gameManager.Economy.CanAfford(cost);

                string statVal = st switch
                {
                    TowerStatType.Damage => $"{gameManager.Tower.Damage:0}",
                    TowerStatType.FireRate => $"{gameManager.Tower.FireRate:0.0}/s",
                    TowerStatType.Range => $"{gameManager.Tower.AttackRange:0.0}",
                    _ => $"{gameManager.Tower.MaxHealth:0}"
                };

                towerStatLabels[st].text = info.IsMaxed
                    ? $"{info.Label} (MAX)\n{statVal}"
                    : $"{info.Label} Lv.{info.StatLevel} [{statVal}]\n<color=#E6BD68>{cost}g</color>";
            }

            // 3. Update All 6 Class-Wide Upgrade Shop Buttons (IUpgradeable)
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
                row.Button.interactable = classUpg.CanUpgrade();
                string countTag = deployedCount > 0 ? $" <color=#65B891>(x{deployedCount})</color>" : "";
                row.Label.text = classUpg.Level >= classUpg.MaxLevel
                    ? $"{classUpg.DisplayName}{countTag}\nMAX LEVEL"
                    : $"{classUpg.DisplayName} Lv.{classUpg.Level}{countTag}\n<color=#E6BD68>Upgrade All: {cost}g</color>";
            }

            // 4. Next Wave CTA
            bool nextIsBoss = (nextWave % 10 == 0);
            nextWaveLabel.text = nextIsBoss ? $"FACE WAVE {nextWave} BOSS" : $"BEGIN WAVE {nextWave}";
            nextWaveBtn.GetComponent<Image>().color = nextIsBoss ? BastionPalette.EnemyBoss : BastionPalette.GoldAccent;
            nextWaveLabel.color = nextIsBoss ? BastionPalette.TextPrimary : BastionPalette.OutlineDark;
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
            inspectorTitle.text = $"{def.DisplayName} (Lv.{def.Level})";
            inspectorTitle.color = def.AccentColor;

            string hpLine = def is HeroBase hb
                ? $"HP: {Mathf.CeilToInt(hb.CurrentHealth)} / {Mathf.CeilToInt(hb.MaxHealth)}   "
                : $"HP: {Mathf.CeilToInt(gameManager.Tower.CurrentHealth)} / {Mathf.CeilToInt(gameManager.Tower.MaxHealth)}   ";

            inspectorStats.text =
                $"{hpLine}DMG: {def.Damage:0}\n" +
                $"SPD: {def.FireRate:0.00}/s   RNG: {def.AttackRange:0.0}m\n" +
                $"CLASS: {def.GetType().Name}";

            inspectorStrategyLabel.text = $"TARGET: {def.TargetingStrategy.StrategyName.ToUpper()}";

            bool isHero = def is HeroBase;
            inspectorUpgradeBtn.gameObject.SetActive(isHero);
            if (def is HeroBase heroDef)
            {
                IUpgradeable classUpg = gameManager.ClassUpgrades.GetClassUpgrade(heroDef.CardData.HeroType);
                inspectorNextSummary.text = "Right-click arena to walk Hero.\n" + classUpg.GetUpgradeSummary();
                inspectorUpgradeBtn.interactable = classUpg.CanUpgrade();
                inspectorUpgradeLabel.text = classUpg.Level >= classUpg.MaxLevel
                    ? "CLASS MAX LV"
                    : $"UPGRADE CLASS ({classUpg.GetUpgradeCost()}g)";
            }
            else
            {
                inspectorNextSummary.text = "Upgrade Monolith in Post-Wave Shop.";
            }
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
                _ => ProceduralSpriteFactory.GetHeroSprite("Frost", BastionPalette.HeroFrost, BastionPalette.TowerSecondary)
            };
        }

        private void Update()
        {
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

            if (oopTelemetryText != null && hudRoot.activeSelf)
            {
                oopTelemetryText.text =
                    $"SpawnQueue: {gameManager.Waves.RemainingToSpawn}  |  Active: {gameManager.Waves.ActiveEnemyCount}  |  Pool(Dict<Queue>): {gameManager.Pools.GetTotalPooledCount()}";
            }

            if (inspectorPanel != null && inspectorPanel.activeSelf && gameManager.SelectedDefender is HeroBase liveHero && liveHero.IsAlive)
            {
                inspectorStats.text =
                    $"HP: {Mathf.CeilToInt(liveHero.CurrentHealth)} / {Mathf.CeilToInt(liveHero.MaxHealth)}   DMG: {liveHero.Damage:0}\n" +
                    $"SPD: {liveHero.FireRate:0.00}/s   RNG: {liveHero.AttackRange:0.0}m\n" +
                    $"CLASS: {liveHero.GetType().Name}";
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

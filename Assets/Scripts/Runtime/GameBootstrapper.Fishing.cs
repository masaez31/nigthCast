using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Runtime.Fishing;

namespace NightCast.Runtime
{
    /// <summary>
    /// Adaptador de vista y escenario para la pantalla de pesca.
    /// Toda la logica de estados, temporizadores, fisicas, IA y las 4 modalidades vive en
    /// NightCast.Runtime.Fishing (FishingSessionController + IFishingModalityStrategy).
    /// </summary>
    public partial class GameBootstrapper
    {
        // Visual stage layers
        private Image _fishingBgImage;
        private RectTransform _rodLayer;
        private RectTransform _weatherLayer;
        private RectTransform _waterRipple;
        private RectTransform _underwaterSonarCone;
        private RectTransform _playerVisualRect;
        private Image _playerVisualImage;
        private RectTransform _kayakVisualRect;
        private RectTransform _fishVisualRect;
        private Image _fishVisualImage;
        private RectTransform _lineRect;
        private Image _lineImage;
        private RectTransform _lureIndicatorRect;
        private Image _lureIndicatorImage;
        private RectTransform _rockHazardVisual;
        private Image _rockHazardImage;

        // HUD elements (matching GDD Fig 10.2)
        private Text _clockText;
        private Text _weatherText;
        private RectTransform _frenzyBanner;
        private Text _frenzyBannerText;
        private Text _moneyText;
        private RectTransform _streakBadge;
        private Image _streakBadgeImage;
        private Text _multiplierText;
        private Button _fishMuteBtn;

        // Center Combat & Action HUD
        private RectTransform _combatHudGroup;
        private Text _fishNameHudText;
        private Text _fishBehaviorHudText;
        private Slider _tensionBar;
        private Text _tensionPercentText;
        private Text _distanceText;
        private Text _brakeText;
        private RectTransform _egingTearMarker;
        private RectTransform _rockWarningBarRoot;
        private Slider _rockWarningBar;
        private RectTransform _kayakBalanceRoot;
        private Slider _kayakBalanceSlider;
        private Image _kayakBalanceFillImage;
        private Text _kayakBalanceText;

        // Cast / Lure Action Gauges
        private RectTransform _castGaugeRoot;
        private Slider _castGaugeSlider;
        private Text _castGaugeText;

        private RectTransform _lureGaugeRoot;
        private Slider _lureGaugeSlider;
        private Image _lureGaugeFillImage;
        private Text _lureGaugeLabel;
        private Text _lureActionHint;
        private Button _mobileJerkBtn;

        private RectTransform _hookWindowRoot;
        private Text _hookWarningText;
        private Slider _hookWindowTimerBar;
        private Button _mobileHookBtn;

        // Bottom Left HUD
        private Text _durabilityText;
        private Slider _durabilityMiniBar;
        private Image _durabilityFillImage;
        private Text _baitHudText;
        private Button _switchBaitBtn;
        private Text _fishingLogText;

        // Level 4 Circular Sonar / Radar Visuals (pool fijo de blips por id)
        private RectTransform _sonarPanel;
        private RectTransform _sonarGrid;
        private RectTransform _sonarSweepNeedle;
        private Text _sonarHintText;
        private readonly Dictionary<int, RectTransform> _sonarBlipVisuals = new Dictionary<int, RectTransform>();
        private readonly List<int> _staleSonarIds = new List<int>(8);

        // =====================================================================
        // BUILD FISHING SCREEN
        // =====================================================================
        private void BuildFishingScreen(Transform root)
        {
            _fishingScreen = UIHelper.CreatePanel("FishingScreen", root);
            _fishingBgImage = _fishingScreen.gameObject.AddComponent<Image>();
            _fishingBgImage.raycastTarget = false;
            _fishingBgImage.color = new Color(0.04f, 0.08f, 0.14f);

            // Underwater sonar cone (behind kayak & fish, Level 4 only)
            _underwaterSonarCone = UIHelper.CreateCenteredSprite("SonarCone", _fishingScreen, UIHelper.GetSonarConeSprite(), new Vector2(360, 420), new Vector2(0.5f, 1f));
            _underwaterSonarCone.gameObject.SetActive(false);

            // Submerged Rock Hazard visual (Level 2 & 3)
            _rockHazardVisual = UIHelper.CreateImagePanel("RockHazard", _fishingScreen, new Color(0.06f, 0.09f, 0.14f, 0.65f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _rockHazardVisual.sizeDelta = new Vector2(320f, 90f);
            _rockHazardVisual.anchoredPosition = new Vector2(-580f, -290f);
            _rockHazardImage = _rockHazardVisual.GetComponent<Image>();
            Outline rockOut = _rockHazardVisual.gameObject.AddComponent<Outline>();
            rockOut.effectColor = new Color(1f, 0.25f, 0.25f, 0.55f);
            rockOut.effectDistance = new Vector2(2f, -2f);
            Text rockLbl = UIHelper.CreateText("RockLbl", _rockHazardVisual, "▲ ROCAS SUMERGIDAS ▲", _font, 17, Vector2.zero, new Vector2(300, 32), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            rockLbl.color = new Color(1f, 0.55f, 0.45f, 0.85f);
            _rockHazardVisual.gameObject.SetActive(false);

            // Water ripple where line enters water
            _waterRipple = UIHelper.CreateCenteredSprite("WaterRipple", _fishingScreen, UIHelper.GetCircleSprite(), new Vector2(44, 14), new Vector2(0.5f, 0.5f));
            _waterRipple.GetComponent<Image>().color = new Color(0.65f, 0.96f, 1f, 0.72f);
            _waterRipple.gameObject.SetActive(false);

            // Lure indicator (Eging pajarito / Spinning minnow visible in water)
            _lureIndicatorRect = UIHelper.CreateCenteredSprite("LureSprite", _fishingScreen, UIHelper.LoadSprite("Art/bait_pajarito", true), new Vector2(56, 28), new Vector2(0.5f, 0.5f));
            _lureIndicatorImage = _lureIndicatorRect.GetComponent<Image>();
            _lureIndicatorRect.gameObject.SetActive(false);

            // Fish sprite in water during fights
            _fishVisualRect = UIHelper.CreateCenteredSprite("FishVisual", _fishingScreen, UIHelper.LoadSprite("Art/fish_dorada", true), new Vector2(150, 88), new Vector2(0.5f, 0.5f));
            _fishVisualImage = _fishVisualRect.GetComponent<Image>();
            _fishVisualRect.gameObject.SetActive(false);

            // Kayak visual (Level 4)
            _kayakVisualRect = UIHelper.CreateCenteredSprite("KayakVisual", _fishingScreen, UIHelper.LoadSprite("Art/kayak", true), new Vector2(320, 155), new Vector2(0.5f, 0.5f));
            _kayakVisualRect.gameObject.SetActive(false);

            // Standing Fisherman visual (Levels 1-3)
            _playerVisualRect = UIHelper.CreateCenteredSprite("PlayerVisual", _fishingScreen, UIHelper.LoadSprite("Art/pescador", true), new Vector2(140, 310), new Vector2(0.5f, 0f));
            _playerVisualImage = _playerVisualRect.GetComponent<Image>();
            _playerVisualRect.anchoredPosition = new Vector2(440f, -340f);

            // Dynamic Curved Rod & Starlite Layer
            _rodLayer = UIHelper.CreatePanel("RodLayer", _fishingScreen);

            // Glowing Fishing Line
            _lineRect = UIHelper.CreateImagePanel("FishingLine", _fishingScreen, new Color(0.52f, 0.96f, 1f, 0.92f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _lineRect.pivot = new Vector2(0f, 0.5f);
            _lineRect.sizeDelta = new Vector2(100f, 2.8f);
            _lineImage = _lineRect.GetComponent<Image>();
            _lineRect.gameObject.SetActive(false);

            // Weather VFX Layer (Night tint, Rain streaks, Lightning flash)
            _weatherLayer = UIHelper.CreatePanel("WeatherLayer", _fishingScreen);

            // --- TOP-LEFT HUD: Clock + Weather/Tide ---
            RectTransform tlBg = UIHelper.CreateHudBg("TL_BG", _fishingScreen, 0f, 1f, new Vector2(32, -28), new Vector2(315, 108),
                new Color(0.02f, 0.05f, 0.12f, 0.84f), new Color(0.35f, 0.78f, 1f, 0.75f));
            _clockText = UIHelper.CreateText("Clock", tlBg, "21:00", _font, 36, new Vector2(0, 22), new Vector2(290, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _clockText.color = Color.white;
            _weatherText = UIHelper.CreateText("Weather", tlBg, "Despejado • Noche #1", _font, 20, new Vector2(0, -24), new Vector2(295, 34), new Vector2(0.5f, 0.5f));
            _weatherText.color = new Color(0.65f, 0.90f, 1f);

            // Frenzy Event Banner
            _frenzyBanner = UIHelper.CreateHudBg("FrenzyBanner", _fishingScreen, 0f, 1f, new Vector2(32, -148), new Vector2(345, 52),
                new Color(0.38f, 0.14f, 0.04f, 0.92f), new Color(1f, 0.65f, 0.20f));
            _frenzyBannerText = UIHelper.CreateText("FrenzyTxt", _frenzyBanner, "★ ¡FRENESÍ DE ACTIVIDAD! x2", _font, 19, Vector2.zero, new Vector2(330, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _frenzyBannerText.color = new Color(1f, 0.92f, 0.40f);
            _frenzyBanner.gameObject.SetActive(false);

            // --- TOP-RIGHT HUD: Money + Flaming Streak + Mute ---
            RectTransform trBg = UIHelper.CreateHudBg("TR_BG", _fishingScreen, 1f, 1f, new Vector2(-32, -28), new Vector2(330, 114),
                new Color(0.02f, 0.05f, 0.12f, 0.84f), new Color(1f, 0.78f, 0.30f, 0.85f));
            _moneyText = UIHelper.CreateText("Money", trBg, "€65", _font, 36, new Vector2(0, 26), new Vector2(295, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _moneyText.color = new Color(1f, 0.88f, 0.32f);

            _streakBadge = UIHelper.CreateHudBg("StreakBadge", trBg, 0.5f, 0.5f, new Vector2(0, -26), new Vector2(296, 40),
                new Color(0.28f, 0.10f, 0.04f, 0.92f), new Color(1f, 0.52f, 0.15f));
            _streakBadgeImage = _streakBadge.GetComponent<Image>();
            _multiplierText = UIHelper.CreateText("Multiplier", _streakBadge, "RACHA x1.0", _font, 23, Vector2.zero, new Vector2(280, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _multiplierText.color = new Color(1f, 0.85f, 0.35f);

            _fishMuteBtn = UIHelper.CreateButton("FishMuteBtn", _fishingScreen, "Sonido", _font, new Vector2(-32, -154), new Vector2(130, 40), new Vector2(1f, 1f), 17);
            _fishMuteBtn.onClick.AddListener(ToggleAudioMute);
            UIHelper.StyleButton(_fishMuteBtn, new Color(0.06f, 0.12f, 0.22f, 0.85f), new Color(0.35f, 0.72f, 0.95f));

            // --- CENTER-TOP COMBAT HUD ---
            _combatHudGroup = UIHelper.CreateHudBg("CombatHud", _fishingScreen, 0.5f, 1f, new Vector2(0, -28), new Vector2(760, 185),
                new Color(0.02f, 0.05f, 0.12f, 0.88f), new Color(0.40f, 0.85f, 1f, 0.85f));

            _fishNameHudText = UIHelper.CreateText("FishNameHud", _combatHudGroup, "DORADA", _font, 26, new Vector2(-175, 66), new Vector2(380, 36), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _fishNameHudText.color = new Color(1f, 0.92f, 0.45f);

            _fishBehaviorHudText = UIHelper.CreateText("FishBehavHud", _combatHudGroup, "EMBESTIDA", _font, 22, new Vector2(185, 66), new Vector2(360, 36), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _fishBehaviorHudText.color = new Color(1f, 0.52f, 0.38f);

            _distanceText = UIHelper.CreateText("Distance", _combatHudGroup, "Distancia: 35m", _font, 24, new Vector2(-210, 26), new Vector2(300, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _brakeText = UIHelper.CreateText("Brake", _combatHudGroup, "Freno: 50% [Rueda / W-S]", _font, 22, new Vector2(165, 26), new Vector2(400, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _brakeText.color = new Color(0.68f, 0.94f, 1f);

            _tensionBar = UIHelper.CreateSlider("TensionBar", _combatHudGroup, new Vector2(0, -22), new Vector2(700, 40));
            _tensionBar.minValue = 0f;
            _tensionBar.maxValue = 1.5f;
            _tensionPercentText = UIHelper.CreateText("TensionPct", _tensionBar.transform, "0%", _font, 22, Vector2.zero, new Vector2(220, 36), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_tensionPercentText, Color.black, 2f);

            _egingTearMarker = UIHelper.CreateImagePanel("EgingTearMark", _tensionBar.transform, new Color(0.95f, 0.30f, 1f, 0.95f), 0.48f, 0f, 0.492f, 1f, false);
            _egingTearMarker.gameObject.SetActive(false);

            _rockWarningBarRoot = UIHelper.CreateHudBg("RockWarnRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -68), new Vector2(700, 30), new Color(0.18f, 0.04f, 0.04f, 0.9f), new Color(1f, 0.35f, 0.30f));
            _rockWarningBar = UIHelper.CreateSlider("RockWarnSlider", _rockWarningBarRoot, Vector2.zero, new Vector2(692, 22), new Color(1f, 0.30f, 0.25f));
            _rockWarningBar.minValue = 0f; _rockWarningBar.maxValue = 1f;
            Text rwTxt = UIHelper.CreateText("RWTxt", _rockWarningBarRoot, "⚠ ROCE CON ROCAS SUMERGIDAS — ¡SUBE EL FRENO!", _font, 16, Vector2.zero, new Vector2(660, 24), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(rwTxt, Color.black, 1.5f);
            _rockWarningBarRoot.gameObject.SetActive(false);

            _kayakBalanceRoot = UIHelper.CreateHudBg("KayakBalRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -68), new Vector2(700, 32), new Color(0.05f, 0.14f, 0.18f, 0.92f), new Color(0.45f, 0.95f, 1f));
            _kayakBalanceSlider = UIHelper.CreateSlider("KayakBalSlider", _kayakBalanceRoot, Vector2.zero, new Vector2(692, 22), new Color(0.35f, 0.95f, 0.72f));
            _kayakBalanceSlider.minValue = 0f; _kayakBalanceSlider.maxValue = 1f;
            _kayakBalanceFillImage = _kayakBalanceSlider.fillRect.GetComponent<Image>();
            _kayakBalanceText = UIHelper.CreateText("KBTxt", _kayakBalanceRoot, "ESTABILIDAD KAYAK [CONTRAPESA CON A / D]", _font, 16, Vector2.zero, new Vector2(660, 24), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_kayakBalanceText, Color.black, 1.5f);
            _kayakBalanceRoot.gameObject.SetActive(false);

            _combatHudGroup.gameObject.SetActive(false);

            // --- CAST POWER BAR ---
            _castGaugeRoot = UIHelper.CreateHudBg("CastGauge", _fishingScreen, 0.5f, 0.5f, new Vector2(0, -230), new Vector2(520, 74),
                new Color(0.02f, 0.06f, 0.14f, 0.88f), new Color(0.45f, 0.92f, 1f));
            _castGaugeText = UIHelper.CreateText("CastTxt", _castGaugeRoot, "POTENCIA DE LANCE: 0%", _font, 20, new Vector2(0, 18), new Vector2(480, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _castGaugeSlider = UIHelper.CreateSlider("CastSlider", _castGaugeRoot, new Vector2(0, -14), new Vector2(480, 24), new Color(0.35f, 0.92f, 1f));
            _castGaugeSlider.minValue = 0f; _castGaugeSlider.maxValue = 100f;
            _castGaugeRoot.gameObject.SetActive(false);

            // --- EGING / SPINNING LURE ACTION BAR ---
            _lureGaugeRoot = UIHelper.CreateHudBg("LureGauge", _fishingScreen, 0.5f, 1f, new Vector2(0, -40), new Vector2(660, 124),
                new Color(0.03f, 0.07f, 0.15f, 0.88f), new Color(0.82f, 0.45f, 1f, 0.85f));
            _lureGaugeLabel = UIHelper.CreateText("LureLbl", _lureGaugeRoot, "PROFUNDIDAD PAJARITO", _font, 22, new Vector2(0, 38), new Vector2(620, 32), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _lureGaugeSlider = UIHelper.CreateSlider("LureSlider", _lureGaugeRoot, new Vector2(0, 2), new Vector2(600, 28), new Color(0.65f, 0.45f, 1f));
            _lureGaugeSlider.minValue = 0f; _lureGaugeSlider.maxValue = 1f;
            _lureGaugeFillImage = _lureGaugeSlider.fillRect.GetComponent<Image>();
            _lureActionHint = UIHelper.CreateText("LureHint", _lureGaugeRoot, "Pulsa [E] con ritmo para dar vida al señuelo", _font, 19, new Vector2(0, -34), new Vector2(620, 30), new Vector2(0.5f, 0.5f));
            _lureActionHint.color = new Color(1f, 0.90f, 0.45f);
            _mobileJerkBtn = UIHelper.CreateButton("JerkBtn", _lureGaugeRoot, "TIRÓN [E]", _font, new Vector2(410, 0), new Vector2(150, 62), new Vector2(0.5f, 0.5f), 20);
            _mobileJerkBtn.onClick.AddListener(PerformRhythmicJerk);
            UIHelper.StyleButton(_mobileJerkBtn, new Color(0.30f, 0.14f, 0.48f), new Color(0.85f, 0.55f, 1f));
            _lureGaugeRoot.gameObject.SetActive(false);

            // --- HOOKING WINDOW PROMPT ---
            _hookWindowRoot = UIHelper.CreateHudBg("HookRoot", _fishingScreen, 0.5f, 0.5f, new Vector2(0, 120), new Vector2(720, 210),
                new Color(0.24f, 0.04f, 0.06f, 0.86f), new Color(1f, 0.35f, 0.25f));
            _hookWarningText = UIHelper.CreateText("HookWarn", _hookWindowRoot, "¡PICADA!\nPULSA [ESPACIO] PARA CLAVAR", _font, 46, new Vector2(0, 34), new Vector2(680, 120), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _hookWarningText.color = new Color(1f, 0.92f, 0.35f);
            UIHelper.AddOutline(_hookWarningText, Color.black, 3f);
            _hookWindowTimerBar = UIHelper.CreateSlider("HookTimer", _hookWindowRoot, new Vector2(0, -44), new Vector2(600, 22), new Color(1f, 0.80f, 0.20f));
            _hookWindowTimerBar.minValue = 0f; _hookWindowTimerBar.maxValue = 1f;
            _mobileHookBtn = UIHelper.CreateButton("HookTouchBtn", _hookWindowRoot, "CLAVAR AHORA [ESPACIO]", _font, new Vector2(0, -82), new Vector2(360, 40), new Vector2(0.5f, 0.5f), 19);
            _mobileHookBtn.onClick.AddListener(TryPerformHook);
            UIHelper.StyleButton(_mobileHookBtn, new Color(0.75f, 0.18f, 0.16f), new Color(1f, 0.88f, 0.35f));
            _hookWindowRoot.gameObject.SetActive(false);

            // --- BOTTOM-LEFT HUD: Durability + Bait + Cut Line ---
            RectTransform blBg = UIHelper.CreateHudBg("BL_BG", _fishingScreen, 0f, 0f, new Vector2(32, 28), new Vector2(360, 178),
                new Color(0.02f, 0.05f, 0.12f, 0.86f), new Color(0.35f, 0.78f, 1f, 0.72f));
            _durabilityText = UIHelper.CreateText("DurTxt", blBg, "Caña: 100%", _font, 22, new Vector2(0, 62), new Vector2(330, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _durabilityMiniBar = UIHelper.CreateSlider("DurBar", blBg, new Vector2(0, 34), new Vector2(324, 16), new Color(0.25f, 0.92f, 0.42f));
            _durabilityMiniBar.minValue = 0f; _durabilityMiniBar.maxValue = 1f;
            _durabilityFillImage = _durabilityMiniBar.fillRect.GetComponent<Image>();

            _baitHudText = UIHelper.CreateText("BaitTxt", blBg, "Cebo: Tita (12)", _font, 19, new Vector2(-42, 4), new Vector2(246, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _baitHudText.color = new Color(0.86f, 0.94f, 1f);

            _switchBaitBtn = UIHelper.CreateButton("SwBait", blBg, "Cambiar", _font, new Vector2(118, 4), new Vector2(96, 30), new Vector2(0.5f, 0.5f), 15);
            _switchBaitBtn.onClick.AddListener(CycleCompatibleBait);
            UIHelper.StyleButton(_switchBaitBtn, new Color(0.10f, 0.24f, 0.38f), new Color(0.45f, 0.85f, 1f));

            Button cutLineBtn = UIHelper.CreateButton("CutLineBtn", blBg, "CORTAR SEDAL [Clic Der.]", _font, new Vector2(0, -48), new Vector2(324, 50), new Vector2(0.5f, 0.5f), 20);
            cutLineBtn.onClick.AddListener(CutLine);
            UIHelper.StyleButton(cutLineBtn, new Color(0.76f, 0.14f, 0.16f), new Color(1f, 0.55f, 0.55f));

            // --- BOTTOM-RIGHT: Return / End Night + Circular Sonar (Level 4) ---
            RectTransform brBg = UIHelper.CreateHudBg("BR_BG", _fishingScreen, 1f, 0f, new Vector2(-32, 28), new Vector2(290, 64),
                new Color(0.03f, 0.07f, 0.14f, 0.88f), new Color(0.45f, 0.85f, 1f));
            Button returnBtn = UIHelper.CreateButton("EndNightBtn", brBg, "Terminar Noche / Puerto", _font, Vector2.zero, new Vector2(272, 50), new Vector2(0.5f, 0.5f), 19);
            returnBtn.onClick.AddListener(EndNightManually);
            UIHelper.StyleButton(returnBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.50f, 0.88f, 1f));

            _sonarPanel = UIHelper.CreateCenteredSprite("SonarCircle", _fishingScreen, UIHelper.GetCircleSprite(), new Vector2(280, 280), new Vector2(1f, 0f));
            _sonarPanel.anchorMin = new Vector2(1f, 0f);
            _sonarPanel.anchorMax = new Vector2(1f, 0f);
            _sonarPanel.anchoredPosition = new Vector2(-32, 108);
            _sonarPanel.GetComponent<Image>().color = new Color(0.02f, 0.22f, 0.10f, 0.92f);

            RectTransform ring1 = UIHelper.CreateCenteredSprite("Ring1", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(268, 268), new Vector2(0.5f, 0.5f));
            ring1.GetComponent<Image>().color = new Color(0.18f, 0.95f, 0.45f, 0.22f);
            RectTransform ring2 = UIHelper.CreateCenteredSprite("Ring2", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(175, 175), new Vector2(0.5f, 0.5f));
            ring2.GetComponent<Image>().color = new Color(0.02f, 0.16f, 0.08f, 0.65f);
            RectTransform ring3 = UIHelper.CreateCenteredSprite("Ring3", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(95, 95), new Vector2(0.5f, 0.5f));
            ring3.GetComponent<Image>().color = new Color(0.18f, 0.95f, 0.45f, 0.20f);

            UIHelper.CreateImagePanel("SonarH", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.06f, 0.495f, 0.94f, 0.505f, false);
            UIHelper.CreateImagePanel("SonarV", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.495f, 0.06f, 0.505f, 0.94f, false);

            _sonarSweepNeedle = UIHelper.CreateImagePanel("Sweep", _sonarPanel, new Color(0.35f, 1f, 0.55f, 0.78f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _sonarSweepNeedle.pivot = new Vector2(0f, 0.5f);
            _sonarSweepNeedle.sizeDelta = new Vector2(130f, 3.5f);

            _sonarGrid = UIHelper.CreatePanel("SonarGrid", _sonarPanel);
            _sonarGrid.anchorMin = new Vector2(0.12f, 0.12f);
            _sonarGrid.anchorMax = new Vector2(0.88f, 0.88f);

            RectTransform centerDot = UIHelper.CreateCenteredSprite("KayakDot", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(14, 14), new Vector2(0.5f, 0.5f));
            centerDot.GetComponent<Image>().color = new Color(1f, 0.95f, 0.35f, 1f);

            Text sonarLbl = UIHelper.CreateText("SonarLbl", _sonarPanel, "SONDA [A/D]", _font, 17, new Vector2(0, 152), new Vector2(200, 26), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            sonarLbl.color = new Color(0.45f, 1f, 0.58f);
            UIHelper.AddOutline(sonarLbl, Color.black, 2f);
            _sonarPanel.gameObject.SetActive(false);

            _fishingLogText = UIHelper.CreateText("LogText", _fishingScreen, "", _font, 26, new Vector2(0, -430), new Vector2(1040, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_fishingLogText, Color.black, 2f);

            _sonarHintText = UIHelper.CreateText("SonarHint", _fishingScreen, "Usa A / D para situar el kayak sobre una marca verde o roja de la sonda", _font, 21, new Vector2(0, -482), new Vector2(1040, 36), new Vector2(0.5f, 0.5f));
            _sonarHintText.color = new Color(0.55f, 1f, 0.72f);
            UIHelper.AddOutline(_sonarHintText, Color.black, 2f);
            _sonarHintText.gameObject.SetActive(false);

            _feedbackManager.Init(
                _tensionBar.GetComponent<RectTransform>(),
                _tensionBar.fillRect.GetComponent<Image>(),
                _fishingScreen,
                _rodLayer,
                _weatherLayer,
                _font);
        }

        // =====================================================================
        // SESSION ENTRYPOINTS & BUTTON DELEGATION
        // =====================================================================
        private void TryStartFishingSession(FishingLocation loc)
        {
            if (!_fishingSession.TryStartSession(_playerState, loc, out string errorMsg))
            {
                _mapStatusText.text = errorMsg;
                return;
            }

            TriggerFirstVisitLevelDialog(loc);
        }

        private void PerformRhythmicJerk() => _fishingSession.PerformRhythmicJerk();
        private void TryPerformHook() => _fishingSession.TryPerformHook();
        private void CutLine() => _fishingSession.CutLine();
        private void CycleCompatibleBait() => _fishingSession.CycleCompatibleBait();
        private void EndNightManually() => _fishingSession.EndNightManually();

        private void TriggerFirstVisitLevelDialog(FishingLocation loc)
        {
            if (loc == FishingLocation.Espigon && !_playerState.HasSeenDialog("mateo_l2"))
            {
                _playerState.MarkDialogSeen("mateo_l2");
                SaveService.Save(_playerState);
                ShowMateoDialog("MATEO — CONSEJO DE EGING",
                    "«En el espigón el pajarito se hunde hacia las rocas. Pulsa [E] con ritmo para darle tirones de muñeca y atraer sepias y calamares. ¡Y vigila la línea morada de tensión o desgarrarás sus tentáculos!»",
                    "voice_mateo_level2");
            }
            else if (loc == FishingLocation.Acantilados && !_playerState.HasSeenDialog("mateo_l3"))
            {
                _playerState.MarkDialogSeen("mateo_l3");
                SaveService.Save(_playerState);
                ShowMateoDialog("MATEO — CONSEJO DE SPINNING",
                    "«En los acantilados los depredadores solo muerden señuelos en movimiento. Recoge sin parar con Clic Izquierdo y pulsa [E]. Cuidado con las rocas sumergidas... y con los saltos de La Llampuga Dorada.»",
                    "voice_mateo_level3");
            }
            else if (loc == FishingLocation.AltaMar && !_playerState.HasSeenDialog("mateo_l4"))
            {
                _playerState.MarkDialogSeen("mateo_l4");
                SaveService.Save(_playerState);
                ShowMateoDialog("MATEO — CONSEJO DE ALTA MAR",
                    "«Usa A y D para colocarte sobre las marcas de la sonda. Cuando clave un grande bajo la tormenta, contrapesa la escora del kayak con A/D o afloja el freno para no volcar. ¡Allá abajo acecha El Coloso del Abismo!»",
                    "voice_mateo_level4");
            }
        }

        // =====================================================================
        // UPDATE LOOP -> DELEGATED TO FishingSessionController
        // =====================================================================
        private void UpdateFishingLoop()
        {
            FishingInputFrame input = _fishingInput.ReadFrame();
            _fishingSession.Tick(input, Time.deltaTime, Time.time);

            if (!_fishingScreen.gameObject.activeInHierarchy) return;

            UpdateFishingVisuals();
            SyncSonarVisuals();
            UpdateFishingHUD();
        }

        // =====================================================================
        // IFishingSessionCallbacks IMPLEMENTATION
        // =====================================================================
        void IFishingSessionCallbacks.OnFishingLog(string message)
        {
            if (_fishingLogText != null) _fishingLogText.text = message;
        }

        void IFishingSessionCallbacks.OnFloatingText(string message, Color color, Vector2 pos, int fontSize, float duration)
        {
            _feedbackManager.SpawnFloatingText(message, color, pos, fontSize, duration);
        }

        void IFishingSessionCallbacks.OnSplashBurst(Vector2 pos, int count, Color? tint)
        {
            _feedbackManager.SpawnSplashBurst(pos, count, tint);
        }

        void IFishingSessionCallbacks.OnScreenShake(float duration, float magnitude)
        {
            _feedbackManager.TriggerScreenShake(duration, magnitude);
        }

        void IFishingSessionCallbacks.OnLightningFlash()
        {
            _feedbackManager.TriggerLightningFlash();
        }

        void IFishingSessionCallbacks.OnPlaySfx(string clipName, float volumeScale, float pitch)
        {
            _audioManager.PlaySfx(clipName, volumeScale, pitch);
        }

        void IFishingSessionCallbacks.OnBossMusicChanged(bool active)
        {
            if (active) _audioManager.PlayMusic("music_boss_tension", 0.30f);
            else _audioManager.PlayMusic("music_lofi_night", 0.24f);
        }

        void IFishingSessionCallbacks.OnTensionAudioChanged(float normalizedTension, bool isFishRunning)
        {
            _audioManager.TargetTension = normalizedTension;
            _audioManager.IsFishRunning = isFishRunning;
        }

        void IFishingSessionCallbacks.OnTensionFeedbackUpdated(float tensionPct, bool cephalopodWarning)
        {
            _feedbackManager.UpdateTensionFeedback(tensionPct, cephalopodWarning);
        }

        void IFishingSessionCallbacks.OnTensionFeedbackReset()
        {
            _feedbackManager.ResetTensionFeedback();
        }

        void IFishingSessionCallbacks.OnStarliteStateChanged(bool active)
        {
            _feedbackManager.SetStarliteActive(active);
        }

        void IFishingSessionCallbacks.OnStarliteUpdated(bool isNibbling, bool isBiting)
        {
            _feedbackManager.UpdateStarlite(isNibbling, isBiting);
        }

        void IFishingSessionCallbacks.OnNightCycleTintUpdated(float gameHours, bool isFullMoon)
        {
            _feedbackManager.UpdateNightCycleTint(gameHours, isFullMoon);
        }

        void IFishingSessionCallbacks.OnSessionStarted(IFishingModalityStrategy modality, WeatherType weather)
        {
            _currentNightStats = _fishingSession.CurrentNightStats;
            ShowOnlyScreen(_fishingScreen);
            RefreshMuteLabels();

            UIHelper.SetBackgroundImage(_fishingScreen, modality.BackgroundSpritePath, new Color(0.04f, 0.08f, 0.16f));

            RodData rod = _fishingSession.Loadout.Rod;
            if (rod.id == "rod_eging") _feedbackManager.SetRodStyleColor(new Color(0.16f, 0.24f, 0.20f), new Color(0.25f, 0.95f, 0.55f));
            else if (rod.id == "rod_carbono") _feedbackManager.SetRodStyleColor(new Color(0.12f, 0.16f, 0.24f), new Color(0.35f, 0.72f, 1f));
            else if (rod.id == "rod_kayak") _feedbackManager.SetRodStyleColor(new Color(0.42f, 0.14f, 0.14f), new Color(1f, 0.76f, 0.24f));
            else _feedbackManager.SetRodStyleColor(new Color(0.45f, 0.30f, 0.18f), new Color(0.22f, 0.24f, 0.28f));

            bool stormy = (weather == WeatherType.Tormenta);
            _feedbackManager.SetRainActive(stormy);
            _audioManager.PlayMusic("music_lofi_night", 0.24f);
            _audioManager.PlayAmbience(stormy ? "amb_storm_sea" : "amb_waves_calm", stormy ? 0.32f : 0.24f);

            _sonarPanel.gameObject.SetActive(modality.UsesSonar);
            _underwaterSonarCone.gameObject.SetActive(modality.UsesSonar);
            _rockHazardVisual.gameObject.SetActive(modality.HasRockHazard);
            _combatHudGroup.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(false);
            _castGaugeRoot.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _frenzyBanner.gameObject.SetActive(false);
            _rockWarningBarRoot.gameObject.SetActive(false);
            ClearSonarVisuals();
        }

        void IFishingSessionCallbacks.OnWorkingLureEntered(string label, string hint, string baitSpritePath)
        {
            _lureGaugeLabel.text = label;
            _lureActionHint.text = hint;
            _lureIndicatorImage.sprite = UIHelper.LoadSprite(baitSpritePath, true);
            _lureGaugeRoot.gameObject.SetActive(true);
        }

        void IFishingSessionCallbacks.OnHookingWindowEntered(bool isBoss)
        {
            _lureGaugeRoot.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(true);
            _hookWarningText.text = isBoss
                ? "¡PICADA COLOSAL!\nPULSA [ESPACIO] YA"
                : "¡PICADA!\nPULSA [ESPACIO] PARA CLAVAR";
        }

        void IFishingSessionCallbacks.OnFightStarted(FishSpecies species, bool isKayak)
        {
            _hookWindowRoot.gameObject.SetActive(false);
            _combatHudGroup.gameObject.SetActive(true);
            _fishVisualImage.sprite = UIHelper.LoadSprite(species.spriteName, true);
            _egingTearMarker.gameObject.SetActive(species.esCefalopodo);
            _kayakBalanceRoot.gameObject.SetActive(isKayak);
            _rockWarningBarRoot.gameObject.SetActive(false);
        }

        void IFishingSessionCallbacks.OnFishSpeciesChanged(FishSpecies species)
        {
            _fishVisualImage.sprite = UIHelper.LoadSprite(species.spriteName, true);
            _egingTearMarker.gameObject.SetActive(species.esCefalopodo);
        }

        void IFishingSessionCallbacks.OnFightUiHidden()
        {
            _combatHudGroup.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(false);
            _rockWarningBarRoot.gameObject.SetActive(false);
        }

        void IFishingSessionCallbacks.OnFrenzyStateChanged(bool active)
        {
            _frenzyBanner.gameObject.SetActive(active);
        }

        void IFishingSessionCallbacks.OnPersistRequested()
        {
            SaveService.Save(_playerState);
        }

        void IFishingSessionCallbacks.OnExpensiveRodBroken()
        {
            _brokeExpensiveRodPending = true;
        }

        void IFishingSessionCallbacks.OnEpilogueUnlocked()
        {
            _epiloguePending = true;
        }

        void IFishingSessionCallbacks.OnFinishToDawn(NightSessionStats stats)
        {
            ShowDawnSummary(stats);
        }

        void IFishingSessionCallbacks.OnFinishToPort()
        {
            ShowPortScreen();
        }

        void IFishingSessionCallbacks.OnResetMouseTrack()
        {
            _fishingInput.ResetMouseTrack();
        }

        Vector2 IFishingSessionCallbacks.GetFishVisualAnchorPosition()
        {
            return _fishVisualRect != null ? _fishVisualRect.anchoredPosition : Vector2.zero;
        }

        // =====================================================================
        // VISUAL STAGE & ANIMATION UPDATES
        // =====================================================================
        private void UpdateFishingVisuals()
        {
            var modality = _fishingSession.Modality;
            var state = _fishingSession.State;
            var fish = _fishingSession.CurrentFish;
            float wave = Mathf.Sin(Time.time * 2.4f) * 6f;

            Vector2 rodBase;
            float rodLen;
            float baseAngle;

            if (modality.UsesKayak)
            {
                _kayakVisualRect.gameObject.SetActive(true);
                _playerVisualRect.gameObject.SetActive(false);

                float kayakX = _fishingSession.KayakX;
                float kayakY = -125f + Mathf.Sin(Time.time * 2.8f) * 8f;
                float tiltDeg = Mathf.Sin(Time.time * 2.2f) * 3.5f - (_fishingSession.Physics.KayakTilt * 24f);
                _kayakVisualRect.anchoredPosition = new Vector2(kayakX, kayakY);
                _kayakVisualRect.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

                _underwaterSonarCone.anchoredPosition = new Vector2(kayakX - 24f, kayakY - 45f);

                rodBase = new Vector2(kayakX - 30f, kayakY + 26f);
                rodLen = 240f;
                baseAngle = 140f;
            }
            else
            {
                _kayakVisualRect.gameObject.SetActive(false);
                _playerVisualRect.gameObject.SetActive(true);

                Vector2 playerPos = modality.GetPlayerPosition();
                _playerVisualRect.anchoredPosition = playerPos;
                rodBase = playerPos + new Vector2(-46f, 168f);
                rodLen = 310f;
                baseAngle = 136f;
            }

            float bend = 0.08f;
            if (state == FishingSessionState.Idle && _fishingSession.CastHoldTime > 0f)
            {
                float holdNorm = _fishingSession.CastHoldTime / 100f;
                bend = Mathf.Lerp(0.05f, -0.58f, holdNorm);
                baseAngle = Mathf.Lerp(baseAngle, 72f, holdNorm);
            }
            else if (state == FishingSessionState.Fighting)
            {
                float tPct = _fishingSession.NormalizedTension;
                bend = Mathf.Lerp(0.20f, 1.05f, tPct) + Mathf.Sin(Time.time * 18f) * 0.05f * tPct;
            }
            else if (state == FishingSessionState.HookingWindow)
            {
                bend = 0.35f + Mathf.Sin(Time.time * 26f) * 0.12f;
            }

            _feedbackManager.UpdateCurvedRod(rodBase, rodLen, baseAngle, bend, -_fishingSession.RodJerkAnim);
            Vector2 rodTip = _feedbackManager.CurrentRodTipLocal;

            // Fish sprite during fight
            if (state == FishingSessionState.Fighting && fish != null)
            {
                _fishVisualRect.gameObject.SetActive(true);
                _lureIndicatorRect.gameObject.SetActive(false);

                Vector2 fishPos = _fishingSession.GetFishPosition(Time.time);
                fishPos.y += fish.JumpHeightNormalized * 175f;
                _fishVisualRect.anchoredPosition = fishPos;
                _fishVisualRect.localRotation = Quaternion.Euler(0f, 0f, fish.JumpHeightNormalized * 32f * Mathf.Sign(Mathf.Sin(Time.time * 5f)));

                float baseScale = fish.Species.esJefe ? 1.55f : 1.0f;
                _fishVisualRect.localScale = Vector3.one * baseScale;
                _fishVisualImage.color = (fish.Species.id == "boss_calamar")
                    ? Color.Lerp(Color.white, new Color(0.55f, 0.95f, 1f), Mathf.PingPong(Time.time * 4f, 1f))
                    : Color.white;
            }
            else
            {
                _fishVisualRect.gameObject.SetActive(false);
            }

            // Fishing line, lure & water ripple
            bool lineActive = state == FishingSessionState.WorkingLure ||
                              state == FishingSessionState.WaitingBite ||
                              state == FishingSessionState.HookingWindow ||
                              state == FishingSessionState.Fighting;

            if (lineActive)
            {
                _lineRect.gameObject.SetActive(true);
                Vector2 target;
                if (state == FishingSessionState.Fighting)
                {
                    target = _fishVisualRect.anchoredPosition;
                    _waterRipple.gameObject.SetActive(fish != null && fish.JumpHeightNormalized < 0.1f);
                    _waterRipple.anchoredPosition = target + new Vector2(0f, -18f);
                    float p = 1.2f + Mathf.Sin(Time.time * 14f) * 0.35f;
                    _waterRipple.localScale = new Vector3(p, 1f, 1f);
                }
                else
                {
                    Vector2 waterTarget = _fishingSession.GetCastWaterTarget();
                    target = waterTarget + new Vector2(0f, wave * 0.5f);
                    if (state == FishingSessionState.WorkingLure)
                    {
                        target.y += modality.GetLureVisualSinkOffset(_fishingSession.LureState.Depth);
                        _lureIndicatorRect.gameObject.SetActive(true);
                        _lureIndicatorRect.anchoredPosition = target;
                    }
                    else
                    {
                        _lureIndicatorRect.gameObject.SetActive(false);
                    }

                    _waterRipple.gameObject.SetActive(true);
                    _waterRipple.anchoredPosition = new Vector2(target.x, waterTarget.y + wave * 0.4f);
                    float rScale = (state == FishingSessionState.HookingWindow)
                        ? (1.6f + Mathf.Sin(Time.time * 24f) * 0.5f)
                        : (0.9f + Mathf.Sin(Time.time * 3f) * 0.15f);
                    _waterRipple.localScale = new Vector3(rScale, 1f, 1f);
                }

                Vector2 dir = target - rodTip;
                float dist = dir.magnitude;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                _lineRect.anchoredPosition = rodTip;
                _lineRect.sizeDelta = new Vector2(dist, state == FishingSessionState.Fighting ? 3.2f : 2.2f);
                _lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);

                // Usa NormalizedTension (potenciaEfectiva) para colorear con precision
                _lineImage.color = (state == FishingSessionState.Fighting)
                    ? Color.Lerp(new Color(0.50f, 0.96f, 1f, 0.92f), new Color(1f, 0.35f, 0.25f, 1f), _fishingSession.NormalizedTension)
                    : new Color(0.55f, 0.96f, 1f, 0.85f);
            }
            else
            {
                _lineRect.gameObject.SetActive(false);
                _waterRipple.gameObject.SetActive(false);
                _lureIndicatorRect.gameObject.SetActive(false);
            }
        }

        // =====================================================================
        // LEVEL 4 CIRCULAR SONAR VISUAL SYNC
        // =====================================================================
        private void ClearSonarVisuals()
        {
            foreach (var kv in _sonarBlipVisuals)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _sonarBlipVisuals.Clear();
        }

        private void SyncSonarVisuals()
        {
            if (!_fishingSession.Modality.UsesSonar) return;

            var sonar = _fishingSession.Sonar;
            if (_sonarSweepNeedle != null)
            {
                _sonarSweepNeedle.localRotation = Quaternion.Euler(0f, 0f, sonar.SweepAngle);
            }

            float gridW = _sonarGrid.rect.width;
            float gridH = _sonarGrid.rect.height;
            if (gridW <= 1f || gridH <= 1f) return;

            var marks = sonar.Marks;
            _staleSonarIds.Clear();
            foreach (var kv in _sonarBlipVisuals)
            {
                bool found = false;
                for (int i = 0; i < marks.Count; i++)
                {
                    if (marks[i].Id == kv.Key)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) _staleSonarIds.Add(kv.Key);
            }

            for (int i = 0; i < _staleSonarIds.Count; i++)
            {
                int id = _staleSonarIds[i];
                if (_sonarBlipVisuals.TryGetValue(id, out RectTransform rt) && rt != null)
                {
                    Destroy(rt.gameObject);
                }
                _sonarBlipVisuals.Remove(id);
            }

            float halfRange = FishingBalanceConfig.SonarRadarHalfRange;
            float radius = gridW * 0.48f;
            float kayakX = _fishingSession.KayakX;

            for (int i = 0; i < marks.Count; i++)
            {
                var mark = marks[i];
                if (!_sonarBlipVisuals.TryGetValue(mark.Id, out RectTransform blip) || blip == null)
                {
                    blip = UIHelper.CreateCenteredSprite("SonarBlip", _sonarGrid, UIHelper.GetCircleSprite(),
                        mark.IsBoss ? new Vector2(22f, 22f) : new Vector2(13f, 13f), new Vector2(0.5f, 0.5f));
                    blip.GetComponent<Image>().color = mark.IsBoss
                        ? new Color(1f, 0.22f, 0.22f, 0.95f)
                        : new Color(0.28f, 1f, 0.45f, 0.90f);
                    _sonarBlipVisuals[mark.Id] = blip;
                }

                float relX = mark.WorldX - kayakX;
                float px = (relX / halfRange) * radius;
                float py = (0.5f - mark.Depth) * (gridH * 0.88f);
                if (px * px + py * py <= radius * radius)
                {
                    blip.gameObject.SetActive(true);
                    blip.anchoredPosition = new Vector2(px, py);
                    if (mark.IsBoss)
                    {
                        float pulse = 1.0f + Mathf.Sin(Time.time * 8f) * 0.25f;
                        blip.localScale = Vector3.one * pulse;
                    }
                }
                else
                {
                    blip.gameObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // HUD REFRESH (sin GetComponent en Update)
        // =====================================================================
        private void UpdateFishingHUD()
        {
            var state = _fishingSession.State;
            var modality = _fishingSession.Modality;
            var loadout = _fishingSession.Loadout;

            // Cast & contextual gauges
            bool showCastGauge = state == FishingSessionState.Idle && _fishingSession.CastHoldTime > 0f;
            _castGaugeRoot.gameObject.SetActive(showCastGauge);
            if (showCastGauge)
            {
                _castGaugeSlider.value = _fishingSession.CastHoldTime;
                _castGaugeText.text = $"CARGANDO LANCE... {Mathf.RoundToInt(_fishingSession.CastHoldTime)}%";
            }

            _sonarHintText.gameObject.SetActive(state == FishingSessionState.Idle && modality.UsesSonar);

            if (state == FishingSessionState.WorkingLure)
            {
                var lure = _fishingSession.LureState;
                _lureGaugeSlider.value = lure.GaugeValue;
                if (modality.Location == FishingLocation.Espigon)
                {
                    _lureGaugeFillImage.color = lure.IsDanger
                        ? Color.Lerp(new Color(1f, 0.5f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                        : new Color(0.55f, 0.45f, 1f);
                }
                else
                {
                    _lureGaugeFillImage.color = lure.IsActiveMove
                        ? new Color(0.25f, 0.92f, 0.65f)
                        : new Color(0.45f, 0.55f, 0.70f);
                }
            }

            if (state == FishingSessionState.HookingWindow && _fishingSession.CurrentFish != null)
            {
                _hookWindowTimerBar.value = _fishingSession.CurrentFish.BiteWindowProgress;
            }

            if (_fishingSession.IsFrenzyActive)
            {
                _frenzyBannerText.text = $"★ ¡FRENESÍ DE ACTIVIDAD! x2 ({Mathf.CeilToInt(_fishingSession.FrenzyRemaining)}s)";
            }

            // Clock & Weather
            float hours = _fishingSession.GameTimeHours;
            int h = Mathf.FloorToInt(hours) % 24;
            int m = Mathf.FloorToInt((hours % 1f) * 60f);
            string ampm = h >= 12 ? "PM" : "AM";
            int h12 = h % 12;
            if (h12 == 0) h12 = 12;
            _clockText.text = $"{h12:00}:{m:00} {ampm}";

            string wLabel;
            switch (_fishingSession.CurrentWeather)
            {
                case WeatherType.LunaLlena: wLabel = "Luna Llena (+25% Agr.)"; break;
                case WeatherType.CambioMarea: wLabel = "Cambio Marea (+25% Agr.)"; break;
                case WeatherType.Tormenta: wLabel = "Tormenta (+25% Agr.)"; break;
                default: wLabel = "Noche Despejada"; break;
            }
            _weatherText.text = $"{wLabel} • N#{_playerState.nochesJugadas}";

            // Money & Streak
            _moneyText.text = $"€{_playerState.dinero}";
            _multiplierText.text = $"RACHA x{_playerState.multiplicadorRacha:F1}";
            float streakGlow = Mathf.InverseLerp(1f, 5f, _playerState.multiplicadorRacha);
            _streakBadgeImage.color = Color.Lerp(new Color(0.10f, 0.16f, 0.26f, 0.9f), new Color(0.52f, 0.14f, 0.04f, 0.96f), streakGlow);

            // Gear durability & bait
            float dur = loadout.DurabilityRatio;
            _durabilityText.text = $"{loadout.Rod.nombre}: {Mathf.RoundToInt(dur * 100)}%";
            Color durCol = dur > 0.5f ? new Color(0.28f, 0.95f, 0.48f) : (dur > 0.22f ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.30f, 0.28f));
            _durabilityText.color = durCol;
            _durabilityMiniBar.value = dur;
            _durabilityFillImage.color = durCol;

            _baitHudText.text = $"{loadout.Bait.nombre} ({_playerState.GetBaitStock(loadout.Bait.id)})";

            // Combat HUD
            var fish = _fishingSession.CurrentFish;
            if (state == FishingSessionState.Fighting && fish != null)
            {
                float tensionPct = _fishingSession.CurrentTension / loadout.EffectivePower;

                _fishNameHudText.text = (fish.Species.esJefe ? "★ " : "") + fish.Species.nombre.ToUpperInvariant();
                _fishBehaviorHudText.text = fish.GetBehaviorLabel();
                _fishBehaviorHudText.color = fish.CurrentState == FishAI.FSMState.Fighting_Tired
                    ? new Color(0.35f, 1f, 0.55f)
                    : new Color(1f, 0.52f, 0.36f);

                _tensionBar.value = Mathf.Clamp(tensionPct, 0f, _tensionBar.maxValue);
                _tensionPercentText.text = $"TENSIÓN: {Mathf.RoundToInt(tensionPct * 100)}%";
                _distanceText.text = $"Distancia: {Mathf.Max(0, Mathf.RoundToInt(_fishingSession.FishDistance))}m";
                _brakeText.text = $"Freno: {Mathf.RoundToInt(_fishingSession.BrakeLevel * 100)}% [Rueda / W-S]";

                if (modality.HasRockHazard)
                {
                    bool inRocks = _fishingSession.IsInRockZone;
                    _rockWarningBarRoot.gameObject.SetActive(inRocks || _fishingSession.Physics.RockAbrasion > 0.05f);
                    _rockWarningBar.value = _fishingSession.Physics.RockAbrasion;
                    if (_rockHazardImage != null)
                    {
                        _rockHazardImage.color = inRocks
                            ? Color.Lerp(new Color(0.45f, 0.06f, 0.06f, 0.8f), new Color(0.85f, 0.14f, 0.14f, 0.9f), Mathf.PingPong(Time.time * 12f, 1f))
                            : new Color(0.06f, 0.09f, 0.14f, 0.65f);
                    }
                }

                if (modality.UsesKayak)
                {
                    float tilt = _fishingSession.Physics.KayakTilt;
                    bool dangerTilt = _fishingSession.IsKayakTiltDanger;
                    _kayakBalanceSlider.value = Mathf.Clamp01(0.5f + tilt * 0.5f);
                    _kayakBalanceFillImage.color = dangerTilt
                        ? Color.Lerp(new Color(1f, 0.55f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                        : new Color(0.32f, 0.95f, 0.72f);
                    _kayakBalanceText.text = dangerTilt
                        ? (tilt > 0 ? "⚠ ¡VUELCO A DERECHA! PULSA [A] O AFLOJA FRENO" : "⚠ ¡VUELCO A IZQUIERDA! PULSA [D] O AFLOJA FRENO")
                        : "ESTABILIDAD KAYAK [CONTRAPESA CON A / D]";
                }
            }
        }
    }
}

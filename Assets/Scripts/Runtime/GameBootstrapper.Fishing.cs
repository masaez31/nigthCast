using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Core.Config;
using NightCast.Core.Events;
using NightCast.Runtime.Fishing;
using NightCast.Runtime.UI;

namespace NightCast.Runtime
{
    /// <summary>
    /// Adaptador de vista y escenario para la pantalla de pesca sobre sub-Canvas dedicados (Fase 3):
    /// - Pool fijo de blips de sonda (cero Instantiate/Destroy/GetComponent en Update).
    /// - Dirty-checking integral del HUD (cero asignaciones de string por frame estable).
    /// - Blindaje contra referencias nulas.
    /// </summary>
    public partial class GameBootstrapper
    {
        private const int SonarBlipPoolSize = 8;

        private sealed class SonarBlipSlot
        {
            public RectTransform Rect;
            public Image Image;
        }

        // Visual stage layers (bajo FishingStageCanvas)
        private RectTransform _fishingStageRoot;
        private RectTransform _rodLayer;
        private RectTransform _weatherLayer;
        private RectTransform _waterRipple;
        private RectTransform _underwaterSonarCone;
        private RectTransform _playerVisualRect;
        private RectTransform _kayakVisualRect;
        private RectTransform _fishVisualRect;
        private Image _fishVisualImage;
        private RectTransform _lineRect;
        private Image _lineImage;
        private RectTransform _lureIndicatorRect;
        private Image _lureIndicatorImage;

        // HUD elements (bajo FishingHudCanvas)
        private Text _clockText;
        private Text _weatherText;
        private RectTransform _frenzyBanner;
        private Text _frenzyBannerText;
        private Text _moneyText;
        private RectTransform _streakBadge;
        private Image _streakBadgeImage;
        private Text _multiplierText;
        private Text _fishMuteBtnText;

        // Center Combat & Action HUD
        private RectTransform _combatHudGroup;
        private Text _fishNameHudText;
        private Text _fishBehaviorHudText;
        private Slider _fishStaminaBar;
        private Slider _tensionBar;
        private Text _tensionPercentText;
        private Text _combatCoachText;
        private Text _distanceText;
        private Text _brakeText;
        private RectTransform _egingTearMarker;
        private RectTransform _rockWarningBarRoot;
        private Slider _rockWarningBar;
        private Text _rockWarningText;
        private RectTransform _kayakBalanceRoot;
        private Slider _kayakBalanceSlider;
        private Image _kayakBalanceFillImage;
        private Text _kayakBalanceText;
        private RectTransform _kayakSteerGroup;

        // Bottom Left HUD
        private Button _cutLineBtn;
        private Text _cutLineBtnText;

        // Cast / Lure Action Gauges
        private RectTransform _castGaugeRoot;
        private Slider _castGaugeSlider;
        private Image _castGaugeFillImage;
        private Text _castGaugeText;

        private RectTransform _lureGaugeRoot;
        private Slider _lureGaugeSlider;
        private Image _lureGaugeFillImage;
        private RectTransform _egingSweetBand;
        private RectTransform _egingDangerBand;
        private RectTransform _spinningOptimalBand;
        private RectTransform _spinningDepthRow;
        private Slider _spinningDepthSlider;
        private Image _spinningDepthFillImage;
        private Text _lureGaugeLabel;
        private Text _lureStatusText;
        private Text _lureActionHint;

        private RectTransform _hookWindowRoot;
        private Text _hookWarningText;
        private Slider _hookWindowTimerBar;

        // Bottom Left HUD
        private Text _durabilityText;
        private Slider _durabilityMiniBar;
        private Image _durabilityFillImage;
        private Text _baitHudText;
        private Text _fishingLogText;

        // Level 4 Circular Sonar / Radar Visuals (pool pre-asignado)
        private RectTransform _sonarPanel;
        private RectTransform _sonarGrid;
        private RectTransform _sonarSweepNeedle;
        private Image _sonarCenterDotImage;
        private Text _sonarHintText;
        private int _hudLastSonarLockState = -1;
        private readonly SonarBlipSlot[] _sonarBlipPool = new SonarBlipSlot[SonarBlipPoolSize];

        // Dirty-checking cache (evita alocaciones de string en UpdateFishingHUD)
        private int _hudLastClockMinute = -1;
        private int _hudLastWeatherKey = -1;
        private int _hudLastNightNumber = -1;
        private int _hudLastMoney = int.MinValue;
        private int _hudLastStreakDeci = -1;
        private string _hudLastRodId = "";
        private int _hudLastDurabilityPct = -1;
        private string _hudLastBaitId = "";
        private int _hudLastBaitStock = -1;
        private int _hudLastCastPct = -1;
        private int _hudLastFrenzySec = -1;
        private string _hudLastFishId = "";
        private int _hudLastFishState = -1;
        private int _hudLastTensionPct = -1;
        private int _hudLastDistanceInt = -1;
        private int _hudLastBrakePct = -1;
        private int _hudLastKayakWarnState = -1;
        private int _hudLastRockWarnState = -1;
        private int _hudLastLureDangerState = -1;
        private int _hudLastLureCoachState = -1;
        private int _hudLastCombatCoachState = -1;
        private string _baseLureHintText = "";

        // =====================================================================
        // BUILD FISHING SCREEN (SUB-CANVAS AISLADOS + POOL SONDA)
        // =====================================================================
        private void BuildFishingScreen(CanvasHierarchy hierarchy)
        {
            _fishingStageRoot = hierarchy.FishingStageRoot;
            RectTransform stageRoot = hierarchy.FishingStageRoot;
            RectTransform hudRoot = hierarchy.FishingHudRoot;
            RectTransform vfxRoot = hierarchy.FishingVfxRoot;

            Image stageBg = stageRoot.gameObject.AddComponent<Image>();
            stageBg.raycastTarget = false;
            stageBg.color = new Color(0.04f, 0.08f, 0.14f);

            _underwaterSonarCone = UIHelper.CreateCenteredSprite("SonarCone", stageRoot, UIHelper.GetSonarConeSprite(), new Vector2(360, 420), new Vector2(0.5f, 1f));
            _underwaterSonarCone.gameObject.SetActive(false);

            _waterRipple = UIHelper.CreateCenteredSprite("WaterRipple", stageRoot, UIHelper.GetCircleSprite(), new Vector2(44, 14), new Vector2(0.5f, 0.5f));
            if (_waterRipple.TryGetComponent(out Image rippleImg)) rippleImg.color = new Color(0.65f, 0.96f, 1f, 0.72f);
            _waterRipple.gameObject.SetActive(false);

            _lureIndicatorRect = UIHelper.CreateCenteredSprite("LureSprite", stageRoot, UIHelper.LoadSprite("Art/bait_pajarito", true), new Vector2(56, 28), new Vector2(0.5f, 0.5f));
            _lureIndicatorRect.TryGetComponent(out _lureIndicatorImage);
            _lureIndicatorRect.gameObject.SetActive(false);

            _fishVisualRect = UIHelper.CreateCenteredSprite("FishVisual", stageRoot, UIHelper.LoadSprite("Art/fish_dorada", true), new Vector2(180, 130), new Vector2(0.5f, 0.5f));
            _fishVisualRect.TryGetComponent(out _fishVisualImage);
            _fishVisualRect.gameObject.SetActive(false);

            _kayakVisualRect = UIHelper.CreateCenteredSprite("KayakVisual", stageRoot, UIHelper.LoadSprite("Art/kayak", true), new Vector2(320, 155), new Vector2(0.5f, 0.5f));
            _kayakVisualRect.gameObject.SetActive(false);

            _playerVisualRect = UIHelper.CreateCenteredSprite("PlayerVisual", stageRoot, UIHelper.LoadSprite("Art/pescador", true), new Vector2(140, 310), new Vector2(0.5f, 0f));
            _playerVisualRect.anchoredPosition = new Vector2(440f, -340f);

            _rodLayer = UIHelper.CreatePanel("RodLayer", stageRoot);

            _lineRect = UIHelper.CreateImagePanel("FishingLine", stageRoot, new Color(0.52f, 0.96f, 1f, 0.92f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _lineRect.pivot = new Vector2(0f, 0.5f);
            _lineRect.sizeDelta = new Vector2(100f, 2.8f);
            _lineRect.TryGetComponent(out _lineImage);
            _lineRect.gameObject.SetActive(false);

            _weatherLayer = UIHelper.CreatePanel("WeatherLayer", stageRoot);

            // --- TOP-LEFT HUD ---
            RectTransform tlBg = UIHelper.CreateHudBg("TL_BG", hudRoot, 0f, 1f, new Vector2(32, -28), new Vector2(315, 108),
                new Color(0.02f, 0.05f, 0.12f, 0.84f), new Color(0.35f, 0.78f, 1f, 0.75f));
            _clockText = UIHelper.CreateText("Clock", tlBg, "21:00", _font, 36, new Vector2(0, 22), new Vector2(290, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _clockText.color = Color.white;
            _weatherText = UIHelper.CreateText("Weather", tlBg, "Despejado • Noche #1", _font, 20, new Vector2(0, -24), new Vector2(295, 34), new Vector2(0.5f, 0.5f));
            _weatherText.color = new Color(0.65f, 0.90f, 1f);

            _frenzyBanner = UIHelper.CreateHudBg("FrenzyBanner", hudRoot, 0f, 1f, new Vector2(32, -148), new Vector2(345, 52),
                new Color(0.38f, 0.14f, 0.04f, 0.92f), new Color(1f, 0.65f, 0.20f));
            _frenzyBannerText = UIHelper.CreateText("FrenzyTxt", _frenzyBanner, "★ ¡FRENESÍ DE ACTIVIDAD! x2", _font, 19, Vector2.zero, new Vector2(330, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _frenzyBannerText.color = new Color(1f, 0.92f, 0.40f);
            _frenzyBanner.gameObject.SetActive(false);

            // --- TOP-RIGHT HUD ---
            RectTransform trBg = UIHelper.CreateHudBg("TR_BG", hudRoot, 1f, 1f, new Vector2(-32, -28), new Vector2(330, 114),
                new Color(0.02f, 0.05f, 0.12f, 0.84f), new Color(1f, 0.78f, 0.30f, 0.85f));
            _moneyText = UIHelper.CreateText("Money", trBg, "€65", _font, 36, new Vector2(0, 26), new Vector2(295, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _moneyText.color = new Color(1f, 0.88f, 0.32f);

            _streakBadge = UIHelper.CreateHudBg("StreakBadge", trBg, 0.5f, 0.5f, new Vector2(0, -26), new Vector2(296, 40),
                new Color(0.28f, 0.10f, 0.04f, 0.92f), new Color(1f, 0.52f, 0.15f));
            _streakBadge.TryGetComponent(out _streakBadgeImage);
            _multiplierText = UIHelper.CreateText("Multiplier", _streakBadge, "RACHA x1.0", _font, 23, Vector2.zero, new Vector2(280, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _multiplierText.color = new Color(1f, 0.85f, 0.35f);

            Button fishPauseBtn = UIHelper.CreateButton("FishPauseBtn", hudRoot, "II Pausa [ESC]", _font, new Vector2(-172, -154), new Vector2(160, 40), new Vector2(1f, 1f), 17);
            fishPauseBtn.onClick.AddListener(OpenFishingPause);
            UIHelper.StyleButton(fishPauseBtn, new Color(0.08f, 0.16f, 0.28f, 0.88f), new Color(0.45f, 0.85f, 1f));

            Button fishMuteBtn = UIHelper.CreateButton("FishMuteBtn", hudRoot, "Sonido", _font, new Vector2(-32, -154), new Vector2(130, 40), new Vector2(1f, 1f), 17);
            _fishMuteBtnText = fishMuteBtn.GetComponentInChildren<Text>();
            fishMuteBtn.onClick.AddListener(ToggleAudioMute);
            UIHelper.StyleButton(fishMuteBtn, new Color(0.06f, 0.12f, 0.22f, 0.85f), new Color(0.35f, 0.72f, 0.95f));

            // --- CENTER-TOP COMBAT HUD ---
            _combatHudGroup = UIHelper.CreateHudBg("CombatHud", hudRoot, 0.5f, 1f, new Vector2(0, -28), new Vector2(780, 232),
                new Color(0.02f, 0.05f, 0.12f, 0.88f), new Color(0.40f, 0.85f, 1f, 0.85f));

            _fishNameHudText = UIHelper.CreateText("FishNameHud", _combatHudGroup, "DORADA", _font, 25, new Vector2(-180, 90), new Vector2(390, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _fishNameHudText.color = new Color(1f, 0.92f, 0.45f);

            _fishBehaviorHudText = UIHelper.CreateText("FishBehavHud", _combatHudGroup, "EMBESTIDA", _font, 21, new Vector2(190, 90), new Vector2(360, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _fishBehaviorHudText.color = new Color(1f, 0.52f, 0.38f);

            _fishStaminaBar = UIHelper.CreateSlider("FishStaminaBar", _combatHudGroup, new Vector2(0, 62), new Vector2(720, 12), new Color(0.38f, 0.86f, 1f));
            _fishStaminaBar.minValue = 0f;
            _fishStaminaBar.maxValue = 1f;

            _distanceText = UIHelper.CreateText("Distance", _combatHudGroup, "Distancia: 35m", _font, 22, new Vector2(-240, 36), new Vector2(240, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _brakeText = UIHelper.CreateText("Brake", _combatHudGroup, "Freno: 50% [Rueda / W-S]", _font, 20, new Vector2(80, 36), new Vector2(340, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight, true);
            _brakeText.color = new Color(0.68f, 0.94f, 1f);

            Button brakeDownBtn = UIHelper.CreateButton("BrakeDownBtn", _combatHudGroup, "-", _font, new Vector2(288, 36), new Vector2(40, 28), new Vector2(0.5f, 0.5f), 22);
            brakeDownBtn.onClick.AddListener(() => _fishingSession?.AdjustBrake(-1f));
            UIHelper.StyleButton(brakeDownBtn, new Color(0.10f, 0.22f, 0.34f), new Color(0.45f, 0.88f, 1f));

            Button brakeUpBtn = UIHelper.CreateButton("BrakeUpBtn", _combatHudGroup, "+", _font, new Vector2(338, 36), new Vector2(40, 28), new Vector2(0.5f, 0.5f), 22);
            brakeUpBtn.onClick.AddListener(() => _fishingSession?.AdjustBrake(1f));
            UIHelper.StyleButton(brakeUpBtn, new Color(0.10f, 0.22f, 0.34f), new Color(0.45f, 0.88f, 1f));

            _tensionBar = UIHelper.CreateSlider("TensionBar", _combatHudGroup, new Vector2(0, -4), new Vector2(720, 38));
            _tensionBar.minValue = 0f;
            _tensionBar.maxValue = 1.5f;

            // Marcadores visuales de umbrales fisicos (75% zona critica y 100% limite rotura)
            UIHelper.CreateImagePanel("OptLimitMark", _tensionBar.transform, new Color(1f, 0.78f, 0.22f, 0.90f), 0.497f, 0f, 0.503f, 1f, false);
            UIHelper.CreateImagePanel("BreakLimitMark", _tensionBar.transform, new Color(1f, 0.25f, 0.25f, 0.95f), 0.664f, 0f, 0.670f, 1f, false);
            Text optLbl = UIHelper.CreateText("Opt75Lbl", _tensionBar.transform, "75%", _font, 12, new Vector2(0f, -26f), new Vector2(48, 16), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            optLbl.color = new Color(1f, 0.84f, 0.35f, 0.90f);
            Text brkLbl = UIHelper.CreateText("Brk100Lbl", _tensionBar.transform, "100%", _font, 12, new Vector2(120f, -26f), new Vector2(54, 16), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            brkLbl.color = new Color(1f, 0.40f, 0.35f, 0.95f);

            _tensionPercentText = UIHelper.CreateText("TensionPct", _tensionBar.transform, "0%", _font, 21, Vector2.zero, new Vector2(260, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_tensionPercentText, Color.black, 2f);

            _egingTearMarker = UIHelper.CreateImagePanel("EgingTearMark", _tensionBar.transform, new Color(0.95f, 0.30f, 1f, 0.95f), 0.476f, 0f, 0.486f, 1f, false);
            _egingTearMarker.gameObject.SetActive(false);

            _combatCoachText = UIHelper.CreateText("CombatCoach", _combatHudGroup, "✓ ZONA ÓPTIMA — MANTÉN CLIC IZQ. PARA RECOGER", _font, 18, new Vector2(0, -48), new Vector2(730, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _combatCoachText.color = new Color(0.35f, 1f, 0.60f);
            UIHelper.AddOutline(_combatCoachText, Color.black, 1.5f);

            _rockWarningBarRoot = UIHelper.CreateHudBg("RockWarnRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -88), new Vector2(720, 30), new Color(0.18f, 0.04f, 0.04f, 0.9f), new Color(1f, 0.35f, 0.30f));
            _rockWarningBar = UIHelper.CreateSlider("RockWarnSlider", _rockWarningBarRoot, Vector2.zero, new Vector2(712, 22), new Color(1f, 0.30f, 0.25f));
            _rockWarningBar.minValue = 0f; _rockWarningBar.maxValue = 1f;
            _rockWarningText = UIHelper.CreateText("RWTxt", _rockWarningBarRoot, "⚠ ¡ESTÁS A PUNTO DE ENROCAR! ¡SUBE EL FRENO!", _font, 16, Vector2.zero, new Vector2(680, 24), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_rockWarningText, Color.black, 1.5f);
            _rockWarningBarRoot.gameObject.SetActive(false);

            _kayakBalanceRoot = UIHelper.CreateHudBg("KayakBalRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -88), new Vector2(720, 32), new Color(0.05f, 0.14f, 0.18f, 0.92f), new Color(0.45f, 0.95f, 1f));
            _kayakBalanceSlider = UIHelper.CreateSlider("KayakBalSlider", _kayakBalanceRoot, Vector2.zero, new Vector2(712, 22), new Color(0.35f, 0.95f, 0.72f));
            _kayakBalanceSlider.minValue = 0f; _kayakBalanceSlider.maxValue = 1f;
            if (_kayakBalanceSlider.fillRect != null) _kayakBalanceSlider.fillRect.TryGetComponent(out _kayakBalanceFillImage);
            _kayakBalanceText = UIHelper.CreateText("KBTxt", _kayakBalanceRoot, "ESTABILIDAD KAYAK [CONTRAPESA CON A / D]", _font, 16, Vector2.zero, new Vector2(680, 24), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_kayakBalanceText, Color.black, 1.5f);
            _kayakBalanceRoot.gameObject.SetActive(false);

            _combatHudGroup.gameObject.SetActive(false);

            // --- CAST POWER BAR (con zonas visuales: Orilla | Medio | Profundo Dorado) ---
            _castGaugeRoot = UIHelper.CreateHudBg("CastGauge", hudRoot, 0.5f, 0.5f, new Vector2(0, -230), new Vector2(660, 82),
                new Color(0.02f, 0.06f, 0.14f, 0.90f), new Color(0.45f, 0.92f, 1f));
            _castGaugeText = UIHelper.CreateText("CastTxt", _castGaugeRoot, "POTENCIA DE LANCE: 0%", _font, 19, new Vector2(0, 20), new Vector2(630, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _castGaugeSlider = UIHelper.CreateSlider("CastSlider", _castGaugeRoot, new Vector2(0, -14), new Vector2(600, 26), new Color(0.35f, 0.92f, 1f));
            _castGaugeSlider.minValue = 0f; _castGaugeSlider.maxValue = 100f;
            if (_castGaugeSlider.fillRect != null) _castGaugeSlider.fillRect.TryGetComponent(out _castGaugeFillImage);
            // Guia visual de zona profunda optima (>=75m)
            UIHelper.CreateImagePanel("CastMidMark", _castGaugeSlider.transform, new Color(0.45f, 0.92f, 1f, 0.55f), 0.418f, 0f, 0.422f, 1f, false);
            UIHelper.CreateImagePanel("CastDeepBand", _castGaugeSlider.transform, new Color(1f, 0.88f, 0.22f, 0.34f), 0.75f, 0f, 1f, 1f, false);
            UIHelper.CreateImagePanel("CastDeepEdge", _castGaugeSlider.transform, new Color(1f, 0.92f, 0.35f, 0.92f), 0.748f, 0f, 0.754f, 1f, false);
            _castGaugeRoot.gameObject.SetActive(false);

            // --- EGING / SPINNING LURE ACTION BAR (con guias visuales de zona optima y profundidad) ---
            _lureGaugeRoot = UIHelper.CreateHudBg("LureGauge", hudRoot, 0.5f, 1f, new Vector2(0, -34), new Vector2(720, 154),
                new Color(0.03f, 0.07f, 0.15f, 0.90f), new Color(0.82f, 0.45f, 1f, 0.85f));
            _lureGaugeLabel = UIHelper.CreateText("LureLbl", _lureGaugeRoot, "PROFUNDIDAD PAJARITO", _font, 20, new Vector2(0, 54), new Vector2(680, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _lureGaugeSlider = UIHelper.CreateSlider("LureSlider", _lureGaugeRoot, new Vector2(0, 18), new Vector2(650, 30), new Color(0.65f, 0.45f, 1f));
            _lureGaugeSlider.minValue = 0f; _lureGaugeSlider.maxValue = 1f;
            if (_lureGaugeSlider.fillRect != null) _lureGaugeSlider.fillRect.TryGetComponent(out _lureGaugeFillImage);

            // Bandas de guia visual dentro de la barra de senuelo
            _egingSweetBand = UIHelper.CreateImagePanel("EgingSweetBand", _lureGaugeSlider.transform, new Color(0.32f, 1f, 0.60f, 0.36f),
                FishingBalanceConfig.EgingJerkSweetMin, 0f, FishingBalanceConfig.LureDangerDepthThreshold, 1f, false);
            _egingDangerBand = UIHelper.CreateImagePanel("EgingDangerBand", _lureGaugeSlider.transform, new Color(1f, 0.22f, 0.22f, 0.45f),
                FishingBalanceConfig.LureDangerDepthThreshold, 0f, 1f, 1f, false);
            _spinningOptimalBand = UIHelper.CreateImagePanel("SpinOptBand", _lureGaugeSlider.transform, new Color(0.32f, 1f, 0.62f, 0.34f),
                0.72f, 0f, 1f, 1f, false);

            _lureStatusText = UIHelper.CreateText("LureStatusTxt", _lureGaugeSlider.transform, "", _font, 16, Vector2.zero, new Vector2(630, 26), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_lureStatusText, Color.black, 1.5f);

            // Mini-barra de profundidad visible en Spinning para anticipar si el minnow se hunde hacia las rocas
            _spinningDepthRow = UIHelper.CreatePanel("SpinDepthRow", _lureGaugeRoot);
            _spinningDepthRow.anchorMin = new Vector2(0.5f, 0.5f);
            _spinningDepthRow.anchorMax = new Vector2(0.5f, 0.5f);
            _spinningDepthRow.sizeDelta = new Vector2(650, 22);
            _spinningDepthRow.anchoredPosition = new Vector2(0, -14);
            Text sdLbl = UIHelper.CreateText("SDLbl", _spinningDepthRow, "PROFUNDIDAD:", _font, 13, new Vector2(-268, 0), new Vector2(114, 20), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            sdLbl.color = new Color(0.75f, 0.90f, 1f);
            _spinningDepthSlider = UIHelper.CreateSlider("SpinDepthSlider", _spinningDepthRow, new Vector2(56, 0), new Vector2(534, 14), new Color(0.35f, 0.80f, 1f));
            _spinningDepthSlider.minValue = 0f; _spinningDepthSlider.maxValue = 1f;
            if (_spinningDepthSlider.fillRect != null) _spinningDepthSlider.fillRect.TryGetComponent(out _spinningDepthFillImage);
            UIHelper.CreateImagePanel("SpinDepthDanger", _spinningDepthSlider.transform, new Color(1f, 0.25f, 0.22f, 0.45f),
                FishingBalanceConfig.LureDangerDepthThreshold, 0f, 1f, 1f, false);
            _spinningDepthRow.gameObject.SetActive(false);

            _lureActionHint = UIHelper.CreateText("LureHint", _lureGaugeRoot, "Pulsa [E] con ritmo para dar vida al señuelo", _font, 18, new Vector2(0, -48), new Vector2(680, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _lureActionHint.color = new Color(1f, 0.90f, 0.45f);
            Button mobileJerkBtn = UIHelper.CreateButton("JerkBtn", _lureGaugeRoot, "TIRÓN [E]", _font, new Vector2(445, 0), new Vector2(148, 62), new Vector2(0.5f, 0.5f), 20);
            mobileJerkBtn.onClick.AddListener(PerformRhythmicJerk);
            UIHelper.StyleButton(mobileJerkBtn, new Color(0.30f, 0.14f, 0.48f), new Color(0.85f, 0.55f, 1f));
            _lureGaugeRoot.gameObject.SetActive(false);

            // --- HOOKING WINDOW PROMPT ---
            _hookWindowRoot = UIHelper.CreateHudBg("HookRoot", hudRoot, 0.5f, 0.5f, new Vector2(0, 120), new Vector2(720, 226),
                new Color(0.24f, 0.04f, 0.06f, 0.88f), new Color(1f, 0.35f, 0.25f));
            _hookWarningText = UIHelper.CreateText("HookWarn", _hookWindowRoot, "¡PICADA!\nPULSA [ESPACIO] PARA CLAVAR", _font, 44, new Vector2(0, 44), new Vector2(680, 114), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _hookWarningText.color = new Color(1f, 0.92f, 0.35f);
            UIHelper.AddOutline(_hookWarningText, Color.black, 3f);
            _hookWindowTimerBar = UIHelper.CreateSlider("HookTimer", _hookWindowRoot, new Vector2(0, -34), new Vector2(600, 24), new Color(0.95f, 0.65f, 0.22f));
            _hookWindowTimerBar.minValue = 0f; _hookWindowTimerBar.maxValue = 1f;
            // Bandas visuales de calidad de clavado: Rojo (malo) | Verde (bien) | Dorado (perfecto)
            UIHelper.CreateImagePanel("HookPoorLeft", _hookWindowTimerBar.transform, new Color(0.95f, 0.20f, 0.20f, 0.45f),
                0f, 0f, FishingBalanceConfig.HookGoodMinProgress, 1f, false);
            UIHelper.CreateImagePanel("HookGoodLeft", _hookWindowTimerBar.transform, new Color(0.25f, 0.85f, 0.65f, 0.32f),
                FishingBalanceConfig.HookGoodMinProgress, 0f, FishingBalanceConfig.HookPerfectMinProgress, 1f, false);
            UIHelper.CreateImagePanel("HookPerfectZone", _hookWindowTimerBar.transform, new Color(1f, 0.92f, 0.22f, 0.58f),
                FishingBalanceConfig.HookPerfectMinProgress, 0f, FishingBalanceConfig.HookPerfectMaxProgress, 1f, false);
            UIHelper.CreateImagePanel("HookGoodRight", _hookWindowTimerBar.transform, new Color(0.25f, 0.85f, 0.65f, 0.32f),
                FishingBalanceConfig.HookPerfectMaxProgress, 0f, FishingBalanceConfig.HookGoodMaxProgress, 1f, false);
            UIHelper.CreateImagePanel("HookPoorRight", _hookWindowTimerBar.transform, new Color(0.95f, 0.20f, 0.20f, 0.45f),
                FishingBalanceConfig.HookGoodMaxProgress, 0f, 1f, 1f, false);
            UIHelper.CreateImagePanel("HookPerfectEdgeL", _hookWindowTimerBar.transform, new Color(1f, 1f, 1f, 0.90f),
                FishingBalanceConfig.HookPerfectMinProgress - 0.003f, 0f, FishingBalanceConfig.HookPerfectMinProgress + 0.003f, 1f, false);
            UIHelper.CreateImagePanel("HookPerfectEdgeR", _hookWindowTimerBar.transform, new Color(1f, 1f, 1f, 0.90f),
                FishingBalanceConfig.HookPerfectMaxProgress - 0.003f, 0f, FishingBalanceConfig.HookPerfectMaxProgress + 0.003f, 1f, false);
            Text hookPerfectHint = UIHelper.CreateText("HookPerfHint", _hookWindowRoot, "★ DORADO = PERFECTO (+15% €)  •  ROJO = MAL ENGANCHADO ★", _font, 15, new Vector2(0, -56), new Vector2(640, 22), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            hookPerfectHint.color = new Color(1f, 0.92f, 0.45f);
            Button mobileHookBtn = UIHelper.CreateButton("HookTouchBtn", _hookWindowRoot, "CLAVAR AHORA [ESPACIO]", _font, new Vector2(0, -88), new Vector2(360, 40), new Vector2(0.5f, 0.5f), 19);
            mobileHookBtn.onClick.AddListener(TryPerformHook);
            UIHelper.StyleButton(mobileHookBtn, new Color(0.75f, 0.18f, 0.16f), new Color(1f, 0.88f, 0.35f));
            _hookWindowRoot.gameObject.SetActive(false);

            // --- BOTTOM-LEFT HUD ---
            RectTransform blBg = UIHelper.CreateHudBg("BL_BG", hudRoot, 0f, 0f, new Vector2(32, 28), new Vector2(360, 178),
                new Color(0.02f, 0.05f, 0.12f, 0.86f), new Color(0.35f, 0.78f, 1f, 0.72f));
            _durabilityText = UIHelper.CreateText("DurTxt", blBg, "Caña: 100%", _font, 22, new Vector2(0, 62), new Vector2(330, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _durabilityMiniBar = UIHelper.CreateSlider("DurBar", blBg, new Vector2(0, 34), new Vector2(324, 16), new Color(0.25f, 0.92f, 0.42f));
            _durabilityMiniBar.minValue = 0f; _durabilityMiniBar.maxValue = 1f;
            if (_durabilityMiniBar.fillRect != null) _durabilityMiniBar.fillRect.TryGetComponent(out _durabilityFillImage);

            _baitHudText = UIHelper.CreateText("BaitTxt", blBg, "Cebo: Tita (12)", _font, 19, new Vector2(-42, 4), new Vector2(246, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _baitHudText.color = new Color(0.86f, 0.94f, 1f);

            Button switchBaitBtn = UIHelper.CreateButton("SwBait", blBg, "Cambiar", _font, new Vector2(118, 4), new Vector2(96, 30), new Vector2(0.5f, 0.5f), 15);
            switchBaitBtn.onClick.AddListener(CycleCompatibleBait);
            UIHelper.StyleButton(switchBaitBtn, new Color(0.10f, 0.24f, 0.38f), new Color(0.45f, 0.85f, 1f));

            _cutLineBtn = UIHelper.CreateButton("CutLineBtn", blBg, "CORTAR SEDAL [Clic Der. + C]", _font, new Vector2(0, -48), new Vector2(324, 50), new Vector2(0.5f, 0.5f), 18);
            _cutLineBtnText = _cutLineBtn.GetComponentInChildren<Text>();
            _cutLineBtn.onClick.AddListener(RequestCutLine);
            UIHelper.StyleButton(_cutLineBtn, new Color(0.76f, 0.14f, 0.16f), new Color(1f, 0.55f, 0.55f));

            // Botones tactiles/raton para Kayak (Nivel 4)
            _kayakSteerGroup = UIHelper.CreateHudBg("KayakSteerGroup", hudRoot, 0f, 0f, new Vector2(406, 28), new Vector2(180, 62),
                new Color(0.02f, 0.08f, 0.14f, 0.86f), new Color(0.35f, 0.92f, 0.72f, 0.80f));
            Button kayakLeftBtn = UIHelper.CreateButton("KayakLeftBtn", _kayakSteerGroup, "◄ [A]", _font, new Vector2(-44, 0), new Vector2(78, 46), new Vector2(0.5f, 0.5f), 18);
            UIHelper.StyleButton(kayakLeftBtn, new Color(0.08f, 0.24f, 0.30f), new Color(0.40f, 0.95f, 0.75f));
            BindHoldAxisButton(kayakLeftBtn.gameObject, -1f);
            Button kayakRightBtn = UIHelper.CreateButton("KayakRightBtn", _kayakSteerGroup, "[D] ►", _font, new Vector2(44, 0), new Vector2(78, 46), new Vector2(0.5f, 0.5f), 18);
            UIHelper.StyleButton(kayakRightBtn, new Color(0.08f, 0.24f, 0.30f), new Color(0.40f, 0.95f, 0.75f));
            BindHoldAxisButton(kayakRightBtn.gameObject, 1f);
            _kayakSteerGroup.gameObject.SetActive(false);

            // --- BOTTOM-RIGHT: End Night + Circular Sonar (Level 4) ---
            RectTransform brBg = UIHelper.CreateHudBg("BR_BG", hudRoot, 1f, 0f, new Vector2(-32, 28), new Vector2(290, 64),
                new Color(0.03f, 0.07f, 0.14f, 0.88f), new Color(0.45f, 0.85f, 1f));
            Button returnBtn = UIHelper.CreateButton("EndNightBtn", brBg, "Terminar Noche / Puerto", _font, Vector2.zero, new Vector2(272, 50), new Vector2(0.5f, 0.5f), 19);
            returnBtn.onClick.AddListener(EndNightManually);
            UIHelper.StyleButton(returnBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.50f, 0.88f, 1f));

            Sprite circleSp = UIHelper.GetCircleSprite();
            _sonarPanel = UIHelper.CreateCenteredSprite("SonarCircle", hudRoot, circleSp, new Vector2(280, 280), new Vector2(1f, 0f));
            _sonarPanel.anchorMin = new Vector2(1f, 0f);
            _sonarPanel.anchorMax = new Vector2(1f, 0f);
            _sonarPanel.anchoredPosition = new Vector2(-32, 108);
            if (_sonarPanel.TryGetComponent(out Image sonarBgImg)) sonarBgImg.color = new Color(0.02f, 0.22f, 0.10f, 0.92f);

            RectTransform ring1 = UIHelper.CreateCenteredSprite("Ring1", _sonarPanel, circleSp, new Vector2(268, 268), new Vector2(0.5f, 0.5f));
            if (ring1.TryGetComponent(out Image r1Img)) r1Img.color = new Color(0.18f, 0.95f, 0.45f, 0.22f);
            RectTransform ring2 = UIHelper.CreateCenteredSprite("Ring2", _sonarPanel, circleSp, new Vector2(175, 175), new Vector2(0.5f, 0.5f));
            if (ring2.TryGetComponent(out Image r2Img)) r2Img.color = new Color(0.02f, 0.16f, 0.08f, 0.65f);
            RectTransform ring3 = UIHelper.CreateCenteredSprite("Ring3", _sonarPanel, circleSp, new Vector2(95, 95), new Vector2(0.5f, 0.5f));
            if (ring3.TryGetComponent(out Image r3Img)) r3Img.color = new Color(0.18f, 0.95f, 0.45f, 0.20f);

            UIHelper.CreateImagePanel("SonarH", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.06f, 0.495f, 0.94f, 0.505f, false);
            UIHelper.CreateImagePanel("SonarV", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.495f, 0.06f, 0.505f, 0.94f, false);

            _sonarSweepNeedle = UIHelper.CreateImagePanel("Sweep", _sonarPanel, new Color(0.35f, 1f, 0.55f, 0.78f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _sonarSweepNeedle.pivot = new Vector2(0f, 0.5f);
            _sonarSweepNeedle.sizeDelta = new Vector2(130f, 3.5f);

            _sonarGrid = UIHelper.CreatePanel("SonarGrid", _sonarPanel);
            _sonarGrid.anchorMin = new Vector2(0.12f, 0.12f);
            _sonarGrid.anchorMax = new Vector2(0.88f, 0.88f);

            // Pool pre-asignado de 8 blips de sonda (0 Instantiate/Destroy en Update)
            for (int i = 0; i < SonarBlipPoolSize; i++)
            {
                RectTransform blip = UIHelper.CreateCenteredSprite("SonarBlip_" + i, _sonarGrid, circleSp, new Vector2(14f, 14f), new Vector2(0.5f, 0.5f));
                blip.TryGetComponent(out Image blipImg);
                blip.gameObject.SetActive(false);
                _sonarBlipPool[i] = new SonarBlipSlot { Rect = blip, Image = blipImg };
            }

            RectTransform centerDot = UIHelper.CreateCenteredSprite("KayakDot", _sonarPanel, circleSp, new Vector2(15, 15), new Vector2(0.5f, 0.5f));
            if (centerDot.TryGetComponent(out _sonarCenterDotImage)) _sonarCenterDotImage.color = new Color(1f, 0.95f, 0.35f, 1f);

            Text sonarLbl = UIHelper.CreateText("SonarLbl", _sonarPanel, "SONDA [A/D]", _font, 17, new Vector2(0, 152), new Vector2(200, 26), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            sonarLbl.color = new Color(0.45f, 1f, 0.58f);
            UIHelper.AddOutline(sonarLbl, Color.black, 2f);
            _sonarPanel.gameObject.SetActive(false);

            _fishingLogText = UIHelper.CreateText("LogText", hudRoot, "", _font, 26, new Vector2(0, -430), new Vector2(1040, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_fishingLogText, Color.black, 2f);

            _sonarHintText = UIHelper.CreateText("SonarHint", hudRoot, "Usa A / D para situar el kayak sobre una marca verde o roja de la sonda", _font, 21, new Vector2(0, -482), new Vector2(1040, 36), new Vector2(0.5f, 0.5f));
            _sonarHintText.color = new Color(0.55f, 1f, 0.72f);
            UIHelper.AddOutline(_sonarHintText, Color.black, 2f);
            _sonarHintText.gameObject.SetActive(false);

            RectTransform tensionBarRect = _tensionBar.GetComponent<RectTransform>();
            Image tensionFillImg = _tensionBar.fillRect != null ? _tensionBar.fillRect.GetComponent<Image>() : null;
            _feedbackManager.Init(tensionBarRect, tensionFillImg, stageRoot, _rodLayer, _weatherLayer, _font, vfxRoot);
        }

        private void ResetHudDirtyCache()
        {
            _hudLastClockMinute = -1;
            _hudLastWeatherKey = -1;
            _hudLastNightNumber = -1;
            _hudLastMoney = int.MinValue;
            _hudLastStreakDeci = -1;
            _hudLastRodId = "";
            _hudLastDurabilityPct = -1;
            _hudLastBaitId = "";
            _hudLastBaitStock = -1;
            _hudLastCastPct = -1;
            _hudLastFrenzySec = -1;
            _hudLastFishId = "";
            _hudLastFishState = -1;
            _hudLastTensionPct = -1;
            _hudLastDistanceInt = -1;
            _hudLastBrakePct = -1;
            _hudLastKayakWarnState = -1;
            _hudLastRockWarnState = -1;
            _hudLastLureDangerState = -1;
            _hudLastLureCoachState = -1;
            _hudLastCombatCoachState = -1;
            _hudLastSonarLockState = -1;
        }

        // =====================================================================
        // SESSION ENTRYPOINTS & BUTTON DELEGATION
        // =====================================================================
        private void TryStartFishingSession(FishingLocation loc)
        {
            if (_fishingSession == null || _playerState == null) return;
            if (!_fishingSession.TryStartSession(_playerState, loc, out string errorMsg))
            {
                _mapPresenter?.SetStatusError(errorMsg);
                return;
            }

            if (NarrativeCatalog.TryGetFirstVisitDialog(loc, out MateoDialogData dialog) &&
                !_playerState.HasSeenDialog(dialog.DialogKey))
            {
                _playerState.MarkDialogSeen(dialog.DialogKey);
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                _portHubPresenter?.ShowMateoDialog(dialog);
            }
        }

        private void BindHoldAxisButton(GameObject buttonObj, float axisValue)
        {
            var trigger = buttonObj.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => _fishingInput?.SetVirtualHorizontal(axisValue));
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => _fishingInput?.SetVirtualHorizontal(0f));
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _fishingInput?.SetVirtualHorizontal(0f));
            trigger.triggers.Add(exit);
        }

        private void PerformRhythmicJerk() => _fishingSession?.PerformRhythmicJerk();
        private void TryPerformHook() => _fishingSession?.TryPerformHook();
        private void RequestCutLine() => _fishingSession?.RequestCutLine();
        private void CycleCompatibleBait() => _fishingSession?.CycleCompatibleBait();
        private void EndNightManually() => _fishingSession?.EndNightManually();

        // =====================================================================
        // UPDATE LOOP -> DELEGATED TO FishingSessionController
        // =====================================================================
        private void UpdateFishingLoop()
        {
            if (_fishingInput == null || _fishingSession == null || _screenRouter == null) return;

            FishingInputFrame input = _fishingInput.ReadFrame();
            _fishingSession.Tick(input, Time.deltaTime, Time.time);

            if (!_screenRouter.IsActive(ScreenId.Fishing)) return;

            UpdateFishingVisuals();
            SyncSonarVisuals();
            UpdateFishingHUD();
        }

        // =====================================================================
        // IFishingSessionCallbacks IMPLEMENTATION (EMITIENDO VIA EVENTBUS)
        // =====================================================================
        void IFishingSessionCallbacks.OnFishingLog(string message)
        {
            if (_fishingLogText != null) _fishingLogText.text = message;
        }

        void IFishingSessionCallbacks.OnFloatingText(string message, Color color, Vector2 pos, int fontSize, float duration)
        {
            if (_feedbackManager != null) _feedbackManager.SpawnFloatingText(message, color, pos, fontSize, duration);
        }

        void IFishingSessionCallbacks.OnSplashBurst(Vector2 pos, int count, Color? tint)
        {
            if (_feedbackManager != null) _feedbackManager.SpawnSplashBurst(pos, count, tint);
        }

        void IFishingSessionCallbacks.OnScreenShake(float duration, float magnitude)
        {
            EventBus<ScreenShakeEvent>.Raise(new ScreenShakeEvent(duration, magnitude));
        }

        void IFishingSessionCallbacks.OnLightningFlash()
        {
            EventBus<LightningFlashEvent>.Raise(new LightningFlashEvent());
        }

        void IFishingSessionCallbacks.OnPlaySfx(string clipName, float volumeScale, float pitch)
        {
            EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent(clipName, volumeScale, pitch));
        }

        void IFishingSessionCallbacks.OnBossMusicChanged(bool active)
        {
            EventBus<PlayMusicEvent>.Raise(active
                ? new PlayMusicEvent("music_boss_tension", 0.30f)
                : new PlayMusicEvent("music_lofi_night", 0.24f));
        }

        void IFishingSessionCallbacks.OnTensionAudioChanged(float normalizedTension, bool isFishRunning)
        {
            EventBus<TensionAudioEvent>.Raise(new TensionAudioEvent(normalizedTension, isFishRunning));
        }

        void IFishingSessionCallbacks.OnTensionFeedbackUpdated(float tensionPct, bool cephalopodWarning)
        {
            if (_feedbackManager != null) _feedbackManager.UpdateTensionFeedback(tensionPct, cephalopodWarning);
        }

        void IFishingSessionCallbacks.OnTensionFeedbackReset()
        {
            if (_feedbackManager != null) _feedbackManager.ResetTensionFeedback();
        }

        void IFishingSessionCallbacks.OnStarliteStateChanged(bool active)
        {
            if (_feedbackManager != null) _feedbackManager.SetStarliteActive(active);
        }

        void IFishingSessionCallbacks.OnStarliteUpdated(bool isNibbling, bool isBiting)
        {
            if (_feedbackManager != null) _feedbackManager.UpdateStarlite(isNibbling, isBiting);
        }

        void IFishingSessionCallbacks.OnNightCycleTintUpdated(float gameHours, bool isFullMoon)
        {
            if (_feedbackManager != null) _feedbackManager.UpdateNightCycleTint(gameHours, isFullMoon);
        }

        void IFishingSessionCallbacks.OnSessionStarted(IFishingModalityStrategy modality, WeatherType weather)
        {
            _screenRouter?.ShowOnly(ScreenId.Fishing);
            RefreshMuteLabels();
            ResetHudDirtyCache();
            if (_feedbackManager != null) _feedbackManager.ClearTransientVfx();

            UIHelper.SetBackgroundImage(_fishingStageRoot, modality.BackgroundSpritePath, new Color(0.04f, 0.08f, 0.16f));

            RodData rod = _fishingSession.Loadout.Rod;
            if (_feedbackManager != null)
            {
                if (rod.id == "rod_eging") _feedbackManager.SetRodStyleColor(new Color(0.16f, 0.24f, 0.20f), new Color(0.25f, 0.95f, 0.55f));
                else if (rod.id == "rod_carbono") _feedbackManager.SetRodStyleColor(new Color(0.12f, 0.16f, 0.24f), new Color(0.35f, 0.72f, 1f));
                else if (rod.id == "rod_kayak") _feedbackManager.SetRodStyleColor(new Color(0.42f, 0.14f, 0.14f), new Color(1f, 0.76f, 0.24f));
                else _feedbackManager.SetRodStyleColor(new Color(0.45f, 0.30f, 0.18f), new Color(0.22f, 0.24f, 0.28f));
            }

            bool stormy = (weather == WeatherType.Tormenta);
            EventBus<RainStateChangedEvent>.Raise(new RainStateChangedEvent(stormy));
            EventBus<PlayMusicEvent>.Raise(new PlayMusicEvent("music_lofi_night", 0.24f));
            EventBus<PlayAmbienceEvent>.Raise(new PlayAmbienceEvent(stormy ? "amb_storm_sea" : "amb_waves_calm", stormy ? 0.32f : 0.24f));

            _sonarPanel.gameObject.SetActive(modality.UsesSonar);
            _underwaterSonarCone.gameObject.SetActive(modality.UsesSonar);
            _kayakSteerGroup.gameObject.SetActive(modality.UsesKayak);
            _combatHudGroup.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(false);
            _castGaugeRoot.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _frenzyBanner.gameObject.SetActive(false);
            _rockWarningBarRoot.gameObject.SetActive(false);
            _catchPopupPresenter?.Hide();
            HideAllSonarBlips();
        }

        void IFishingSessionCallbacks.OnWorkingLureEntered(string label, string hint, string baitSpritePath)
        {
            _baseLureHintText = hint;
            _hudLastLureDangerState = -1;
            _hudLastLureCoachState = -1;
            bool isEging = _fishingSession.CurrentLocation == FishingLocation.Espigon;
            if (_egingSweetBand != null) _egingSweetBand.gameObject.SetActive(isEging);
            if (_egingDangerBand != null) _egingDangerBand.gameObject.SetActive(isEging);
            if (_spinningOptimalBand != null) _spinningOptimalBand.gameObject.SetActive(!isEging);
            if (_spinningDepthRow != null) _spinningDepthRow.gameObject.SetActive(!isEging);
            if (_lureGaugeLabel != null) _lureGaugeLabel.text = label;
            if (_lureActionHint != null)
            {
                _lureActionHint.text = hint;
                _lureActionHint.color = new Color(1f, 0.90f, 0.45f);
            }
            if (_lureIndicatorImage != null) _lureIndicatorImage.sprite = UIHelper.LoadSprite(baitSpritePath, true);
            if (_lureGaugeRoot != null) _lureGaugeRoot.gameObject.SetActive(true);
        }

        void IFishingSessionCallbacks.OnHookingWindowEntered(bool isBoss)
        {
            if (_lureGaugeRoot != null) _lureGaugeRoot.gameObject.SetActive(false);
            if (_hookWindowRoot != null) _hookWindowRoot.gameObject.SetActive(true);
            if (_hookWarningText != null)
            {
                _hookWarningText.text = isBoss
                    ? "¡PICADA COLOSAL!\nPULSA [ESPACIO] YA"
                    : "¡PICADA!\nPULSA [ESPACIO] PARA CLAVAR";
            }
        }

        void IFishingSessionCallbacks.OnFightStarted(FishSpecies species, bool isKayak)
        {
            if (_hookWindowRoot != null) _hookWindowRoot.gameObject.SetActive(false);
            if (_combatHudGroup != null) _combatHudGroup.gameObject.SetActive(true);
            if (_fishVisualImage != null) _fishVisualImage.sprite = UIHelper.LoadSprite(species.spriteName, true);
            if (_egingTearMarker != null) _egingTearMarker.gameObject.SetActive(species.esCefalopodo);
            if (_kayakBalanceRoot != null) _kayakBalanceRoot.gameObject.SetActive(isKayak);
            if (_rockWarningBarRoot != null) _rockWarningBarRoot.gameObject.SetActive(false);
            _hudLastFishId = "";
            _hudLastFishState = -1;
            _hudLastKayakWarnState = -1;
            _hudLastCombatCoachState = -1;
        }

        void IFishingSessionCallbacks.OnFishSpeciesChanged(FishSpecies species)
        {
            if (_fishVisualImage != null) _fishVisualImage.sprite = UIHelper.LoadSprite(species.spriteName, true);
            if (_egingTearMarker != null) _egingTearMarker.gameObject.SetActive(species.esCefalopodo);
            _hudLastFishId = "";
            _hudLastFishState = -1;
        }

        void IFishingSessionCallbacks.OnFightUiHidden()
        {
            if (_combatHudGroup != null) _combatHudGroup.gameObject.SetActive(false);
            if (_lureGaugeRoot != null) _lureGaugeRoot.gameObject.SetActive(false);
            if (_hookWindowRoot != null) _hookWindowRoot.gameObject.SetActive(false);
            if (_rockWarningBarRoot != null) _rockWarningBarRoot.gameObject.SetActive(false);
        }

        void IFishingSessionCallbacks.OnFrenzyStateChanged(bool active)
        {
            if (_frenzyBanner != null) _frenzyBanner.gameObject.SetActive(active);
            _hudLastFrenzySec = -1;
        }

        void IFishingSessionCallbacks.OnCutLineArmChanged(bool armed)
        {
            if (_cutLineBtn == null) return;
            if (_cutLineBtnText != null)
            {
                _cutLineBtnText.text = armed
                    ? "¿CONFIRMAR CORTE? [C / Clic Der.]"
                    : "CORTAR SEDAL [Clic Der. + C]";
            }
            UIHelper.StyleButton(_cutLineBtn,
                armed ? new Color(0.95f, 0.35f, 0.08f) : new Color(0.76f, 0.14f, 0.16f),
                armed ? new Color(1f, 0.94f, 0.35f) : new Color(1f, 0.55f, 0.55f));
        }

        void IFishingSessionCallbacks.OnCaptureCompleted(FishSpecies species, float weight, CaptureRewardResult reward, float streakMultiplier)
        {
            _catchPopupPresenter?.Show(species, weight, reward, streakMultiplier);
        }

        void IFishingSessionCallbacks.OnPersistRequested()
        {
            EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
        }

        void IFishingSessionCallbacks.OnExpensiveRodBroken() => _brokeExpensiveRodPending = true;
        void IFishingSessionCallbacks.OnEpilogueUnlocked() => _epiloguePending = true;
        void IFishingSessionCallbacks.OnFinishToDawn(NightSessionStats stats) => ShowDawnSummary(stats);
        void IFishingSessionCallbacks.OnFinishToPort() => ShowPortScreen();
        void IFishingSessionCallbacks.OnResetMouseTrack() => _fishingInput?.ResetMouseTrack();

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
                if (!_kayakVisualRect.gameObject.activeSelf) _kayakVisualRect.gameObject.SetActive(true);
                if (_playerVisualRect.gameObject.activeSelf) _playerVisualRect.gameObject.SetActive(false);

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
                if (_kayakVisualRect.gameObject.activeSelf) _kayakVisualRect.gameObject.SetActive(false);
                if (!_playerVisualRect.gameObject.activeSelf) _playerVisualRect.gameObject.SetActive(true);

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

            if (state == FishingSessionState.Fighting && fish != null)
            {
                if (!_fishVisualRect.gameObject.activeSelf) _fishVisualRect.gameObject.SetActive(true);
                if (_lureIndicatorRect.gameObject.activeSelf) _lureIndicatorRect.gameObject.SetActive(false);

                Vector2 fishPos = _fishingSession.GetFishPosition(Time.time);
                fishPos.y += fish.JumpHeightNormalized * 175f;
                _fishVisualRect.anchoredPosition = fishPos;

                float thrashRot;
                float squashX = 1f;
                if (fish.CurrentState == FishAI.FSMState.Fighting_Jump)
                {
                    thrashRot = fish.JumpHeightNormalized * 34f * Mathf.Sign(Mathf.Sin(Time.time * 5f));
                }
                else if (fish.CurrentState == FishAI.FSMState.Fighting_Tired)
                {
                    thrashRot = Mathf.Sin(Time.time * 4f) * 3f;
                }
                else
                {
                    thrashRot = Mathf.Sin(Time.time * 18f) * 7f;
                    squashX = 1f + Mathf.Sin(Time.time * 20f) * 0.05f;
                }
                _fishVisualRect.localRotation = Quaternion.Euler(0f, 0f, thrashRot);

                float baseScale = fish.Species.esJefe ? 1.65f : 1.05f;
                _fishVisualRect.localScale = new Vector3(baseScale * squashX, baseScale, 1f);
                if (_fishVisualImage != null)
                {
                    _fishVisualImage.color = (fish.Species.id == "boss_calamar")
                        ? Color.Lerp(Color.white, new Color(0.55f, 0.95f, 1f), Mathf.PingPong(Time.time * 4f, 1f))
                        : Color.white;
                }
            }
            else if (_fishVisualRect.gameObject.activeSelf)
            {
                _fishVisualRect.gameObject.SetActive(false);
            }

            bool lineActive = state == FishingSessionState.WorkingLure ||
                              state == FishingSessionState.WaitingBite ||
                              state == FishingSessionState.HookingWindow ||
                              state == FishingSessionState.Fighting;

            if (lineActive)
            {
                if (!_lineRect.gameObject.activeSelf) _lineRect.gameObject.SetActive(true);
                Vector2 target;
                if (state == FishingSessionState.Fighting)
                {
                    target = _fishVisualRect.anchoredPosition;
                    bool showRipple = fish != null && fish.JumpHeightNormalized < 0.1f;
                    if (_waterRipple.gameObject.activeSelf != showRipple) _waterRipple.gameObject.SetActive(showRipple);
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
                        if (!_lureIndicatorRect.gameObject.activeSelf) _lureIndicatorRect.gameObject.SetActive(true);
                        _lureIndicatorRect.anchoredPosition = target;
                    }
                    else if (_lureIndicatorRect.gameObject.activeSelf)
                    {
                        _lureIndicatorRect.gameObject.SetActive(false);
                    }

                    if (!_waterRipple.gameObject.activeSelf) _waterRipple.gameObject.SetActive(true);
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

                if (_lineImage != null)
                {
                    _lineImage.color = (state == FishingSessionState.Fighting)
                        ? Color.Lerp(new Color(0.50f, 0.96f, 1f, 0.92f), new Color(1f, 0.35f, 0.25f, 1f), _fishingSession.NormalizedTension)
                        : new Color(0.55f, 0.96f, 1f, 0.85f);
                }
            }
            else
            {
                if (_lineRect.gameObject.activeSelf) _lineRect.gameObject.SetActive(false);
                if (_waterRipple.gameObject.activeSelf) _waterRipple.gameObject.SetActive(false);
                if (_lureIndicatorRect.gameObject.activeSelf) _lureIndicatorRect.gameObject.SetActive(false);
            }
        }

        // =====================================================================
        // LEVEL 4 CIRCULAR SONAR VISUAL SYNC (ZERO ALLOCATION POOL)
        // =====================================================================
        private void HideAllSonarBlips()
        {
            for (int i = 0; i < SonarBlipPoolSize; i++)
            {
                var slot = _sonarBlipPool[i];
                if (slot != null && slot.Rect != null && slot.Rect.gameObject.activeSelf)
                {
                    slot.Rect.gameObject.SetActive(false);
                }
            }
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
            float halfRange = FishingBalanceConfig.SonarRadarHalfRange;
            float radius = gridW * 0.48f;
            float radiusSq = radius * radius;
            float kayakX = _fishingSession.KayakX;
            int count = Mathf.Min(marks.Count, SonarBlipPoolSize);

            for (int i = 0; i < count; i++)
            {
                var mark = marks[i];
                var slot = _sonarBlipPool[i];
                if (slot == null || slot.Rect == null) continue;

                float relX = mark.WorldX - kayakX;
                float px = (relX / halfRange) * radius;
                float py = (0.5f - mark.Depth) * (gridH * 0.88f);

                if (px * px + py * py <= radiusSq)
                {
                    if (!slot.Rect.gameObject.activeSelf) slot.Rect.gameObject.SetActive(true);
                    slot.Rect.anchoredPosition = new Vector2(px, py);
                    slot.Rect.sizeDelta = mark.IsBoss ? new Vector2(22f, 22f) : new Vector2(13f, 13f);
                    if (slot.Image != null)
                    {
                        slot.Image.color = mark.IsBoss
                            ? new Color(1f, 0.22f, 0.22f, 0.95f)
                            : new Color(0.28f, 1f, 0.45f, 0.90f);
                    }
                    if (mark.IsBoss)
                    {
                        float pulse = 1.0f + Mathf.Sin(Time.time * 8f) * 0.25f;
                        slot.Rect.localScale = Vector3.one * pulse;
                    }
                    else
                    {
                        slot.Rect.localScale = Vector3.one;
                    }
                }
                else if (slot.Rect.gameObject.activeSelf)
                {
                    slot.Rect.gameObject.SetActive(false);
                }
            }

            for (int i = count; i < SonarBlipPoolSize; i++)
            {
                var slot = _sonarBlipPool[i];
                if (slot != null && slot.Rect != null && slot.Rect.gameObject.activeSelf)
                {
                    slot.Rect.gameObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // HUD REFRESH WITH DIRTY-CHECKING (0 STRING ALLOCS ON STEADY FRAMES)
        // =====================================================================
        private void UpdateFishingHUD()
        {
            var state = _fishingSession.State;
            var modality = _fishingSession.Modality;
            var loadout = _fishingSession.Loadout;

            bool showCastGauge = state == FishingSessionState.Idle && _fishingSession.CastHoldTime > 0f;
            if (_castGaugeRoot.gameObject.activeSelf != showCastGauge) _castGaugeRoot.gameObject.SetActive(showCastGauge);
            if (showCastGauge)
            {
                _castGaugeSlider.value = _fishingSession.CastHoldTime;
                int castPct = Mathf.RoundToInt(_fishingSession.CastHoldTime);
                if (castPct != _hudLastCastPct)
                {
                    _hudLastCastPct = castPct;
                    int estDist = Mathf.RoundToInt(Mathf.Clamp(_fishingSession.CastHoldTime, FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance));
                    if (estDist >= 75)
                    {
                        _castGaugeText.text = $"★ LANCE PROFUNDO ({estDist}m) — ¡ZONA ÓPTIMA PARA GRANDES PIEZAS!";
                        _castGaugeText.color = new Color(1f, 0.92f, 0.35f);
                        if (_castGaugeFillImage != null) _castGaugeFillImage.color = new Color(1f, 0.82f, 0.22f);
                    }
                    else if (estDist >= 42)
                    {
                        _castGaugeText.text = $"✓ LANCE MEDIO ({estDist}m) — Sigue manteniendo para zona profunda";
                        _castGaugeText.color = new Color(0.65f, 0.96f, 1f);
                        if (_castGaugeFillImage != null) _castGaugeFillImage.color = new Color(0.35f, 0.92f, 1f);
                    }
                    else
                    {
                        _castGaugeText.text = $"LANCE CORTO ({estDist}m) — Orilla (piezas pequeñas)";
                        _castGaugeText.color = new Color(0.82f, 0.88f, 0.95f);
                        if (_castGaugeFillImage != null) _castGaugeFillImage.color = new Color(0.55f, 0.68f, 0.82f);
                    }
                }
            }

            bool showSonarHint = state == FishingSessionState.Idle && modality.UsesSonar;
            if (_sonarHintText.gameObject.activeSelf != showSonarHint) _sonarHintText.gameObject.SetActive(showSonarHint);
            if (showSonarHint)
            {
                bool locked = _fishingSession.Sonar.TryFindMarkUnderKayak(_fishingSession.KayakX, out bool isBossUnder);
                int lockState = !locked ? 0 : (isBossUnder ? 2 : 1);
                if (lockState != _hudLastSonarLockState)
                {
                    _hudLastSonarLockState = lockState;
                    if (lockState == 2)
                    {
                        _sonarHintText.text = "★ ¡FIRMA COLOSAL DETECTADA BAJO EL KAYAK! ¡LANZA AHORA! ★";
                        _sonarHintText.color = new Color(1f, 0.42f, 0.28f);
                    }
                    else if (lockState == 1)
                    {
                        _sonarHintText.text = "★ ¡BANCO DE PECES DETECTADO BAJO EL KAYAK! ¡LANZA AHORA! ★";
                        _sonarHintText.color = new Color(0.40f, 1f, 0.62f);
                    }
                    else
                    {
                        _sonarHintText.text = "Usa [A / D] o [◄]/[►] para situar el kayak sobre una marca verde o roja de la sonda";
                        _sonarHintText.color = new Color(0.60f, 0.90f, 0.78f);
                    }
                }
                if (_sonarCenterDotImage != null)
                {
                    _sonarCenterDotImage.color = lockState == 2
                        ? Color.Lerp(new Color(1f, 0.25f, 0.25f), Color.yellow, Mathf.PingPong(Time.time * 10f, 1f))
                        : (lockState == 1 ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.95f, 0.35f));
                }
            }

            if (state == FishingSessionState.WorkingLure)
            {
                var lure = _fishingSession.LureState;
                bool isEging = modality.Location == FishingLocation.Espigon;
                _lureGaugeSlider.value = lure.GaugeValue;

                if (!isEging && _spinningDepthSlider != null)
                {
                    _spinningDepthSlider.value = Mathf.Clamp01(lure.Depth);
                    if (_spinningDepthFillImage != null)
                    {
                        _spinningDepthFillImage.color = lure.IsDanger
                            ? Color.Lerp(new Color(1f, 0.45f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                            : new Color(0.35f, 0.82f, 1f);
                    }
                }

                if (_lureGaugeFillImage != null)
                {
                    if (lure.IsDanger)
                    {
                        _lureGaugeFillImage.color = Color.Lerp(new Color(1f, 0.45f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f));
                    }
                    else if (isEging)
                    {
                        bool inSweet = lure.Depth >= FishingBalanceConfig.EgingJerkSweetMin && lure.Depth <= FishingBalanceConfig.LureDangerDepthThreshold;
                        _lureGaugeFillImage.color = inSweet ? new Color(0.32f, 0.96f, 0.62f) : new Color(0.55f, 0.45f, 1f);
                    }
                    else
                    {
                        _lureGaugeFillImage.color = lure.LureLife >= 0.72f
                            ? new Color(0.32f, 1f, 0.65f)
                            : (lure.IsActiveMove ? new Color(0.30f, 0.82f, 0.95f) : new Color(0.52f, 0.56f, 0.68f));
                    }
                }

                int coachState;
                if (isEging)
                {
                    if (lure.IsDanger) coachState = 10;
                    else if (lure.Depth >= FishingBalanceConfig.EgingJerkSweetMin) coachState = 11;
                    else coachState = 12;
                }
                else
                {
                    if (lure.IsDanger) coachState = 20;
                    else if (lure.LureLife >= 0.72f) coachState = 21;
                    else if (lure.IsActiveMove) coachState = 22;
                    else coachState = 23;
                }

                if (coachState != _hudLastLureCoachState && _lureStatusText != null)
                {
                    _hudLastLureCoachState = coachState;
                    switch (coachState)
                    {
                        case 10:
                            _lureStatusText.text = "⚠ ¡ROCAS MUY CERCA! ¡TIRA AHORA!";
                            _lureStatusText.color = Color.white;
                            break;
                        case 11:
                            _lureStatusText.text = "★ ZONA VERDE ÓPTIMA — ¡PULSA [E / Clic Izq.] AHORA! ★";
                            _lureStatusText.color = new Color(0.88f, 1f, 0.90f);
                            break;
                        case 12:
                            _lureStatusText.text = "DEJA HUNDIR HASTA LA FRANJA VERDE...";
                            _lureStatusText.color = new Color(0.82f, 0.92f, 1f);
                            break;
                        case 20:
                            _lureStatusText.text = "⚠ ¡SE HUNDE A LAS ROCAS! ¡RECOGE YA!";
                            _lureStatusText.color = Color.white;
                            break;
                        case 21:
                            _lureStatusText.text = "★ ¡VIDA ÓPTIMA! MÁXIMA PROBABILIDAD DE ATAQUE ★";
                            _lureStatusText.color = new Color(0.90f, 1f, 0.92f);
                            break;
                        case 22:
                            _lureStatusText.text = "✓ RECOGIENDO BIEN — Pulsa [E] para llevarlo a zona verde";
                            _lureStatusText.color = new Color(0.86f, 0.97f, 1f);
                            break;
                        default:
                            _lureStatusText.text = "SEÑUELO QUIETO (hundiéndose) — Mantén Clic Izquierdo";
                            _lureStatusText.color = new Color(1f, 0.86f, 0.50f);
                            break;
                    }
                }

                int dangerState = lure.IsDanger ? 1 : 0;
                if (dangerState != _hudLastLureDangerState && _lureActionHint != null)
                {
                    _hudLastLureDangerState = dangerState;
                    if (lure.IsDanger)
                    {
                        _lureActionHint.text = isEging
                            ? "⚠ ¡ESTÁS A PUNTO DE ENROCAR! ¡PULSA [E / Clic Izq.] YA!"
                            : "⚠ ¡ESTÁS A PUNTO DE ENROCAR EN EL FONDO! ¡RECOGE O TIRA [E]!";
                        _lureActionHint.color = new Color(1f, 0.42f, 0.30f);
                    }
                    else
                    {
                        _lureActionHint.text = _baseLureHintText;
                        _lureActionHint.color = new Color(1f, 0.90f, 0.45f);
                    }
                }
            }

            if (state == FishingSessionState.HookingWindow && _fishingSession.CurrentFish != null)
            {
                _hookWindowTimerBar.value = _fishingSession.CurrentFish.BiteWindowProgress;
            }

            if (_fishingSession.IsFrenzyActive)
            {
                int frenzySec = Mathf.CeilToInt(_fishingSession.FrenzyRemaining);
                if (frenzySec != _hudLastFrenzySec)
                {
                    _hudLastFrenzySec = frenzySec;
                    _frenzyBannerText.text = $"★ ¡FRENESÍ DE ACTIVIDAD! x2 ({frenzySec}s)";
                }
            }

            // Clock (solo formatea cuando cambia el minuto)
            float hours = _fishingSession.GameTimeHours;
            int totalMinutes = Mathf.FloorToInt(hours * 60f);
            if (totalMinutes != _hudLastClockMinute)
            {
                _hudLastClockMinute = totalMinutes;
                int h = (totalMinutes / 60) % 24;
                int m = totalMinutes % 60;
                string ampm = h >= 12 ? "PM" : "AM";
                int h12 = h % 12;
                if (h12 == 0) h12 = 12;
                _clockText.text = $"{h12:00}:{m:00} {ampm}";
            }

            // Weather & Night #
            int weatherKey = (int)_fishingSession.CurrentWeather;
            if (weatherKey != _hudLastWeatherKey || _playerState.nochesJugadas != _hudLastNightNumber)
            {
                _hudLastWeatherKey = weatherKey;
                _hudLastNightNumber = _playerState.nochesJugadas;
                string wLabel;
                switch (_fishingSession.CurrentWeather)
                {
                    case WeatherType.LunaLlena: wLabel = "Luna Llena (+25% Agr.)"; break;
                    case WeatherType.CambioMarea: wLabel = "Cambio Marea (+25% Agr.)"; break;
                    case WeatherType.Tormenta: wLabel = "Tormenta (+25% Agr.)"; break;
                    default: wLabel = "Noche Despejada"; break;
                }
                _weatherText.text = $"{wLabel} • N#{_playerState.nochesJugadas}";
            }

            // Money
            if (_playerState.dinero != _hudLastMoney)
            {
                _hudLastMoney = _playerState.dinero;
                _moneyText.text = $"€{_playerState.dinero}";
            }

            // Streak
            int streakDeci = Mathf.RoundToInt(_playerState.multiplicadorRacha * 10f);
            if (streakDeci != _hudLastStreakDeci)
            {
                _hudLastStreakDeci = streakDeci;
                _multiplierText.text = $"RACHA x{_playerState.multiplicadorRacha:F1}";
                if (_streakBadgeImage != null)
                {
                    float streakGlow = Mathf.InverseLerp(1f, FishingBalanceConfig.StreakCap, _playerState.multiplicadorRacha);
                    _streakBadgeImage.color = Color.Lerp(new Color(0.10f, 0.16f, 0.26f, 0.9f), new Color(0.52f, 0.14f, 0.04f, 0.96f), streakGlow);
                }
            }

            // Rod Durability
            float dur = loadout.DurabilityRatio;
            int durPct = Mathf.RoundToInt(dur * 100f);
            if (durPct != _hudLastDurabilityPct || loadout.Rod.id != _hudLastRodId)
            {
                _hudLastDurabilityPct = durPct;
                _hudLastRodId = loadout.Rod.id;
                _durabilityText.text = $"{loadout.Rod.nombre}: {durPct}%";
                Color durCol = dur > 0.5f ? new Color(0.28f, 0.95f, 0.48f) : (dur > 0.22f ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.30f, 0.28f));
                _durabilityText.color = durCol;
                _durabilityMiniBar.value = dur;
                if (_durabilityFillImage != null) _durabilityFillImage.color = durCol;
            }

            // Bait Stock
            int baitStock = _playerState.GetBaitStock(loadout.Bait.id);
            if (baitStock != _hudLastBaitStock || loadout.Bait.id != _hudLastBaitId)
            {
                _hudLastBaitStock = baitStock;
                _hudLastBaitId = loadout.Bait.id;
                _baitHudText.text = $"{loadout.Bait.nombre} ({baitStock})";
            }

            // Combat HUD
            var fish = _fishingSession.CurrentFish;
            if (state == FishingSessionState.Fighting && fish != null)
            {
                float tensionPct = _fishingSession.CurrentTension / loadout.EffectivePower;

                if (fish.Species.id != _hudLastFishId)
                {
                    _hudLastFishId = fish.Species.id;
                    string hookTag = fish.HookResult == HookQuality.Poor
                        ? " [⚠ MAL ENGANCHADO]"
                        : (fish.HookResult == HookQuality.Perfect ? " [★ PERFECTO]" : "");
                    _fishNameHudText.text = (fish.Species.esJefe ? "★ " : "") + fish.Species.nombre.ToUpperInvariant() + hookTag;
                }

                int fishStateInt = (int)fish.CurrentState;
                if (fishStateInt != _hudLastFishState)
                {
                    _hudLastFishState = fishStateInt;
                    _fishBehaviorHudText.text = fish.GetBehaviorLabel();
                    _fishBehaviorHudText.color = fish.CurrentState == FishAI.FSMState.Fighting_Tired
                        ? new Color(0.35f, 1f, 0.55f)
                        : new Color(1f, 0.52f, 0.36f);
                }

                if (_fishStaminaBar != null)
                {
                    _fishStaminaBar.value = fish.StaminaRatio;
                }

                _tensionBar.value = Mathf.Clamp(tensionPct, 0f, _tensionBar.maxValue);
                int tensionInt = Mathf.RoundToInt(tensionPct * 100f);
                if (tensionInt != _hudLastTensionPct)
                {
                    _hudLastTensionPct = tensionInt;
                    _tensionPercentText.text = $"TENSIÓN: {tensionInt}%";
                }

                int distInt = Mathf.Max(0, Mathf.RoundToInt(_fishingSession.FishDistance));
                if (distInt != _hudLastDistanceInt)
                {
                    _hudLastDistanceInt = distInt;
                    _distanceText.text = $"Distancia: {distInt}m";
                }

                int brakeInt = Mathf.RoundToInt(_fishingSession.BrakeLevel * 100f);
                if (brakeInt != _hudLastBrakePct)
                {
                    _hudLastBrakePct = brakeInt;
                    _brakeText.text = $"Freno: {brakeInt}% [Rueda / W-S]";
                }

                // Guia visual en directo durante el combate ("¿Lo estoy haciendo bien?")
                int combatCoach;
                bool cephWarn = fish.Species.esCefalopodo && _fishingSession.Physics.TentacleDangerProgress > FishingBalanceConfig.TentacleWarningProgress;
                if (tensionPct >= 1.0f) combatCoach = 1;
                else if (cephWarn) combatCoach = 2;
                else if (tensionPct >= FishingBalanceConfig.OptimalTensionThreshold) combatCoach = 3;
                else if (_fishingSession.IsBrakeSlipping) combatCoach = 4;
                else if (fish.CurrentState == FishAI.FSMState.Fighting_Tired) combatCoach = _fishingSession.IsReelingEffectively ? 5 : 6;
                else if (_fishingSession.IsReelingEffectively) combatCoach = 7;
                else combatCoach = 8;

                if (combatCoach != _hudLastCombatCoachState && _combatCoachText != null)
                {
                    _hudLastCombatCoachState = combatCoach;
                    switch (combatCoach)
                    {
                        case 1:
                            _combatCoachText.text = "☠ ¡PELIGRO DE ROTURA (>100%)! SUELTA CLIC IZQ. Y AFLOJA FRENO";
                            _combatCoachText.color = new Color(1f, 0.32f, 0.28f);
                            break;
                        case 2:
                            _combatCoachText.text = "⚠ ¡TENTÁCULOS AL LÍMITE! AFLOJA FRENO PARA NO DESGARRAR";
                            _combatCoachText.color = new Color(0.95f, 0.45f, 1f);
                            break;
                        case 3:
                            _combatCoachText.text = "⚠ ZONA CRÍTICA (>75%): DESGASTE RÁPIDO — SUELTA O BAJA FRENO";
                            _combatCoachText.color = new Color(1f, 0.72f, 0.22f);
                            break;
                        case 4:
                            _combatCoachText.text = "⚠ EL CARRETE PATINA — SUBE EL FRENO [W / Rueda / +]";
                            _combatCoachText.color = new Color(1f, 0.80f, 0.28f);
                            break;
                        case 5:
                            _combatCoachText.text = "★ ¡GENIAL! PEZ FATIGADO — RECOGIENDO A MÁXIMA VELOCIDAD ★";
                            _combatCoachText.color = new Color(0.35f, 1f, 0.62f);
                            break;
                        case 6:
                            _combatCoachText.text = "★ ¡PEZ FATIGADO! MANTÉN CLIC IZQ. PARA ACERCARLO RÁPIDO ★";
                            _combatCoachText.color = new Color(1f, 0.92f, 0.35f);
                            break;
                        case 7:
                            _combatCoachText.text = "✓ ¡MUY BIEN! ZONA ÓPTIMA — AGOTANDO Y ACERCANDO AL PEZ";
                            _combatCoachText.color = new Color(0.35f, 1f, 0.62f);
                            break;
                        default:
                            _combatCoachText.text = "✓ ZONA SEGURA — MANTÉN CLIC IZQ. PARA RECOGER";
                            _combatCoachText.color = new Color(0.58f, 0.94f, 1f);
                            break;
                    }
                }

                if (modality.HasRockHazard)
                {
                    bool inRocks = _fishingSession.IsInRockZone;
                    bool nearRocks = _fishingSession.IsNearRockZone;
                    bool showRockWarn = inRocks || nearRocks || _fishingSession.Physics.RockAbrasion > 0.05f;
                    if (_rockWarningBarRoot.gameObject.activeSelf != showRockWarn) _rockWarningBarRoot.gameObject.SetActive(showRockWarn);
                    if (showRockWarn)
                    {
                        _rockWarningBar.value = inRocks || _fishingSession.Physics.RockAbrasion > 0.05f
                            ? _fishingSession.Physics.RockAbrasion
                            : 0.15f + Mathf.PingPong(Time.time * 0.45f, 0.15f);

                        int rockState = (inRocks || _fishingSession.Physics.RockAbrasion > 0.05f) ? 2 : 1;
                        if (rockState != _hudLastRockWarnState && _rockWarningText != null)
                        {
                            _hudLastRockWarnState = rockState;
                            _rockWarningText.text = rockState == 2
                                ? "⚠ ¡ENROCANDO! EL SEDAL ROZA LAS ROCAS — ¡SUBE EL FRENO YA!"
                                : "⚠ ¡ESTÁS A PUNTO DE ENROCAR! ¡FRENA AL PEZ ANTES DE LAS ROCAS!";
                            _rockWarningText.color = rockState == 2
                                ? new Color(1f, 0.85f, 0.80f)
                                : new Color(1f, 0.92f, 0.45f);
                        }
                    }
                }

                if (modality.UsesKayak)
                {
                    float tilt = _fishingSession.Physics.KayakTilt;
                    bool dangerTilt = _fishingSession.IsKayakTiltDanger;
                    _kayakBalanceSlider.value = Mathf.Clamp01(0.5f + tilt * 0.5f);
                    if (_kayakBalanceFillImage != null)
                    {
                        _kayakBalanceFillImage.color = dangerTilt
                            ? Color.Lerp(new Color(1f, 0.55f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                            : new Color(0.32f, 0.95f, 0.72f);
                    }
                    int warnState = !dangerTilt ? 0 : (tilt > 0f ? 1 : 2);
                    if (warnState != _hudLastKayakWarnState)
                    {
                        _hudLastKayakWarnState = warnState;
                        _kayakBalanceText.text = warnState == 0
                            ? "ESTABILIDAD KAYAK [CONTRAPESA CON A / D]"
                            : (warnState == 1
                                ? "⚠ ¡VUELCO A DERECHA! PULSA [A] O AFLOJA FRENO"
                                : "⚠ ¡VUELCO A IZQUIERDA! PULSA [D] O AFLOJA FRENO");
                    }
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NightCast.Core;

namespace NightCast.Runtime
{
    /// <summary>
    /// Bucle jugable completo de los 4 niveles de Night Cast:
    /// - Nivel 1: Playa de Arena (Surfcasting)
    /// - Nivel 2: El Espigon del Puerto (Eging con tirones ritmicos [E], profundidad y desgarro de tentaculos)
    /// - Nivel 3: Acantilados y Rocas (Spinning con recogida activa, rocas sumergidas y emboscada depredador-presa)
    /// - Nivel 4: Alta Mar (Kayak movil [A/D], sonda circular + cono subacuatico, tormenta electrica y vuelco lateral)
    /// </summary>
    public partial class GameBootstrapper
    {
        private enum FishingState
        {
            Idle,
            Casting,
            WorkingLure,    // Eging (sink/jerk) & Spinning (active retrieve/jerk)
            WaitingBite,    // Surfcasting & Kayak
            HookingWindow,
            Fighting,
            Resolution
        }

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
        private Text _kayakBalanceText;

        // Cast / Lure Action Gauges
        private RectTransform _castGaugeRoot;
        private Slider _castGaugeSlider;
        private Text _castGaugeText;

        private RectTransform _lureGaugeRoot;
        private Slider _lureGaugeSlider;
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
        private Text _baitHudText;
        private Button _switchBaitBtn;
        private Text _fishingLogText;

        // Level 4 Circular Sonar / Radar
        private RectTransform _sonarPanel;
        private RectTransform _sonarGrid;
        private RectTransform _sonarSweepNeedle;
        private Text _sonarHintText;
        private float _sonarSweepAngle = 0f;
        private float _sonarPingTimer = 0f;

        private class SonarFish
        {
            public float x;
            public float depth;
            public bool isBoss;
            public RectTransform rect;
        }
        private readonly List<SonarFish> _sonarFishes = new List<SonarFish>();
        private float _sonarSpawnTimer = 0f;

        // Runtime fishing state
        private FishingLocation _currentLocation = FishingLocation.Playa;
        private FishingState _currentFishingState = FishingState.Idle;
        private WeatherType _currentWeather = WeatherType.Despejado;
        private FishAI _currentFish;

        private float _gameTimeHours = 21.0f; // 21:00 -> 30.0 (06:00 AM)
        private float _castHoldTime = 0f;
        private float _castDistance = 0f;
        private float _fishDistance = 0f;
        private float _brakeLevel = 0.50f;
        private float _currentTension = 0f;
        private float _kayakX = 0f;
        private float _rodJerkAnim = 0f;
        private float _lastMouseY = 0f;

        // Eging (L2) & Spinning (L3) lure work state
        private float _lureDepth = 0.25f;      // 0 = surface, 1 = rocky bottom snag!
        private float _lureAttraction = 0f;    // 0..1 -> triggers bite!
        private float _lureActionSpeed = 0f;   // Spinning active speed
        private float _jerkCooldown = 0f;

        // Dynamic Events (Frenzy + Storm Lightning)
        private bool _isFrenzyActive = false;
        private float _frenzyTimer = 0f;
        private float _nextFrenzyCheck = 28f;
        private float _lightningTimer = 7f;
        private bool _bossMusicPlaying = false;
        private float _ambushCheckTimer = 0f;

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
            _multiplierText = UIHelper.CreateText("Multiplier", _streakBadge, "RACHA x1.0", _font, 23, Vector2.zero, new Vector2(280, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _multiplierText.color = new Color(1f, 0.85f, 0.35f);

            _fishMuteBtn = UIHelper.CreateButton("FishMuteBtn", _fishingScreen, "Sonido", _font, new Vector2(-32, -154), new Vector2(130, 40), new Vector2(1f, 1f), 17);
            _fishMuteBtn.onClick.AddListener(ToggleAudioMute);
            UIHelper.StyleButton(_fishMuteBtn, new Color(0.06f, 0.12f, 0.22f, 0.85f), new Color(0.35f, 0.72f, 0.95f));

            // --- CENTER-TOP COMBAT HUD (Barra de Tension + Distancia + Freno + Peligros) ---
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

            // Eging cephalopod tear limit marker line inside TensionBar
            _egingTearMarker = UIHelper.CreateImagePanel("EgingTearMark", _tensionBar.transform, new Color(0.95f, 0.30f, 1f, 0.95f), 0.48f, 0f, 0.492f, 1f, false);
            _egingTearMarker.gameObject.SetActive(false);

            // Rock Abrasion Sub-bar (Level 2 & 3)
            _rockWarningBarRoot = UIHelper.CreateHudBg("RockWarnRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -68), new Vector2(700, 30), new Color(0.18f, 0.04f, 0.04f, 0.9f), new Color(1f, 0.35f, 0.30f));
            _rockWarningBar = UIHelper.CreateSlider("RockWarnSlider", _rockWarningBarRoot, Vector2.zero, new Vector2(692, 22), new Color(1f, 0.30f, 0.25f));
            _rockWarningBar.minValue = 0f; _rockWarningBar.maxValue = 1f;
            Text rwTxt = UIHelper.CreateText("RWTxt", _rockWarningBarRoot, "⚠ ROCE CON ROCAS SUMERGIDAS — ¡SUBE EL FRENO!", _font, 16, Vector2.zero, new Vector2(660, 24), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(rwTxt, Color.black, 1.5f);
            _rockWarningBarRoot.gameObject.SetActive(false);

            // Kayak Stability Sub-bar (Level 4)
            _kayakBalanceRoot = UIHelper.CreateHudBg("KayakBalRoot", _combatHudGroup, 0.5f, 0.5f, new Vector2(0, -68), new Vector2(700, 32), new Color(0.05f, 0.14f, 0.18f, 0.92f), new Color(0.45f, 0.95f, 1f));
            _kayakBalanceSlider = UIHelper.CreateSlider("KayakBalSlider", _kayakBalanceRoot, Vector2.zero, new Vector2(692, 22), new Color(0.35f, 0.95f, 0.72f));
            _kayakBalanceSlider.minValue = 0f; _kayakBalanceSlider.maxValue = 1f;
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

            // Circular Radar / Sonar (matching GDD Fig 10.2!)
            _sonarPanel = UIHelper.CreateCenteredSprite("SonarCircle", _fishingScreen, UIHelper.GetCircleSprite(), new Vector2(280, 280), new Vector2(1f, 0f));
            _sonarPanel.anchorMin = new Vector2(1f, 0f);
            _sonarPanel.anchorMax = new Vector2(1f, 0f);
            _sonarPanel.anchoredPosition = new Vector2(-32, 108);
            _sonarPanel.GetComponent<Image>().color = new Color(0.02f, 0.22f, 0.10f, 0.92f);

            // Inner radar rings
            RectTransform ring1 = UIHelper.CreateCenteredSprite("Ring1", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(268, 268), new Vector2(0.5f, 0.5f));
            ring1.GetComponent<Image>().color = new Color(0.18f, 0.95f, 0.45f, 0.22f);
            RectTransform ring2 = UIHelper.CreateCenteredSprite("Ring2", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(175, 175), new Vector2(0.5f, 0.5f));
            ring2.GetComponent<Image>().color = new Color(0.02f, 0.16f, 0.08f, 0.65f);
            RectTransform ring3 = UIHelper.CreateCenteredSprite("Ring3", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(95, 95), new Vector2(0.5f, 0.5f));
            ring3.GetComponent<Image>().color = new Color(0.18f, 0.95f, 0.45f, 0.20f);

            // Crosshairs
            UIHelper.CreateImagePanel("SonarH", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.06f, 0.495f, 0.94f, 0.505f, false);
            UIHelper.CreateImagePanel("SonarV", _sonarPanel, new Color(0.25f, 1f, 0.50f, 0.30f), 0.495f, 0.06f, 0.505f, 0.94f, false);

            // Rotating radar sweep line
            _sonarSweepNeedle = UIHelper.CreateImagePanel("Sweep", _sonarPanel, new Color(0.35f, 1f, 0.55f, 0.78f), 0.5f, 0.5f, 0.5f, 0.5f, false);
            _sonarSweepNeedle.pivot = new Vector2(0f, 0.5f);
            _sonarSweepNeedle.sizeDelta = new Vector2(130f, 3.5f);

            // Fish marks grid inside circle
            _sonarGrid = UIHelper.CreatePanel("SonarGrid", _sonarPanel);
            _sonarGrid.anchorMin = new Vector2(0.12f, 0.12f);
            _sonarGrid.anchorMax = new Vector2(0.88f, 0.88f);

            // Center kayak dot
            RectTransform centerDot = UIHelper.CreateCenteredSprite("KayakDot", _sonarPanel, UIHelper.GetCircleSprite(), new Vector2(14, 14), new Vector2(0.5f, 0.5f));
            centerDot.GetComponent<Image>().color = new Color(1f, 0.95f, 0.35f, 1f);

            Text sonarLbl = UIHelper.CreateText("SonarLbl", _sonarPanel, "SONDA [A/D]", _font, 17, new Vector2(0, 152), new Vector2(200, 26), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            sonarLbl.color = new Color(0.45f, 1f, 0.58f);
            UIHelper.AddOutline(sonarLbl, Color.black, 2f);
            _sonarPanel.gameObject.SetActive(false);

            // Bottom Center Log & Kayak Hint
            _fishingLogText = UIHelper.CreateText("LogText", _fishingScreen, "", _font, 26, new Vector2(0, -430), new Vector2(1040, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(_fishingLogText, Color.black, 2f);

            _sonarHintText = UIHelper.CreateText("SonarHint", _fishingScreen, "Usa A / D para situar el kayak sobre una marca verde o roja de la sonda", _font, 21, new Vector2(0, -482), new Vector2(1040, 36), new Vector2(0.5f, 0.5f));
            _sonarHintText.color = new Color(0.55f, 1f, 0.72f);
            UIHelper.AddOutline(_sonarHintText, Color.black, 2f);
            _sonarHintText.gameObject.SetActive(false);

            // Wire FeedbackManager
            _feedbackManager.Init(
                _tensionBar.GetComponent<RectTransform>(),
                _tensionBar.fillRect.GetComponent<Image>(),
                _fishingScreen,
                _rodLayer,
                _weatherLayer,
                _font);
        }

        // =====================================================================
        // START FISHING SESSION
        // =====================================================================
        private void TryStartFishingSession(FishingLocation loc)
        {
            RodData rod = _playerState.GetEquippedRodWithDurability();
            if (rod.durabilidadActual <= 0.1f)
            {
                _mapStatusText.text = "Tu caña equipada está rota (0%). Repárala en la Lonja o cambia de caña en el Garaje.";
                _audioManager.PlaySfx("sfx_line_snap", 0.5f, 0.8f);
                return;
            }

            // Verificar compatibilidad de cebo/senuelo segun GDD (o auto-seleccionar compatible si existe en inventario)
            FishingModality neededMod = GameCatalog.GetModalityForLocation(loc);
            BaitData eqBait = _playerState.GetEquippedBait();
            if (eqBait.modalidadCompatible != neededMod || _playerState.GetBaitStock(eqBait.id) <= 0)
            {
                string foundCompatible = FindAvailableBaitForModality(neededMod);
                if (!string.IsNullOrEmpty(foundCompatible))
                {
                    _playerState.equippedBaitId = foundCompatible;
                }
                else
                {
                    BaitData rec = GameCatalog.GetBait(GameCatalog.GetRecommendedBaitForLocation(loc));
                    _mapStatusText.text = $"Necesitas {rec.nombre} (modalidad {neededMod}) para pescar aquí. Cómpralo en la Lonja.";
                    _audioManager.PlaySfx("sfx_line_snap", 0.5f, 0.9f);
                    return;
                }
            }

            StartFishingSession(loc);
        }

        private string FindAvailableBaitForModality(FishingModality mod)
        {
            for (int i = 0; i < GameCatalog.Baits.Length; i++)
            {
                if (GameCatalog.Baits[i].modalidadCompatible == mod && _playerState.GetBaitStock(GameCatalog.Baits[i].id) > 0)
                {
                    return GameCatalog.Baits[i].id;
                }
            }
            return null;
        }

        private void CycleCompatibleBait()
        {
            FishingModality mod = GameCatalog.GetModalityForLocation(_currentLocation);
            var compatible = new List<string>();
            for (int i = 0; i < GameCatalog.Baits.Length; i++)
            {
                if (GameCatalog.Baits[i].modalidadCompatible == mod && _playerState.GetBaitStock(GameCatalog.Baits[i].id) > 0)
                {
                    compatible.Add(GameCatalog.Baits[i].id);
                }
            }
            if (compatible.Count <= 1) return;
            int cur = compatible.IndexOf(_playerState.equippedBaitId);
            _playerState.equippedBaitId = compatible[(cur + 1) % compatible.Count];
            _audioManager.PlaySfx("sfx_coin_shop", 0.45f, 1.25f);
            _feedbackManager.SpawnFloatingText("Cebo: " + _playerState.GetEquippedBait().nombre, Color.cyan, new Vector2(-460, -260), 28, 1.5f);
        }

        private void StartFishingSession(FishingLocation loc)
        {
            CancelInvoke();
            _currentLocation = loc;
            _currentNightStats = new NightSessionStats
            {
                nightNumber = _playerState.nochesJugadas,
                locationName = GameCatalog.GetLocationTitle(loc)
            };

            // Clima dinamico segun zona
            if (loc == FishingLocation.AltaMar)
            {
                _currentWeather = WeatherType.Tormenta;
            }
            else if (loc == FishingLocation.Acantilados)
            {
                _currentWeather = Random.value < 0.55f ? WeatherType.Tormenta : WeatherType.CambioMarea;
            }
            else if (loc == FishingLocation.Espigon)
            {
                _currentWeather = Random.value < 0.50f ? WeatherType.LunaLlena : WeatherType.Despejado;
            }
            else
            {
                _currentWeather = Random.value < 0.30f ? WeatherType.LunaLlena : WeatherType.Despejado;
            }

            ShowOnlyScreen(_fishingScreen);
            RefreshMuteLabels();

            // Background por nivel
            string bgPath = "Art/bg_playa";
            if (loc == FishingLocation.Espigon) bgPath = "Art/bg_espigon";
            else if (loc == FishingLocation.Acantilados) bgPath = "Art/bg_acantilados";
            else if (loc == FishingLocation.AltaMar) bgPath = "Art/bg_kayak";
            UIHelper.SetBackgroundImage(_fishingScreen, bgPath, new Color(0.04f, 0.08f, 0.16f));

            // Color visual de la cana equipada
            RodData rod = _playerState.GetEquippedRodWithDurability();
            if (rod.id == "rod_eging") _feedbackManager.SetRodStyleColor(new Color(0.16f, 0.24f, 0.20f), new Color(0.25f, 0.95f, 0.55f));
            else if (rod.id == "rod_carbono") _feedbackManager.SetRodStyleColor(new Color(0.12f, 0.16f, 0.24f), new Color(0.35f, 0.72f, 1f));
            else if (rod.id == "rod_kayak") _feedbackManager.SetRodStyleColor(new Color(0.42f, 0.14f, 0.14f), new Color(1f, 0.76f, 0.24f));
            else _feedbackManager.SetRodStyleColor(new Color(0.45f, 0.30f, 0.18f), new Color(0.22f, 0.24f, 0.28f));

            // Audio ambiente & clima
            bool stormy = (_currentWeather == WeatherType.Tormenta);
            _feedbackManager.SetRainActive(stormy);
            _audioManager.PlayMusic("music_lofi_night", 0.24f);
            _audioManager.PlayAmbience(stormy ? "amb_storm_sea" : "amb_waves_calm", stormy ? 0.32f : 0.24f);
            _bossMusicPlaying = false;

            // Visibilidad de elementos por nivel
            bool isKayak = (loc == FishingLocation.AltaMar);
            _sonarPanel.gameObject.SetActive(isKayak);
            _underwaterSonarCone.gameObject.SetActive(isKayak);
            _rockHazardVisual.gameObject.SetActive(loc == FishingLocation.Espigon || loc == FishingLocation.Acantilados);
            _combatHudGroup.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(false);
            _castGaugeRoot.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _frenzyBanner.gameObject.SetActive(false);

            if (isKayak)
            {
                _kayakX = 0f;
                ClearSonarFishes();
                SpawnSonarFish(-220f, 0.42f, false);
                SpawnSonarFish(190f, 0.60f, false);
                SpawnSonarFish(410f, 0.76f, true);
                _sonarSpawnTimer = 2.8f;
            }

            _gameTimeHours = 21.0f;
            _isFrenzyActive = false;
            _nextFrenzyCheck = Random.Range(24f, 40f);
            _lightningTimer = Random.Range(5f, 11f);
            _brakeLevel = 0.50f;
            ResetFishingState();

            // Dialogo de bienvenida de Mateo la primera vez en Niveles 2, 3 o 4
            TriggerFirstVisitLevelDialog(loc);
        }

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
        // MAIN FISHING UPDATE LOOP
        // =====================================================================
        private void UpdateFishingLoop()
        {
            float dt = Time.deltaTime;

            // 1. Ciclo Horario Nocturno (21:00 -> 06:00 AM, ~6 minutos reales por noche completa)
            _gameTimeHours += dt * 0.028f;
            _feedbackManager.UpdateNightCycleTint(_gameTimeHours, _currentWeather == WeatherType.LunaLlena);

            // Al llegar a las 06:00 AM termina la noche al quedar en Idle (no corta un combate activo)
            if (_gameTimeHours >= 30.0f && _currentFishingState == FishingState.Idle)
            {
                _currentNightStats.endedByDawn = true;
                ShowDawnSummary(_currentNightStats);
                return;
            }

            // 2. Relampagos en tormenta
            if (_currentWeather == WeatherType.Tormenta)
            {
                _lightningTimer -= dt;
                if (_lightningTimer <= 0f)
                {
                    _lightningTimer = Random.Range(7f, 16f);
                    _feedbackManager.TriggerLightningFlash();
                    _audioManager.PlaySfx("sfx_thunder", 0.55f, Random.Range(0.88f, 1.08f));
                }
            }

            // 3. Disparador de Evento: Frenesi de Actividad (duplica picadas 60s)
            UpdateFrenzyEvent(dt);

            // 4. Controles globales de Freno (Rueda del raton o teclas W/S)
            float scroll = Input.mouseScrollDelta.y;
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) scroll = 1f;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) scroll = -1f;
            if (scroll != 0f)
            {
                _brakeLevel = Mathf.Clamp01(_brakeLevel + Mathf.Sign(scroll) * 0.08f);
            }

            // 5. Corte de emergencia (Clic Derecho)
            if (Input.GetMouseButtonDown(1) && _currentFishingState != FishingState.Idle && _currentFishingState != FishingState.Resolution)
            {
                CutLine();
                return;
            }

            // 6. Movimiento de Kayak en Idle (Nivel 4)
            if (_currentLocation == FishingLocation.AltaMar && _currentFishingState == FishingState.Idle)
            {
                float h = Input.GetAxisRaw("Horizontal");
                _kayakX = Mathf.Clamp(_kayakX + h * dt * 290f, -540f, 340f);
            }

            if (_rodJerkAnim > 0f) _rodJerkAnim = Mathf.Max(0f, _rodJerkAnim - dt * 65f);
            if (_jerkCooldown > 0f) _jerkCooldown -= dt;

            // 7. Maquina de Estados de Pesca
            switch (_currentFishingState)
            {
                case FishingState.Idle:
                    UpdateIdleState(dt);
                    break;
                case FishingState.WorkingLure:
                    UpdateWorkingLureState(dt);
                    break;
                case FishingState.WaitingBite:
                    UpdateWaitingBiteState(dt);
                    break;
                case FishingState.HookingWindow:
                    UpdateHookingWindowState(dt);
                    break;
                case FishingState.Fighting:
                    UpdateFightingState(dt);
                    break;
            }

            // 8. Actualizar Visuales, Sonda y HUD
            UpdateFishingVisuals(dt);
            UpdateSonar(dt);
            UpdateFishingHUD();
        }

        private void UpdateFrenzyEvent(float dt)
        {
            if (_isFrenzyActive)
            {
                _frenzyTimer -= dt;
                _frenzyBannerText.text = $"★ ¡FRENESÍ DE ACTIVIDAD! x2 ({Mathf.CeilToInt(_frenzyTimer)}s)";
                if (_frenzyTimer <= 0f)
                {
                    _isFrenzyActive = false;
                    _frenzyBanner.gameObject.SetActive(false);
                    _nextFrenzyCheck = Random.Range(45f, 75f);
                }
            }
            else
            {
                _nextFrenzyCheck -= dt;
                if (_nextFrenzyCheck <= 0f)
                {
                    _isFrenzyActive = true;
                    _frenzyTimer = 60f;
                    _frenzyBanner.gameObject.SetActive(true);
                    _audioManager.PlaySfx("sfx_bite_alert", 0.65f, 1.2f);
                    _feedbackManager.SpawnFloatingText("¡FRENESÍ DE ACTIVIDAD! (x2 PICADAS)", new Color(1f, 0.78f, 0.25f), new Vector2(0, 160), 40, 2.8f);
                }
            }
        }

        private bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void UpdateIdleState(float dt)
        {
            _audioManager.TargetTension = 0f;
            _audioManager.IsFishRunning = false;
            _feedbackManager.SetStarliteActive(false);
            _combatHudGroup.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _sonarHintText.gameObject.SetActive(_currentLocation == FishingLocation.AltaMar);

            RodData rod = _playerState.GetEquippedRodWithDurability();
            if (rod.durabilidadActual <= 0.1f)
            {
                _castGaugeRoot.gameObject.SetActive(false);
                _fishingLogText.text = "Tu caña está rota (0%). Pulsa 'Terminar Noche / Puerto' para repararla.";
                return;
            }

            BaitData bait = _playerState.GetEquippedBait();
            if (_playerState.GetBaitStock(bait.id) <= 0)
            {
                string alt = FindAvailableBaitForModality(GameCatalog.GetModalityForLocation(_currentLocation));
                if (!string.IsNullOrEmpty(alt))
                {
                    _playerState.equippedBaitId = alt;
                }
                else
                {
                    _castGaugeRoot.gameObject.SetActive(false);
                    _fishingLogText.text = $"Sin {bait.nombre} en la caja. Vuelve al Puerto para comprar más en la Lonja.";
                    return;
                }
            }

            if (Input.GetMouseButton(0) && !IsPointerOverUI())
            {
                _castHoldTime = Mathf.Clamp(_castHoldTime + dt * 62f, 0f, 100f);
                _castGaugeRoot.gameObject.SetActive(true);
                _castGaugeSlider.value = _castHoldTime;
                _castGaugeText.text = $"CARGANDO LANCE... {Mathf.RoundToInt(_castHoldTime)}%";
                _fishingLogText.text = "Suelta Clic Izquierdo para lanzar la caña";
            }
            else if (Input.GetMouseButtonUp(0) && _castHoldTime > 3f)
            {
                _castDistance = Mathf.Clamp(_castHoldTime, 18f, 100f);
                _castHoldTime = 0f;
                _castGaugeRoot.gameObject.SetActive(false);
                _sonarHintText.gameObject.SetActive(false);

                // Cebos naturales (Nivel 1) se consumen al lanzar; artificiales solo si parte/corta/engancha
                if (bait.esConsumible)
                {
                    _playerState.AddBaitStock(bait.id, -1);
                }

                _currentFishingState = FishingState.Casting;
                _audioManager.PlaySfx("sfx_cast", 0.78f, Random.Range(0.94f, 1.06f));
                _fishingLogText.text = $"Lanzando {bait.nombre} a {Mathf.RoundToInt(_castDistance)}m...";
                Invoke(nameof(FinishCast), 0.85f);
            }
            else
            {
                _castHoldTime = 0f;
                _castGaugeRoot.gameObject.SetActive(false);
            }
        }

        private void FinishCast()
        {
            _fishingPhysics.ResetTensionState();
            _ambushCheckTimer = 3.2f;
            _feedbackManager.SpawnSplashBurst(GetCastWaterTarget(), 9);

            // Seleccionar especie segun zona, cebo y sonda
            FishSpecies selected = PickSpeciesForCast(out bool sonarHit, out bool forcedBoss);
            LineData line = _playerState.GetEquippedLine();
            float hookBonus = _economyService.GetHookReflexBonus(_playerState);

            _currentFish = new FishAI(selected, _currentWeather, hookBonus, _isFrenzyActive, line.bonusPicada, !forcedBoss);

            if (forcedBoss)
            {
                _fishingLogText.text = "¡ALERTA EN SONDA! Firma gigantesca detectada bajo el kayak...";
                _currentFish.AccelerateBite(10f);
            }
            else if (sonarHit)
            {
                _fishingLogText.text = "¡Lance directo sobre banco de peces en sonda!";
                _currentFish.AccelerateBite(10f);
            }

            // Niveles 2 (Eging) y 3 (Spinning) usan fase activa de trabajo del senuelo!
            if (_currentLocation == FishingLocation.Espigon || _currentLocation == FishingLocation.Acantilados)
            {
                _currentFishingState = FishingState.WorkingLure;
                _lureDepth = 0.25f;
                _lureAttraction = 0f;
                _lureActionSpeed = 0f;
                _lureGaugeRoot.gameObject.SetActive(true);
                _feedbackManager.SetStarliteActive(true);
                _lureIndicatorImage.sprite = UIHelper.LoadSprite(_playerState.GetEquippedBait().spriteName, true);

                if (_currentLocation == FishingLocation.Espigon)
                {
                    _lureGaugeLabel.text = "EGING — PROFUNDIDAD DEL PAJARITO (¡NO TOQUES EL FONDO!)";
                    _lureActionHint.text = "Pulsa [E] o el botón TIRÓN con ritmo para elevar el señuelo y atraer cefalópodos";
                    _fishingLogText.text = "Da tirones rítmicos [E] antes de que el pajarito toque las rocas del fondo.";
                }
                else
                {
                    _lureGaugeLabel.text = "SPINNING — ACTIVIDAD DEL SEÑUELO";
                    _lureActionHint.text = "Mantén Clic Izquierdo para recoger y pulsa [E] para dar vida al paseante";
                    _fishingLogText.text = "Recoge activamente (Clic Izq) + tirones [E] para provocar ataques de depredadores.";
                }
            }
            else
            {
                _currentFishingState = FishingState.WaitingBite;
                _feedbackManager.SetStarliteActive(true);
                if (!forcedBoss && !sonarHit)
                {
                    _fishingLogText.text = $"Esperando picada a {Mathf.RoundToInt(_castDistance)}m... Vigila el starlite.";
                }
            }
        }

        private FishSpecies PickSpeciesForCast(out bool sonarHit, out bool forcedBoss)
        {
            sonarHit = false;
            forcedBoss = false;

            if (_currentLocation == FishingLocation.AltaMar)
            {
                foreach (var mark in _sonarFishes)
                {
                    if (Mathf.Abs(mark.x - _kayakX) < 120f)
                    {
                        sonarHit = true;
                        if (mark.isBoss)
                        {
                            forcedBoss = true;
                            return GameCatalog.GetSpecies("boss_atun");
                        }
                        return Random.value < 0.55f ? GameCatalog.GetSpecies("fish_bacoreta") : GameCatalog.GetSpecies("fish_serviola");
                    }
                }
            }

            var pool = GameCatalog.GetCommonSpeciesForLocation(_currentLocation);
            string eqBaitId = _playerState.equippedBaitId;

            // Ponderar especies que prefieren el cebo equipado
            var weighted = new List<FishSpecies>();
            foreach (var sp in pool)
            {
                weighted.Add(sp);
                if (sp.ceboPreferidoId == eqBaitId)
                {
                    weighted.Add(sp);
                    weighted.Add(sp);
                }
            }
            return weighted[Random.Range(0, weighted.Count)];
        }

        /// <summary>
        /// Nivel 2 (Eging: tirones ritmicos + peligro de enganche en fondo rocoso)
        /// y Nivel 3 (Spinning: recogida activa en movimiento para atraer depredadores).
        /// </summary>
        private void UpdateWorkingLureState(float dt)
        {
            _feedbackManager.UpdateStarlite(false, false);

            if (Input.GetKeyDown(KeyCode.E))
            {
                PerformRhythmicJerk();
            }

            if (_currentLocation == FishingLocation.Espigon)
            {
                // El pajarito se hunde hacia las rocas del fondo (0 = superficie, 1 = rocas)
                _lureDepth += dt * 0.21f;
                _lureGaugeSlider.value = Mathf.Clamp01(_lureDepth);
                _lureGaugeSlider.fillRect.GetComponent<Image>().color = _lureDepth > 0.78f
                    ? Color.Lerp(new Color(1f, 0.5f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                    : new Color(0.55f, 0.45f, 1f);

                // Si baja al 100%, se engancha en las rocas del espigon y se pierde el pajarito!
                if (_lureDepth >= 1.0f)
                {
                    _lureGaugeRoot.gameObject.SetActive(false);
                    LoseEquippedArtificialLure();
                    _audioManager.PlaySfx("sfx_line_snap", 0.75f, 0.85f);
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _fishingLogText.text = "¡ENGANCHE EN LAS ROCAS DEL FONDO! Perdiste el pajarito.";
                    _feedbackManager.SpawnFloatingText("¡ENGANCHE EN ROCA!", Color.red, new Vector2(0, 60));
                    EndFight();
                    return;
                }

                // Atrae cefalopodos cuando navega en media-agua (0.35 - 0.80)
                if (_lureDepth >= 0.30f && _lureDepth <= 0.82f)
                {
                    _lureAttraction += dt * (_isFrenzyActive ? 0.34f : 0.20f);
                }
            }
            else
            {
                // Nivel 3: Spinning (recogida activa con Clic Izquierdo + tirones E)
                bool reeling = Input.GetMouseButton(0) && !IsPointerOverUI();
                if (reeling)
                {
                    _lureActionSpeed = Mathf.MoveTowards(_lureActionSpeed, 1.0f, dt * 1.4f);
                    _castDistance = Mathf.Max(8f, _castDistance - dt * 5.2f);
                    _lureAttraction += dt * (_isFrenzyActive ? 0.46f : 0.27f);
                }
                else
                {
                    _lureActionSpeed = Mathf.MoveTowards(_lureActionSpeed, 0f, dt * 1.8f);
                }

                _lureGaugeSlider.value = Mathf.Clamp01(_lureAttraction);
                _lureGaugeSlider.fillRect.GetComponent<Image>().color = reeling
                    ? new Color(0.25f, 0.92f, 0.65f)
                    : new Color(0.45f, 0.55f, 0.70f);

                if (_castDistance <= 9f && _lureAttraction < 1.0f)
                {
                    _lureGaugeRoot.gameObject.SetActive(false);
                    _fishingLogText.text = "Recogiste el señuelo hasta la orilla sin picada. ¡Vuelve a lanzar!";
                    ResetFishingState();
                    return;
                }
            }

            if (_lureAttraction >= 1.0f)
            {
                _lureGaugeRoot.gameObject.SetActive(false);
                _currentFish.AccelerateBite(10f);
                _currentFish.Tick(0.3f); // Fuerza entrada en Bite
                EnterHookingWindow();
            }
        }

        private void PerformRhythmicJerk()
        {
            if (_currentFishingState != FishingState.WorkingLure || _jerkCooldown > 0f) return;
            _jerkCooldown = 0.35f;
            _rodJerkAnim = 24f;
            _audioManager.PlaySfx("sfx_jerk", 0.72f, Random.Range(0.95f, 1.15f));

            if (_currentLocation == FishingLocation.Espigon)
            {
                // Eleva el pajarito y da gran bonus de atraccion si se hace en zona optima
                bool sweetSpot = _lureDepth >= 0.42f && _lureDepth <= 0.85f;
                _lureDepth = Mathf.Max(0.12f, _lureDepth - 0.32f);
                _lureAttraction += sweetSpot ? 0.34f : 0.16f;
                _feedbackManager.SpawnFloatingText(sweetSpot ? "¡TIRÓN PERFECTO!" : "Tirón", sweetSpot ? new Color(0.75f, 0.55f, 1f) : Color.cyan, new Vector2(0, 60), 30, 1.0f);
            }
            else
            {
                _lureAttraction += 0.24f;
                _feedbackManager.SpawnFloatingText("¡PASEANTE VIVO!", new Color(0.35f, 1f, 0.78f), new Vector2(0, 60), 30, 1.0f);
            }
            _feedbackManager.SpawnSplashBurst(GetCastWaterTarget(), 5, new Color(0.65f, 0.92f, 1f, 0.75f));
        }

        private void UpdateWaitingBiteState(float dt)
        {
            var prev = _currentFish.CurrentState;
            _currentFish.Tick(dt);

            bool isNibbling = _currentFish.CurrentState == FishAI.FSMState.Nibbling;
            _feedbackManager.UpdateStarlite(isNibbling, false);

            if (isNibbling && prev != FishAI.FSMState.Nibbling)
            {
                _fishingLogText.text = "Algo está tanteando el cebo... ¡Espera a la picada franca!";
                _audioManager.PlaySfx("sfx_jerk", 0.32f, 1.35f);
            }

            // Si el jugador da tiron prematuro durante un toque de prueba
            if (isNibbling && Input.GetKeyDown(KeyCode.Space))
            {
                TryPerformHook();
                return;
            }

            if (_currentFish.CurrentState == FishAI.FSMState.Bite)
            {
                EnterHookingWindow();
            }
        }

        private void EnterHookingWindow()
        {
            _currentFishingState = FishingState.HookingWindow;
            _hookWindowRoot.gameObject.SetActive(true);
            _lastMouseY = Input.mousePosition.y;
            _audioManager.PlaySfx("sfx_bite_alert", 0.85f, _currentFish.Species.esJefe ? 0.82f : 1.08f);
            _feedbackManager.SpawnSplashBurst(GetCastWaterTarget(), 12);

            if (_currentFish.Species.esJefe)
            {
                _hookWarningText.text = "¡PICADA COLOSAL!\nPULSA [ESPACIO] YA";
                _feedbackManager.TriggerScreenShake(0.30f, 10f);
            }
            else
            {
                _hookWarningText.text = "¡PICADA!\nPULSA [ESPACIO] PARA CLAVAR";
            }
        }

        private void UpdateHookingWindowState(float dt)
        {
            _currentFish.Tick(dt);
            _feedbackManager.UpdateStarlite(false, true);
            _hookWindowTimerBar.value = _currentFish.BiteWindowProgress;

            // Permite clavar con ESPACIO o tirón seco del raton hacia atras (GDD Sec 10.4)
            float mouseDeltaY = Input.mousePosition.y - _lastMouseY;
            _lastMouseY = Input.mousePosition.y;
            bool mouseWhip = Input.GetMouseButton(0) && mouseDeltaY > 42f;

            if (Input.GetKeyDown(KeyCode.Space) || mouseWhip)
            {
                TryPerformHook();
            }
            else if (_currentFish.CurrentState == FishAI.FSMState.Resolved)
            {
                _hookWindowRoot.gameObject.SetActive(false);
                _fishingLogText.text = "¡Se escapó por no clavar a tiempo!";
                _economyService.HandleEscapeOrBreak(_playerState);
                _currentFishingState = FishingState.Resolution;
                _feedbackManager.SetStarliteActive(false);
                Invoke(nameof(ResetFishingState), 1.8f);
            }
        }

        private void TryPerformHook()
        {
            _hookWindowRoot.gameObject.SetActive(false);
            if (_currentFish.TryHook(out HookQuality quality))
            {
                _currentFishingState = FishingState.Fighting;
                _combatHudGroup.gameObject.SetActive(true);
                _fishDistance = _castDistance;
                _feedbackManager.SetStarliteActive(false);
                _rodJerkAnim = 30f;

                _fishVisualImage.sprite = UIHelper.LoadSprite(_currentFish.Species.spriteName, true);
                _egingTearMarker.gameObject.SetActive(_currentFish.Species.esCefalopodo);
                _kayakBalanceRoot.gameObject.SetActive(_currentLocation == FishingLocation.AltaMar);
                _rockWarningBarRoot.gameObject.SetActive(false);

                string qText = quality == HookQuality.Perfect ? "¡CLAVADO PERFECTO!" : (quality == HookQuality.Good ? "¡BIEN CLAVADO!" : "¡MAL ENGANCHADO — CUIDADO!");
                Color qCol = quality == HookQuality.Perfect ? new Color(1f, 0.90f, 0.25f) : (quality == HookQuality.Good ? Color.cyan : new Color(1f, 0.50f, 0.35f));
                _feedbackManager.SpawnFloatingText(qText, qCol, new Vector2(0, 130), 46);
                _feedbackManager.SpawnSplashBurst(GetCastWaterTarget(), 14);

                if (_currentFish.Species.esJefe)
                {
                    _audioManager.PlaySfx("sfx_boss_fanfare", 0.88f, 1.0f);
                    _audioManager.PlayMusic("music_boss_tension", 0.30f);
                    _bossMusicPlaying = true;
                    _feedbackManager.TriggerScreenShake(0.45f, 14f);
                    _feedbackManager.SpawnFloatingText($"★ ¡REY DE LA NOCHE: {_currentFish.Species.nombre.ToUpperInvariant()}! ★", new Color(1f, 0.78f, 0.22f), new Vector2(0, 210), 40, 3.2f);
                }
                else
                {
                    _audioManager.PlaySfx("sfx_hook_perfect", 0.80f, quality == HookQuality.Perfect ? 1.05f : 0.90f);
                }

                _fishingLogText.text = $"¡En combate: {_currentFish.Species.nombre}! Recoge (Clic Izq) y regula el freno (Rueda / W-S).";
            }
            else
            {
                _fishingLogText.text = "¡Tiraste demasiado pronto y espantaste al pez!";
                _economyService.HandleEscapeOrBreak(_playerState);
                _currentFishingState = FishingState.Resolution;
                _feedbackManager.SetStarliteActive(false);
                Invoke(nameof(ResetFishingState), 1.8f);
            }
        }

        private void UpdateFightingState(float dt)
        {
            var prevState = _currentFish.CurrentState;
            _currentFish.Tick(dt);

            if (_currentFish.CurrentState == FishAI.FSMState.Resolved && _currentFish.CurrentResolution == FishAI.Resolution.Escaped)
            {
                _fishingLogText.text = "¡El anzuelo estaba mal clavado y el pez se soltó!";
                _economyService.HandleEscapeOrBreak(_playerState);
                _feedbackManager.SpawnFloatingText("¡SE SOLTÓ!", new Color(1f, 0.55f, 0.30f), Vector2.zero);
                EndFight();
                return;
            }

            // Efecto de salto de La Llampuga Dorada / Anjova
            if (_currentFish.CurrentState == FishAI.FSMState.Fighting_Jump && prevState != FishAI.FSMState.Fighting_Jump)
            {
                _audioManager.PlaySfx("sfx_splash_jump", 0.85f, 1.05f);
                _feedbackManager.SpawnSplashBurst(_fishVisualRect.anchoredPosition, 16);
                _feedbackManager.SpawnFloatingText("¡SALTO ACROBÁTICO!", new Color(1f, 0.90f, 0.30f), new Vector2(0, 120), 38, 1.4f);
            }

            // Interaccion Depredador-Presa en Niveles 3 y 4!
            if ((_currentLocation == FishingLocation.Acantilados || _currentLocation == FishingLocation.AltaMar) && !_currentFish.Species.esJefe)
            {
                _ambushCheckTimer -= dt;
                if (_ambushCheckTimer <= 0f && _fishDistance < _castDistance * 0.65f)
                {
                    if (_currentFish.TryPredatorAmbush(_currentLocation))
                    {
                        _fishVisualImage.sprite = UIHelper.LoadSprite(_currentFish.Species.spriteName, true);
                        _fishDistance += 26f;
                        _audioManager.PlaySfx("sfx_boss_fanfare", 0.90f, 1.0f);
                        _audioManager.PlayMusic("music_boss_tension", 0.30f);
                        _bossMusicPlaying = true;
                        _feedbackManager.TriggerScreenShake(0.50f, 16f);
                        _feedbackManager.SpawnSplashBurst(_fishVisualRect.anchoredPosition, 20, new Color(1f, 0.85f, 0.5f));
                        _feedbackManager.SpawnFloatingText($"¡EMBOSCADA! ¡UN {_currentFish.Species.nombre.ToUpperInvariant()} ATACÓ TU PRESA!", new Color(1f, 0.38f, 0.25f), new Vector2(0, 160), 38, 3.2f);
                        _fishingLogText.text = $"¡Depredador al ataque! Ahora luchas contra {_currentFish.Species.nombre}.";
                    }
                    _ambushCheckTimer = 999f;
                }
            }

            // Fisicas de Tension (Formula GDD + Carrete + Linea)
            RodData rod = _playerState.GetEquippedRodWithDurability();
            ReelData reel = _playerState.GetEquippedReel();
            LineData line = _playerState.GetEquippedLine();

            float elasticidadTotal = rod.elasticidad + line.elasticidadBonus + reel.suavidad;
            float potenciaEfectiva = rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult;

            float fishPull = _currentFish.GetCurrentPullForce(Time.time);
            bool playerReeling = Input.GetMouseButton(0) && !IsPointerOverUI();
            float playerPull = playerReeling ? 22f : 0f;

            _currentTension = _fishingPhysics.CalculateTension(fishPull, _brakeLevel, playerPull, elasticidadTotal);
            float tensionPct = _currentTension / Mathf.Max(1f, potenciaEfectiva);

            _audioManager.TargetTension = Mathf.Clamp01(tensionPct);
            _audioManager.IsFishRunning = (tensionPct > 0.65f || (_currentFish.CurrentState == FishAI.FSMState.Fighting_Run && fishPull > playerPull));
            _feedbackManager.UpdateTensionFeedback(tensionPct, _currentFish.Species.esCefalopodo && _fishingPhysics.TentacleDangerProgress > 0.20f);

            var tensionResult = _fishingPhysics.EvaluateTension(
                _currentTension, rod.accionPotencia, potenciaEfectiva, _brakeLevel,
                _currentFish.Species.esCefalopodo, _currentFish.Species.esJefe, dt);

            // 1. Rotura de sedal
            if (tensionResult == FishingPhysics.TensionState.LineBroken)
            {
                _currentNightStats.linesBroken++;
                LoseEquippedArtificialLure();
                _audioManager.PlaySfx("sfx_line_snap", 0.90f, 1.0f);
                _feedbackManager.TriggerScreenShake(0.30f, 12f);
                _fishingLogText.text = "¡Sedal roto por exceso de tensión (>100%)!";
                _economyService.HandleEscapeOrBreak(_playerState);
                _feedbackManager.SpawnFloatingText("¡SEDAL ROTO!", Color.red, Vector2.zero);
                EndFight();
                return;
            }
            // 2. Rotura de cana (Freno ~100% + Tension >= 150%)
            if (tensionResult == FishingPhysics.TensionState.RodBroken)
            {
                _currentNightStats.rodsBroken++;
                _playerState.SetRodDurability(rod.id, 0f);
                if (rod.costeReparacion >= 50f) _brokeExpensiveRodPending = true;
                LoseEquippedArtificialLure();
                _audioManager.PlaySfx("sfx_rod_break", 0.95f, 1.0f);
                _feedbackManager.TriggerScreenShake(0.50f, 18f);
                _fishingLogText.text = "¡CAÑA PARTIDA EN DOS! Bloqueaste el freno ante un pez superior.";
                _economyService.HandleEscapeOrBreak(_playerState);
                _feedbackManager.SpawnFloatingText("¡CAÑA PARTIDA!", Color.red, Vector2.zero, 56);
                EndFight();
                return;
            }
            // 3. Desgarro de tentaculos (Nivel 2 Eging)
            if (tensionResult == FishingPhysics.TensionState.TentacleTorn)
            {
                _audioManager.PlaySfx("sfx_line_snap", 0.72f, 1.25f);
                _fishingLogText.text = "¡Tiraste demasiado fuerte y desgarraste los tentáculos! El cefalópodo escapó.";
                _economyService.HandleEscapeOrBreak(_playerState);
                _feedbackManager.SpawnFloatingText("¡TENTÁCULOS DESGARRADOS!", new Color(0.95f, 0.35f, 1f), Vector2.zero);
                EndFight();
                return;
            }
            // 4. Desgaste acelerado en Zona Critica (76%-99%)
            if (tensionResult == FishingPhysics.TensionState.Degrading)
            {
                float wear = dt * (rod.modalidadOptima == _currentFish.Species.modalidad ? 4.2f : 6.8f);
                _playerState.SetRodDurability(rod.id, rod.durabilidadActual - wear);
            }

            // 5. Colision con Rocas Sumergidas (Niveles 2 y 3)
            if (_currentLocation == FishingLocation.Espigon || _currentLocation == FishingLocation.Acantilados)
            {
                float rockLimit = _currentLocation == FishingLocation.Acantilados ? 68f : 78f;
                bool inRocks = _fishDistance > rockLimit;
                bool cutByRock = _fishingPhysics.UpdateRockCollision(inRocks, line.resistenciaRoce, dt);
                _rockWarningBarRoot.gameObject.SetActive(inRocks || _fishingPhysics.RockAbrasion > 0.05f);
                _rockWarningBar.value = _fishingPhysics.RockAbrasion;
                if (_rockHazardImage != null)
                {
                    _rockHazardImage.color = inRocks
                        ? Color.Lerp(new Color(0.45f, 0.06f, 0.06f, 0.8f), new Color(0.85f, 0.14f, 0.14f, 0.9f), Mathf.PingPong(Time.time * 12f, 1f))
                        : new Color(0.06f, 0.09f, 0.14f, 0.65f);
                }
                if (cutByRock)
                {
                    _currentNightStats.linesBroken++;
                    LoseEquippedArtificialLure();
                    _audioManager.PlaySfx("sfx_line_snap", 0.90f, 0.88f);
                    _fishingLogText.text = "¡ROCE CON ROCAS AFILADAS! El sedal se cortó contra el fondo. (Usa Fluorocarbono)";
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _feedbackManager.SpawnFloatingText("¡CORTADO POR ROCAS!", Color.red, Vector2.zero);
                    EndFight();
                    return;
                }
            }

            // 6. Estabilidad del Kayak (Nivel 4 — Vuelco)
            if (_currentLocation == FishingLocation.AltaMar)
            {
                float playerBalance = Input.GetAxisRaw("Horizontal"); // A/D contrapesa!
                float latPull = (_currentFish.CurrentState == FishAI.FSMState.Fighting_Tired ? 0.15f : 1.0f)
                                * (_currentFish.Species.fuerzaBase / 115f)
                                * _currentFish.LateralDirection;
                bool capsized = _fishingPhysics.UpdateKayakStability(
                    latPull, _brakeLevel, playerBalance,
                    _economyService.GetKayakStabilityBonus(_playerState),
                    _currentWeather == WeatherType.Tormenta, dt);

                // Arrastra ligeramente el kayak durante la lucha con gigantes!
                _kayakX = Mathf.Clamp(_kayakX + latPull * dt * 22f, -540f, 340f);

                _kayakBalanceSlider.value = Mathf.Clamp01(0.5f + _fishingPhysics.KayakTilt * 0.5f);
                bool dangerTilt = Mathf.Abs(_fishingPhysics.KayakTilt) > 0.62f;
                _kayakBalanceSlider.fillRect.GetComponent<Image>().color = dangerTilt
                    ? Color.Lerp(new Color(1f, 0.55f, 0f), Color.red, Mathf.PingPong(Time.time * 14f, 1f))
                    : new Color(0.32f, 0.95f, 0.72f);
                _kayakBalanceText.text = dangerTilt
                    ? (_fishingPhysics.KayakTilt > 0 ? "⚠ ¡VUELCO A DERECHA! PULSA [A] O AFLOJA FRENO" : "⚠ ¡VUELCO A IZQUIERDA! PULSA [D] O AFLOJA FRENO")
                    : "ESTABILIDAD KAYAK [CONTRAPESA CON A / D]";

                if (capsized)
                {
                    _currentNightStats.capsized = true;
                    _audioManager.PlaySfx("sfx_splash_jump", 1.0f, 0.72f);
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _feedbackManager.TriggerScreenShake(0.60f, 20f);
                    _feedbackManager.SpawnFloatingText("¡EL KAYAK HA VOLCADO!", Color.red, Vector2.zero, 54);
                    // Penalizacion GDD: pierde el bote de la noche y regresa al Resumen
                    int lostHaul = Mathf.Min(_playerState.dinero, _currentNightStats.moneyEarned);
                    _playerState.dinero -= lostHaul;
                    _currentNightStats.moneyEarned = 0;
                    _currentNightStats.caughtSummary.Clear();
                    Invoke(nameof(FinishAfterCapsize), 2.0f);
                    _currentFishingState = FishingState.Resolution;
                    _combatHudGroup.gameObject.SetActive(false);
                    return;
                }
            }

            // 7. Avance / Retroceso del pez
            bool optimalZone = tensionPct < 0.75f;
            if (optimalZone && playerReeling)
            {
                float reelSpeed = reel.velocidadRecogida;
                if (_currentFish.CurrentState == FishAI.FSMState.Fighting_Tired) reelSpeed *= 1.45f;
                _fishDistance -= dt * reelSpeed;
                _currentFish.DrainStamina(dt * 16f);
            }
            else if (fishPull > playerPull && _brakeLevel < 0.85f)
            {
                float runAway = (_currentFish.Species.fuerzaBase / 32f) * (1.15f - _brakeLevel);
                _fishDistance += dt * Mathf.Clamp(runAway, 2.2f, 9.5f);
            }

            // 8. Captura o vaciado de bobina
            if (_fishDistance <= 0f)
            {
                CompleteCapture();
            }
            else if (_fishDistance > reel.capacidadHilo)
            {
                _audioManager.PlaySfx("sfx_line_snap", 0.75f, 0.85f);
                _fishingLogText.text = $"El pez vació los {Mathf.RoundToInt(reel.capacidadHilo)}m de tu carrete. ¡Se escapó!";
                _economyService.HandleEscapeOrBreak(_playerState);
                _feedbackManager.SpawnFloatingText("¡BOBINA VACIADA!", new Color(1f, 0.55f, 0.25f), Vector2.zero);
                EndFight();
            }
        }

        private void CompleteCapture()
        {
            float weight = Random.Range(_currentFish.Species.pesoMin, _currentFish.Species.pesoMax) * _currentFish.WeightMultiplier;
            var res = _economyService.SellCapture(_playerState, _currentFish.Species, weight, _currentNightStats);
            SaveService.Save(_playerState);

            _audioManager.PlaySfx("sfx_catch_fanfare", 0.90f, _currentFish.Species.esJefe ? 0.92f : 1.05f);
            _feedbackManager.SpawnSplashBurst(_fishVisualRect.anchoredPosition, 18, new Color(0.55f, 1f, 0.85f));

            string prefix = _currentFish.Species.esJefe ? "★ ¡REY CAPTURADO: " : "¡Capturado: ";
            string tag = res.isNewSpecies ? " [¡NUEVA ESPECIE!]" : (res.isNewRecord ? " [¡NUEVO RÉCORD!]" : "");
            _fishingLogText.text = $"{prefix}{_currentFish.Species.nombre} ({weight:F2} kg){tag} — +€{res.moneyEarned}";

            _feedbackManager.SpawnFloatingText($"+€{res.moneyEarned}  (Racha x{_playerState.multiplicadorRacha:F1})", new Color(0.32f, 1f, 0.52f), new Vector2(0, 75), 48, 2.8f);
            if (res.isNewSpecies)
            {
                _feedbackManager.SpawnFloatingText("★ REGISTRADO EN EL CUADERNO ★", new Color(1f, 0.88f, 0.35f), new Vector2(0, 155), 34, 2.8f);
            }
            if (res.isFirstBossKill && _currentFish.Species.id == "boss_atun")
            {
                _epiloguePending = true;
                _feedbackManager.SpawnFloatingText("★ ¡MAESTRO DE LA COSTA — MURO DE HONOR DESBLOQUEADO! ★", new Color(1f, 0.90f, 0.25f), new Vector2(0, 225), 36, 3.6f);
            }

            EndFight();
        }

        private void LoseEquippedArtificialLure()
        {
            BaitData b = _playerState.GetEquippedBait();
            if (b.esArtificial && _playerState.GetBaitStock(b.id) > 0)
            {
                _playerState.AddBaitStock(b.id, -1);
            }
        }

        private void FinishAfterCapsize()
        {
            ShowDawnSummary(_currentNightStats);
        }

        private void EndFight()
        {
            _currentFishingState = FishingState.Resolution;
            _combatHudGroup.gameObject.SetActive(false);
            _lureGaugeRoot.gameObject.SetActive(false);
            _hookWindowRoot.gameObject.SetActive(false);
            _feedbackManager.ResetTensionFeedback();
            _audioManager.TargetTension = 0f;
            _audioManager.IsFishRunning = false;

            if (_bossMusicPlaying)
            {
                _bossMusicPlaying = false;
                _audioManager.PlayMusic("music_lofi_night", 0.24f);
            }

            SaveService.Save(_playerState);
            Invoke(nameof(ResetFishingState), 2.3f);
        }

        private void CutLine()
        {
            if (_currentFishingState == FishingState.Idle || _currentFishingState == FishingState.Resolution) return;
            CancelInvoke(nameof(FinishCast));
            LoseEquippedArtificialLure();
            _audioManager.PlaySfx("sfx_cut_line", 0.88f, 1.0f);
            _economyService.HandleEscapeOrBreak(_playerState);
            _fishingLogText.text = "Cortaste el sedal. Sacrificaste la racha y el señuelo, pero salvaste tu caña.";
            _feedbackManager.SpawnFloatingText("SEDAL CORTADO", new Color(1f, 0.65f, 0.22f), Vector2.zero);
            EndFight();
        }

        private void ResetFishingState()
        {
            _currentFishingState = FishingState.Idle;
            _castHoldTime = 0f;
            _fishingPhysics.ResetTensionState();
            _rockWarningBarRoot.gameObject.SetActive(false);

            RodData rod = _playerState.GetEquippedRodWithDurability();
            if (rod.durabilidadActual <= 0.1f)
            {
                _fishingLogText.text = "Tu caña está rota. Vuelve al puerto a repararla.";
            }
            else
            {
                _fishingLogText.text = $"[{GameCatalog.GetLocationShortName(_currentLocation)}] Mantén Clic Izquierdo para cargar y lanzar.";
            }
        }

        private void EndNightManually()
        {
            CancelInvoke();
            if (_currentNightStats != null && (_currentNightStats.totalCaptures > 0 || _currentNightStats.linesBroken > 0 || _currentNightStats.rodsBroken > 0))
            {
                _currentNightStats.endedByDawn = false;
                ShowDawnSummary(_currentNightStats);
            }
            else
            {
                ShowPortScreen();
            }
        }

        // =====================================================================
        // VISUAL STAGE & ANIMATION UPDATES
        // =====================================================================
        private Vector2 GetCastWaterTarget()
        {
            float castNorm = Mathf.InverseLerp(18f, 100f, _castDistance);
            if (_currentLocation == FishingLocation.AltaMar)
            {
                float tx = Mathf.Clamp(_kayakX - Mathf.Lerp(120f, 340f, castNorm), -820f, 440f);
                return new Vector2(tx, -210f);
            }
            if (_currentLocation == FishingLocation.Espigon)
            {
                return new Vector2(Mathf.Lerp(-120f, -740f, castNorm), Mathf.Lerp(-180f, -65f, castNorm));
            }
            if (_currentLocation == FishingLocation.Acantilados)
            {
                return new Vector2(Mathf.Lerp(-180f, -760f, castNorm), Mathf.Lerp(-210f, -90f, castNorm));
            }
            // Playa
            float bx = Mathf.Lerp(-170f, -760f, castNorm);
            float by = Mathf.Lerp(-55f, 35f, castNorm);
            float shoreSafe = (-105f + 0.28f * bx) + 45f;
            return new Vector2(bx, Mathf.Clamp(by, shoreSafe, 52f));
        }

        private void UpdateFishingVisuals(float dt)
        {
            float wave = Mathf.Sin(Time.time * 2.4f) * 6f;
            Vector2 rodBase;
            float rodLen;
            float baseAngle;

            if (_currentLocation == FishingLocation.AltaMar)
            {
                _kayakVisualRect.gameObject.SetActive(true);
                _playerVisualRect.gameObject.SetActive(false);

                float kayakY = -125f + Mathf.Sin(Time.time * 2.8f) * 8f;
                float tiltDeg = Mathf.Sin(Time.time * 2.2f) * 3.5f - (_fishingPhysics.KayakTilt * 24f);
                _kayakVisualRect.anchoredPosition = new Vector2(_kayakX, kayakY);
                _kayakVisualRect.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

                _underwaterSonarCone.anchoredPosition = new Vector2(_kayakX - 24f, kayakY - 45f);

                rodBase = new Vector2(_kayakX - 30f, kayakY + 26f);
                rodLen = 240f;
                baseAngle = 140f; // Apunta arriba-izquierda hacia el mar
            }
            else
            {
                _kayakVisualRect.gameObject.SetActive(false);
                _playerVisualRect.gameObject.SetActive(true);

                // Posicion natural del pescador en cada escenario
                Vector2 playerPos;
                if (_currentLocation == FishingLocation.Espigon) playerPos = new Vector2(455f, -315f);
                else if (_currentLocation == FishingLocation.Acantilados) playerPos = new Vector2(475f, -210f);
                else playerPos = new Vector2(440f, -350f);

                _playerVisualRect.anchoredPosition = playerPos;
                // Manos del pescador (izq del pecho)
                rodBase = playerPos + new Vector2(-46f, 168f);
                rodLen = 310f;
                baseAngle = 136f;
            }

            // Curvatura parabolica de la cana (0 = recta, +1 = muy combada por tension, -0.5 = cargando atras)
            float bend = 0.08f;
            if (_currentFishingState == FishingState.Idle && _castHoldTime > 0f)
            {
                bend = Mathf.Lerp(0.05f, -0.58f, _castHoldTime / 100f);
                baseAngle = Mathf.Lerp(baseAngle, 72f, _castHoldTime / 100f);
            }
            else if (_currentFishingState == FishingState.Fighting)
            {
                RodData rod = _playerState.GetEquippedRodWithDurability();
                ReelData reel = _playerState.GetEquippedReel();
                LineData line = _playerState.GetEquippedLine();
                float cap = Mathf.Max(1f, rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult);
                float tPct = Mathf.Clamp01(_currentTension / cap);
                bend = Mathf.Lerp(0.20f, 1.05f, tPct) + Mathf.Sin(Time.time * 18f) * 0.05f * tPct;
            }
            else if (_currentFishingState == FishingState.HookingWindow)
            {
                bend = 0.35f + Mathf.Sin(Time.time * 26f) * 0.12f;
            }

            _feedbackManager.UpdateCurvedRod(rodBase, rodLen, baseAngle, bend, -_rodJerkAnim);
            Vector2 rodTip = _feedbackManager.CurrentRodTipLocal;

            // Pez visible durante el combate
            if (_currentFishingState == FishingState.Fighting && _currentFish != null)
            {
                _fishVisualRect.gameObject.SetActive(true);
                _lureIndicatorRect.gameObject.SetActive(false);

                float norm = Mathf.Clamp01(_fishDistance / 105f);
                Vector2 fishPos;
                if (_currentLocation == FishingLocation.AltaMar)
                {
                    float fx = Mathf.Clamp(Mathf.Lerp(_kayakX - 110f, _kayakX - 420f, norm), -820f, 440f);
                    float fy = Mathf.Lerp(-215f, -355f, norm) + Mathf.Sin(Time.time * 7.5f) * 12f;
                    fishPos = new Vector2(fx, fy);
                }
                else
                {
                    Vector2 farTarget = GetCastWaterTarget();
                    Vector2 nearShore = (_currentLocation == FishingLocation.Playa) ? new Vector2(-120f, -68f) : new Vector2(-95f, -195f);
                    fishPos = Vector2.Lerp(nearShore, farTarget, norm) + new Vector2(0f, Mathf.Sin(Time.time * 7.5f) * 10f);
                }

                // Salto fuera del agua (Llampuga Dorada / Anjova)
                float jumpArc = _currentFish.JumpHeightNormalized * 175f;
                fishPos.y += jumpArc;
                _fishVisualRect.anchoredPosition = fishPos;
                _fishVisualRect.localRotation = Quaternion.Euler(0f, 0f, _currentFish.JumpHeightNormalized * 32f * Mathf.Sign(Mathf.Sin(Time.time * 5f)));

                float baseScale = _currentFish.Species.esJefe ? 1.55f : 1.0f;
                _fishVisualRect.localScale = Vector3.one * baseScale;
                _fishVisualImage.color = (_currentFish.Species.id == "boss_calamar")
                    ? Color.Lerp(Color.white, new Color(0.55f, 0.95f, 1f), Mathf.PingPong(Time.time * 4f, 1f))
                    : Color.white;
            }
            else
            {
                _fishVisualRect.gameObject.SetActive(false);
            }

            // Sedal, senuelo y onda en el agua
            bool lineActive = _currentFishingState == FishingState.WorkingLure ||
                              _currentFishingState == FishingState.WaitingBite ||
                              _currentFishingState == FishingState.HookingWindow ||
                              _currentFishingState == FishingState.Fighting;

            if (lineActive)
            {
                _lineRect.gameObject.SetActive(true);
                Vector2 target;
                if (_currentFishingState == FishingState.Fighting)
                {
                    target = _fishVisualRect.anchoredPosition;
                    _waterRipple.gameObject.SetActive(_currentFish.JumpHeightNormalized < 0.1f);
                    _waterRipple.anchoredPosition = target + new Vector2(0f, -18f);
                    float p = 1.2f + Mathf.Sin(Time.time * 14f) * 0.35f;
                    _waterRipple.localScale = new Vector3(p, 1f, 1f);
                }
                else
                {
                    target = GetCastWaterTarget() + new Vector2(0f, wave * 0.5f);
                    if (_currentFishingState == FishingState.WorkingLure)
                    {
                        float sinkOffset = (_currentLocation == FishingLocation.Espigon) ? (-_lureDepth * 140f) : 0f;
                        target.y += sinkOffset;
                        _lureIndicatorRect.gameObject.SetActive(true);
                        _lureIndicatorRect.anchoredPosition = target;
                    }
                    else
                    {
                        _lureIndicatorRect.gameObject.SetActive(false);
                    }
                    _waterRipple.gameObject.SetActive(true);
                    _waterRipple.anchoredPosition = new Vector2(target.x, GetCastWaterTarget().y + wave * 0.4f);
                    float rScale = (_currentFishingState == FishingState.HookingWindow)
                        ? (1.6f + Mathf.Sin(Time.time * 24f) * 0.5f)
                        : (0.9f + Mathf.Sin(Time.time * 3f) * 0.15f);
                    _waterRipple.localScale = new Vector3(rScale, 1f, 1f);
                }

                Vector2 dir = target - rodTip;
                float dist = dir.magnitude;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                _lineRect.anchoredPosition = rodTip;
                _lineRect.sizeDelta = new Vector2(dist, _currentFishingState == FishingState.Fighting ? 3.2f : 2.2f);
                _lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);

                // Brillo del sedal segun tension
                if (_currentFishingState == FishingState.Fighting)
                {
                    float tNorm = Mathf.Clamp01(_currentTension / Mathf.Max(1f, _playerState.GetEquippedRodWithDurability().accionPotencia));
                    _lineImage.color = Color.Lerp(new Color(0.50f, 0.96f, 1f, 0.92f), new Color(1f, 0.35f, 0.25f, 1f), tNorm);
                }
                else
                {
                    _lineImage.color = new Color(0.55f, 0.96f, 1f, 0.85f);
                }
            }
            else
            {
                _lineRect.gameObject.SetActive(false);
                _waterRipple.gameObject.SetActive(false);
                _lureIndicatorRect.gameObject.SetActive(false);
            }
        }

        // =====================================================================
        // LEVEL 4 CIRCULAR SONAR / RADAR
        // =====================================================================
        private void ClearSonarFishes()
        {
            foreach (var f in _sonarFishes)
            {
                if (f.rect != null) Destroy(f.rect.gameObject);
            }
            _sonarFishes.Clear();
        }

        private void SpawnSonarFish(float worldX, float depth, bool isBoss)
        {
            RectTransform mark = UIHelper.CreateCenteredSprite("SonarBlip", _sonarGrid, UIHelper.GetCircleSprite(),
                isBoss ? new Vector2(22f, 22f) : new Vector2(13f, 13f), new Vector2(0.5f, 0.5f));
            mark.GetComponent<Image>().color = isBoss ? new Color(1f, 0.22f, 0.22f, 0.95f) : new Color(0.28f, 1f, 0.45f, 0.90f);

            _sonarFishes.Add(new SonarFish
            {
                x = worldX,
                depth = Mathf.Clamp(depth, 0.18f, 0.82f),
                isBoss = isBoss,
                rect = mark
            });
        }

        private void UpdateSonar(float dt)
        {
            if (_currentLocation != FishingLocation.AltaMar) return;

            // Barrido rotatorio del radar + ping acustico suave
            _sonarSweepAngle = (_sonarSweepAngle - dt * 110f) % 360f;
            if (_sonarSweepNeedle != null)
            {
                _sonarSweepNeedle.localRotation = Quaternion.Euler(0f, 0f, _sonarSweepAngle);
            }

            _sonarPingTimer -= dt;
            if (_sonarPingTimer <= 0f)
            {
                _sonarPingTimer = 3.2f;
                if (_currentFishingState == FishingState.Idle)
                {
                    _audioManager.PlaySfx("sfx_sonar_ping", 0.22f, 1.0f);
                }
            }

            _sonarSpawnTimer -= dt;
            if (_sonarSpawnTimer <= 0f && _sonarFishes.Count < 7)
            {
                bool isBoss = Random.value < 0.24f;
                SpawnSonarFish(_kayakX + Random.Range(240f, 680f), Random.Range(0.22f, 0.80f), isBoss);
                _sonarSpawnTimer = Random.Range(2.4f, 4.2f);
            }

            float gridW = _sonarGrid.rect.width;
            float gridH = _sonarGrid.rect.height;
            if (gridW <= 1f || gridH <= 1f) return;

            float halfRange = 760f;
            float radius = gridW * 0.48f;
            for (int i = _sonarFishes.Count - 1; i >= 0; i--)
            {
                var f = _sonarFishes[i];
                f.x -= dt * 26f;

                float relX = f.x - _kayakX;
                if (relX < -1200f)
                {
                    if (f.rect != null) Destroy(f.rect.gameObject);
                    _sonarFishes.RemoveAt(i);
                    continue;
                }

                float px = (relX / halfRange) * radius;
                float py = (0.5f - f.depth) * (gridH * 0.88f);
                if (px * px + py * py <= radius * radius)
                {
                    f.rect.gameObject.SetActive(true);
                    f.rect.anchoredPosition = new Vector2(px, py);
                    if (f.isBoss)
                    {
                        float pulse = 1.0f + Mathf.Sin(Time.time * 8f) * 0.25f;
                        f.rect.localScale = Vector3.one * pulse;
                    }
                }
                else
                {
                    f.rect.gameObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // HUD REFRESH
        // =====================================================================
        private void UpdateFishingHUD()
        {
            int h = Mathf.FloorToInt(_gameTimeHours) % 24;
            int m = Mathf.FloorToInt((_gameTimeHours % 1f) * 60f);
            string ampm = h >= 12 ? "PM" : "AM";
            int h12 = h % 12;
            if (h12 == 0) h12 = 12;
            _clockText.text = $"{h12:00}:{m:00} {ampm}";

            string wLabel;
            switch (_currentWeather)
            {
                case WeatherType.LunaLlena: wLabel = "Luna Llena (+25% Agr.)"; break;
                case WeatherType.CambioMarea: wLabel = "Cambio Marea (+25% Agr.)"; break;
                case WeatherType.Tormenta: wLabel = "Tormenta (+25% Agr.)"; break;
                default: wLabel = "Noche Despejada"; break;
            }
            _weatherText.text = $"{wLabel} • N#{_playerState.nochesJugadas}";

            _moneyText.text = $"€{_playerState.dinero}";
            _multiplierText.text = $"RACHA x{_playerState.multiplicadorRacha:F1}";
            float streakGlow = Mathf.InverseLerp(1f, 5f, _playerState.multiplicadorRacha);
            _streakBadge.GetComponent<Image>().color = Color.Lerp(new Color(0.10f, 0.16f, 0.26f, 0.9f), new Color(0.52f, 0.14f, 0.04f, 0.96f), streakGlow);

            RodData rod = _playerState.GetEquippedRodWithDurability();
            float dur = rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax);
            _durabilityText.text = $"{rod.nombre}: {Mathf.RoundToInt(dur * 100)}%";
            Color durCol = dur > 0.5f ? new Color(0.28f, 0.95f, 0.48f) : (dur > 0.22f ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.30f, 0.28f));
            _durabilityText.color = durCol;
            _durabilityMiniBar.value = dur;
            _durabilityMiniBar.fillRect.GetComponent<Image>().color = durCol;

            BaitData bait = _playerState.GetEquippedBait();
            _baitHudText.text = $"{bait.nombre} ({_playerState.GetBaitStock(bait.id)})";

            if (_currentFishingState == FishingState.Fighting && _currentFish != null)
            {
                ReelData reel = _playerState.GetEquippedReel();
                LineData line = _playerState.GetEquippedLine();
                float cap = Mathf.Max(1f, rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult);
                float tensionPct = _currentTension / cap;

                _fishNameHudText.text = (_currentFish.Species.esJefe ? "★ " : "") + _currentFish.Species.nombre.ToUpperInvariant();
                _fishBehaviorHudText.text = _currentFish.GetBehaviorLabel();
                _fishBehaviorHudText.color = _currentFish.CurrentState == FishAI.FSMState.Fighting_Tired
                    ? new Color(0.35f, 1f, 0.55f)
                    : new Color(1f, 0.52f, 0.36f);

                _tensionBar.value = Mathf.Clamp(tensionPct, 0f, _tensionBar.maxValue);
                _tensionPercentText.text = $"TENSIÓN: {Mathf.RoundToInt(tensionPct * 100)}%";
                _distanceText.text = $"Distancia: {Mathf.Max(0, Mathf.RoundToInt(_fishDistance))}m";
                _brakeText.text = $"Freno: {Mathf.RoundToInt(_brakeLevel * 100)}% [Rueda / W-S]";
            }
        }
    }
}

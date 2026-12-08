using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NightCast.Core;
using NightCast.Juice;
using NightCast.Runtime.Fishing;

namespace NightCast.Runtime
{
    /// <summary>
    /// Punto de entrada unico (Zero-Inspector Wiring) para Night Cast: El Camino del Pescador.
    /// Instancia toda la jerarquia UI, gestores de audio/feedback y conecta el bucle completo
    /// de pantallas del GDD: Splash -> Titulo -> Prologo -> Puerto Base <-> (Garaje, Lonja,
    /// Cuaderno de Capturas, Mapa de la Costa) -> Pantalla de Pesca (Niveles 1-4) -> Resumen del Amanecer.
    /// </summary>
    public partial class GameBootstrapper : MonoBehaviour, IFishingSessionCallbacks
    {
        // Core Services & State
        private PlayerState _playerState;
        private EconomyService _economyService;
        private FishingPhysics _fishingPhysics;
        private FishingInputReader _fishingInput;
        private FishingSessionController _fishingSession;

        // Juice Managers
        private FeedbackManager _feedbackManager;
        private AudioManager _audioManager;

        // Shared Font & Canvas
        private Canvas _mainCanvas;
        private Font _font;

        // All Top-Level Screens (hermanos bajo MainCanvas)
        private RectTransform _splashScreen;
        private RectTransform _titleScreen;
        private RectTransform _prologueScreen;
        private RectTransform _creditsPanel;
        private RectTransform _portScreen;
        private RectTransform _garageScreen;
        private RectTransform _shopScreen;
        private RectTransform _journalScreen;
        private RectTransform _mapScreen;
        private RectTransform _fishingScreen;
        private RectTransform _dawnScreen;

        // Splash & Title
        private float _splashTimer = 0f;
        private bool _isSplashActive = true;
        private Button _continueBtn;
        private Button _titleMuteBtn;

        // Prologue slides
        private int _prologueIndex = 0;
        private Text _prologueTitleText;
        private Text _prologueBodyText;
        private Text _prologuePageText;
        private Image _prologueBgImage;
        private readonly string[] _prologueTitles = new string[]
        {
            "PRÓLOGO — EL REGRESO A LA COSTA",
            "LA LEYENDA DE LOS CUATRO REYES",
            "EL CAMINO DEL PESCADOR"
        };
        private readonly string[] _prologueBodies = new string[]
        {
            "Agotado por el ritmo frenético de la ciudad, regresas a la costa mediterránea donde veraneabas en tu infancia.\n\nEn el viejo garaje familiar encuentras una caña telescópica llena de polvo y una caja básica de aparejos. Al caer el sol bajas a la playa buscando calma...",
            "En la lonja del puerto, Mateo —el viejo patrón— y los pescadores locales hablan en voz baja de «Los Cuatro Reyes de la Noche»: ejemplares míticos que dominan la Playa, el Espigón, los Acantilados y Alta Mar, destrozando las cañas de todo imprudente.",
            "Encadena rachas de capturas para multiplicar tus ingresos, cuida el desgaste de tu equipo, elige qué caña llevar en cada salida y demuestra tu temple hasta colgar tu foto en el Muro de Honor de la lonja."
        };
        private readonly string[] _prologueBgs = new string[]
        {
            "Art/bg_playa",
            "Art/bg_puerto",
            "Art/portada"
        };
        private readonly string[] _prologueVoices = new string[]
        {
            "voice_prologue",
            "voice_prologue_2",
            "voice_prologue_3"
        };

        // Port Hub UI
        private Text _portMoneyText;
        private Text _portRankText;
        private Text _portGearText;
        private Text _portWarningText;
        private Text _portFreeModeBadge;
        private Button _portMuteBtn;

        // Mateo Voiced Dialog Modal (accessible over Port or Dawn)
        private RectTransform _mateoOverlay;
        private Text _mateoNameText;
        private Text _mateoDialogText;
        private Action _onMateoClosed;

        // Dawn Summary UI
        private Text _dawnHeaderText;
        private Text _dawnStatsText;
        private Text _dawnCapturesText;
        private Text _dawnRankText;
        private RectTransform _dawnWallOfHonorBanner;
        private NightSessionStats _currentNightStats;

        private bool _brokeExpensiveRodPending = false;
        private bool _epiloguePending = false;

        /// <summary>
        /// Garantiza Zero-Inspector Wiring en CUALQUIER escena (incluida una escena vacia "Untitled"):
        /// al pulsar Play, si no existe GameBootstrapper en la escena, se autoinstancia al instante.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapIfMissing()
        {
            if (FindAnyObjectByType<GameBootstrapper>() == null)
            {
                var go = new GameObject("GameBootstrapper");
                go.AddComponent<GameBootstrapper>();
            }
        }

        private void Awake()
        {
            _playerState = SaveService.LoadOrDefault();
            _economyService = new EconomyService();
            _fishingPhysics = new FishingPhysics();
            _fishingInput = new FishingInputReader();
            _fishingSession = new FishingSessionController(_economyService, _fishingPhysics, this);

            _feedbackManager = gameObject.AddComponent<FeedbackManager>();
            _audioManager = gameObject.AddComponent<AudioManager>();
            _audioManager.SetMuted(_playerState.audioMuted);

            CreateUIHierarchy();

            ShowOnlyScreen(_splashScreen);
            _isSplashActive = true;
            _splashTimer = 0f;
            _audioManager.PlayAmbience("amb_waves_calm", 0.22f);
        }

        private void OnApplicationQuit()
        {
            SaveService.Save(_playerState);
        }

        private void CreateUIHierarchy()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasObj = new GameObject("MainCanvas");
            _mainCanvas = canvasObj.AddComponent<Canvas>();
            _mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _mainCanvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            _font = UIHelper.GetDefaultFont();

            BuildSplashScreen(canvasObj.transform);
            BuildTitleScreen(canvasObj.transform);
            BuildPrologueScreen(canvasObj.transform);
            BuildPortScreen(canvasObj.transform);
            BuildGarageScreen(canvasObj.transform);
            BuildShopScreen(canvasObj.transform);
            BuildJournalScreen(canvasObj.transform);
            BuildMapScreen(canvasObj.transform);
            BuildFishingScreen(canvasObj.transform);
            BuildDawnScreen(canvasObj.transform);
            BuildMateoOverlay(canvasObj.transform);
        }

        // =====================================================================
        // 1. SPLASH SCREEN
        // =====================================================================
        private void BuildSplashScreen(Transform root)
        {
            _splashScreen = UIHelper.CreatePanel("SplashScreen", root);
            UIHelper.SetBackgroundImage(_splashScreen, "Art/portada", new Color(0.03f, 0.06f, 0.14f));
            UIHelper.CreateImagePanel("Dim", _splashScreen, new Color(0.01f, 0.03f, 0.08f, 0.42f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("SplashCard", _splashScreen, 0.5f, 0.5f, Vector2.zero, new Vector2(1320, 340),
                new Color(0.02f, 0.05f, 0.11f, 0.78f), new Color(0.35f, 0.82f, 1f, 0.7f));

            Text title = UIHelper.CreateText("SplashTitle", card, "NIGHT CAST\nEL CAMINO DEL PESCADOR", _font, 66,
                new Vector2(0, 48), new Vector2(1260, 180), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            title.color = new Color(0.88f, 0.97f, 1f);
            UIHelper.AddOutline(title, Color.black, 3f);

            Text sub = UIHelper.CreateText("SplashSub", card, "Miguel Ángel Sáez Rodríguez  •  Diseño y Desarrollo de Videojuegos (MUIINF — UPV)", _font, 26,
                new Vector2(0, -82), new Vector2(1220, 50), new Vector2(0.5f, 0.5f));
            sub.color = new Color(0.68f, 0.88f, 1f);

            Text hint = UIHelper.CreateText("SplashHint", card, "Pulsa cualquier tecla o haz clic para continuar...", _font, 20,
                new Vector2(0, -135), new Vector2(900, 34), new Vector2(0.5f, 0.5f));
            hint.color = new Color(0.85f, 0.92f, 0.75f, 0.85f);
        }

        // =====================================================================
        // 2. TITLE SCREEN & CREDITS
        // =====================================================================
        private void BuildTitleScreen(Transform root)
        {
            _titleScreen = UIHelper.CreatePanel("TitleScreen", root);
            UIHelper.SetBackgroundImage(_titleScreen, "Art/portada", new Color(0.04f, 0.08f, 0.18f));
            UIHelper.CreateImagePanel("Vignette", _titleScreen, new Color(0.01f, 0.03f, 0.07f, 0.32f), 0, 0, 1, 1, false);

            RectTransform banner = UIHelper.CreateHudBg("TitleBanner", _titleScreen, 0.5f, 0.5f, new Vector2(0, 300), new Vector2(1060, 185),
                new Color(0.02f, 0.05f, 0.12f, 0.75f), new Color(0.35f, 0.85f, 1f, 0.65f));
            Text t1 = UIHelper.CreateText("MainTitle", banner, "NIGHT CAST", _font, 82, new Vector2(0, 26), new Vector2(1000, 100), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            t1.color = new Color(0.90f, 0.98f, 1f);
            UIHelper.AddOutline(t1, Color.black, 4f);
            Text t2 = UIHelper.CreateText("SubTitle", banner, "EL CAMINO DEL PESCADOR  •  v1.0", _font, 28, new Vector2(0, -52), new Vector2(900, 46), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            t2.color = new Color(0.55f, 0.90f, 1f);
            UIHelper.AddOutline(t2, Color.black, 2f);

            _continueBtn = UIHelper.CreateButton("PlayBtn", _titleScreen, "JUGAR", _font, new Vector2(0, 95), new Vector2(400, 82), new Vector2(0.5f, 0.5f), 28);
            _continueBtn.onClick.AddListener(OnTitlePlayClicked);
            UIHelper.StyleButton(_continueBtn, new Color(0.10f, 0.36f, 0.54f), new Color(0.45f, 0.92f, 1f));

            Button newGameBtn = UIHelper.CreateButton("NewGameBtn", _titleScreen, "NUEVA PARTIDA / PRÓLOGO", _font, new Vector2(0, -5), new Vector2(400, 70), new Vector2(0.5f, 0.5f), 22);
            newGameBtn.onClick.AddListener(OnNewGameClicked);
            UIHelper.StyleButton(newGameBtn, new Color(0.08f, 0.22f, 0.36f), new Color(0.35f, 0.78f, 0.95f));

            Button creditsBtn = UIHelper.CreateButton("CreditsBtn", _titleScreen, "CRÉDITOS", _font, new Vector2(0, -95), new Vector2(400, 70), new Vector2(0.5f, 0.5f), 24);
            creditsBtn.onClick.AddListener(() => _creditsPanel.gameObject.SetActive(true));
            UIHelper.StyleButton(creditsBtn, new Color(0.10f, 0.16f, 0.28f), new Color(0.45f, 0.75f, 1f));

            Button exitBtn = UIHelper.CreateButton("ExitBtn", _titleScreen, "SALIR", _font, new Vector2(0, -185), new Vector2(400, 70), new Vector2(0.5f, 0.5f), 24);
            exitBtn.onClick.AddListener(ExitGame);
            UIHelper.StyleButton(exitBtn, new Color(0.34f, 0.10f, 0.14f), new Color(1f, 0.45f, 0.48f));

            _titleMuteBtn = UIHelper.CreateButton("MuteTitleBtn", _titleScreen, "Audio: ON", _font, new Vector2(-40, -40), new Vector2(180, 52), new Vector2(1f, 1f), 20);
            _titleMuteBtn.onClick.AddListener(ToggleAudioMute);
            UIHelper.StyleButton(_titleMuteBtn, new Color(0.08f, 0.14f, 0.24f, 0.9f), new Color(0.4f, 0.8f, 1f));

            // Credits Modal
            _creditsPanel = UIHelper.CreatePanel("CreditsPanel", _titleScreen);
            _creditsPanel.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.09f, 0.95f);
            RectTransform cbox = UIHelper.CreateHudBg("CredBox", _creditsPanel, 0.5f, 0.5f, Vector2.zero, new Vector2(1180, 620),
                new Color(0.05f, 0.09f, 0.18f, 0.98f), new Color(0.4f, 0.85f, 1f));
            UIHelper.CreateText("CredTitle", cbox, "CRÉDITOS", _font, 52, new Vector2(0, 230), new Vector2(900, 70), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            Text cbody = UIHelper.CreateText("CredBody", cbox,
                "NIGHT CAST: EL CAMINO DEL PESCADOR (v1.0)\n\n" +
                "Autoría, Diseño y Dirección: Miguel Ángel Sáez Rodríguez\n" +
                "Asignatura: Diseño y Desarrollo de Videojuegos\n" +
                "Máster Universitario en Ingeniería Informática (MUIINF — UPV)\n\n" +
                "Motor: Unity 6 (2D Built-in Render Pipeline, C#)\n" +
                "Arquitectura: NightCast.Core • NightCast.Runtime • NightCast.Juice\n" +
                "Audio: Lofi Nocturno, Ambiente Marítimo, Doblaje ES y Carraca Procedural\n" +
                "Clasificación: PEGI 3 — Apto para todas las edades",
                _font, 26, new Vector2(0, 10), new Vector2(1080, 380), new Vector2(0.5f, 0.5f));
            cbody.color = new Color(0.86f, 0.94f, 1f);
            Button closeCred = UIHelper.CreateButton("CloseCredBtn", cbox, "CERRAR", _font, new Vector2(0, -235), new Vector2(260, 66), new Vector2(0.5f, 0.5f), 24);
            closeCred.onClick.AddListener(() => _creditsPanel.gameObject.SetActive(false));
            UIHelper.StyleButton(closeCred, new Color(0.14f, 0.24f, 0.40f), new Color(0.45f, 0.85f, 1f));
            _creditsPanel.gameObject.SetActive(false);
        }

        // =====================================================================
        // 3. PROLOGUE SCREEN (Historia / Lore del GDD)
        // =====================================================================
        private void BuildPrologueScreen(Transform root)
        {
            _prologueScreen = UIHelper.CreatePanel("PrologueScreen", root);
            _prologueBgImage = _prologueScreen.gameObject.AddComponent<Image>();
            _prologueBgImage.color = new Color(0.04f, 0.07f, 0.14f);
            UIHelper.CreateImagePanel("Darken", _prologueScreen, new Color(0.01f, 0.03f, 0.08f, 0.62f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("PrologueCard", _prologueScreen, 0.5f, 0.5f, new Vector2(0, 10), new Vector2(1280, 560),
                new Color(0.03f, 0.06f, 0.13f, 0.88f), new Color(0.95f, 0.80f, 0.38f, 0.85f));

            _prologueTitleText = UIHelper.CreateText("PTitle", card, "", _font, 42, new Vector2(0, 195), new Vector2(1180, 70), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _prologueTitleText.color = new Color(1f, 0.88f, 0.48f);
            UIHelper.AddOutline(_prologueTitleText, Color.black, 2f);

            _prologueBodyText = UIHelper.CreateText("PBody", card, "", _font, 30, new Vector2(0, 10), new Vector2(1140, 290), new Vector2(0.5f, 0.5f));
            _prologueBodyText.color = new Color(0.92f, 0.96f, 1f);

            _prologuePageText = UIHelper.CreateText("PPage", card, "1 / 3", _font, 22, new Vector2(-460, -210), new Vector2(160, 44), new Vector2(0.5f, 0.5f));
            _prologuePageText.color = new Color(0.65f, 0.82f, 0.95f);

            Button skipBtn = UIHelper.CreateButton("SkipPrologue", card, "SALTAR", _font, new Vector2(180, -210), new Vector2(220, 62), new Vector2(0.5f, 0.5f), 22);
            skipBtn.onClick.AddListener(FinishPrologue);
            UIHelper.StyleButton(skipBtn, new Color(0.14f, 0.18f, 0.28f), new Color(0.5f, 0.7f, 0.9f));

            Button nextBtn = UIHelper.CreateButton("NextPrologue", card, "SIGUIENTE ▶", _font, new Vector2(440, -210), new Vector2(260, 62), new Vector2(0.5f, 0.5f), 22);
            nextBtn.onClick.AddListener(AdvancePrologue);
            UIHelper.StyleButton(nextBtn, new Color(0.14f, 0.38f, 0.54f), new Color(0.45f, 0.92f, 1f));
        }

        // =====================================================================
        // 4. PORT HUB SCREEN (Puerto Base)
        // =====================================================================
        private void BuildPortScreen(Transform root)
        {
            _portScreen = UIHelper.CreatePanel("PortScreen", root);
            UIHelper.SetBackgroundImage(_portScreen, "Art/bg_puerto", new Color(0.05f, 0.09f, 0.17f));
            UIHelper.CreateImagePanel("PortScrim", _portScreen, new Color(0.01f, 0.03f, 0.08f, 0.45f), 0, 0, 1, 1, false);

            // Top Status Bar
            RectTransform topBar = UIHelper.CreateHudBg("PortTopBar", _portScreen, 0.5f, 1f, new Vector2(0, -28), new Vector2(1740, 86),
                new Color(0.02f, 0.05f, 0.12f, 0.88f), new Color(0.35f, 0.78f, 1f, 0.75f));

            _portMoneyText = UIHelper.CreateText("PortMoney", topBar, "€65", _font, 36, new Vector2(-710, 0), new Vector2(280, 60), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _portMoneyText.color = new Color(1f, 0.88f, 0.30f);

            _portRankText = UIHelper.CreateText("PortRank", topBar, "Rango: Aprendiz de Orilla (Nv.1)", _font, 25, new Vector2(-280, 0), new Vector2(540, 56), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _portRankText.color = new Color(0.55f, 0.94f, 1f);

            _portGearText = UIHelper.CreateText("PortGear", topBar, "", _font, 22, new Vector2(360, 0), new Vector2(720, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight);
            _portGearText.color = new Color(0.86f, 0.95f, 1f);

            // Title & Wall of Honor badge
            Text portTitle = UIHelper.CreateText("PortTitle", _portScreen, "PUERTO BASE", _font, 68, new Vector2(0, 340), new Vector2(900, 95), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(portTitle, Color.black, 3f);

            _portFreeModeBadge = UIHelper.CreateText("FreeModeBadge", _portScreen, "", _font, 24, new Vector2(0, 272), new Vector2(1100, 42), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _portFreeModeBadge.color = new Color(1f, 0.85f, 0.30f);
            UIHelper.AddOutline(_portFreeModeBadge, Color.black, 2f);

            // Mateo standing on the dock (left-bottom) - clickable for tips!
            Sprite mateoSp = UIHelper.LoadSprite("Art/mateo", true);
            RectTransform mateoCard = UIHelper.CreateHudBg("MateoDock", _portScreen, 0f, 0f, new Vector2(48, 42), new Vector2(230, 310),
                new Color(0.03f, 0.06f, 0.12f, 0.72f), new Color(0.95f, 0.78f, 0.30f, 0.75f));
            RectTransform mateoImg = UIHelper.CreateCenteredSprite("MateoSprite", mateoCard, mateoSp, new Vector2(180, 230), new Vector2(0.5f, 0.5f), new Color(0.9f, 0.75f, 0.2f));
            mateoImg.anchoredPosition = new Vector2(0, 22);
            Button talkMateoBtn = UIHelper.CreateButton("TalkMateo", mateoCard, "Hablar con Mateo", _font, new Vector2(0, -124), new Vector2(204, 44), new Vector2(0.5f, 0.5f), 18);
            talkMateoBtn.onClick.AddListener(OnTalkToMateoClicked);
            UIHelper.StyleButton(talkMateoBtn, new Color(0.24f, 0.18f, 0.06f), new Color(0.98f, 0.80f, 0.30f));

            // Main Hub Navigation Grid (matching GDD Fig 10.1!)
            Button btnMap = UIHelper.CreateButton("MapBtn", _portScreen, "MAPA DE LA COSTA\n(Salir a Pescar • Niveles 1 a 4)", _font, new Vector2(0, 125), new Vector2(560, 130), new Vector2(0.5f, 0.5f), 28);
            btnMap.onClick.AddListener(ShowMapScreen);
            UIHelper.StyleButton(btnMap, new Color(0.10f, 0.38f, 0.56f, 0.95f), new Color(0.45f, 0.94f, 1f));

            Button btnGarage = UIHelper.CreateButton("GarageBtn", _portScreen, "GARAJE DE APAREJOS\n(Cañas, Carretes, Líneas y Cebos)", _font, new Vector2(-380, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnGarage.onClick.AddListener(ShowGarageScreen);
            UIHelper.StyleButton(btnGarage, new Color(0.08f, 0.16f, 0.30f, 0.95f), new Color(0.45f, 0.82f, 1f));

            Button btnShop = UIHelper.CreateButton("ShopBtn", _portScreen, "LONJA Y TIENDA\n(Reparar, Equipo y Licencias)", _font, new Vector2(0, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnShop.onClick.AddListener(ShowShopScreen);
            UIHelper.StyleButton(btnShop, new Color(0.24f, 0.16f, 0.08f, 0.95f), new Color(1f, 0.78f, 0.32f));

            Button btnJournal = UIHelper.CreateButton("JournalBtn", _portScreen, "CUADERNO DE CAPTURAS\n(Bestiario y Reyes de la Noche)", _font, new Vector2(380, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnJournal.onClick.AddListener(ShowJournalScreen);
            UIHelper.StyleButton(btnJournal, new Color(0.10f, 0.24f, 0.22f, 0.95f), new Color(0.35f, 0.95f, 0.70f));

            _portWarningText = UIHelper.CreateText("PortWarning", _portScreen, "", _font, 25, new Vector2(0, -165), new Vector2(1100, 50), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _portWarningText.color = new Color(1f, 0.45f, 0.42f);
            UIHelper.AddOutline(_portWarningText, Color.black, 2f);

            Button backTitleBtn = UIHelper.CreateButton("BackTitleBtn", _portScreen, "Menú Principal", _font, new Vector2(0, -280), new Vector2(280, 62), new Vector2(0.5f, 0.5f), 22);
            backTitleBtn.onClick.AddListener(ShowTitleScreen);
            UIHelper.StyleButton(backTitleBtn, new Color(0.12f, 0.15f, 0.24f, 0.92f), new Color(0.55f, 0.70f, 0.88f));

            _portMuteBtn = UIHelper.CreateButton("MutePortBtn", _portScreen, "Audio: ON", _font, new Vector2(-42, 42), new Vector2(180, 52), new Vector2(1f, 0f), 20);
            _portMuteBtn.onClick.AddListener(ToggleAudioMute);
            UIHelper.StyleButton(_portMuteBtn, new Color(0.08f, 0.14f, 0.24f, 0.9f), new Color(0.4f, 0.8f, 1f));
        }

        // =====================================================================
        // 5. MATEO VOICED DIALOGUE OVERLAY
        // =====================================================================
        private void BuildMateoOverlay(Transform root)
        {
            _mateoOverlay = UIHelper.CreatePanel("MateoOverlay", root);
            _mateoOverlay.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.07f, 0.82f);

            RectTransform box = UIHelper.CreateHudBg("MateoBox", _mateoOverlay, 0.5f, 0.5f, Vector2.zero, new Vector2(1320, 420),
                new Color(0.06f, 0.10f, 0.19f, 0.98f), new Color(0.98f, 0.80f, 0.32f));

            Sprite mateoSp = UIHelper.LoadSprite("Art/mateo", true);
            RectTransform portrait = UIHelper.CreateCenteredSprite("MateoPortrait", box, mateoSp, new Vector2(230, 320), new Vector2(0.5f, 0.5f), new Color(0.95f, 0.78f, 0.25f));
            portrait.anchoredPosition = new Vector2(-495, 10);

            _mateoNameText = UIHelper.CreateText("MateoName", box, "MATEO, EL VIEJO LONJERO", _font, 32, new Vector2(115, 145), new Vector2(920, 50), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _mateoNameText.color = new Color(1f, 0.85f, 0.35f);

            _mateoDialogText = UIHelper.CreateText("MateoText", box, "", _font, 28, new Vector2(115, 5), new Vector2(920, 210), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _mateoDialogText.color = new Color(0.94f, 0.97f, 1f);

            Button okBtn = UIHelper.CreateButton("CloseMateoBtn", box, "ENTENDIDO", _font, new Vector2(390, -145), new Vector2(260, 62), new Vector2(0.5f, 0.5f), 24);
            okBtn.onClick.AddListener(CloseMateoDialog);
            UIHelper.StyleButton(okBtn, new Color(0.16f, 0.32f, 0.48f), new Color(0.98f, 0.80f, 0.32f));

            _mateoOverlay.gameObject.SetActive(false);
        }

        private void ShowMateoDialog(string speakerTitle, string message, string voiceClipName = null, Action onClosed = null)
        {
            _mateoNameText.text = speakerTitle;
            _mateoDialogText.text = message;
            _onMateoClosed = onClosed;
            _mateoOverlay.SetAsLastSibling();
            _mateoOverlay.gameObject.SetActive(true);
            if (!string.IsNullOrEmpty(voiceClipName))
            {
                _audioManager.PlayVoice(voiceClipName);
            }
        }

        private void CloseMateoDialog()
        {
            _audioManager.StopVoice();
            _mateoOverlay.gameObject.SetActive(false);
            var cb = _onMateoClosed;
            _onMateoClosed = null;
            cb?.Invoke();
        }

        // =====================================================================
        // 6. DAWN SUMMARY SCREEN (Resumen del Amanecer + Epilogo)
        // =====================================================================
        private void BuildDawnScreen(Transform root)
        {
            _dawnScreen = UIHelper.CreatePanel("DawnScreen", root);
            UIHelper.SetBackgroundImage(_dawnScreen, "Art/bg_amanecer", new Color(0.24f, 0.16f, 0.22f));
            UIHelper.CreateImagePanel("DawnScrim", _dawnScreen, new Color(0.03f, 0.03f, 0.08f, 0.52f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("DawnCard", _dawnScreen, 0.5f, 0.5f, Vector2.zero, new Vector2(1380, 820),
                new Color(0.04f, 0.06f, 0.13f, 0.88f), new Color(1f, 0.76f, 0.38f, 0.90f));

            _dawnHeaderText = UIHelper.CreateText("DawnHeader", card, "RESUMEN DEL AMANECER — NOCHE #1", _font, 48,
                new Vector2(0, 340), new Vector2(1280, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _dawnHeaderText.color = new Color(1f, 0.88f, 0.50f);
            UIHelper.AddOutline(_dawnHeaderText, Color.black, 3f);

            _dawnWallOfHonorBanner = UIHelper.CreateHudBg("WallBanner", card, 0.5f, 0.5f, new Vector2(0, 260), new Vector2(1220, 66),
                new Color(0.32f, 0.22f, 0.05f, 0.95f), new Color(1f, 0.85f, 0.30f));
            Text wallTxt = UIHelper.CreateText("WallTxt", _dawnWallOfHonorBanner,
                "★ ¡LEYENDA DE LA COSTA! TU FOTO CUELGA EN EL MURO DE HONOR DE LA LONJA — MODO LIBRE DESBLOQUEADO ★",
                _font, 22, Vector2.zero, new Vector2(1180, 50), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            wallTxt.color = new Color(1f, 0.94f, 0.55f);
            _dawnWallOfHonorBanner.gameObject.SetActive(false);

            // Left Column: Session Metrics
            RectTransform leftBox = UIHelper.CreateHudBg("LeftBox", card, 0.5f, 0.5f, new Vector2(-330, -10), new Vector2(600, 440),
                new Color(0.03f, 0.07f, 0.15f, 0.9f), new Color(0.35f, 0.72f, 0.95f, 0.55f));
            UIHelper.CreateText("LTitle", leftBox, "BALANCE DE LA JORNADA", _font, 28, new Vector2(0, 185), new Vector2(560, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(0.55f, 0.90f, 1f);
            _dawnStatsText = UIHelper.CreateText("LBody", leftBox, "", _font, 25, new Vector2(0, -10), new Vector2(540, 350), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _dawnStatsText.color = Color.white;

            // Right Column: Captures Log
            RectTransform rightBox = UIHelper.CreateHudBg("RightBox", card, 0.5f, 0.5f, new Vector2(330, -10), new Vector2(600, 440),
                new Color(0.03f, 0.07f, 0.15f, 0.9f), new Color(0.35f, 0.90f, 0.65f, 0.55f));
            UIHelper.CreateText("RTitle", rightBox, "CAPTURAS REGISTRADAS", _font, 28, new Vector2(0, 185), new Vector2(560, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(0.45f, 1f, 0.70f);
            _dawnCapturesText = UIHelper.CreateText("RBody", rightBox, "", _font, 22, new Vector2(0, -10), new Vector2(540, 350), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _dawnCapturesText.color = new Color(0.86f, 0.96f, 0.90f);

            _dawnRankText = UIHelper.CreateText("DawnRank", card, "", _font, 24, new Vector2(0, -268), new Vector2(1240, 46), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _dawnRankText.color = new Color(0.65f, 0.95f, 1f);

            Button backPortBtn = UIHelper.CreateButton("DawnPortBtn", card, "REGRESAR AL PUERTO BASE", _font, new Vector2(0, -345), new Vector2(440, 74), new Vector2(0.5f, 0.5f), 26);
            backPortBtn.onClick.AddListener(ShowPortScreen);
            UIHelper.StyleButton(backPortBtn, new Color(0.12f, 0.36f, 0.54f), new Color(0.50f, 0.95f, 1f));
        }

        // =====================================================================
        // NAVIGATION & LIFECYCLE
        // =====================================================================
        private void ShowOnlyScreen(RectTransform target)
        {
            _splashScreen.gameObject.SetActive(target == _splashScreen);
            _titleScreen.gameObject.SetActive(target == _titleScreen);
            _prologueScreen.gameObject.SetActive(target == _prologueScreen);
            _portScreen.gameObject.SetActive(target == _portScreen);
            _garageScreen.gameObject.SetActive(target == _garageScreen);
            _shopScreen.gameObject.SetActive(target == _shopScreen);
            _journalScreen.gameObject.SetActive(target == _journalScreen);
            _mapScreen.gameObject.SetActive(target == _mapScreen);
            _fishingScreen.gameObject.SetActive(target == _fishingScreen);
            _dawnScreen.gameObject.SetActive(target == _dawnScreen);
        }

        private void Update()
        {
            if (_isSplashActive)
            {
                _splashTimer += Time.deltaTime;
                if (_splashTimer >= 3.0f || Input.anyKeyDown || Input.GetMouseButtonDown(0))
                {
                    _isSplashActive = false;
                    ShowTitleScreen();
                }
                return;
            }

            if (_mateoOverlay.gameObject.activeInHierarchy)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                {
                    CloseMateoDialog();
                }
                return;
            }

            if (_fishingScreen.gameObject.activeInHierarchy)
            {
                UpdateFishingLoop();
            }
        }

        private void ToggleAudioMute()
        {
            _playerState.audioMuted = !_playerState.audioMuted;
            _audioManager.SetMuted(_playerState.audioMuted);
            SaveService.Save(_playerState);
            RefreshMuteLabels();
        }

        private void RefreshMuteLabels()
        {
            string lbl = _playerState.audioMuted ? "Audio: OFF" : "Audio: ON";
            if (_titleMuteBtn != null) _titleMuteBtn.GetComponentInChildren<Text>().text = lbl;
            if (_portMuteBtn != null) _portMuteBtn.GetComponentInChildren<Text>().text = lbl;
            if (_fishMuteBtn != null) _fishMuteBtn.GetComponentInChildren<Text>().text = _playerState.audioMuted ? "Mudo" : "Sonido";
        }

        private void ShowTitleScreen()
        {
            _fishingSession?.AbortSession();
            _audioManager.TargetTension = 0f;
            _audioManager.IsFishRunning = false;
            _audioManager.StopVoice();
            _audioManager.PlayMusic("music_lofi_night", 0.26f);
            _audioManager.PlayAmbience("amb_waves_calm", 0.20f);
            _creditsPanel.gameObject.SetActive(false);

            bool hasSave = SaveService.HasSave();
            _continueBtn.GetComponentInChildren<Text>().text = hasSave ? "CONTINUAR PARTIDA" : "JUGAR";
            RefreshMuteLabels();
            ShowOnlyScreen(_titleScreen);
        }

        private void OnTitlePlayClicked()
        {
            _audioManager.PlaySfx("sfx_coin_shop", 0.5f, 1.0f);
            if (!_playerState.prologueSeen)
            {
                StartPrologue();
            }
            else
            {
                ShowPortScreen();
            }
        }

        private void OnNewGameClicked()
        {
            SaveService.DeleteSave();
            _playerState = PlayerState.CreateDefault();
            _audioManager.SetMuted(_playerState.audioMuted);
            SaveService.Save(_playerState);
            StartPrologue();
        }

        private void StartPrologue()
        {
            _prologueIndex = 0;
            ShowOnlyScreen(_prologueScreen);
            RefreshPrologueSlide();
        }

        private void RefreshPrologueSlide()
        {
            _prologueTitleText.text = _prologueTitles[_prologueIndex];
            _prologueBodyText.text = _prologueBodies[_prologueIndex];
            _prologuePageText.text = $"{_prologueIndex + 1} / {_prologueTitles.Length}";
            Sprite bg = UIHelper.LoadSprite(_prologueBgs[_prologueIndex], false);
            if (bg != null)
            {
                _prologueBgImage.sprite = bg;
                _prologueBgImage.color = Color.white;
            }
            if (_prologueIndex < _prologueVoices.Length)
            {
                _audioManager.PlayVoice(_prologueVoices[_prologueIndex]);
            }
        }

        private void AdvancePrologue()
        {
            _prologueIndex++;
            if (_prologueIndex >= _prologueTitles.Length)
            {
                FinishPrologue();
            }
            else
            {
                RefreshPrologueSlide();
            }
        }

        private void FinishPrologue()
        {
            _audioManager.StopVoice();
            _playerState.prologueSeen = true;
            SaveService.Save(_playerState);
            ShowPortScreen();
        }

        private void ShowPortScreen()
        {
            _fishingSession?.AbortSession();
            _audioManager.TargetTension = 0f;
            _audioManager.IsFishRunning = false;
            _audioManager.PlayMusic("music_lofi_night", 0.26f);
            _audioManager.PlayAmbience("amb_waves_calm", 0.20f);
            SaveService.Save(_playerState);

            ShowOnlyScreen(_portScreen);
            _portWarningText.text = "";
            RefreshMuteLabels();

            RodData rod = _playerState.GetEquippedRodWithDurability();
            ReelData reel = _playerState.GetEquippedReel();
            LineData line = _playerState.GetEquippedLine();
            BaitData bait = _playerState.GetEquippedBait();
            int durPct = Mathf.RoundToInt((rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax)) * 100f);
            int baitCount = _playerState.GetBaitStock(bait.id);

            _portMoneyText.text = $"€{_playerState.dinero}";
            _portRankText.text = $"{_economyService.GetReputationTitle(_playerState)}  (Nv.{_economyService.GetReputationLevel(_playerState)} • Noche #{_playerState.nochesJugadas})";
            _portGearText.text = $"{rod.nombre} ({durPct}%)  |  {line.nombre}  |  {bait.nombre} ({baitCount})";

            int kings = _playerState.defeatedBossIds.Count;
            if (_playerState.freeModeUnlocked)
            {
                _portFreeModeBadge.text = "★ MURO DE HONOR DE LA LONJA — MODO LIBRE DE CAZA DE RÉCORDS ACTIVO (4/4 REYES) ★";
            }
            else
            {
                _portFreeModeBadge.text = $"Reyes de la Noche derrotados: {kings} / 4  •  {reel.nombre}";
            }

            // Dialogos contextuales doblados de Mateo
            if (!_playerState.HasSeenDialog("mateo_intro"))
            {
                _playerState.MarkDialogSeen("mateo_intro");
                SaveService.Save(_playerState);
                ShowMateoDialog(
                    "MATEO, EL VIEJO LONJERO",
                    "«El mar de noche engaña, muchacho. Empieza en la arena con algo de tita y gambón. Coge ritmo con las doradas, pero si notas que algo tira como un tren... no bloquees el carrete o volverás a casa con un palo roto.»",
                    "voice_mateo_intro");
            }
            else if (_epiloguePending)
            {
                _epiloguePending = false;
                _playerState.MarkDialogSeen("mateo_epilogue");
                SaveService.Save(_playerState);
                ShowMateoDialog(
                    "MATEO — MURO DE HONOR DE LA LONJA",
                    "«¡Lo conseguiste, muchacho! ¡El Atún Rojo Gigante! Tu foto se cuelga hoy mismo en el muro de honor de la lonja. Eres el maestro indiscutible de esta costa y el Modo Libre de Caza de Récords es tuyo.»",
                    "voice_mateo_epilogue");
            }
            else if (_brokeExpensiveRodPending)
            {
                _brokeExpensiveRodPending = false;
                ShowMateoDialog(
                    "MATEO, EL VIEJO LONJERO",
                    "«¿Te llevaste la caña de carbono para sacar morralla y te ha entrado un bicho? Te lo advertí. Reparar esas anillas te va a costar toda la racha de la noche.»",
                    "voice_mateo_broken");
            }
        }

        private void OnTalkToMateoClicked()
        {
            int kings = _playerState.defeatedBossIds.Count;
            if (_playerState.freeModeUnlocked)
            {
                ShowMateoDialog("MATEO, EL VIEJO LONJERO",
                    "«¡Maestro! Tu foto brilla en la lonja. Ahora puedes recorrer cualquier zona del mapa cazando récords de peso y completando el Cuaderno de Capturas al 100%.»",
                    "voice_mateo_epilogue");
            }
            else if (kings == 0)
            {
                ShowMateoDialog("MATEO, EL VIEJO LONJERO",
                    "«En la Playa de Arena encadena rachas con Doradas y Sargos usando Tita y Gambón. Cuando derrotes a El Gran Sargo Real y compres la Licencia del Espigón, te abriré el paso al Nivel 2.»",
                    "voice_mateo_intro");
            }
            else if (kings == 1)
            {
                ShowMateoDialog("MATEO, EL VIEJO LONJERO",
                    "«¡Bien hecho con el Sargo Real! En el Espigón usa Pajaritos de Eging y la caña especialista: da tirones rítmicos con [E], no toques el fondo rocoso y no fuerces la tensión o desgarrarás al Calamar Fantasma.»",
                    "voice_mateo_level2");
            }
            else if (kings == 2)
            {
                ShowMateoDialog("MATEO, EL VIEJO LONJERO",
                    "«Los Acantilados son palabras mayores. Equipa Fluorocarbono para que las piedras sumergidas no corten el sedal, recoge el Minnow sin parar y prepárate cuando salte La Llampuga Dorada.»",
                    "voice_mateo_level3");
            }
            else
            {
                ShowMateoDialog("MATEO, EL VIEJO LONJERO",
                    "«Solo te falta Alta Mar en kayak. Sigue las marcas en la sonda, contrapesa el vuelco con A y D cuando tire de lado, y ten nervios de acero frente a El Coloso del Abismo.»",
                    "voice_mateo_level4");
            }
        }

        private void ShowDawnSummary(NightSessionStats stats)
        {
            _fishingSession?.AbortSession();
            _audioManager.TargetTension = 0f;
            _audioManager.IsFishRunning = false;
            _audioManager.PlayMusic("music_lofi_night", 0.28f);
            _audioManager.PlayAmbience("amb_waves_calm", 0.22f);

            _playerState.nochesJugadas++;
            SaveService.Save(_playerState);

            ShowOnlyScreen(_dawnScreen);

            string reason = stats.capsized
                ? "REGRESO DE EMERGENCIA (VUELCO DE KAYAK)"
                : (stats.endedByDawn ? "EL AMANECER — 06:00 AM" : "FIN DE JORNADA NOCTURNA");

            _dawnHeaderText.text = $"{reason}  •  NOCHE #{stats.nightNumber}";
            _dawnWallOfHonorBanner.gameObject.SetActive(stats.bossDefeatedName == "El Coloso del Abismo");

            RodData rod = _playerState.GetEquippedRodWithDurability();
            int estRepair = _economyService.GetRepairCost(rod);
            string bestFish = stats.biggestFishWeight > 0f
                ? $"{stats.biggestFishName} ({stats.biggestFishWeight:F2} kg)"
                : "Ninguna captura";

            _dawnStatsText.text =
                $"Zona: {stats.locationName}\n" +
                $"Capturas totales: {stats.totalCaptures}\n" +
                $"Especies nuevas descubiertas: {stats.newSpeciesCount}\n" +
                $"Reyes derrotados esta noche: {stats.bossesDefeatedThisNight}\n" +
                $"Mayor ejemplar: {bestFish}\n" +
                $"Mejor racha alcanzada: x{Mathf.Clamp(1f + stats.maxStreakReached * 0.15f, 1f, 5f):F1}\n" +
                $"Ingresos de la noche: +€{stats.moneyEarned}\n" +
                $"Reputación ganada: +{stats.reputationGained} XP\n" +
                $"Incidencias: {stats.linesBroken} roturas sedal, {stats.rodsBroken} roturas caña\n" +
                $"Coste estimado de reparación: €{estRepair}";

            if (stats.caughtSummary.Count == 0)
            {
                _dawnCapturesText.text = stats.capsized
                    ? "El vuelco del kayak arrojó el cubo al mar.\n¡Afloja el freno y contrapesa con A/D la próxima vez!"
                    : "No se registraron capturas esta noche.\nPrueba otro cebo o ajusta el freno en el siguiente lance.";
            }
            else
            {
                int showMax = Mathf.Min(11, stats.caughtSummary.Count);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < showMax; i++)
                {
                    sb.Append("• ").AppendLine(stats.caughtSummary[i]);
                }
                if (stats.caughtSummary.Count > showMax)
                {
                    sb.Append($"... y {stats.caughtSummary.Count - showMax} capturas más.");
                }
                _dawnCapturesText.text = sb.ToString();
            }

            int repLvl = _economyService.GetReputationLevel(_playerState);
            float reflexMs = _economyService.GetHookReflexBonus(_playerState) * 1000f;
            float stabPct = _economyService.GetKayakStabilityBonus(_playerState) * 100f;
            _dawnRankText.text = $"Rango actual: {_economyService.GetReputationTitle(_playerState)} (Nv.{repLvl})  •  Reflejos Clavado: +{reflexMs:F0} ms  •  Estabilidad Kayak: +{stabPct:F0}%";
        }

        private void ExitGame()
        {
            SaveService.Save(_playerState);
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}

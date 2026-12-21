using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Core.Config;
using NightCast.Core.Events;

namespace NightCast.Runtime.UI
{
    /// <summary>
    /// Presenter de Splash, Titulo, Creditos y Prologo narrativo.
    /// </summary>
    public sealed class SplashTitlePresenter
    {
        private readonly Font _font;
        private readonly Action _onPlayClicked;
        private readonly Action _onNewGameClicked;
        private readonly Action _onSettingsClicked;
        private readonly Action _onToggleMute;
        private readonly Action _onPrologueFinished;
        private readonly Action _onExitClicked;

        public RectTransform SplashRoot { get; private set; }
        public RectTransform TitleRoot { get; private set; }
        public RectTransform PrologueRoot { get; private set; }
        public bool IsCreditsOpen => _creditsPanel != null && _creditsPanel.gameObject.activeSelf;

        private RectTransform _creditsPanel;
        private Button _continueBtn;
        private Text _continueBtnText;
        private Button _titleMuteBtn;
        private Text _titleMuteBtnText;

        private int _prologueIndex;
        private Text _prologueTitleText;
        private Text _prologueBodyText;
        private Text _prologuePageText;
        private Image _prologueBgImage;

        public SplashTitlePresenter(
            Transform staticRoot,
            Font font,
            Action onPlayClicked,
            Action onNewGameClicked,
            Action onSettingsClicked,
            Action onToggleMute,
            Action onPrologueFinished,
            Action onExitClicked)
        {
            _font = font;
            _onPlayClicked = onPlayClicked;
            _onNewGameClicked = onNewGameClicked;
            _onSettingsClicked = onSettingsClicked;
            _onToggleMute = onToggleMute;
            _onPrologueFinished = onPrologueFinished;
            _onExitClicked = onExitClicked;

            BuildSplash(staticRoot);
            BuildTitle(staticRoot);
            BuildPrologue(staticRoot);
        }

        private void BuildSplash(Transform root)
        {
            SplashRoot = UIHelper.CreatePanel("SplashScreen", root);
            UIHelper.SetBackgroundImage(SplashRoot, "Art/portada", new Color(0.03f, 0.06f, 0.14f));
            UIHelper.CreateImagePanel("Dim", SplashRoot, new Color(0.01f, 0.03f, 0.08f, 0.42f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("SplashCard", SplashRoot, 0.5f, 0.5f, Vector2.zero, new Vector2(1320, 340),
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

        private void BuildTitle(Transform root)
        {
            TitleRoot = UIHelper.CreatePanel("TitleScreen", root);
            UIHelper.SetBackgroundImage(TitleRoot, "Art/portada", new Color(0.04f, 0.08f, 0.18f));
            UIHelper.CreateImagePanel("Vignette", TitleRoot, new Color(0.01f, 0.03f, 0.07f, 0.32f), 0, 0, 1, 1, false);

            RectTransform banner = UIHelper.CreateHudBg("TitleBanner", TitleRoot, 0.5f, 0.5f, new Vector2(0, 300), new Vector2(1060, 185),
                new Color(0.02f, 0.05f, 0.12f, 0.75f), new Color(0.35f, 0.85f, 1f, 0.65f));
            Text t1 = UIHelper.CreateText("MainTitle", banner, "NIGHT CAST", _font, 82, new Vector2(0, 26), new Vector2(1000, 100), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            t1.color = new Color(0.90f, 0.98f, 1f);
            UIHelper.AddOutline(t1, Color.black, 4f);
            Text t2 = UIHelper.CreateText("SubTitle", banner, "EL CAMINO DEL PESCADOR  •  v1.0", _font, 28, new Vector2(0, -52), new Vector2(900, 46), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            t2.color = new Color(0.55f, 0.90f, 1f);
            UIHelper.AddOutline(t2, Color.black, 2f);

            _continueBtn = UIHelper.CreateButton("PlayBtn", TitleRoot, "JUGAR", _font, new Vector2(0, 120), new Vector2(420, 78), new Vector2(0.5f, 0.5f), 28);
            _continueBtnText = _continueBtn.GetComponentInChildren<Text>();
            _continueBtn.onClick.AddListener(() => _onPlayClicked?.Invoke());
            UIHelper.StyleButton(_continueBtn, new Color(0.10f, 0.36f, 0.54f), new Color(0.45f, 0.92f, 1f));

            Button newGameBtn = UIHelper.CreateButton("NewGameBtn", TitleRoot, "NUEVA PARTIDA / PRÓLOGO", _font, new Vector2(0, 30), new Vector2(420, 66), new Vector2(0.5f, 0.5f), 22);
            newGameBtn.onClick.AddListener(() => _onNewGameClicked?.Invoke());
            UIHelper.StyleButton(newGameBtn, new Color(0.08f, 0.22f, 0.36f), new Color(0.35f, 0.78f, 0.95f));

            Button settingsBtn = UIHelper.CreateButton("SettingsTitleBtn", TitleRoot, "AJUSTES Y CONTROLES", _font, new Vector2(0, -52), new Vector2(420, 66), new Vector2(0.5f, 0.5f), 22);
            settingsBtn.onClick.AddListener(() => _onSettingsClicked?.Invoke());
            UIHelper.StyleButton(settingsBtn, new Color(0.09f, 0.20f, 0.32f), new Color(0.45f, 0.85f, 1f));

            Button creditsBtn = UIHelper.CreateButton("CreditsBtn", TitleRoot, "CRÉDITOS", _font, new Vector2(0, -134), new Vector2(420, 66), new Vector2(0.5f, 0.5f), 23);
            creditsBtn.onClick.AddListener(() => _creditsPanel.gameObject.SetActive(true));
            UIHelper.StyleButton(creditsBtn, new Color(0.10f, 0.16f, 0.28f), new Color(0.45f, 0.75f, 1f));

            Button exitBtn = UIHelper.CreateButton("ExitBtn", TitleRoot, "SALIR", _font, new Vector2(0, -216), new Vector2(420, 66), new Vector2(0.5f, 0.5f), 23);
            exitBtn.onClick.AddListener(() => _onExitClicked?.Invoke());
            UIHelper.StyleButton(exitBtn, new Color(0.34f, 0.10f, 0.14f), new Color(1f, 0.45f, 0.48f));

            _titleMuteBtn = UIHelper.CreateButton("MuteTitleBtn", TitleRoot, "Audio: ON", _font, new Vector2(-40, -40), new Vector2(180, 52), new Vector2(1f, 1f), 20);
            _titleMuteBtnText = _titleMuteBtn.GetComponentInChildren<Text>();
            _titleMuteBtn.onClick.AddListener(() => _onToggleMute?.Invoke());
            UIHelper.StyleButton(_titleMuteBtn, new Color(0.08f, 0.14f, 0.24f, 0.9f), new Color(0.4f, 0.8f, 1f));

            _creditsPanel = UIHelper.CreatePanel("CreditsPanel", TitleRoot);
            _creditsPanel.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.09f, 0.95f);
            RectTransform cbox = UIHelper.CreateHudBg("CredBox", _creditsPanel, 0.5f, 0.5f, Vector2.zero, new Vector2(1180, 620),
                new Color(0.05f, 0.09f, 0.18f, 0.98f), new Color(0.4f, 0.85f, 1f));
            UIHelper.CreateText("CredTitle", cbox, "CRÉDITOS", _font, 52, new Vector2(0, 230), new Vector2(900, 70), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            Text cbody = UIHelper.CreateText("CredBody", cbox, NarrativeCatalog.CreditsBody, _font, 26, new Vector2(0, 10), new Vector2(1080, 380), new Vector2(0.5f, 0.5f));
            cbody.color = new Color(0.86f, 0.94f, 1f);
            Button closeCred = UIHelper.CreateButton("CloseCredBtn", cbox, "CERRAR", _font, new Vector2(0, -235), new Vector2(260, 66), new Vector2(0.5f, 0.5f), 24);
            closeCred.onClick.AddListener(() => _creditsPanel.gameObject.SetActive(false));
            UIHelper.StyleButton(closeCred, new Color(0.14f, 0.24f, 0.40f), new Color(0.45f, 0.85f, 1f));
            _creditsPanel.gameObject.SetActive(false);
        }

        private void BuildPrologue(Transform root)
        {
            PrologueRoot = UIHelper.CreatePanel("PrologueScreen", root);
            _prologueBgImage = PrologueRoot.gameObject.AddComponent<Image>();
            _prologueBgImage.color = new Color(0.04f, 0.07f, 0.14f);
            UIHelper.CreateImagePanel("Darken", PrologueRoot, new Color(0.01f, 0.03f, 0.08f, 0.62f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("PrologueCard", PrologueRoot, 0.5f, 0.5f, new Vector2(0, 10), new Vector2(1280, 560),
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

        public void RefreshTitle(bool hasSave, bool audioMuted)
        {
            _creditsPanel.gameObject.SetActive(false);
            if (_continueBtnText != null) _continueBtnText.text = hasSave ? "CONTINUAR PARTIDA" : "JUGAR";
            UpdateMuteLabel(audioMuted);
        }

        public void UpdateMuteLabel(bool audioMuted)
        {
            if (_titleMuteBtnText != null) _titleMuteBtnText.text = audioMuted ? "Audio: OFF" : "Audio: ON";
        }

        public void CloseCredits()
        {
            if (_creditsPanel != null) _creditsPanel.gameObject.SetActive(false);
        }

        public void HandlePrologueKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                AdvancePrologue();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                FinishPrologue();
            }
        }

        public void StartPrologue()
        {
            _prologueIndex = 0;
            RefreshPrologueSlide();
        }

        private void RefreshPrologueSlide()
        {
            var slides = NarrativeCatalog.PrologueSlides;
            var slide = slides[_prologueIndex];

            _prologueTitleText.text = slide.Title;
            _prologueBodyText.text = slide.Body;
            _prologuePageText.text = $"{_prologueIndex + 1} / {slides.Length}";

            Sprite bg = UIHelper.LoadSprite(slide.BackgroundSprite, false);
            if (bg != null)
            {
                _prologueBgImage.sprite = bg;
                _prologueBgImage.color = Color.white;
            }
            if (!string.IsNullOrEmpty(slide.VoiceClip))
            {
                EventBus<PlayVoiceEvent>.Raise(new PlayVoiceEvent(slide.VoiceClip));
            }
        }

        private void AdvancePrologue()
        {
            _prologueIndex++;
            if (_prologueIndex >= NarrativeCatalog.PrologueSlides.Length)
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
            EventBus<StopVoiceEvent>.Raise(new StopVoiceEvent());
            _onPrologueFinished?.Invoke();
        }
    }

    /// <summary>
    /// Presenter del Puerto Base y del modal doblado de Mateo.
    /// </summary>
    public sealed class PortHubPresenter
    {
        private readonly Font _font;
        private readonly EconomyService _economyService;

        public RectTransform PortRoot { get; private set; }
        public RectTransform MateoOverlayRoot { get; private set; }

        private Text _portMoneyText;
        private Text _portRankText;
        private Text _portGearText;
        private Text _portWarningText;
        private Text _portObjectiveText;
        private Text _portFreeModeBadge;
        private Text _portMuteBtnText;
        private Button _emergencyAidBtn;
        private Text _emergencyAidBtnText;
        private Action _onEmergencyAid;

        private Text _mateoNameText;
        private Text _mateoDialogText;
        private Action _onMateoClosed;

        public bool IsMateoOpen => MateoOverlayRoot != null && MateoOverlayRoot.gameObject.activeInHierarchy;

        public PortHubPresenter(
            Transform staticRoot,
            Transform modalRoot,
            Font font,
            EconomyService economyService,
            Action onOpenMap,
            Action onOpenGarage,
            Action onOpenShop,
            Action onOpenJournal,
            Action onBackToTitle,
            Action onToggleMute,
            Action onOpenSettings,
            Action onTalkMateo,
            Action onEmergencyAid)
        {
            _font = font;
            _economyService = economyService;
            _onEmergencyAid = onEmergencyAid;

            BuildPort(staticRoot, onOpenMap, onOpenGarage, onOpenShop, onOpenJournal, onBackToTitle, onToggleMute, onOpenSettings, onTalkMateo);
            BuildMateoOverlay(modalRoot);
        }

        private void BuildPort(
            Transform root,
            Action onOpenMap,
            Action onOpenGarage,
            Action onOpenShop,
            Action onOpenJournal,
            Action onBackToTitle,
            Action onToggleMute,
            Action onOpenSettings,
            Action onTalkMateo)
        {
            PortRoot = UIHelper.CreatePanel("PortScreen", root);
            UIHelper.SetBackgroundImage(PortRoot, "Art/bg_puerto", new Color(0.05f, 0.09f, 0.17f));
            UIHelper.CreateImagePanel("PortScrim", PortRoot, new Color(0.01f, 0.03f, 0.08f, 0.45f), 0, 0, 1, 1, false);

            RectTransform topBar = UIHelper.CreateHudBg("PortTopBar", PortRoot, 0.5f, 1f, new Vector2(0, -28), new Vector2(1740, 86),
                new Color(0.02f, 0.05f, 0.12f, 0.88f), new Color(0.35f, 0.78f, 1f, 0.75f));

            _portMoneyText = UIHelper.CreateText("PortMoney", topBar, "€65", _font, 36, new Vector2(-710, 0), new Vector2(280, 60), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _portMoneyText.color = new Color(1f, 0.88f, 0.30f);

            _portRankText = UIHelper.CreateText("PortRank", topBar, "Rango: Aprendiz de Orilla (Nv.1)", _font, 25, new Vector2(-280, 0), new Vector2(540, 56), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _portRankText.color = new Color(0.55f, 0.94f, 1f);

            _portGearText = UIHelper.CreateText("PortGear", topBar, "", _font, 22, new Vector2(360, 0), new Vector2(720, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight);
            _portGearText.color = new Color(0.86f, 0.95f, 1f);

            Text portTitle = UIHelper.CreateText("PortTitle", PortRoot, "PUERTO BASE", _font, 64, new Vector2(0, 355), new Vector2(900, 86), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(portTitle, Color.black, 3f);

            _portFreeModeBadge = UIHelper.CreateText("FreeModeBadge", PortRoot, "", _font, 23, new Vector2(0, 294), new Vector2(1180, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _portFreeModeBadge.color = new Color(1f, 0.85f, 0.30f);
            UIHelper.AddOutline(_portFreeModeBadge, Color.black, 2f);

            RectTransform objBanner = UIHelper.CreateHudBg("PortObjectiveBanner", PortRoot, 0.5f, 0.5f, new Vector2(0, 234), new Vector2(1220, 48),
                new Color(0.03f, 0.10f, 0.20f, 0.88f), new Color(0.42f, 0.90f, 1f, 0.78f));
            _portObjectiveText = UIHelper.CreateText("PortObjectiveTxt", objBanner, "", _font, 20, Vector2.zero, new Vector2(1180, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _portObjectiveText.color = new Color(0.88f, 0.98f, 1f);

            Sprite mateoSp = UIHelper.LoadSprite("Art/mateo", true);
            RectTransform mateoCard = UIHelper.CreateHudBg("MateoDock", PortRoot, 0f, 0f, new Vector2(48, 42), new Vector2(230, 310),
                new Color(0.03f, 0.06f, 0.12f, 0.72f), new Color(0.95f, 0.78f, 0.30f, 0.75f));
            RectTransform mateoImg = UIHelper.CreateCenteredSprite("MateoSprite", mateoCard, mateoSp, new Vector2(180, 230), new Vector2(0.5f, 0.5f), new Color(0.9f, 0.75f, 0.2f));
            mateoImg.anchoredPosition = new Vector2(0, 22);
            Button talkMateoBtn = UIHelper.CreateButton("TalkMateo", mateoCard, "Hablar con Mateo", _font, new Vector2(0, -124), new Vector2(204, 44), new Vector2(0.5f, 0.5f), 18);
            talkMateoBtn.onClick.AddListener(() => onTalkMateo?.Invoke());
            UIHelper.StyleButton(talkMateoBtn, new Color(0.24f, 0.18f, 0.06f), new Color(0.98f, 0.80f, 0.30f));

            Button btnMap = UIHelper.CreateButton("MapBtn", PortRoot, "MAPA DE LA COSTA\n(Salir a Pescar • Niveles 1 a 4)", _font, new Vector2(0, 125), new Vector2(560, 130), new Vector2(0.5f, 0.5f), 28);
            btnMap.onClick.AddListener(() => { EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.30f, 1.30f)); onOpenMap?.Invoke(); });
            UIHelper.StyleButton(btnMap, new Color(0.10f, 0.38f, 0.56f, 0.95f), new Color(0.45f, 0.94f, 1f));

            Button btnGarage = UIHelper.CreateButton("GarageBtn", PortRoot, "GARAJE DE APAREJOS\n(Cañas, Carretes, Líneas y Cebos)", _font, new Vector2(-380, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnGarage.onClick.AddListener(() => { EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.26f, 1.32f)); onOpenGarage?.Invoke(); });
            UIHelper.StyleButton(btnGarage, new Color(0.08f, 0.16f, 0.30f, 0.95f), new Color(0.45f, 0.82f, 1f));

            Button btnShop = UIHelper.CreateButton("ShopBtn", PortRoot, "LONJA Y TIENDA\n(Reparar, Equipo y Licencias)", _font, new Vector2(0, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnShop.onClick.AddListener(() => { EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.26f, 1.25f)); onOpenShop?.Invoke(); });
            UIHelper.StyleButton(btnShop, new Color(0.24f, 0.16f, 0.08f, 0.95f), new Color(1f, 0.78f, 0.32f));

            Button btnJournal = UIHelper.CreateButton("JournalBtn", PortRoot, "CUADERNO DE CAPTURAS\n(Bestiario y Reyes de la Noche)", _font, new Vector2(380, -45), new Vector2(360, 125), new Vector2(0.5f, 0.5f), 22);
            btnJournal.onClick.AddListener(() => { EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.26f, 1.36f)); onOpenJournal?.Invoke(); });
            UIHelper.StyleButton(btnJournal, new Color(0.10f, 0.24f, 0.22f, 0.95f), new Color(0.35f, 0.95f, 0.70f));

            _portWarningText = UIHelper.CreateText("PortWarning", PortRoot, "", _font, 23, new Vector2(0, -155), new Vector2(1120, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _portWarningText.color = new Color(1f, 0.55f, 0.42f);
            UIHelper.AddOutline(_portWarningText, Color.black, 2f);

            _emergencyAidBtn = UIHelper.CreateButton("EmergencyAidBtn", PortRoot, "AYUDA DE LA COFRADÍA (GRATIS)", _font, new Vector2(0, -212), new Vector2(540, 52), new Vector2(0.5f, 0.5f), 20);
            _emergencyAidBtnText = _emergencyAidBtn.GetComponentInChildren<Text>();
            _emergencyAidBtn.onClick.AddListener(() => _onEmergencyAid?.Invoke());
            UIHelper.StyleButton(_emergencyAidBtn, new Color(0.14f, 0.40f, 0.24f), new Color(0.45f, 1f, 0.65f));
            _emergencyAidBtn.gameObject.SetActive(false);

            Button backTitleBtn = UIHelper.CreateButton("BackTitleBtn", PortRoot, "Menú Principal", _font, new Vector2(0, -295), new Vector2(280, 62), new Vector2(0.5f, 0.5f), 22);
            backTitleBtn.onClick.AddListener(() => onBackToTitle?.Invoke());
            UIHelper.StyleButton(backTitleBtn, new Color(0.12f, 0.15f, 0.24f, 0.92f), new Color(0.55f, 0.70f, 0.88f));

            Button portSettingsBtn = UIHelper.CreateButton("SettingsPortBtn", PortRoot, "Ajustes / Controles", _font, new Vector2(-238, 42), new Vector2(230, 52), new Vector2(1f, 0f), 19);
            portSettingsBtn.onClick.AddListener(() => onOpenSettings?.Invoke());
            UIHelper.StyleButton(portSettingsBtn, new Color(0.08f, 0.16f, 0.28f, 0.92f), new Color(0.45f, 0.85f, 1f));

            Button portMuteBtn = UIHelper.CreateButton("MutePortBtn", PortRoot, "Audio: ON", _font, new Vector2(-42, 42), new Vector2(180, 52), new Vector2(1f, 0f), 20);
            _portMuteBtnText = portMuteBtn.GetComponentInChildren<Text>();
            portMuteBtn.onClick.AddListener(() => onToggleMute?.Invoke());
            UIHelper.StyleButton(portMuteBtn, new Color(0.08f, 0.14f, 0.24f, 0.9f), new Color(0.4f, 0.8f, 1f));
        }

        private void BuildMateoOverlay(Transform root)
        {
            MateoOverlayRoot = UIHelper.CreatePanel("MateoOverlay", root);
            MateoOverlayRoot.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.07f, 0.82f);

            RectTransform box = UIHelper.CreateHudBg("MateoBox", MateoOverlayRoot, 0.5f, 0.5f, Vector2.zero, new Vector2(1320, 420),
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

            MateoOverlayRoot.gameObject.SetActive(false);
        }

        public void RefreshPort(PlayerState player)
        {
            _portWarningText.text = "";
            UpdateMuteLabel(player.audioMuted);

            EquippedLoadout loadout = player.GetEquippedLoadout();
            int durPct = Mathf.RoundToInt(loadout.DurabilityRatio * 100f);
            int baitCount = player.GetBaitStock(loadout.Bait.id);

            _portMoneyText.text = $"€{player.dinero}";
            _portRankText.text = $"{_economyService.GetReputationTitle(player)}  (Nv.{_economyService.GetReputationLevel(player)} • Noche #{player.nochesJugadas})";
            _portGearText.text = $"{loadout.Rod.nombre} ({durPct}%)  |  {loadout.Line.nombre}  |  {loadout.Bait.nombre} ({baitCount})";

            int kings = player.defeatedBossIds.Count;
            _portFreeModeBadge.text = player.freeModeUnlocked
                ? "★ MURO DE HONOR DE LA LONJA — MODO LIBRE DE CAZA DE RÉCORDS ACTIVO (4/4 REYES) ★"
                : $"Reyes de la Noche derrotados: {kings} / 4  •  {loadout.Reel.nombre}";

            if (_portObjectiveText != null)
            {
                _portObjectiveText.text = _economyService.GetNextObjectiveText(player);
            }

            bool needsAid = _economyService.NeedsEmergencyAid(player, out string aidDesc);
            if (_emergencyAidBtn != null)
            {
                _emergencyAidBtn.gameObject.SetActive(needsAid);
                if (needsAid)
                {
                    _portWarningText.text = aidDesc;
                    if (_emergencyAidBtnText != null) _emergencyAidBtnText.text = "RECIBIR AYUDA DE LA COFRADÍA (GRATIS)";
                }
            }
        }

        public void UpdateMuteLabel(bool audioMuted)
        {
            if (_portMuteBtnText != null) _portMuteBtnText.text = audioMuted ? "Audio: OFF" : "Audio: ON";
        }

        public void ShowMateoDialog(MateoDialogData dialog, Action onClosed = null)
        {
            _mateoNameText.text = dialog.SpeakerTitle;
            _mateoDialogText.text = dialog.Message;
            _onMateoClosed = onClosed;
            MateoOverlayRoot.SetAsLastSibling();
            MateoOverlayRoot.gameObject.SetActive(true);
            if (!string.IsNullOrEmpty(dialog.VoiceClip))
            {
                EventBus<PlayVoiceEvent>.Raise(new PlayVoiceEvent(dialog.VoiceClip));
            }
        }

        public void CloseMateoDialog()
        {
            EventBus<StopVoiceEvent>.Raise(new StopVoiceEvent());
            MateoOverlayRoot.gameObject.SetActive(false);
            var cb = _onMateoClosed;
            _onMateoClosed = null;
            cb?.Invoke();
        }
    }

    /// <summary>
    /// Presenter de la pantalla de Resumen del Amanecer.
    /// </summary>
    public sealed class DawnSummaryPresenter
    {
        private readonly Font _font;
        private readonly EconomyService _economyService;
        private readonly StringBuilder _sb = new StringBuilder(512);

        public RectTransform DawnRoot { get; private set; }

        private Text _dawnHeaderText;
        private Text _dawnStatsText;
        private Text _dawnCapturesText;
        private Text _dawnRankText;
        private RectTransform _dawnWallOfHonorBanner;

        public DawnSummaryPresenter(Transform staticRoot, Font font, EconomyService economyService, Action onReturnToPort)
        {
            _font = font;
            _economyService = economyService;
            BuildDawn(staticRoot, onReturnToPort);
        }

        private void BuildDawn(Transform root, Action onReturnToPort)
        {
            DawnRoot = UIHelper.CreatePanel("DawnScreen", root);
            UIHelper.SetBackgroundImage(DawnRoot, "Art/bg_amanecer", new Color(0.24f, 0.16f, 0.22f));
            UIHelper.CreateImagePanel("DawnScrim", DawnRoot, new Color(0.03f, 0.03f, 0.08f, 0.52f), 0, 0, 1, 1, false);

            RectTransform card = UIHelper.CreateHudBg("DawnCard", DawnRoot, 0.5f, 0.5f, Vector2.zero, new Vector2(1380, 820),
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

            RectTransform leftBox = UIHelper.CreateHudBg("LeftBox", card, 0.5f, 0.5f, new Vector2(-330, -10), new Vector2(600, 440),
                new Color(0.03f, 0.07f, 0.15f, 0.9f), new Color(0.35f, 0.72f, 0.95f, 0.55f));
            UIHelper.CreateText("LTitle", leftBox, "BALANCE DE LA JORNADA", _font, 28, new Vector2(0, 185), new Vector2(560, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(0.55f, 0.90f, 1f);
            _dawnStatsText = UIHelper.CreateText("LBody", leftBox, "", _font, 25, new Vector2(0, -10), new Vector2(540, 350), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _dawnStatsText.color = Color.white;

            RectTransform rightBox = UIHelper.CreateHudBg("RightBox", card, 0.5f, 0.5f, new Vector2(330, -10), new Vector2(600, 440),
                new Color(0.03f, 0.07f, 0.15f, 0.9f), new Color(0.35f, 0.90f, 0.65f, 0.55f));
            UIHelper.CreateText("RTitle", rightBox, "CAPTURAS REGISTRADAS", _font, 28, new Vector2(0, 185), new Vector2(560, 44), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(0.45f, 1f, 0.70f);
            _dawnCapturesText = UIHelper.CreateText("RBody", rightBox, "", _font, 22, new Vector2(0, -10), new Vector2(540, 350), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _dawnCapturesText.color = new Color(0.86f, 0.96f, 0.90f);

            _dawnRankText = UIHelper.CreateText("DawnRank", card, "", _font, 24, new Vector2(0, -268), new Vector2(1240, 46), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _dawnRankText.color = new Color(0.65f, 0.95f, 1f);

            Button backPortBtn = UIHelper.CreateButton("DawnPortBtn", card, "REGRESAR AL PUERTO BASE", _font, new Vector2(0, -345), new Vector2(440, 74), new Vector2(0.5f, 0.5f), 26);
            backPortBtn.onClick.AddListener(() => onReturnToPort?.Invoke());
            UIHelper.StyleButton(backPortBtn, new Color(0.12f, 0.36f, 0.54f), new Color(0.50f, 0.95f, 1f));
        }

        public void ShowSummary(PlayerState player, NightSessionStats stats)
        {
            string reason = stats.capsized
                ? "REGRESO DE EMERGENCIA (VUELCO DE KAYAK)"
                : (stats.endedByDawn ? "EL AMANECER — 06:00 AM" : "FIN DE JORNADA NOCTURNA");

            _dawnHeaderText.text = $"{reason}  •  NOCHE #{stats.nightNumber}";
            _dawnWallOfHonorBanner.gameObject.SetActive(stats.bossDefeatedName == "El Coloso del Abismo");

            RodData rod = player.GetEquippedRodWithDurability();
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
                $"Mejor racha alcanzada: x{Mathf.Clamp(1f + stats.maxStreakReached * FishingBalanceConfig.StreakStep, 1f, FishingBalanceConfig.StreakCap):F1}\n" +
                $"Ingresos de la noche: +€{stats.moneyEarned}\n" +
                $"Reputación ganada: +{stats.reputationGained} XP\n" +
                $"Incidencias: {stats.linesBroken} roturas sedal, {stats.rodsBroken} roturas caña\n" +
                $"Coste estimado de reparación: €{estRepair}";

            if (stats.caughtSummary.Count == 0)
            {
                if (stats.capsized)
                    _dawnCapturesText.text = "El vuelco del kayak arrojó el cubo al mar.\n¡Afloja el freno y contrapesa con A/D la próxima vez!";
                else if (stats.rodsBroken > 0)
                    _dawnCapturesText.text = "Tu caña se partió durante la jornada.\nRepárala en la Lonja (o pide la Ayuda de la Cofradía si estás sin fondos).";
                else
                    _dawnCapturesText.text = "No se registraron capturas esta noche.\nPrueba a lanzar más lejos o ajustar el freno en el siguiente lance.";
            }
            else
            {
                int showMax = Mathf.Min(11, stats.caughtSummary.Count);
                _sb.Clear();
                for (int i = 0; i < showMax; i++)
                {
                    _sb.Append("• ").AppendLine(stats.caughtSummary[i]);
                }
                if (stats.caughtSummary.Count > showMax)
                {
                    _sb.Append($"... y {stats.caughtSummary.Count - showMax} capturas más.");
                }
                _dawnCapturesText.text = _sb.ToString();
            }

            int repLvl = _economyService.GetReputationLevel(player);
            float reflexMs = _economyService.GetHookReflexBonus(player) * 1000f;
            float stabPct = _economyService.GetKayakStabilityBonus(player) * 100f;
            _dawnRankText.text = $"Rango: {_economyService.GetReputationTitle(player)} (Nv.{repLvl})  •  Reflejos +{reflexMs:F0}ms  •  Estabilidad Kayak +{stabPct:F0}%";
        }
    }
}

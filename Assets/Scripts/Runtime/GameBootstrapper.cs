using UnityEngine;
using NightCast.Core;
using NightCast.Core.Config;
using NightCast.Core.Events;
using NightCast.Juice;
using NightCast.Runtime.Fishing;
using NightCast.Runtime.UI;

namespace NightCast.Runtime
{
    /// <summary>
    /// Composition Root unico (Zero-Inspector Wiring) para Night Cast: El Camino del Pescador.
    /// Instancia servicios Core, gestores de Juice, sub-Canvas aislados, enrutador de pantallas
    /// y presenters MVP sin requerir ninguna referencia manual en el Inspector.
    /// </summary>
    public partial class GameBootstrapper : MonoBehaviour, IFishingSessionCallbacks
    {
        // Core Services & Controllers
        private PlayerState _playerState;
        private EconomyService _economyService;
        private FishingPhysics _fishingPhysics;
        private FishingInputReader _fishingInput;
        private FishingSessionController _fishingSession;

        // Juice Managers
        private FeedbackManager _feedbackManager;
        private AudioManager _audioManager;

        // UI Infrastructure & Core Presenters
        private CanvasHierarchy _canvasHierarchy;
        private ScreenRouter _screenRouter;
        private Font _font;
        private RectTransform _fishingScreen;

        private SplashTitlePresenter _splashTitlePresenter;
        private PortHubPresenter _portHubPresenter;
        private DawnSummaryPresenter _dawnPresenter;
        private PauseSettingsPresenter _pauseSettingsPresenter;
        private CatchPopupPresenter _catchPopupPresenter;

        // Splash & Narrative Pending Flags
        private float _splashTimer;
        private bool _isSplashActive = true;
        private bool _brokeExpensiveRodPending;
        private bool _epiloguePending;

        // EventBus bindings
        private EventBinding<SaveRequestedEvent> _saveBinding;
        private bool _eventsRegistered;

        /// <summary>
        /// Garantiza Zero-Inspector Wiring en cualquier escena (incluida una escena vacia):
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
            _audioManager.SetVolumes(_playerState.musicVolume, _playerState.sfxVolume);

            _saveBinding = new EventBinding<SaveRequestedEvent>(OnSaveRequested);
            RegisterEvents();

            BuildApplicationUI();

            _screenRouter.ShowOnly(ScreenId.Splash);
            _isSplashActive = true;
            _splashTimer = 0f;
            EventBus<PlayAmbienceEvent>.Raise(new PlayAmbienceEvent("amb_waves_calm", 0.22f));
        }

        private void OnEnable()
        {
            RegisterEvents();
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        private void OnDestroy()
        {
            UnregisterEvents();
            _fishingSession?.AbortSession();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveService.FlushIfDirty(_playerState, Time.unscaledTime, forceImmediate: true);
            }
        }

        private void OnApplicationQuit()
        {
            SaveService.Save(_playerState);
        }

        private void RegisterEvents()
        {
            if (_eventsRegistered || _saveBinding == null) return;
            EventBus<SaveRequestedEvent>.Register(_saveBinding);
            _eventsRegistered = true;
        }

        private void UnregisterEvents()
        {
            if (!_eventsRegistered) return;
            EventBus<SaveRequestedEvent>.Deregister(_saveBinding);
            _eventsRegistered = false;
        }

        private void OnSaveRequested(SaveRequestedEvent evt)
        {
            if (evt.Immediate)
            {
                SaveService.Save(_playerState);
            }
            else
            {
                SaveService.MarkDirty();
            }
        }

        private void BuildApplicationUI()
        {
            _canvasHierarchy = new CanvasHierarchy();
            _screenRouter = new ScreenRouter();
            _font = _canvasHierarchy.DefaultFont;
            _fishingScreen = _canvasHierarchy.FishingRoot;

            Transform staticRoot = _canvasHierarchy.StaticMenusRoot;
            Transform modalRoot = _canvasHierarchy.ModalOverlayRoot;

            _splashTitlePresenter = new SplashTitlePresenter(
                staticRoot, _font,
                OnTitlePlayClicked,
                OnNewGameClicked,
                OpenSettingsFromMenu,
                ToggleAudioMute,
                FinishPrologue,
                ExitGame);

            _portHubPresenter = new PortHubPresenter(
                staticRoot, modalRoot, _font, _economyService,
                ShowMapScreen,
                ShowGarageScreen,
                ShowShopScreen,
                ShowJournalScreen,
                ShowTitleScreen,
                ToggleAudioMute,
                OpenSettingsFromMenu,
                OnTalkToMateoClicked,
                OnPortEmergencyAidClicked);

            _dawnPresenter = new DawnSummaryPresenter(staticRoot, _font, _economyService, ShowPortScreen);

            _pauseSettingsPresenter = new PauseSettingsPresenter(
                modalRoot, _font,
                ClosePauseOrSettings,
                OnReturnToPortFromPause,
                ToggleAudioMute,
                OnAudioVolumesChanged);

            _catchPopupPresenter = new CatchPopupPresenter(_canvasHierarchy.FishingHudRoot, _font);

            BuildMetaPresenters(staticRoot);
            BuildFishingScreen(_canvasHierarchy);

            _screenRouter.Register(ScreenId.Splash, _splashTitlePresenter.SplashRoot);
            _screenRouter.Register(ScreenId.Title, _splashTitlePresenter.TitleRoot);
            _screenRouter.Register(ScreenId.Prologue, _splashTitlePresenter.PrologueRoot);
            _screenRouter.Register(ScreenId.Port, _portHubPresenter.PortRoot);
            _screenRouter.Register(ScreenId.Garage, _garagePresenter.Root);
            _screenRouter.Register(ScreenId.Shop, _shopPresenter.Root);
            _screenRouter.Register(ScreenId.Journal, _journalPresenter.Root);
            _screenRouter.Register(ScreenId.Map, _mapPresenter.Root);
            _screenRouter.Register(ScreenId.Fishing, _fishingScreen);
            _screenRouter.Register(ScreenId.Dawn, _dawnPresenter.DawnRoot);
        }

        private void Update()
        {
            SaveService.FlushIfDirty(_playerState, Time.unscaledTime);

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

            if (_pauseSettingsPresenter != null && _pauseSettingsPresenter.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ClosePauseOrSettings();
                }
                return;
            }

            if (_portHubPresenter != null && _portHubPresenter.IsMateoOpen)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                {
                    _portHubPresenter.CloseMateoDialog();
                    _fishingInput?.SuppressNextFrame();
                }
                return;
            }

            if (_screenRouter != null)
            {
                if (_screenRouter.IsActive(ScreenId.Fishing))
                {
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        OpenFishingPause();
                        return;
                    }
                    UpdateFishingLoop();
                    _catchPopupPresenter?.Tick(Time.deltaTime);
                    return;
                }

                if (_screenRouter.IsActive(ScreenId.Prologue))
                {
                    _splashTitlePresenter?.HandlePrologueKeyboard();
                    return;
                }

                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (_screenRouter.IsActive(ScreenId.Title) && _splashTitlePresenter != null && _splashTitlePresenter.IsCreditsOpen)
                    {
                        _splashTitlePresenter.CloseCredits();
                    }
                    else if (_screenRouter.IsActive(ScreenId.Garage) ||
                             _screenRouter.IsActive(ScreenId.Shop) ||
                             _screenRouter.IsActive(ScreenId.Journal) ||
                             _screenRouter.IsActive(ScreenId.Map))
                    {
                        ShowPortScreen();
                    }
                }
            }
        }

        private void OpenSettingsFromMenu()
        {
            _pauseSettingsPresenter?.Open(_playerState, inFishing: false);
        }

        private void OpenFishingPause()
        {
            _fishingSession?.SetPaused(true);
            _pauseSettingsPresenter?.Open(_playerState, inFishing: true);
        }

        private void ClosePauseOrSettings()
        {
            _pauseSettingsPresenter?.Close();
            if (_screenRouter != null && _screenRouter.IsActive(ScreenId.Fishing))
            {
                _fishingSession?.SetPaused(false);
                _fishingInput?.SuppressNextFrame();
            }
        }

        private void OnReturnToPortFromPause()
        {
            _pauseSettingsPresenter?.Close();
            _fishingSession?.SetPaused(false);
            EndNightManually();
        }

        private void OnAudioVolumesChanged(float musicVol, float sfxVol)
        {
            _playerState.musicVolume = Mathf.Clamp01(musicVol);
            _playerState.sfxVolume = Mathf.Clamp01(sfxVol);
            _playerState.volumesInitialized = true;
            EventBus<AudioVolumeChangedEvent>.Raise(new AudioVolumeChangedEvent(_playerState.musicVolume, _playerState.sfxVolume));
            EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
        }

        private void OnPortEmergencyAidClicked()
        {
            if (_economyService.ApplyEmergencyAid(_playerState, out string msg))
            {
                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_catch_fanfare", 0.7f, 1.05f));
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(true));
                _portHubPresenter.RefreshPort(_playerState);
                _portHubPresenter.ShowMateoDialog(new MateoDialogData(
                    "mateo_aid", "MATEO — AYUDA DE LA COFRADÍA", msg, "voice_mateo_intro"));
            }
        }

        private void ToggleAudioMute()
        {
            _playerState.audioMuted = !_playerState.audioMuted;
            EventBus<AudioMuteChangedEvent>.Raise(new AudioMuteChangedEvent(_playerState.audioMuted));
            EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
            RefreshMuteLabels();
        }

        private void RefreshMuteLabels()
        {
            _splashTitlePresenter?.UpdateMuteLabel(_playerState.audioMuted);
            _portHubPresenter?.UpdateMuteLabel(_playerState.audioMuted);
            _pauseSettingsPresenter?.UpdateMuteState(_playerState.audioMuted);
            if (_fishMuteBtnText != null) _fishMuteBtnText.text = _playerState.audioMuted ? "Mudo" : "Sonido";
        }

        private void ShowTitleScreen()
        {
            _fishingSession?.AbortSession();
            _pauseSettingsPresenter?.Close();
            _catchPopupPresenter?.Hide();
            EventBus<TensionAudioEvent>.Raise(new TensionAudioEvent(0f, false));
            EventBus<StopVoiceEvent>.Raise(new StopVoiceEvent());
            EventBus<PlayMusicEvent>.Raise(new PlayMusicEvent("music_lofi_night", 0.26f));
            EventBus<PlayAmbienceEvent>.Raise(new PlayAmbienceEvent("amb_waves_calm", 0.20f));

            _splashTitlePresenter.RefreshTitle(SaveService.HasSave(), _playerState.audioMuted);
            RefreshMuteLabels();
            _screenRouter.ShowOnly(ScreenId.Title);
        }

        private void OnTitlePlayClicked()
        {
            EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.5f, 1.0f));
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
            EventBus<AudioMuteChangedEvent>.Raise(new AudioMuteChangedEvent(_playerState.audioMuted));
            EventBus<AudioVolumeChangedEvent>.Raise(new AudioVolumeChangedEvent(_playerState.musicVolume, _playerState.sfxVolume));
            SaveService.Save(_playerState);
            StartPrologue();
        }

        private void StartPrologue()
        {
            _screenRouter.ShowOnly(ScreenId.Prologue);
            _splashTitlePresenter.StartPrologue();
        }

        private void FinishPrologue()
        {
            _playerState.prologueSeen = true;
            SaveService.Save(_playerState);
            ShowPortScreen();
        }

        private void ShowPortScreen()
        {
            _fishingSession?.AbortSession();
            _pauseSettingsPresenter?.Close();
            _catchPopupPresenter?.Hide();
            EventBus<TensionAudioEvent>.Raise(new TensionAudioEvent(0f, false));
            EventBus<PlayMusicEvent>.Raise(new PlayMusicEvent("music_lofi_night", 0.26f));
            EventBus<PlayAmbienceEvent>.Raise(new PlayAmbienceEvent("amb_waves_calm", 0.20f));
            SaveService.FlushIfDirty(_playerState, Time.unscaledTime, forceImmediate: true);

            _screenRouter.ShowOnly(ScreenId.Port);
            _portHubPresenter.RefreshPort(_playerState);
            RefreshMuteLabels();

            // Dialogos contextuales doblados de Mateo
            if (!_playerState.HasSeenDialog(NarrativeCatalog.MateoIntro.DialogKey))
            {
                _playerState.MarkDialogSeen(NarrativeCatalog.MateoIntro.DialogKey);
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                _portHubPresenter.ShowMateoDialog(NarrativeCatalog.MateoIntro);
            }
            else if (_epiloguePending)
            {
                _epiloguePending = false;
                _playerState.MarkDialogSeen(NarrativeCatalog.MateoEpilogue.DialogKey);
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                _portHubPresenter.ShowMateoDialog(NarrativeCatalog.MateoEpilogue);
            }
            else if (_brokeExpensiveRodPending)
            {
                _brokeExpensiveRodPending = false;
                _portHubPresenter.ShowMateoDialog(NarrativeCatalog.MateoBrokenRod);
            }
        }

        private void OnTalkToMateoClicked()
        {
            _portHubPresenter.ShowMateoDialog(NarrativeCatalog.GetMateoDockTip(_playerState));
        }

        private void ShowDawnSummary(NightSessionStats stats)
        {
            _fishingSession?.AbortSession();
            _pauseSettingsPresenter?.Close();
            _catchPopupPresenter?.Hide();
            EventBus<TensionAudioEvent>.Raise(new TensionAudioEvent(0f, false));
            EventBus<PlayMusicEvent>.Raise(new PlayMusicEvent("music_lofi_night", 0.28f));
            EventBus<PlayAmbienceEvent>.Raise(new PlayAmbienceEvent("amb_waves_calm", 0.22f));

            _playerState.nochesJugadas++;
            SaveService.Save(_playerState);

            _screenRouter.ShowOnly(ScreenId.Dawn);
            _dawnPresenter.ShowSummary(_playerState, stats);
        }

        private void ExitGame()
        {
            SaveService.Save(_playerState);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

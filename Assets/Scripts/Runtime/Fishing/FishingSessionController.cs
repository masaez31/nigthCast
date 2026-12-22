using System.Collections.Generic;
using UnityEngine;
using NightCast.Core;
using NightCast.Core.FSM;

namespace NightCast.Runtime.Fishing
{
    public enum FishingSessionState
    {
        Idle,
        Casting,
        WorkingLure,
        WaitingBite,
        HookingWindow,
        Fighting,
        Resolution
    }

    /// <summary>
    /// Puertos de salida desde FishingSessionController hacia UI, Audio y Feedback.
    /// En Fase 2 migrara transparentemente al EventBus tipado.
    /// </summary>
    public interface IFishingSessionCallbacks
    {
        void OnFishingLog(string message);
        void OnFloatingText(string message, Color color, Vector2 pos, int fontSize = 46, float duration = 2.3f);
        void OnSplashBurst(Vector2 pos, int count = 10, Color? tint = null);
        void OnScreenShake(float duration, float magnitude);
        void OnLightningFlash();
        void OnPlaySfx(string clipName, float volumeScale = 1.0f, float pitch = 1.0f);
        void OnBossMusicChanged(bool active);
        void OnTensionAudioChanged(float normalizedTension, bool isFishRunning);
        void OnTensionFeedbackUpdated(float tensionPct, bool cephalopodWarning);
        void OnTensionFeedbackReset();
        void OnStarliteStateChanged(bool active);
        void OnStarliteUpdated(bool isNibbling, bool isBiting);
        void OnNightCycleTintUpdated(float gameHours, bool isFullMoon);
        void OnSessionStarted(IFishingModalityStrategy modality, WeatherType weather);
        void OnWorkingLureEntered(string label, string hint, string baitSpritePath);
        void OnHookingWindowEntered(bool isBoss);
        void OnFightStarted(FishSpecies species, bool isKayak);
        void OnFishSpeciesChanged(FishSpecies species);
        void OnFightUiHidden();
        void OnFrenzyStateChanged(bool active);
        void OnCutLineArmChanged(bool armed);
        void OnCaptureCompleted(FishSpecies species, float weight, CaptureRewardResult reward, float streakMultiplier);
        void OnPersistRequested();
        void OnExpensiveRodBroken();
        void OnEpilogueUnlocked();
        void OnFinishToDawn(NightSessionStats stats);
        void OnFinishToPort();
        void OnResetMouseTrack();
        Vector2 GetFishVisualAnchorPosition();
    }

    /// <summary>
    /// Controlador integral de la sesion de pesca.
    /// Reemplaza los Invoke/CancelInvoke por CountdownTimers deterministas sincronizados con Tick(dt),
    /// aplica clamp a deltaTime y delega las reglas de cada zona a IFishingModalityStrategy.
    /// </summary>
    public sealed class FishingSessionController
    {
        private readonly EconomyService _economyService;
        private readonly FishingPhysics _physics;
        private readonly IFishingSessionCallbacks _callbacks;
        private readonly IRandomProvider _rng;
        private readonly SonarController _sonar = new SonarController();

        private PlayerState _playerState;
        private IFishingModalityStrategy _modality = FishingModalityFactory.Get(FishingLocation.Playa);
        private NightSessionStats _currentNightStats;
        private FishAI _currentFish;
        private EquippedLoadout _cachedLoadout;

        // Temporizadores deterministas (cero MonoBehaviour.Invoke)
        private readonly CountdownTimer _castTimer = new CountdownTimer();
        private readonly CountdownTimer _resetTimer = new CountdownTimer();
        private readonly CountdownTimer _capsizeTimer = new CountdownTimer();
        private readonly CountdownTimer _ambushTimer = new CountdownTimer();
        private readonly CountdownTimer _frenzyTimer = new CountdownTimer();
        private readonly CountdownTimer _nextFrenzyTimer = new CountdownTimer();
        private readonly CountdownTimer _lightningTimer = new CountdownTimer();
        private readonly CountdownTimer _jerkCooldownTimer = new CountdownTimer();
        private readonly CountdownTimer _dryCastTimer = new CountdownTimer();
        private readonly CountdownTimer _cutLineArmTimer = new CountdownTimer();

        private const float CutLineArmDuration = 2.5f;

        private bool _sessionActive;
        private bool _isPaused;
        private bool _bossMusicPlaying;
        private bool _loadoutDirty = true;
        private bool _isDryCast;
        private bool _dawnWarningShown;
        private float _lastCastNorm = 0.5f;
        private float _slipWarningCooldown;
        private float _rockAlertCooldown;
        private LureWorkState _lureState = LureWorkState.CreateInitial();

        public FishingSessionState State { get; private set; } = FishingSessionState.Idle;
        public bool IsPaused => _isPaused;
        public bool IsCutLineArmed => _cutLineArmTimer.IsRunning;
        public IFishingModalityStrategy Modality => _modality;
        public FishingLocation CurrentLocation => _modality.Location;
        public WeatherType CurrentWeather { get; private set; } = WeatherType.Despejado;
        public FishAI CurrentFish => _currentFish;
        public NightSessionStats CurrentNightStats => _currentNightStats;
        public SonarController Sonar => _sonar;
        public FishingPhysics Physics => _physics;
        public EquippedLoadout Loadout => _cachedLoadout;
        public LureWorkState LureState => _lureState;

        public float GameTimeHours { get; private set; } = FishingBalanceConfig.NightStartHour;
        public float CastHoldTime { get; private set; }
        public float CastDistance { get; private set; }
        public float FishDistance { get; private set; }
        public float BrakeLevel { get; private set; } = FishingBalanceConfig.InitialBrakeLevel;
        public float CurrentTension { get; private set; }
        public float NormalizedTension { get; private set; }
        public float KayakX { get; private set; }
        public float RodJerkAnim { get; private set; }
        public bool IsFrenzyActive { get; private set; }
        public float FrenzyRemaining => _frenzyTimer.Remaining;
        public bool IsInRockZone { get; private set; }
        public bool IsNearRockZone { get; private set; }
        public bool IsReelingEffectively { get; private set; }
        public bool IsBrakeSlipping { get; private set; }
        public bool IsKayakTiltDanger => CoreMath.Abs(_physics.KayakTilt) > FishingBalanceConfig.KayakDangerTiltThreshold;

        public FishingSessionController(
            EconomyService economyService,
            FishingPhysics physics,
            IFishingSessionCallbacks callbacks,
            IRandomProvider rng = null)
        {
            _economyService = economyService;
            _physics = physics;
            _callbacks = callbacks;
            _rng = rng ?? SystemRandomProvider.Shared;

            _castTimer.OnCompleted += FinishCast;
            _resetTimer.OnCompleted += ResetFishingState;
            _capsizeTimer.OnCompleted += FinishAfterCapsize;
        }

        public bool TryStartSession(PlayerState playerState, FishingLocation location, out string failureReason)
        {
            failureReason = "";
            _playerState = playerState;

            if (_playerState.demoUnlockAll)
            {
                _economyService.EquipOptimalLoadoutForLocation(_playerState, location);
            }

            RodData rod = _playerState.GetEquippedRodWithDurability();
            if (rod.durabilidadActual <= 0.1f)
            {
                failureReason = "Tu caña equipada está rota (0%). Repárala en la Lonja o cambia de caña en el Garaje.";
                _callbacks.OnPlaySfx("sfx_line_snap", 0.5f, 0.8f);
                return false;
            }

            FishingModality neededMod = GameCatalog.GetModalityForLocation(location);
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
                    BaitData rec = GameCatalog.GetBait(GameCatalog.GetRecommendedBaitForLocation(location));
                    failureReason = $"Necesitas {rec.nombre} (modalidad {neededMod}) para pescar aquí. Cómpralo en la Lonja.";
                    _callbacks.OnPlaySfx("sfx_line_snap", 0.5f, 0.9f);
                    return false;
                }
            }

            StartSession(location);
            return true;
        }

        public void AbortSession()
        {
            _sessionActive = false;
            _isPaused = false;
            CancelAllTimers();
            _currentFish = null;
            CurrentTension = 0f;
            NormalizedTension = 0f;
            RodJerkAnim = 0f;
            CastHoldTime = 0f;
            IsFrenzyActive = false;
            IsInRockZone = false;
            IsNearRockZone = false;
            _rockAlertCooldown = 0f;
            _bossMusicPlaying = false;
            _physics.ResetTensionState();
            _callbacks.OnCutLineArmChanged(false);
            _callbacks.OnTensionAudioChanged(0f, false);
            _callbacks.OnTensionFeedbackReset();
        }

        public void SetPaused(bool paused)
        {
            if (_isPaused == paused) return;
            _isPaused = paused;
            if (_isPaused)
            {
                _callbacks.OnTensionAudioChanged(0f, false);
            }
            else
            {
                _callbacks.OnResetMouseTrack();
            }
        }

        public void AdjustBrake(float direction)
        {
            if (!_sessionActive || _isPaused || direction == 0f) return;
            float prev = BrakeLevel;
            BrakeLevel = CoreMath.Clamp01(BrakeLevel + CoreMath.Sign(direction) * FishingBalanceConfig.BrakeStep);
            if (CoreMath.Abs(BrakeLevel - prev) > 0.001f)
            {
                _callbacks.OnPlaySfx("sfx_jerk", 0.22f, 1.12f + BrakeLevel * 0.22f);
            }
        }

        public void Tick(FishingInputFrame input, float rawDeltaTime, float timeNow)
        {
            if (!_sessionActive || _isPaused || _playerState == null) return;

            float dt = CoreMath.Clamp(rawDeltaTime, 0f, FishingBalanceConfig.MaxDeltaTime);
            if (_loadoutDirty)
            {
                _cachedLoadout = _playerState.GetEquippedLoadout();
                _loadoutDirty = false;
            }

            // 1. Ciclo Horario Nocturno (21:00 -> 06:00 AM)
            GameTimeHours += dt * FishingBalanceConfig.GameHoursPerSecond;
            _callbacks.OnNightCycleTintUpdated(GameTimeHours, CurrentWeather == WeatherType.LunaLlena);

            if (!_dawnWarningShown && GameTimeHours >= 29.0f)
            {
                _dawnWarningShown = true;
                _callbacks.OnFloatingText("05:00 AM — ¡El amanecer se acerca!", new Color(1f, 0.78f, 0.45f), new Vector2(0, 185), 34, 2.8f);
                _callbacks.OnFishingLog("05:00 AM: falta poco para el amanecer (06:00 AM). ¡Aprovecha los últimos lances!");
            }

            if (GameTimeHours >= FishingBalanceConfig.DawnEndHour && State == FishingSessionState.Idle)
            {
                _currentNightStats.endedByDawn = true;
                _sessionActive = false;
                CancelAllTimers();
                _callbacks.OnFinishToDawn(_currentNightStats);
                return;
            }

            // 2. Relampagos en tormenta
            if (CurrentWeather == WeatherType.Tormenta && _lightningTimer.Tick(dt))
            {
                _lightningTimer.Start(_rng.Range(FishingBalanceConfig.LightningIntervalMin, FishingBalanceConfig.LightningIntervalMax));
                _callbacks.OnLightningFlash();
                _callbacks.OnPlaySfx("sfx_thunder", 0.55f, _rng.Range(0.88f, 1.08f));
            }

            // 3. Frenesi de Actividad
            TickFrenzyEvent(dt);

            // 4. Freno (rueda / W-S)
            if (input.BrakeDelta != 0f)
            {
                AdjustBrake(input.BrakeDelta);
            }

            // 5. Corte de emergencia (doble confirmacion segura segun GDD: Clic Der. + C / doble toque)
            if (_cutLineArmTimer.IsRunning && _cutLineArmTimer.Tick(dt))
            {
                _callbacks.OnCutLineArmChanged(false);
            }

            if (State != FishingSessionState.Idle && State != FishingSessionState.Resolution)
            {
                if (input.CutLinePressed)
                {
                    RequestCutLine();
                    if (State == FishingSessionState.Resolution) return;
                }
                else if (input.CutLineConfirmPressed && _cutLineArmTimer.IsRunning)
                {
                    CutLine();
                    return;
                }
            }

            // 6. Movimiento de Kayak en Idle
            if (_modality.UsesKayak && State == FishingSessionState.Idle)
            {
                KayakX = CoreMath.Clamp(
                    KayakX + input.HorizontalAxis * dt * FishingBalanceConfig.KayakMoveSpeed,
                    FishingBalanceConfig.KayakMinX,
                    FishingBalanceConfig.KayakMaxX);
            }

            if (RodJerkAnim > 0f)
            {
                RodJerkAnim = CoreMath.Max(0f, RodJerkAnim - dt * FishingBalanceConfig.RodJerkRecoverySpeed);
            }
            _jerkCooldownTimer.Tick(dt);

            // 7. Temporizadores de transicion y estados de pesca
            switch (State)
            {
                case FishingSessionState.Idle:
                    TickIdle(input, dt);
                    break;
                case FishingSessionState.Casting:
                    _castTimer.Tick(dt);
                    break;
                case FishingSessionState.WorkingLure:
                    TickWorkingLure(input, dt);
                    break;
                case FishingSessionState.WaitingBite:
                    TickWaitingBite(input, dt);
                    break;
                case FishingSessionState.HookingWindow:
                    TickHookingWindow(input, dt);
                    break;
                case FishingSessionState.Fighting:
                    TickFighting(input, dt, timeNow);
                    break;
                case FishingSessionState.Resolution:
                    _resetTimer.Tick(dt);
                    if (_sessionActive)
                    {
                        _capsizeTimer.Tick(dt);
                    }
                    break;
            }

            // 8. Simulacion de Sonda (Nivel 4)
            if (_sessionActive && _modality.UsesSonar)
            {
                _sonar.Tick(dt, KayakX, State == FishingSessionState.Idle, _rng, out bool shouldPing);
                if (shouldPing)
                {
                    _callbacks.OnPlaySfx("sfx_sonar_ping", 0.22f, 1.0f);
                }
            }
        }

        public void PerformRhythmicJerk()
        {
            if (!_sessionActive || State != FishingSessionState.WorkingLure || _jerkCooldownTimer.IsRunning) return;

            JerkOutcome outcome = _modality.PerformJerk(ref _lureState);
            if (!outcome.Applied) return;

            _jerkCooldownTimer.Start(_modality.JerkCooldownDuration);
            RodJerkAnim = FishingBalanceConfig.RodJerkAnimationStrength;
            _callbacks.OnPlaySfx("sfx_jerk", 0.72f, _rng.Range(0.95f, 1.15f));
            _callbacks.OnFloatingText(outcome.FloatingText, outcome.TextColor, new Vector2(0, 60), 30, 1.0f);
            _callbacks.OnSplashBurst(GetCastWaterTarget(), 5, new Color(0.65f, 0.92f, 1f, 0.75f));
        }

        public void TryPerformHook()
        {
            if (!_sessionActive || _currentFish == null) return;
            if (State != FishingSessionState.HookingWindow && State != FishingSessionState.WaitingBite) return;

            if (_currentFish.TryHook(out HookQuality quality))
            {
                State = FishingSessionState.Fighting;
                if (quality == HookQuality.Perfect)
                {
                    FishDistance = CoreMath.Max(6f, CastDistance * (1f - FishingBalanceConfig.PerfectHookDistanceBonus));
                }
                else if (quality == HookQuality.Poor)
                {
                    FishDistance = CastDistance * (1f + FishingBalanceConfig.PoorHookDistancePenalty);
                }
                else
                {
                    FishDistance = CastDistance;
                }
                RodJerkAnim = FishingBalanceConfig.HookJerkAnimationStrength;
                IsInRockZone = false;
                IsNearRockZone = false;
                _rockAlertCooldown = 0f;
                _callbacks.OnStarliteStateChanged(false);
                _callbacks.OnFightStarted(_currentFish.Species, _modality.UsesKayak);

                string qText = quality == HookQuality.Perfect
                    ? "¡CLAVADO PERFECTO! (+15% € / -22% energía)"
                    : (quality == HookQuality.Good ? "¡BIEN CLAVADO!" : "¡MAL ENGANCHADO — RIESGO DE ESCAPE!");
                Color qCol = quality == HookQuality.Perfect
                    ? new Color(1f, 0.90f, 0.25f)
                    : (quality == HookQuality.Good ? Color.cyan : new Color(1f, 0.42f, 0.28f));

                _callbacks.OnFloatingText(qText, qCol, new Vector2(0, 130), quality == HookQuality.Perfect ? 40 : 44, 2.4f);
                _callbacks.OnSplashBurst(GetCastWaterTarget(), 14, null);

                if (_currentFish.Species.esJefe)
                {
                    _callbacks.OnPlaySfx("sfx_boss_fanfare", 0.88f, 1.0f);
                    _bossMusicPlaying = true;
                    _callbacks.OnBossMusicChanged(true);
                    _callbacks.OnScreenShake(0.45f, 14f);
                    _callbacks.OnFloatingText(
                        $"★ ¡REY DE LA NOCHE: {_currentFish.Species.nombre.ToUpperInvariant()}! ★",
                        new Color(1f, 0.78f, 0.22f), new Vector2(0, 210), 40, 3.2f);
                }
                else
                {
                    _callbacks.OnPlaySfx("sfx_hook_perfect", 0.80f, quality == HookQuality.Perfect ? 1.08f : (quality == HookQuality.Poor ? 0.78f : 0.94f));
                }

                _callbacks.OnFishingLog(quality == HookQuality.Poor
                    ? $"⚠ ¡Mal clavado (fuera de zona)! {_currentFish.Species.nombre} puede soltarse: mantén tensión constante."
                    : $"¡En combate: {_currentFish.Species.nombre}! Recoge (Clic Izq) y regula el freno (Rueda / W-S / - +).");
            }
            else
            {
                bool wasHookingWindow = (State == FishingSessionState.HookingWindow);
                _callbacks.OnFightUiHidden();
                _callbacks.OnPlaySfx("sfx_line_snap", 0.55f, 1.15f);
                _callbacks.OnFloatingText(
                    wasHookingWindow ? "¡CLAVADO FALLIDO!" : "¡MUY PRONTO!",
                    new Color(1f, 0.45f, 0.30f), new Vector2(0, 110), 42, 1.8f);
                _callbacks.OnFishingLog(wasHookingWindow
                    ? "¡Clavaste fuera de la franja óptima y el pez escupió el anzuelo!"
                    : "¡Tiraste demasiado pronto y espantaste al pez!");
                _economyService.HandleEscapeOrBreak(_playerState);
                State = FishingSessionState.Resolution;
                _callbacks.OnStarliteStateChanged(false);
                _resetTimer.Start(FishingBalanceConfig.QuickEscapeDelay);
            }
        }

        public void RequestCutLine()
        {
            if (!_sessionActive || _isPaused || State == FishingSessionState.Idle || State == FishingSessionState.Resolution) return;

            if (_cutLineArmTimer.IsRunning)
            {
                CutLine();
                return;
            }

            _cutLineArmTimer.Start(CutLineArmDuration);
            _callbacks.OnCutLineArmChanged(true);
            _callbacks.OnPlaySfx("sfx_jerk", 0.45f, 1.35f);
            _callbacks.OnFishingLog("¿CONFIRMAR CORTE DE SEDAL? Pulsa [C], [Clic Der.] o el botón rojo de nuevo (2.5s).");
        }

        public void CutLine()
        {
            if (!_sessionActive || State == FishingSessionState.Idle || State == FishingSessionState.Resolution) return;

            _cutLineArmTimer.Cancel();
            _callbacks.OnCutLineArmChanged(false);
            _castTimer.Cancel();
            LoseEquippedArtificialLure();
            _callbacks.OnPlaySfx("sfx_cut_line", 0.88f, 1.0f);
            _economyService.HandleEscapeOrBreak(_playerState);
            _callbacks.OnFishingLog("Cortaste el sedal. Sacrificaste la racha y el señuelo, pero salvaste tu caña.");
            _callbacks.OnFloatingText("SEDAL CORTADO", new Color(1f, 0.65f, 0.22f), Vector2.zero, 46, 2.3f);
            EndFight();
        }

        public void CycleCompatibleBait()
        {
            if (!_sessionActive || _playerState == null) return;

            FishingModality mod = _modality.Modality;
            var compatible = new List<string>(4);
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
            _cachedLoadout = _playerState.GetEquippedLoadout();
            _loadoutDirty = false;
            _callbacks.OnPlaySfx("sfx_coin_shop", 0.45f, 1.25f);
            _callbacks.OnFloatingText("Cebo: " + _cachedLoadout.Bait.nombre, Color.cyan, new Vector2(-460, -260), 28, 1.5f);
        }

        public void EndNightManually()
        {
            if (!_sessionActive) return;
            _sessionActive = false;
            CancelAllTimers();
            _callbacks.OnTensionAudioChanged(0f, false);
            _callbacks.OnTensionFeedbackReset();

            if (_currentNightStats != null &&
                (_currentNightStats.totalCaptures > 0 || _currentNightStats.linesBroken > 0 || _currentNightStats.rodsBroken > 0))
            {
                _currentNightStats.endedByDawn = false;
                _callbacks.OnFinishToDawn(_currentNightStats);
            }
            else
            {
                _callbacks.OnFinishToPort();
            }
        }

        public Vector2 GetCastWaterTarget()
        {
            return _modality.GetCastWaterTarget(CastDistance, KayakX);
        }

        public Vector2 GetFishPosition(float timeNow)
        {
            return _modality.GetFishPosition(FishDistance, CastDistance, KayakX, timeNow);
        }

        private void StartSession(FishingLocation location)
        {
            CancelAllTimers();
            _modality = FishingModalityFactory.Get(location);
            _currentNightStats = new NightSessionStats
            {
                nightNumber = _playerState.nochesJugadas,
                locationName = GameCatalog.GetLocationTitle(location)
            };

            _economyService.ResetNightStreak(_playerState);
            CurrentWeather = _modality.RollInitialWeather(_rng);
            _bossMusicPlaying = false;
            _isDryCast = false;
            _dawnWarningShown = false;
            _slipWarningCooldown = 0f;
            GameTimeHours = FishingBalanceConfig.NightStartHour;
            IsFrenzyActive = false;
            IsInRockZone = false;
            IsNearRockZone = false;
            _rockAlertCooldown = 0f;
            BrakeLevel = FishingBalanceConfig.InitialBrakeLevel;
            CurrentTension = 0f;
            NormalizedTension = 0f;
            RodJerkAnim = 0f;
            KayakX = 0f;
            _cachedLoadout = _playerState.GetEquippedLoadout();
            _loadoutDirty = false;

            if (_modality.UsesSonar)
            {
                _sonar.ResetForSession();
            }
            else
            {
                _sonar.Clear();
            }

            _nextFrenzyTimer.Start(_rng.Range(FishingBalanceConfig.FrenzyFirstCheckMin, FishingBalanceConfig.FrenzyFirstCheckMax));
            _lightningTimer.Start(_rng.Range(FishingBalanceConfig.LightningFirstMin, FishingBalanceConfig.LightningFirstMax));

            _sessionActive = true;
            _callbacks.OnSessionStarted(_modality, CurrentWeather);
            ResetFishingState();
        }

        private void CancelAllTimers()
        {
            _castTimer.Cancel();
            _resetTimer.Cancel();
            _capsizeTimer.Cancel();
            _ambushTimer.Cancel();
            _frenzyTimer.Cancel();
            _nextFrenzyTimer.Cancel();
            _lightningTimer.Cancel();
            _jerkCooldownTimer.Cancel();
            _dryCastTimer.Cancel();
            _cutLineArmTimer.Cancel();
            _isDryCast = false;
        }

        private void TickFrenzyEvent(float dt)
        {
            if (IsFrenzyActive)
            {
                if (_frenzyTimer.Tick(dt))
                {
                    IsFrenzyActive = false;
                    _callbacks.OnFrenzyStateChanged(false);
                    _nextFrenzyTimer.Start(_rng.Range(FishingBalanceConfig.FrenzyNextCheckMin, FishingBalanceConfig.FrenzyNextCheckMax));
                }
            }
            else if (_nextFrenzyTimer.Tick(dt))
            {
                IsFrenzyActive = true;
                _frenzyTimer.Start(FishingBalanceConfig.FrenzyDuration);
                _callbacks.OnFrenzyStateChanged(true);
                _callbacks.OnPlaySfx("sfx_bite_alert", 0.65f, 1.2f);
                _callbacks.OnFloatingText("¡FRENESÍ DE ACTIVIDAD! (x2 PICADAS)", new Color(1f, 0.78f, 0.25f), new Vector2(0, 160), 40, 2.8f);
            }
        }

        private void TickIdle(FishingInputFrame input, float dt)
        {
            _callbacks.OnTensionAudioChanged(0f, false);
            _callbacks.OnStarliteStateChanged(false);

            if (_cachedLoadout.Rod.durabilidadActual <= 0.1f)
            {
                CastHoldTime = 0f;
                _callbacks.OnFishingLog("Tu caña está rota (0%). Pulsa 'Terminar Noche / Puerto' para repararla.");
                return;
            }

            BaitData bait = _cachedLoadout.Bait;
            if (_playerState.GetBaitStock(bait.id) <= 0)
            {
                string alt = FindAvailableBaitForModality(_modality.Modality);
                if (!string.IsNullOrEmpty(alt))
                {
                    _playerState.equippedBaitId = alt;
                    _cachedLoadout = _playerState.GetEquippedLoadout();
                    bait = _cachedLoadout.Bait;
                }
                else
                {
                    CastHoldTime = 0f;
                    _callbacks.OnFishingLog($"Sin {bait.nombre} en la caja. Vuelve al Puerto para comprar más en la Lonja.");
                    return;
                }
            }

            if (input.PrimaryHeld)
            {
                CastHoldTime = CoreMath.Clamp(CastHoldTime + dt * FishingBalanceConfig.CastChargeRate, 0f, FishingBalanceConfig.CastMaxDistance);
                _callbacks.OnFishingLog("Suelta Clic Izquierdo para lanzar la caña");
            }
            else if (input.PrimaryReleased && CastHoldTime > FishingBalanceConfig.CastMinHoldToRelease)
            {
                CastDistance = CoreMath.Clamp(CastHoldTime, FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance);
                CastHoldTime = 0f;

                if (bait.esConsumible)
                {
                    _playerState.AddBaitStock(bait.id, -1);
                }

                State = FishingSessionState.Casting;
                _callbacks.OnPlaySfx("sfx_cast", 0.78f, _rng.Range(0.94f, 1.06f));
                _callbacks.OnFishingLog($"Lanzando {bait.nombre} a {CoreMath.RoundToInt(CastDistance)}m...");
                _castTimer.Start(FishingBalanceConfig.CastFlightDuration);
            }
            else
            {
                CastHoldTime = 0f;
            }
        }

        private void FinishCast()
        {
            if (!_sessionActive) return;

            _physics.ResetTensionState();
            IsInRockZone = false;
            IsNearRockZone = false;
            _rockAlertCooldown = 0f;
            _ambushTimer.Start(FishingBalanceConfig.AmbushInitialDelay);
            _callbacks.OnSplashBurst(GetCastWaterTarget(), 9, null);

            FishSpecies selected = _modality.PickSpecies(_playerState, _sonar, KayakX, _rng, out bool sonarHit, out bool forcedBoss);
            float hookBonus = _economyService.GetHookReflexBonus(_playerState);
            _cachedLoadout = _playerState.GetEquippedLoadout();
            float castDistNorm = CoreMath.InverseLerp(FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance, CastDistance);
            _lastCastNorm = castDistNorm;

            // Probabilidad de lance sin picada escalada por distancia (orilla 42% -> profundo 6%; 0% en Frenesi/Sonda)
            float dryChance = CoreMath.Lerp(
                FishingBalanceConfig.DryCastChanceMinDistance,
                FishingBalanceConfig.DryCastChanceMaxDistance,
                castDistNorm);
            _isDryCast = !_modality.UsesWorkingLurePhase &&
                         !IsFrenzyActive &&
                         !sonarHit &&
                         !forcedBoss &&
                         _rng.NextFloat() < dryChance;

            if (_isDryCast)
            {
                _currentFish = null;
                State = FishingSessionState.WaitingBite;
                float dryWait = _rng.Range(FishingBalanceConfig.WaitBiteMin, FishingBalanceConfig.WaitBiteMax);
                dryWait *= CoreMath.Clamp(1.0f - _cachedLoadout.Line.bonusPicada, 0.65f, 1.0f);
                dryWait *= CoreMath.Lerp(FishingBalanceConfig.CastShortWaitMult, FishingBalanceConfig.CastLongWaitMult, castDistNorm);
                _dryCastTimer.Start(CoreMath.Max(3.5f, dryWait));
                _callbacks.OnStarliteStateChanged(true);
                _callbacks.OnFishingLog($"Esperando picada a {CoreMath.RoundToInt(CastDistance)}m... Vigila el starlite.");
                return;
            }

            _currentFish = new FishAI(selected, CurrentWeather, hookBonus, IsFrenzyActive, _cachedLoadout.Line.bonusPicada, !forcedBoss, _rng, castDistNorm);

            if (forcedBoss)
            {
                _callbacks.OnFishingLog("¡ALERTA EN SONDA! Firma gigantesca detectada bajo el kayak...");
                _currentFish.AccelerateBite(10f);
            }
            else if (sonarHit)
            {
                _callbacks.OnFishingLog("¡Lance directo sobre banco de peces en sonda!");
                _currentFish.AccelerateBite(10f);
            }

            if (_modality.UsesWorkingLurePhase)
            {
                State = FishingSessionState.WorkingLure;
                _lureState = LureWorkState.CreateInitial();
                _modality.GetLureHudText(out string label, out string hint, out string logMsg);
                _callbacks.OnStarliteStateChanged(true);
                _callbacks.OnWorkingLureEntered(label, hint, _cachedLoadout.Bait.spriteName);
                _callbacks.OnFishingLog(logMsg);
            }
            else
            {
                State = FishingSessionState.WaitingBite;
                _callbacks.OnStarliteStateChanged(true);
                if (!forcedBoss && !sonarHit)
                {
                    _callbacks.OnFishingLog($"Esperando picada a {CoreMath.RoundToInt(CastDistance)}m... Vigila el starlite.");
                }
            }
        }

        private void TickWorkingLure(FishingInputFrame input, float dt)
        {
            _callbacks.OnStarliteUpdated(false, false);
            if (_rockAlertCooldown > 0f) _rockAlertCooldown -= dt;

            if (input.JerkPressed || (_modality.Location == FishingLocation.Espigon && input.PrimaryClicked))
            {
                PerformRhythmicJerk();
            }

            float dist = CastDistance;
            float lureCastScale = CoreMath.Lerp(
                FishingBalanceConfig.WorkingLureShortCastMult,
                FishingBalanceConfig.WorkingLureLongCastMult,
                _lastCastNorm);
            LureTickOutcome outcome = _modality.TickWorkingLure(ref _lureState, ref dist, IsFrenzyActive, input.PrimaryHeld, dt);
            CastDistance = dist;

            // Aviso tenso de enroque inminente (sin mostrar caja visible en el mar)
            if (outcome == LureTickOutcome.Continue && _lureState.IsDanger && _rockAlertCooldown <= 0f)
            {
                _rockAlertCooldown = 1.85f;
                _callbacks.OnPlaySfx("sfx_bite_alert", 0.35f, 0.76f);
                _callbacks.OnFloatingText("⚠ ¡ESTÁS A PUNTO DE ENROCAR!", new Color(1f, 0.45f, 0.22f), new Vector2(0, 125), 34, 1.4f);
                _callbacks.OnFishingLog("⚠ ¡Estás a punto de enrocar en las rocas ocultas! Recoge o da un tirón [E].");
            }

            // Tirada probabilistica de picada en cada tick segun vida/atraccion, distancia y sedal
            if (outcome == LureTickOutcome.Continue && _lureState.StrikeRatePerSec > 0f && _currentFish != null)
            {
                float lineBonus = 1.0f + _cachedLoadout.Line.bonusPicada;
                float effectiveRate = _lureState.StrikeRatePerSec * lureCastScale * lineBonus;
                if (_rng.NextFloat() < effectiveRate * dt)
                {
                    outcome = LureTickOutcome.TriggerBite;
                }
            }

            switch (outcome)
            {
                case LureTickOutcome.SnaggedBottom:
                    LoseEquippedArtificialLure();
                    _callbacks.OnPlaySfx("sfx_line_snap", 0.75f, 0.85f);
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _callbacks.OnFishingLog("¡ENROQUE EN LAS ROCAS DEL FONDO! Perdiste el señuelo.");
                    _callbacks.OnFloatingText("¡ENROCADO EN ROCAS!", Color.red, new Vector2(0, 60), 46, 2.3f);
                    EndFight();
                    break;

                case LureTickOutcome.RetrievedToShore:
                    _callbacks.OnFightUiHidden();
                    _callbacks.OnFishingLog("Recogiste el señuelo hasta la orilla sin picada. ¡Vuelve a lanzar!");
                    ResetFishingState();
                    break;

                case LureTickOutcome.TriggerBite:
                    _currentFish.ForceBite();
                    EnterHookingWindow();
                    break;
            }
        }

        private void TickWaitingBite(FishingInputFrame input, float dt)
        {
            if (_isDryCast)
            {
                _callbacks.OnStarliteUpdated(false, false);
                if (_dryCastTimer.Tick(dt))
                {
                    _isDryCast = false;
                    _callbacks.OnStarliteStateChanged(false);
                    _callbacks.OnFishingLog("Nada picó en este lance. Prueba a lanzar más lejos o cambiar de cebo.");
                    _callbacks.OnFloatingText("SIN PICADA", new Color(0.70f, 0.82f, 0.94f), new Vector2(0, 70), 34, 1.5f);
                    State = FishingSessionState.Resolution;
                    _resetTimer.Start(1.5f);
                }
                return;
            }

            if (_currentFish == null) return;

            var prev = _currentFish.CurrentState;
            _currentFish.Tick(dt);

            bool isNibbling = _currentFish.CurrentState == FishAI.FSMState.Nibbling;
            _callbacks.OnStarliteUpdated(isNibbling, false);

            if (isNibbling && prev != FishAI.FSMState.Nibbling)
            {
                _callbacks.OnFishingLog("Algo está tanteando el cebo... ¡Espera a la picada franca!");
                _callbacks.OnPlaySfx("sfx_jerk", 0.32f, 1.35f);
            }

            if (isNibbling && input.HookPressed)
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
            State = FishingSessionState.HookingWindow;
            _callbacks.OnResetMouseTrack();
            _callbacks.OnHookingWindowEntered(_currentFish.Species.esJefe);
            _callbacks.OnPlaySfx("sfx_bite_alert", 0.85f, _currentFish.Species.esJefe ? 0.82f : 1.08f);
            _callbacks.OnSplashBurst(GetCastWaterTarget(), 12, null);

            if (_currentFish.Species.esJefe)
            {
                _callbacks.OnScreenShake(0.30f, 10f);
            }
        }

        private void TickHookingWindow(FishingInputFrame input, float dt)
        {
            if (_currentFish == null) return;

            _currentFish.Tick(dt);
            _callbacks.OnStarliteUpdated(false, true);

            if (input.HookPressed || input.MouseWhipHook)
            {
                TryPerformHook();
            }
            else if (_currentFish.CurrentState == FishAI.FSMState.Resolved)
            {
                _callbacks.OnFightUiHidden();
                _callbacks.OnFishingLog("¡Se escapó por no clavar a tiempo!");
                _economyService.HandleEscapeOrBreak(_playerState);
                State = FishingSessionState.Resolution;
                _callbacks.OnStarliteStateChanged(false);
                _resetTimer.Start(FishingBalanceConfig.QuickEscapeDelay);
            }
        }

        private void TickFighting(FishingInputFrame input, float dt, float timeNow)
        {
            if (_currentFish == null) return;

            var prevState = _currentFish.CurrentState;
            _currentFish.Tick(dt);

            if (_currentFish.CurrentState == FishAI.FSMState.Resolved && _currentFish.CurrentResolution == FishAI.Resolution.Escaped)
            {
                _callbacks.OnFishingLog("¡El anzuelo estaba mal clavado y el pez se soltó!");
                _economyService.HandleEscapeOrBreak(_playerState);
                _callbacks.OnFloatingText("¡SE SOLTÓ!", new Color(1f, 0.55f, 0.30f), Vector2.zero, 46, 2.3f);
                EndFight();
                return;
            }

            // Salto acrobatico (despegue y aterrizaje)
            if (_currentFish.CurrentState == FishAI.FSMState.Fighting_Jump && prevState != FishAI.FSMState.Fighting_Jump)
            {
                _callbacks.OnPlaySfx("sfx_splash_jump", 0.85f, 1.05f);
                _callbacks.OnSplashBurst(_callbacks.GetFishVisualAnchorPosition(), 16, null);
                _callbacks.OnFloatingText("¡SALTO ACROBÁTICO!", new Color(1f, 0.90f, 0.30f), new Vector2(0, 120), 38, 1.4f);
                _callbacks.OnFishingLog("¡Saltó fuera del agua! Prepárate para el tirón violento al caer...");
            }
            else if (prevState == FishAI.FSMState.Fighting_Jump && _currentFish.CurrentState != FishAI.FSMState.Fighting_Jump)
            {
                _callbacks.OnPlaySfx("sfx_splash_jump", 0.70f, 0.88f);
                _callbacks.OnSplashBurst(_callbacks.GetFishVisualAnchorPosition(), 14, null);
            }

            // Emboscada Depredador-Presa (Niveles 3 y 4)
            if (_modality.SupportsPredatorAmbush && !_currentFish.Species.esJefe && _ambushTimer.IsRunning)
            {
                if (_ambushTimer.Tick(dt) && FishDistance < CastDistance * FishingBalanceConfig.AmbushDistanceRatio)
                {
                    if (_currentFish.TryPredatorAmbush(_modality.Location))
                    {
                        _physics.ResetHazardTimers();
                        FishDistance += FishingBalanceConfig.AmbushAddedDistance;
                        _callbacks.OnFishSpeciesChanged(_currentFish.Species);
                        _callbacks.OnPlaySfx("sfx_boss_fanfare", 0.90f, 1.0f);
                        _bossMusicPlaying = true;
                        _callbacks.OnBossMusicChanged(true);
                        _callbacks.OnScreenShake(0.50f, 16f);
                        _callbacks.OnSplashBurst(_callbacks.GetFishVisualAnchorPosition(), 20, new Color(1f, 0.85f, 0.5f));
                        _callbacks.OnFloatingText(
                            $"¡EMBOSCADA! ¡UN {_currentFish.Species.nombre.ToUpperInvariant()} ATACÓ TU PRESA!",
                            new Color(1f, 0.38f, 0.25f), new Vector2(0, 160), 38, 3.2f);
                        _callbacks.OnFishingLog($"¡Depredador al ataque! Ahora luchas contra {_currentFish.Species.nombre}.");
                    }
                }
                else if (!_ambushTimer.IsRunning && FishDistance >= CastDistance * FishingBalanceConfig.AmbushDistanceRatio)
                {
                    // Reintenta una vez mas cuando el pez se acerque a la distancia umbral
                    _ambushTimer.Start(0.4f);
                }
            }

            // Fisicas de tension usando EquippedLoadout canonico
            RodData rod = _cachedLoadout.Rod;
            ReelData reel = _cachedLoadout.Reel;
            LineData line = _cachedLoadout.Line;

            float fishPull = _currentFish.GetCurrentPullForce(timeNow);
            float playerPull = input.PrimaryHeld ? FishingBalanceConfig.PlayerPullForce : 0f;

            CurrentTension = _physics.CalculateTension(fishPull, BrakeLevel, playerPull, _cachedLoadout.TotalElasticity);
            float tensionPct = CurrentTension / _cachedLoadout.EffectivePower;
            NormalizedTension = CoreMath.Clamp01(tensionPct);

            bool fishRunningAudio = tensionPct > 0.65f || (_currentFish.CurrentState == FishAI.FSMState.Fighting_Run && fishPull > playerPull);
            _callbacks.OnTensionAudioChanged(NormalizedTension, fishRunningAudio);
            _callbacks.OnTensionFeedbackUpdated(
                tensionPct,
                _currentFish.Species.esCefalopodo && _physics.TentacleDangerProgress > FishingBalanceConfig.TentacleWarningProgress);

            var tensionResult = _physics.EvaluateTension(
                CurrentTension, rod.accionPotencia, _cachedLoadout.EffectivePower, BrakeLevel,
                _currentFish.Species.esCefalopodo, _currentFish.Species.esJefe, dt);

            if (tensionResult == FishingPhysics.TensionState.LineBroken)
            {
                _currentNightStats.linesBroken++;
                LoseEquippedArtificialLure();
                _callbacks.OnPlaySfx("sfx_line_snap", 0.90f, 1.0f);
                _callbacks.OnScreenShake(0.30f, 12f);
                _callbacks.OnFishingLog("¡Sedal roto por exceso de tensión (>100%)!");
                _economyService.HandleEscapeOrBreak(_playerState);
                _callbacks.OnFloatingText("¡SEDAL ROTO!", Color.red, Vector2.zero, 46, 2.3f);
                EndFight();
                return;
            }

            if (tensionResult == FishingPhysics.TensionState.RodBroken)
            {
                _currentNightStats.rodsBroken++;
                _playerState.SetRodDurability(rod.id, 0f);
                _loadoutDirty = true;
                if (rod.costeReparacion >= FishingBalanceConfig.ExpensiveRodRepairThreshold)
                {
                    _callbacks.OnExpensiveRodBroken();
                }
                LoseEquippedArtificialLure();
                _callbacks.OnPlaySfx("sfx_rod_break", 0.95f, 1.0f);
                _callbacks.OnScreenShake(0.50f, 18f);
                _callbacks.OnFishingLog("¡CAÑA PARTIDA EN DOS! Bloqueaste el freno ante un pez superior.");
                _economyService.HandleEscapeOrBreak(_playerState);
                _callbacks.OnFloatingText("¡CAÑA PARTIDA!", Color.red, Vector2.zero, 56, 2.3f);
                EndFight();
                return;
            }

            if (tensionResult == FishingPhysics.TensionState.TentacleTorn)
            {
                _callbacks.OnPlaySfx("sfx_line_snap", 0.72f, 1.25f);
                _callbacks.OnFishingLog("¡Tiraste demasiado fuerte y desgarraste los tentáculos! El cefalópodo escapó.");
                _economyService.HandleEscapeOrBreak(_playerState);
                _callbacks.OnFloatingText("¡TENTÁCULOS DESGARRADOS!", new Color(0.95f, 0.35f, 1f), Vector2.zero, 46, 2.3f);
                EndFight();
                return;
            }

            if (tensionResult == FishingPhysics.TensionState.Degrading)
            {
                float wear = dt * (rod.modalidadOptima == _currentFish.Species.modalidad
                    ? FishingBalanceConfig.OptimalRodWearPerSec
                    : FishingBalanceConfig.MismatchRodWearPerSec);
                _playerState.SetRodDurability(rod.id, rod.durabilidadActual - wear);
                _loadoutDirty = true;
            }
            else if (tensionResult == FishingPhysics.TensionState.Optimal &&
                     tensionPct >= FishingBalanceConfig.NormalWearTensionThreshold)
            {
                float baseWear = dt * FishingBalanceConfig.NormalCombatRodWearPerSec;
                _playerState.SetRodDurability(rod.id, rod.durabilidadActual - baseWear);
                _loadoutDirty = true;
            }

            // Rocas sumergidas invisibles (Niveles 2 y 3 — aviso de tension antes de enrocar)
            if (_rockAlertCooldown > 0f) _rockAlertCooldown -= dt;
            if (_modality.HasRockHazard)
            {
                IsInRockZone = FishDistance > _modality.RockDistanceLimit;
                IsNearRockZone = !IsInRockZone && FishDistance > (_modality.RockDistanceLimit - FishingBalanceConfig.RockProximityWarningMargin);

                if ((IsNearRockZone || IsInRockZone) && _rockAlertCooldown <= 0f)
                {
                    _rockAlertCooldown = 2.6f;
                    _callbacks.OnPlaySfx("sfx_bite_alert", 0.36f, IsInRockZone ? 0.72f : 0.85f);
                    _callbacks.OnFloatingText(
                        IsInRockZone ? "⚠ ¡ROZANDO ROCAS!" : "⚠ ¡A PUNTO DE ENROCAR!",
                        IsInRockZone ? new Color(1f, 0.30f, 0.22f) : new Color(1f, 0.65f, 0.22f),
                        new Vector2(0, 145), 34, 1.5f);
                }

                bool cutByRock = _physics.UpdateRockCollision(IsInRockZone, line.resistenciaRoce, dt);
                if (cutByRock)
                {
                    _currentNightStats.linesBroken++;
                    LoseEquippedArtificialLure();
                    _callbacks.OnPlaySfx("sfx_line_snap", 0.90f, 0.88f);
                    _callbacks.OnFishingLog("¡ENROQUE Y CORTE CONTRA ROCAS! El sedal se partió. (Usa Fluorocarbono o frena antes)");
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _callbacks.OnFloatingText("¡CORTADO POR ROCAS!", Color.red, Vector2.zero, 46, 2.3f);
                    EndFight();
                    return;
                }
            }
            else
            {
                IsInRockZone = false;
                IsNearRockZone = false;
            }

            // Estabilidad del Kayak (Nivel 4)
            if (_modality.UsesKayak)
            {
                float latPull = (_currentFish.CurrentState == FishAI.FSMState.Fighting_Tired ? 0.15f : 1.0f)
                                * (_currentFish.Species.fuerzaBase / FishingBalanceConfig.KayakLateralForceDivisor)
                                * _currentFish.LateralDirection;
                bool capsized = _physics.UpdateKayakStability(
                    latPull, BrakeLevel, input.HorizontalAxis,
                    _economyService.GetKayakStabilityBonus(_playerState),
                    CurrentWeather == WeatherType.Tormenta, dt);

                KayakX = CoreMath.Clamp(
                    KayakX + latPull * dt * FishingBalanceConfig.KayakFightDragSpeed,
                    FishingBalanceConfig.KayakMinX,
                    FishingBalanceConfig.KayakMaxX);

                if (capsized)
                {
                    _currentNightStats.capsized = true;
                    _callbacks.OnPlaySfx("sfx_splash_jump", 1.0f, 0.72f);
                    _economyService.HandleEscapeOrBreak(_playerState);
                    _callbacks.OnScreenShake(0.60f, 20f);
                    _callbacks.OnFloatingText("¡EL KAYAK HA VOLCADO!", Color.red, Vector2.zero, 54, 2.3f);

                    int lostHaul = CoreMath.Min(_playerState.dinero, _currentNightStats.moneyEarned);
                    _playerState.dinero -= lostHaul;
                    _currentNightStats.moneyEarned = 0;
                    _currentNightStats.caughtSummary.Clear();

                    State = FishingSessionState.Resolution;
                    _callbacks.OnFightUiHidden();
                    _callbacks.OnTensionAudioChanged(0f, false);
                    _callbacks.OnTensionFeedbackReset();
                    _capsizeTimer.Start(FishingBalanceConfig.CapsizeTransitionDelay);
                    return;
                }
            }

            // Avance / Retroceso del pez (con freno efectivo: elimina exploit de Freno 0%)
            if (_slipWarningCooldown > 0f) _slipWarningCooldown -= dt;
            bool optimalZone = tensionPct < FishingBalanceConfig.OptimalTensionThreshold;
            bool isTired = _currentFish.CurrentState == FishAI.FSMState.Fighting_Tired;
            IsReelingEffectively = false;
            IsBrakeSlipping = false;

            if (BrakeLevel < FishingBalanceConfig.MinBrakeToEngageDrag)
            {
                float runAway = (_currentFish.Species.fuerzaBase / 24f) * 1.25f;
                FishDistance += dt * CoreMath.Clamp(runAway, 3.0f, 14.0f);
                IsBrakeSlipping = input.PrimaryHeld;
                if (input.PrimaryHeld && _slipWarningCooldown <= 0f)
                {
                    _slipWarningCooldown = 2.0f;
                    _callbacks.OnFishingLog("¡El carrete patina! Sube el freno [W / Rueda] para poder frenar y recoger al pez.");
                    _callbacks.OnFloatingText("¡SUBE EL FRENO!", new Color(1f, 0.78f, 0.25f), new Vector2(0, 90), 34, 1.3f);
                }
            }
            else
            {
                float dragForce = _cachedLoadout.EffectivePower * BrakeLevel;
                float holdRatio = dragForce / CoreMath.Max(1f, fishPull);

                if (optimalZone && input.PrimaryHeld && (isTired || holdRatio >= FishingBalanceConfig.MinEffectiveBrakeRatio))
                {
                    IsReelingEffectively = true;
                    float speedFactor = isTired
                        ? (1.35f * CoreMath.Min(1f, BrakeLevel / 0.30f))
                        : CoreMath.Min(1f, ((holdRatio - FishingBalanceConfig.MinEffectiveBrakeRatio) / 0.55f) + 0.25f);
                    FishDistance -= dt * reel.velocidadRecogida * speedFactor;
                    _currentFish.DrainStamina(dt * (11f + 6f * speedFactor));
                }
                else if (!isTired)
                {
                    float runAway = (_currentFish.Species.fuerzaBase / 28f) * CoreMath.Max(0.25f, 1.20f - BrakeLevel);
                    FishDistance += dt * CoreMath.Clamp(runAway, 2.2f, 12.5f);
                    if (input.PrimaryHeld && optimalZone && holdRatio < FishingBalanceConfig.MinEffectiveBrakeRatio)
                    {
                        IsBrakeSlipping = true;
                        if (_slipWarningCooldown <= 0f)
                        {
                            _slipWarningCooldown = 2.5f;
                            _callbacks.OnFishingLog("Freno demasiado flojo: ¡el pez saca hilo! Sube el freno [W / Rueda] con cuidado.");
                        }
                    }
                }
            }

            // Captura o vaciado de bobina
            if (FishDistance <= 0f)
            {
                CompleteCapture();
            }
            else if (FishDistance > reel.capacidadHilo)
            {
                _callbacks.OnPlaySfx("sfx_line_snap", 0.75f, 0.85f);
                _callbacks.OnFishingLog($"El pez vació los {CoreMath.RoundToInt(reel.capacidadHilo)}m de tu carrete. ¡Se escapó!");
                _economyService.HandleEscapeOrBreak(_playerState);
                _callbacks.OnFloatingText("¡BOBINA VACIADA!", new Color(1f, 0.55f, 0.25f), Vector2.zero, 46, 2.3f);
                EndFight();
            }
        }

        private void CompleteCapture()
        {
            float u = _rng.NextFloat();
            float weightNorm = CoreMath.Lerp(
                u * FishingBalanceConfig.ShortCastWeightCapRatio,
                FishingBalanceConfig.DeepCastWeightFloorRatio + u * (1f - FishingBalanceConfig.DeepCastWeightFloorRatio),
                _lastCastNorm);
            float weight = CoreMath.Lerp(_currentFish.Species.pesoMin, _currentFish.Species.pesoMax, weightNorm) * _currentFish.WeightMultiplier;
            if (_lastCastNorm >= FishingBalanceConfig.DeepCastTrophyThreshold)
            {
                weight *= FishingBalanceConfig.DeepCastTrophyBonus;
            }

            float hookMult = (_currentFish.HookResult == HookQuality.Perfect)
                ? FishingBalanceConfig.PerfectHookMoneyMult
                : 1.0f;
            var res = _economyService.SellCapture(_playerState, _currentFish.Species, weight, _currentNightStats, hookMult);

            _callbacks.OnPlaySfx("sfx_catch_fanfare", 0.90f, _currentFish.Species.esJefe ? 0.92f : 1.05f);
            _callbacks.OnSplashBurst(_callbacks.GetFishVisualAnchorPosition(), 18, new Color(0.55f, 1f, 0.85f));

            string prefix = _currentFish.Species.esJefe ? "★ ¡REY CAPTURADO: " : "¡Capturado: ";
            string tag = res.isNewSpecies ? " [¡NUEVA ESPECIE!]" : (res.isNewRecord ? " [¡NUEVO RÉCORD!]" : "");
            _callbacks.OnFishingLog($"{prefix}{_currentFish.Species.nombre} ({weight:F2} kg){tag} — +€{res.moneyEarned}");

            _callbacks.OnFloatingText(
                $"+€{res.moneyEarned}  (Racha x{_playerState.multiplicadorRacha:F1})",
                new Color(0.32f, 1f, 0.52f), new Vector2(0, 75), 48, 2.8f);

            if (res.isNewSpecies)
            {
                _callbacks.OnFloatingText("★ REGISTRADO EN EL CUADERNO ★", new Color(1f, 0.88f, 0.35f), new Vector2(0, 155), 34, 2.8f);
            }
            if (res.isFirstBossKill && _currentFish.Species.id == "boss_atun")
            {
                _callbacks.OnEpilogueUnlocked();
                _callbacks.OnFloatingText("★ ¡MAESTRO DE LA COSTA — MURO DE HONOR DESBLOQUEADO! ★", new Color(1f, 0.90f, 0.25f), new Vector2(0, 225), 36, 3.6f);
            }

            _callbacks.OnCaptureCompleted(_currentFish.Species, weight, res, _playerState.multiplicadorRacha);

            // EndFight persiste una unica vez (evita doble guardado sincrono en el mismo frame)
            EndFight();
        }

        private void EndFight()
        {
            State = FishingSessionState.Resolution;
            IsInRockZone = false;
            IsNearRockZone = false;
            IsReelingEffectively = false;
            IsBrakeSlipping = false;
            CurrentTension = 0f;
            NormalizedTension = 0f;
            _ambushTimer.Cancel();
            _cutLineArmTimer.Cancel();
            _callbacks.OnCutLineArmChanged(false);
            _callbacks.OnFightUiHidden();
            _callbacks.OnTensionFeedbackReset();
            _callbacks.OnTensionAudioChanged(0f, false);

            if (_bossMusicPlaying)
            {
                _bossMusicPlaying = false;
                _callbacks.OnBossMusicChanged(false);
            }

            _callbacks.OnPersistRequested();
            _resetTimer.Start(FishingBalanceConfig.FightResolutionDelay);
        }

        private void ResetFishingState()
        {
            if (!_sessionActive) return;

            State = FishingSessionState.Idle;
            CastHoldTime = 0f;
            CurrentTension = 0f;
            NormalizedTension = 0f;
            IsInRockZone = false;
            IsNearRockZone = false;
            _physics.ResetTensionState();
            _cachedLoadout = _playerState.GetEquippedLoadout();
            _loadoutDirty = false;

            if (_cachedLoadout.Rod.durabilidadActual <= 0.1f)
            {
                _callbacks.OnFishingLog("Tu caña está rota. Vuelve al puerto a repararla.");
            }
            else
            {
                _callbacks.OnFishingLog($"[{GameCatalog.GetLocationShortName(_modality.Location)}] Mantén Clic Izquierdo para cargar y lanzar.");
            }
        }

        private void FinishAfterCapsize()
        {
            if (!_sessionActive) return;
            _sessionActive = false;
            CancelAllTimers();
            _callbacks.OnFinishToDawn(_currentNightStats);
        }

        private void LoseEquippedArtificialLure()
        {
            BaitData b = _playerState.GetEquippedBait();
            if (b.esArtificial && _playerState.GetBaitStock(b.id) > 0)
            {
                _playerState.AddBaitStock(b.id, -1);
            }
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
    }
}

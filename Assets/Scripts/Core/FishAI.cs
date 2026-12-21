using NightCast.Core.AI;
using NightCast.Core.FSM;

namespace NightCast.Core
{
    /// <summary>
    /// IA de pez basada en FSM modular (unity-fsm) + Estrategias ponderadas (unity-strategy-pattern).
    /// 100% C# puro y determinista mediante IRandomProvider inyectable.
    /// </summary>
    public class FishAI
    {
        public enum FSMState
        {
            Idle,
            Nibbling,
            Bite,
            Fighting_Run,
            Fighting_Headshake,
            Fighting_Jump,
            Fighting_Jet,
            Fighting_Tired,
            Resolved
        }

        public enum Resolution
        {
            None,
            Caught,
            Escaped,
            LineBroken,
            RodBroken,
            TentacleTorn,
            RockCut,
            Capsized
        }

        private readonly IRandomProvider _rng;
        private readonly CoreStateMachine _fsm;
        private readonly CountdownTimer _stateTimer;

        private readonly FishIdleState _idleState;
        private readonly FishNibblingState _nibblingState;
        private readonly FishBiteState _biteState;
        private readonly FishRunState _runState;
        private readonly FishHeadshakeState _headshakeState;
        private readonly FishJumpState _jumpState;
        private readonly FishJetState _jetState;
        private readonly FishTiredState _tiredState;
        private readonly FishResolvedState _resolvedState;

        private IFishBehaviorStrategy _behaviorStrategy;

        public FSMState CurrentState => (_fsm.CurrentState as IFishFSMState)?.StateId ?? FSMState.Idle;
        public Resolution CurrentResolution { get; private set; }
        public FishSpecies Species { get; private set; }
        public HookQuality HookResult { get; private set; } = HookQuality.Good;
        public bool WasPredatorAmbush { get; private set; }
        public bool IsMonsterSpecimen { get; private set; }
        public float WeightMultiplier { get; private set; } = 1.0f;
        public float LateralDirection { get; private set; } = 1.0f;
        public float JumpHeightNormalized { get; private set; } = 0f;
        public float StaminaRatio => _maxStamina > 0f ? CoreMath.Clamp01(_stamina / _maxStamina) : 0f;
        public float BiteWindowProgress => CurrentState == FSMState.Bite ? _stateTimer.Progress : 0f;

        internal float CurrentStateDuration => _stateTimer.InitialDuration;
        internal bool IsExhausted => _stamina <= 0f;

        private float _stamina;
        private float _maxStamina;
        private int _nibblesRemaining;
        private readonly float _weatherAggressionMult;
        private readonly float _hookWindowBonus;
        private float _poorHookEscapeTimer;
        private bool _canAmbushCheckDone;

        public FishAI(
            FishSpecies species,
            WeatherType weather,
            float hookWindowBonus,
            bool isFrenzy,
            float lineBiteBonus,
            bool allowMonsterRng = true,
            IRandomProvider rng = null,
            float castDistanceNorm = 0.5f)
        {
            _rng = rng ?? SystemRandomProvider.Shared;
            _fsm = new CoreStateMachine();
            _stateTimer = new CountdownTimer();

            _idleState = new FishIdleState(this);
            _nibblingState = new FishNibblingState(this);
            _biteState = new FishBiteState(this);
            _runState = new FishRunState(this);
            _headshakeState = new FishHeadshakeState(this);
            _jumpState = new FishJumpState(this);
            _jetState = new FishJetState(this);
            _tiredState = new FishTiredState(this);
            _resolvedState = new FishResolvedState(this);

            _fsm.RegisterState(_idleState);
            _fsm.RegisterState(_nibblingState);
            _fsm.RegisterState(_biteState);
            _fsm.RegisterState(_runState);
            _fsm.RegisterState(_headshakeState);
            _fsm.RegisterState(_jumpState);
            _fsm.RegisterState(_jetState);
            _fsm.RegisterState(_tiredState);
            _fsm.RegisterState(_resolvedState);

            Species = species;
            _hookWindowBonus = hookWindowBonus;
            _weatherAggressionMult = (weather == WeatherType.Despejado) ? 1.0f : FishingBalanceConfig.WeatherAggressionBoost;

            // Evento: Picada Monstruosa RNG (requiere lance medio/largo; bonificado en profundidad)
            float clampedCastNorm = CoreMath.Clamp01(castDistanceNorm);
            float monsterChance = isFrenzy
                ? FishingBalanceConfig.MonsterChanceFrenzy
                : FishingBalanceConfig.MonsterChanceNormal;
            if (clampedCastNorm >= FishingBalanceConfig.DeepCastTrophyThreshold)
            {
                monsterChance *= FishingBalanceConfig.DeepCastMonsterMult;
            }

            if (allowMonsterRng &&
                !species.esJefe &&
                clampedCastNorm >= FishingBalanceConfig.MinCastNormForBossOrMonster &&
                _rng.NextFloat() <= monsterChance)
            {
                IsMonsterSpecimen = true;
                if (_rng.NextFloat() <= FishingBalanceConfig.MonsterBossReplaceChance)
                {
                    Species = GameCatalog.GetBossForLocation(species.location);
                }
                else
                {
                    WeightMultiplier = _rng.Range(1.35f, 1.75f);
                    var boosted = Species;
                    boosted.fuerzaBase *= FishingBalanceConfig.MonsterForceBoost;
                    boosted.precioBase = CoreMath.RoundToInt(boosted.precioBase * FishingBalanceConfig.MonsterPriceBoost);
                    Species = boosted;
                }
            }

            _behaviorStrategy = FishBehaviorStrategyFactory.CreateFor(Species);
            CurrentResolution = Resolution.None;

            _maxStamina = Species.fuerzaBase * (Species.esJefe
                ? FishingBalanceConfig.BossStaminaMult
                : FishingBalanceConfig.NormalStaminaMult);
            _stamina = _maxStamina;

            // Especies desconfiadas dan 1-2 toques previos antes de comer
            _nibblesRemaining = Species.esDesconfiado ? _rng.Range(1, 3) : 0;

            float baseWait = _rng.Range(FishingBalanceConfig.WaitBiteMin, FishingBalanceConfig.WaitBiteMax);
            if (isFrenzy) baseWait *= 0.55f;
            baseWait *= CoreMath.Clamp(1.0f - lineBiteBonus, 0.65f, 1.0f);
            float distMult = CoreMath.Lerp(FishingBalanceConfig.CastShortWaitMult, FishingBalanceConfig.CastLongWaitMult, clampedCastNorm);
            baseWait *= distMult;
            _stateTimer.Start(CoreMath.Max(1.2f, baseWait));
            LateralDirection = _rng.NextFloat() < 0.5f ? -1f : 1f;

            _fsm.SetState(_idleState);
        }

        public void AccelerateBite(float seconds)
        {
            if (CurrentState == FSMState.Idle)
            {
                _stateTimer.Subtract(seconds, 0.25f);
            }
        }

        /// <summary>
        /// Transicion explicita y segura a estado Bite (usada al completar atraccion en Eging/Spinning).
        /// </summary>
        public void ForceBite()
        {
            if (CurrentState == FSMState.Resolved || CurrentState == FSMState.Bite) return;
            _nibblesRemaining = 0;
            EnterBiteState();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || CurrentState == FSMState.Resolved) return;
            _fsm.Tick(dt);
        }

        public bool TryHook(out HookQuality quality)
        {
            if (CurrentState == FSMState.Bite)
            {
                float progress = BiteWindowProgress; // 1.0 = recien pico, 0.0 = casi acaba
                if (progress >= FishingBalanceConfig.HookPerfectMinProgress &&
                    progress <= FishingBalanceConfig.HookPerfectMaxProgress)
                {
                    quality = HookQuality.Perfect;
                    _stamina = CoreMath.Max(0f, _stamina - (_maxStamina * FishingBalanceConfig.PerfectHookStaminaDrainRatio));
                }
                else if (progress >= FishingBalanceConfig.HookGoodMinProgress &&
                         progress <= FishingBalanceConfig.HookGoodMaxProgress)
                {
                    quality = HookQuality.Good;
                }
                else
                {
                    quality = HookQuality.Poor;
                    // Clavar demasiado pronto (>94%) o demasiado tarde (<10%) puede hacer que escupa el anzuelo al instante
                    bool extremeEdge = progress > FishingBalanceConfig.HookInstantMissHighProgress ||
                                       progress < FishingBalanceConfig.HookInstantMissLowProgress;
                    if (extremeEdge && _rng.NextFloat() < FishingBalanceConfig.HookInstantMissChance)
                    {
                        HookResult = HookQuality.Poor;
                        Resolve(Resolution.Escaped);
                        return false;
                    }
                }

                HookResult = quality;
                _poorHookEscapeTimer = 0f;
                EnterCombatState(Species.esCefalopodo ? FSMState.Fighting_Jet : FSMState.Fighting_Run, 1.9f);
                return true;
            }

            if (CurrentState == FSMState.Nibbling)
            {
                if (_rng.NextFloat() < FishingBalanceConfig.NibblePrematureHookChance)
                {
                    quality = HookQuality.Poor;
                    HookResult = HookQuality.Poor;
                    _poorHookEscapeTimer = 0f;
                    EnterCombatState(FSMState.Fighting_Run, 1.8f);
                    return true;
                }

                quality = HookQuality.Poor;
                Resolve(Resolution.Escaped);
                return false;
            }

            quality = HookQuality.Poor;
            Resolve(Resolution.Escaped);
            return false;
        }

        public float GetCurrentPullForce(float timeNow)
        {
            if (!(_fsm.CurrentState is IFishFSMState state)) return 0f;
            float baseForce = Species.fuerzaBase * _weatherAggressionMult;
            return state.ComputePullForce(baseForce, timeNow);
        }

        public string GetBehaviorLabel()
        {
            return (_fsm.CurrentState as IFishFSMState)?.BehaviorLabel ?? "";
        }

        /// <summary>
        /// Interaccion Depredador-Presa (Niveles 3 y 4) guiada por tabla FishingBalanceConfig.
        /// Al emboscar, actualiza estrategia y resetea riesgo de mal clavado heredado de la presa anterior.
        /// </summary>
        public bool TryPredatorAmbush(FishingLocation loc)
        {
            if (_canAmbushCheckDone || Species.esJefe) return false;
            if (!FishingBalanceConfig.TryGetAmbushRule(loc, out PredatorAmbushRule rule)) return false;

            _canAmbushCheckDone = true;
            if (_rng.NextFloat() > rule.TriggerChance) return false;

            string predatorId = _rng.NextFloat() < rule.BossChance ? rule.BossSpeciesId : rule.CommonPredatorId;
            Species = GameCatalog.GetSpecies(predatorId);
            WasPredatorAmbush = true;

            _behaviorStrategy = FishBehaviorStrategyFactory.CreateFor(Species);
            _maxStamina = Species.fuerzaBase * FishingBalanceConfig.AmbushStaminaMult;
            _stamina = _maxStamina;
            HookResult = HookQuality.Good;
            _poorHookEscapeTimer = 0f;

            EnterCombatState(FSMState.Fighting_Run, 2.6f);
            return true;
        }

        public void DrainStamina(float amount)
        {
            if (amount <= 0f) return;
            if (_fsm.CurrentState is IFishFSMState state && state.CanDrainStamina)
            {
                _stamina = CoreMath.Max(0f, _stamina - amount);
            }
        }

        public void Resolve(Resolution resolution)
        {
            CurrentResolution = resolution;
            _stateTimer.Cancel();
            _fsm.SetState(_resolvedState);
        }

        internal bool TickStateTimer(float dt) => _stateTimer.Tick(dt);

        internal void SetJumpHeightNormalized(float value)
        {
            JumpHeightNormalized = CoreMath.Clamp01(value);
        }

        internal void HandleIdleOrNibbleTimerExpired()
        {
            if (_nibblesRemaining > 0)
            {
                _nibblesRemaining--;
                float dur = CurrentState == FSMState.Idle ? _rng.Range(0.75f, 1.25f) : _rng.Range(0.85f, 1.35f);
                _stateTimer.Start(dur);
                if (CurrentState != FSMState.Nibbling)
                {
                    _fsm.SetState(_nibblingState);
                }
            }
            else
            {
                EnterBiteState();
            }
        }

        internal bool CheckPoorHookEscape(float dt)
        {
            if (HookResult != HookQuality.Poor) return false;

            _poorHookEscapeTimer += dt;
            if (_poorHookEscapeTimer < FishingBalanceConfig.PoorHookEscapeCheckInterval) return false;

            _poorHookEscapeTimer = 0f;
            if (_rng.NextFloat() < FishingBalanceConfig.PoorHookEscapeChance)
            {
                Resolve(Resolution.Escaped);
                return true;
            }
            return false;
        }

        internal void TransitionToNextCombatState()
        {
            if (_rng.NextFloat() < FishingBalanceConfig.LateralFlipChance)
            {
                LateralDirection = -LateralDirection;
            }

            FSMState next = _behaviorStrategy.SelectNextCombatState(
                Species, _stamina, _weatherAggressionMult, _rng, out float duration);
            EnterCombatState(next, duration);
        }

        internal void EnterRunAfterJump()
        {
            EnterCombatState(FSMState.Fighting_Run, _rng.Range(1.4f, 2.3f));
        }

        internal void RefillTiredStamina()
        {
            _stamina = _maxStamina * FishingBalanceConfig.TiredStaminaRefillRatio;
        }

        private void EnterBiteState()
        {
            float baseWin = (Species.modalidad == FishingModality.Spinning)
                ? FishingBalanceConfig.SpinningBiteWindow
                : FishingBalanceConfig.DefaultBiteWindow;
            _stateTimer.Start(baseWin + _hookWindowBonus);
            _fsm.SetState(_biteState);
        }

        private void EnterCombatState(FSMState target, float duration)
        {
            _stateTimer.Start(duration);
            _fsm.SetState(ResolveStateInstance(target));
        }

        private ICoreState ResolveStateInstance(FSMState state)
        {
            switch (state)
            {
                case FSMState.Idle: return _idleState;
                case FSMState.Nibbling: return _nibblingState;
                case FSMState.Bite: return _biteState;
                case FSMState.Fighting_Run: return _runState;
                case FSMState.Fighting_Headshake: return _headshakeState;
                case FSMState.Fighting_Jump: return _jumpState;
                case FSMState.Fighting_Jet: return _jetState;
                case FSMState.Fighting_Tired: return _tiredState;
                default: return _resolvedState;
            }
        }
    }
}

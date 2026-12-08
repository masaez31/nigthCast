using UnityEngine;

namespace NightCast.Core
{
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

        public FSMState CurrentState { get; private set; }
        public Resolution CurrentResolution { get; private set; }
        public FishSpecies Species { get; private set; }
        public HookQuality HookResult { get; private set; } = HookQuality.Good;
        public bool WasPredatorAmbush { get; private set; }
        public bool IsMonsterSpecimen { get; private set; }
        public float WeightMultiplier { get; private set; } = 1.0f;
        public float LateralDirection { get; private set; } = 1.0f;
        public float JumpHeightNormalized { get; private set; } = 0f;
        public float StaminaRatio => _maxStamina > 0f ? Mathf.Clamp01(_stamina / _maxStamina) : 0f;
        public float BiteWindowProgress => _biteWindowDuration > 0f ? Mathf.Clamp01(_stateTimer / _biteWindowDuration) : 0f;

        private float _stateTimer;
        private float _biteWindowDuration = 2.0f;
        private float _stamina;
        private float _maxStamina;
        private int _nibblesRemaining = 0;
        private float _weatherAggressionMult = 1.0f;
        private float _hookWindowBonus = 0f;
        private float _jumpElapsed = 0f;
        private float _jumpDuration = 1.25f;
        private float _poorHookEscapeTimer = 0f;
        private bool _canAmbushCheckDone = false;

        public FishAI(
            FishSpecies species,
            WeatherType weather,
            float hookWindowBonus,
            bool isFrenzy,
            float lineBiteBonus,
            bool allowMonsterRng = true)
        {
            Species = species;
            _hookWindowBonus = hookWindowBonus;

            // Eventos de entorno: tormenta, luna llena o cambio de marea aumentan agresividad +25%
            _weatherAggressionMult = (weather == WeatherType.Despejado) ? 1.0f : 1.25f;

            // Disparador de Evento: Picada Monstruosa RNG (12% en condiciones normales, 18% con frenesi)
            float monsterChance = isFrenzy ? 0.18f : 0.12f;
            if (allowMonsterRng && !species.esJefe && Random.value <= monsterChance)
            {
                IsMonsterSpecimen = true;
                // 55% sustituye por el Rey de la zona, 45% ejemplar monstruoso de peso extremo
                if (Random.value <= 0.55f)
                {
                    Species = GameCatalog.GetBossForLocation(species.location);
                }
                else
                {
                    WeightMultiplier = Random.Range(1.35f, 1.75f);
                    var boosted = Species;
                    boosted.fuerzaBase *= 1.28f;
                    boosted.precioBase = Mathf.RoundToInt(boosted.precioBase * 1.45f);
                    Species = boosted;
                }
            }

            CurrentState = FSMState.Idle;
            CurrentResolution = Resolution.None;

            _maxStamina = Species.fuerzaBase * (Species.esJefe ? 7.5f : 5.4f);
            _stamina = _maxStamina;

            // Especies desconfiadas dan 1-2 toques previos antes de comer
            _nibblesRemaining = Species.esDesconfiado ? Random.Range(1, 3) : 0;

            float baseWait = Random.Range(2.2f, 4.6f);
            if (isFrenzy) baseWait *= 0.5f; // Frenesi duplica la frecuencia de picadas
            baseWait *= Mathf.Clamp(1.0f - lineBiteBonus, 0.65f, 1.0f);
            _stateTimer = Mathf.Max(0.8f, baseWait);
            LateralDirection = Random.value < 0.5f ? -1f : 1f;
        }

        public void AccelerateBite(float seconds)
        {
            if (CurrentState == FSMState.Idle)
            {
                _stateTimer -= seconds;
                if (_stateTimer < 0.25f) _stateTimer = 0.25f;
            }
        }

        public void Tick(float dt)
        {
            if (CurrentState == FSMState.Resolved) return;

            _stateTimer -= dt;

            switch (CurrentState)
            {
                case FSMState.Idle:
                    if (_stateTimer <= 0f)
                    {
                        if (_nibblesRemaining > 0)
                        {
                            _nibblesRemaining--;
                            CurrentState = FSMState.Nibbling;
                            _stateTimer = Random.Range(0.75f, 1.25f);
                        }
                        else
                        {
                            EnterBiteState();
                        }
                    }
                    break;

                case FSMState.Nibbling:
                    if (_stateTimer <= 0f)
                    {
                        if (_nibblesRemaining > 0)
                        {
                            _nibblesRemaining--;
                            _stateTimer = Random.Range(0.85f, 1.35f);
                        }
                        else
                        {
                            EnterBiteState();
                        }
                    }
                    break;

                case FSMState.Bite:
                    if (_stateTimer <= 0f)
                    {
                        Resolve(Resolution.Escaped);
                    }
                    break;

                case FSMState.Fighting_Jump:
                    _jumpElapsed += dt;
                    float jt = Mathf.Clamp01(_jumpElapsed / _jumpDuration);
                    JumpHeightNormalized = Mathf.Sin(jt * Mathf.PI);
                    if (_stateTimer <= 0f)
                    {
                        JumpHeightNormalized = 0f;
                        // Tras caer del salto da un tiron violento inmediato!
                        CurrentState = FSMState.Fighting_Run;
                        _stateTimer = Random.Range(1.4f, 2.3f);
                    }
                    break;

                case FSMState.Fighting_Run:
                case FSMState.Fighting_Headshake:
                case FSMState.Fighting_Jet:
                case FSMState.Fighting_Tired:
                    JumpHeightNormalized = 0f;
                    // Si quedo mal enganchado, existe riesgo real de soltarse durante la pelea
                    if (HookResult == HookQuality.Poor && CurrentState != FSMState.Fighting_Tired)
                    {
                        _poorHookEscapeTimer += dt;
                        if (_poorHookEscapeTimer >= 2.2f)
                        {
                            _poorHookEscapeTimer = 0f;
                            if (Random.value < 0.22f)
                            {
                                Resolve(Resolution.Escaped);
                                return;
                            }
                        }
                    }
                    ProcessFightingState();
                    break;
            }
        }

        private void EnterBiteState()
        {
            CurrentState = FSMState.Bite;
            // Depredadores de spinning atacan violento y rapido; surfcasting da ventana mas pausada
            float baseWin = (Species.modalidad == FishingModality.Spinning) ? 1.55f : 2.15f;
            _biteWindowDuration = baseWin + _hookWindowBonus;
            _stateTimer = _biteWindowDuration;
        }

        private void ProcessFightingState()
        {
            if (_stateTimer <= 0f)
            {
                // Cambia de lado ocasionalmente para exigir contrapeso en Kayak
                if (Random.value < 0.45f) LateralDirection = -LateralDirection;

                if (_stamina <= 0f)
                {
                    CurrentState = FSMState.Fighting_Tired;
                    // En tormenta / luna llena se fatigan un 25% menos tiempo
                    float tiredDur = 3.6f / _weatherAggressionMult;
                    _stateTimer = tiredDur;
                    _stamina = _maxStamina * 0.28f;
                }
                else
                {
                    float roll = Random.value;
                    if (Species.saltaAgua && roll < 0.28f)
                    {
                        CurrentState = FSMState.Fighting_Jump;
                        _jumpElapsed = 0f;
                        _jumpDuration = 1.15f;
                        _stateTimer = _jumpDuration;
                    }
                    else if (Species.esCefalopodo && roll < 0.42f)
                    {
                        CurrentState = FSMState.Fighting_Jet;
                        _stateTimer = Random.Range(1.4f, 2.4f);
                    }
                    else if (roll < 0.50f)
                    {
                        CurrentState = FSMState.Fighting_Run;
                        _stateTimer = Random.Range(1.4f, 2.8f);
                    }
                    else if (roll < 0.82f)
                    {
                        CurrentState = FSMState.Fighting_Headshake;
                        _stateTimer = Random.Range(1.3f, 2.3f);
                    }
                    else
                    {
                        CurrentState = FSMState.Fighting_Tired;
                        _stateTimer = Random.Range(1.9f, 2.8f) / _weatherAggressionMult;
                    }
                }
            }
        }

        public bool TryHook(out HookQuality quality)
        {
            if (CurrentState == FSMState.Bite)
            {
                float progress = BiteWindowProgress; // 1.0 = recien pico, 0.0 = casi acaba
                // Zona perfecta: ni excesivamente pronto (>0.92) ni al limite (<0.24)
                if (progress >= 0.28f && progress <= 0.88f)
                {
                    quality = HookQuality.Perfect;
                }
                else if (progress >= 0.14f)
                {
                    quality = HookQuality.Good;
                }
                else
                {
                    quality = HookQuality.Poor;
                }

                HookResult = quality;
                CurrentState = Species.esCefalopodo ? FSMState.Fighting_Jet : FSMState.Fighting_Run;
                _stateTimer = 1.9f;
                return true;
            }
            else if (CurrentState == FSMState.Nibbling)
            {
                // Tirar durante un toque previo engancha mal o espanta al pez!
                if (Random.value < 0.45f)
                {
                    quality = HookQuality.Poor;
                    HookResult = HookQuality.Poor;
                    CurrentState = FSMState.Fighting_Run;
                    _stateTimer = 1.8f;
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
            float baseF = Species.fuerzaBase * _weatherAggressionMult;
            switch (CurrentState)
            {
                case FSMState.Fighting_Run:
                    return baseF * 1.05f;
                case FSMState.Fighting_Headshake:
                    // Picos erraticos de tension
                    float spike = 0.60f + Mathf.Abs(Mathf.Sin(timeNow * 14.5f)) * 0.85f;
                    return baseF * spike;
                case FSMState.Fighting_Jump:
                    // Caida brusca de tension en el aire!
                    return baseF * 0.12f;
                case FSMState.Fighting_Jet:
                    // Chorros pulsatiles del Calamar Fantasma / cefalopodos
                    float pulse = 0.55f + 0.65f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(timeNow * 6.5f)), 2f);
                    return baseF * pulse;
                case FSMState.Fighting_Tired:
                    return baseF * 0.22f;
                default:
                    return 0f;
            }
        }

        public string GetBehaviorLabel()
        {
            switch (CurrentState)
            {
                case FSMState.Fighting_Run: return "EMBESTIDA";
                case FSMState.Fighting_Headshake: return "CABECEO ERRÁTICO";
                case FSMState.Fighting_Jump: return "¡SALTO FUERA DEL AGUA!";
                case FSMState.Fighting_Jet: return "CHORRO PROPULSIVO";
                case FSMState.Fighting_Tired: return "FATIGADO — ¡RECOGE!";
                default: return "";
            }
        }

        /// <summary>
        /// Interaccion Depredador-Presa (Niveles 3 y 4):
        /// Mientras traes un pez pequeno, un gran depredador puede atacarlo en mitad del combate!
        /// </summary>
        public bool TryPredatorAmbush(FishingLocation loc)
        {
            if (_canAmbushCheckDone || Species.esJefe) return false;
            if (loc != FishingLocation.Acantilados && loc != FishingLocation.AltaMar) return false;

            _canAmbushCheckDone = true;
            if (Random.value > 0.16f) return false;

            FishSpecies predator = (loc == FishingLocation.Acantilados)
                ? (Random.value < 0.35f ? GameCatalog.GetSpecies("boss_llampuga") : GameCatalog.GetSpecies("fish_palometon"))
                : (Random.value < 0.35f ? GameCatalog.GetSpecies("boss_atun") : GameCatalog.GetSpecies("fish_serviola"));

            Species = predator;
            WasPredatorAmbush = true;
            _maxStamina = Species.fuerzaBase * 6.8f;
            _stamina = _maxStamina;
            CurrentState = FSMState.Fighting_Run;
            _stateTimer = 2.6f;
            return true;
        }

        public void DrainStamina(float amount)
        {
            if (CurrentState == FSMState.Fighting_Run ||
                CurrentState == FSMState.Fighting_Headshake ||
                CurrentState == FSMState.Fighting_Jet)
            {
                _stamina -= amount;
                if (_stamina < 0f) _stamina = 0f;
            }
        }

        public void Resolve(Resolution resolution)
        {
            CurrentState = FSMState.Resolved;
            CurrentResolution = resolution;
        }
    }
}

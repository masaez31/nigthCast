namespace NightCast.Core
{
    public class FishingPhysics
    {
        public enum TensionState
        {
            Optimal,
            Degrading,
            LineBroken,
            RodBroken,
            TentacleTorn,
            RockCut,
            Capsized
        }

        private float _timeInCritical = 0f;
        private float _timeInTentacleDanger = 0f;
        private float _rockAbrasion = 0f; // 0..1
        private float _kayakTilt = 0f;    // -1..+1

        public float CriticalProgress => CoreMath.Clamp01(_timeInCritical / FishingBalanceConfig.CriticalBreakDuration);
        public float TentacleDangerProgress => CoreMath.Clamp01(_timeInTentacleDanger / FishingBalanceConfig.TentacleTearDuration);
        public float RockAbrasion => CoreMath.Clamp01(_rockAbrasion);
        public float KayakTilt => _kayakTilt; // -1..1 (abs >= 1 => capsized)

        /// <summary>
        /// Formula fisica exacta del GDD:
        /// Tension Actual = max(0, (Fuerza_Pez * Coeficiente_Freno) + Fuerza_Recogida_Jugador - Elasticidad_Total)
        /// </summary>
        public float CalculateTension(float fuerzaPez, float coeficienteFreno, float fuerzaRecogidaJugador, float elasticidadTotal)
        {
            float raw = (fuerzaPez * coeficienteFreno) + fuerzaRecogidaJugador - elasticidadTotal;
            return CoreMath.Max(0f, raw);
        }

        /// <summary>
        /// Evalua todos los umbrales de colision y rotura del GDD:
        /// - 0-75%: Zona Optima (desgasta energia del pez)
        /// - 76-99%: Zona Critica (desgaste acelerado de durabilidad)
        /// - >=100% durante >1.0s: Rotura de Sedal
        /// - Freno ~100% y tension >= 150% accion base: Rotura de Cana
        /// - Eging (cefalopodos): tension alta prolongada desgarra tentaculos
        /// </summary>
        public TensionState EvaluateTension(
            float tensionActual,
            float accionPotenciaBase,
            float potenciaEfectivaTotal,
            float coeficienteFreno,
            bool isCephalopod,
            bool isBoss,
            float dt)
        {
            dt = CoreMath.Clamp(dt, 0f, FishingBalanceConfig.MaxDeltaTime);

            if (accionPotenciaBase <= 0f) accionPotenciaBase = 1f;
            if (potenciaEfectivaTotal <= 0f) potenciaEfectivaTotal = accionPotenciaBase;

            // Rotura de cana si el freno esta bloqueado (~100%) ante tension >= 125% de la potencia efectiva
            if (coeficienteFreno >= FishingBalanceConfig.RodBreakBrakeThreshold &&
                tensionActual >= potenciaEfectivaTotal * FishingBalanceConfig.RodBreakEffectiveMultiplier)
            {
                return TensionState.RodBroken;
            }

            float percentage = tensionActual / potenciaEfectivaTotal;

            // Mecanica especifica Nivel 2 (Eging): desgarro de tentaculos si tiras demasiado fuerte
            if (isCephalopod)
            {
                float tearThreshold = isBoss
                    ? FishingBalanceConfig.CephalopodBossTearThreshold
                    : FishingBalanceConfig.CephalopodNormalTearThreshold;

                if (percentage >= tearThreshold)
                {
                    _timeInTentacleDanger += dt;
                    if (_timeInTentacleDanger > FishingBalanceConfig.TentacleTearDuration)
                    {
                        return TensionState.TentacleTorn;
                    }
                }
                else
                {
                    _timeInTentacleDanger = CoreMath.Max(0f, _timeInTentacleDanger - dt * FishingBalanceConfig.TentacleRecoveryRate);
                }
            }
            else
            {
                _timeInTentacleDanger = 0f;
            }

            if (percentage >= FishingBalanceConfig.CriticalTensionThreshold)
            {
                _timeInCritical += dt;
                if (_timeInCritical > FishingBalanceConfig.CriticalBreakDuration)
                {
                    return TensionState.LineBroken;
                }
                return TensionState.Degrading;
            }

            _timeInCritical = CoreMath.Max(0f, _timeInCritical - dt * FishingBalanceConfig.CriticalRecoveryRate);

            if (percentage >= FishingBalanceConfig.DegradingTensionThreshold)
            {
                return TensionState.Degrading;
            }
            return TensionState.Optimal;
        }

        /// <summary>
        /// Colision del sedal con rocas sumergidas (Nivel 2 y Nivel 3).
        /// El Bajo de Fluorocarbono mitiga hasta un 82% el roce.
        /// </summary>
        public bool UpdateRockCollision(bool inRockZone, float lineRockResistance, float dt)
        {
            dt = CoreMath.Clamp(dt, 0f, FishingBalanceConfig.MaxDeltaTime);

            if (inRockZone)
            {
                float rate = FishingBalanceConfig.RockAbrasionBaseRate * (1f - CoreMath.Clamp(lineRockResistance, 0f, FishingBalanceConfig.RockMaxResistance));
                _rockAbrasion += dt * rate;
                if (_rockAbrasion >= 1.0f)
                {
                    _rockAbrasion = 1.0f;
                    return true;
                }
            }
            else
            {
                _rockAbrasion = CoreMath.Max(0f, _rockAbrasion - dt * FishingBalanceConfig.RockRecoveryRate);
            }
            return false;
        }

        /// <summary>
        /// Estabilidad lateral del Kayak (Nivel 4).
        /// Traccion lateral extrema con freno cerrado supera el equilibrio y provoca vuelco.
        /// El jugador puede contrapesar con A/D y su atributo de Estabilidad en Kayak.
        /// </summary>
        public bool UpdateKayakStability(
            float fishLateralForce,
            float brakeLevel,
            float playerBalanceInput,
            float playerStabilityBonus,
            bool isStorm,
            float dt)
        {
            dt = CoreMath.Clamp(dt, 0f, FishingBalanceConfig.MaxDeltaTime);

            float stormMult = isStorm ? FishingBalanceConfig.KayakStormTorqueMult : 1.0f;
            float stabilityDamp = CoreMath.Clamp(1.0f - playerStabilityBonus, FishingBalanceConfig.KayakMinStabilityDamp, 1.0f);

            // Fuerza lateral cuando el freno esta alto
            float torque = fishLateralForce * CoreMath.Max(0f, brakeLevel - FishingBalanceConfig.KayakBrakeDeadzone) * stormMult * stabilityDamp;
            // Contrapeso del jugador (teclas A/D) y recuperacion natural del casco
            float recovery = (-_kayakTilt * FishingBalanceConfig.KayakHullRecoveryRate) + (playerBalanceInput * FishingBalanceConfig.KayakBalanceInputPower);

            _kayakTilt += (torque + recovery) * dt;
            if (CoreMath.Abs(_kayakTilt) >= 1.0f)
            {
                _kayakTilt = CoreMath.Sign(_kayakTilt);
                return true; // Vuelco!
            }
            return false;
        }

        /// <summary>
        /// Reinicia temporizadores de peligro critico/tentaculos (p. ej. al cambiar de presa por emboscada).
        /// </summary>
        public void ResetHazardTimers()
        {
            _timeInCritical = 0f;
            _timeInTentacleDanger = 0f;
        }

        public void ResetTensionState()
        {
            _timeInCritical = 0f;
            _timeInTentacleDanger = 0f;
            _rockAbrasion = 0f;
            _kayakTilt = 0f;
        }
    }
}

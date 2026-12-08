using UnityEngine;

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

        public float CriticalProgress => Mathf.Clamp01(_timeInCritical / 1.0f);
        public float TentacleDangerProgress => Mathf.Clamp01(_timeInTentacleDanger / 1.05f);
        public float RockAbrasion => Mathf.Clamp01(_rockAbrasion);
        public float KayakTilt => _kayakTilt; // -1..1 (abs >= 1 => capsized)

        /// <summary>
        /// Formula fisica exacta del GDD:
        /// Tension Actual = max(0, (Fuerza_Pez * Coeficiente_Freno) + Fuerza_Recogida_Jugador - Elasticidad_Total)
        /// </summary>
        public float CalculateTension(float fuerzaPez, float coeficienteFreno, float fuerzaRecogidaJugador, float elasticidadTotal)
        {
            float raw = (fuerzaPez * coeficienteFreno) + fuerzaRecogidaJugador - elasticidadTotal;
            return Mathf.Max(0f, raw);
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
            if (accionPotenciaBase <= 0f) accionPotenciaBase = 1f;
            if (potenciaEfectivaTotal <= 0f) potenciaEfectivaTotal = accionPotenciaBase;

            // Rotura de cana si el freno esta bloqueado (~100%) ante tension >= 150% de su accion
            if (coeficienteFreno >= 0.98f && tensionActual >= accionPotenciaBase * 1.50f)
            {
                return TensionState.RodBroken;
            }

            float percentage = tensionActual / potenciaEfectivaTotal;

            // Mecanica especifica Nivel 2 (Eging): desgarro de tentaculos si tiras demasiado fuerte
            if (isCephalopod)
            {
                float tearThreshold = isBoss ? 0.68f : 0.76f;
                if (percentage >= tearThreshold)
                {
                    _timeInTentacleDanger += dt;
                    if (_timeInTentacleDanger > 1.05f)
                    {
                        return TensionState.TentacleTorn;
                    }
                }
                else
                {
                    _timeInTentacleDanger = Mathf.Max(0f, _timeInTentacleDanger - dt * 1.4f);
                }
            }
            else
            {
                _timeInTentacleDanger = 0f;
            }

            if (percentage >= 1.0f)
            {
                _timeInCritical += dt;
                if (_timeInCritical > 1.0f)
                {
                    return TensionState.LineBroken;
                }
                return TensionState.Degrading;
            }
            else
            {
                _timeInCritical = Mathf.Max(0f, _timeInCritical - dt * 1.5f);

                if (percentage >= 0.76f)
                {
                    return TensionState.Degrading;
                }
                return TensionState.Optimal;
            }
        }

        /// <summary>
        /// Colision del sedal con rocas sumergidas (Nivel 2 y Nivel 3).
        /// El Bajo de Fluorocarbono mitiga hasta un 82% el roce.
        /// </summary>
        public bool UpdateRockCollision(bool inRockZone, float lineRockResistance, float dt)
        {
            if (inRockZone)
            {
                float rate = 0.72f * (1f - Mathf.Clamp(lineRockResistance, 0f, 0.90f));
                _rockAbrasion += dt * rate;
                if (_rockAbrasion >= 1.0f)
                {
                    _rockAbrasion = 1.0f;
                    return true;
                }
            }
            else
            {
                _rockAbrasion = Mathf.Max(0f, _rockAbrasion - dt * 0.35f);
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
            float stormMult = isStorm ? 1.25f : 1.0f;
            float stabilityDamp = Mathf.Clamp(1.0f - playerStabilityBonus, 0.55f, 1.0f);

            // Fuerza lateral cuando el freno esta alto
            float torque = fishLateralForce * Mathf.Max(0f, brakeLevel - 0.35f) * stormMult * stabilityDamp;
            // Contrapeso del jugador (teclas A/D) y recuperacion natural del casco
            float recovery = (-_kayakTilt * 0.95f) + (playerBalanceInput * 1.15f);

            _kayakTilt += (torque + recovery) * dt;
            if (Mathf.Abs(_kayakTilt) >= 1.0f)
            {
                _kayakTilt = Mathf.Sign(_kayakTilt);
                return true; // Vuelco!
            }
            return false;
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

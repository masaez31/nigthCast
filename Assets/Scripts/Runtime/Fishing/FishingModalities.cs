using UnityEngine;
using NightCast.Core;

namespace NightCast.Runtime.Fishing
{
    public struct LureWorkState
    {
        public float Depth;            // 0 = superficie, 1 = rocas del fondo (enroque en Eging y Spinning)
        public float Attraction;       // Acumulador de interes (Eging)
        public float LureLife;         // 0..1 vida actual del senuelo (Spinning)
        public float StrikeRatePerSec; // Tasa probabilistica de picada por segundo (Poisson)
        public float GaugeValue;       // Valor actual a mostrar en el slider
        public bool IsDanger;          // Alerta roja (a punto de enrocar en fondo)
        public bool IsActiveMove;      // Recogida activa (Spinning)

        public static LureWorkState CreateInitial()
        {
            return new LureWorkState
            {
                Depth = 0.24f,
                Attraction = 0f,
                LureLife = 0.20f,
                StrikeRatePerSec = 0f,
                GaugeValue = 0.24f,
                IsDanger = false,
                IsActiveMove = false
            };
        }
    }

    public enum LureTickOutcome
    {
        Continue,
        SnaggedBottom,
        RetrievedToShore,
        TriggerBite
    }

    public readonly struct JerkOutcome
    {
        public readonly bool Applied;
        public readonly string FloatingText;
        public readonly Color TextColor;

        public JerkOutcome(bool applied, string floatingText, Color textColor)
        {
            Applied = applied;
            FloatingText = floatingText;
            TextColor = textColor;
        }
    }

    /// <summary>
    /// Estrategia por modalidad de pesca (patron unity-strategy-pattern).
    /// Elimina las ramas if (_currentLocation == ...) dispersas en el bucle de pesca.
    /// </summary>
    public interface IFishingModalityStrategy
    {
        FishingLocation Location { get; }
        FishingModality Modality { get; }
        string BackgroundSpritePath { get; }
        bool UsesWorkingLurePhase { get; }
        bool HasRockHazard { get; }
        float RockDistanceLimit { get; }
        bool UsesSonar { get; }
        bool UsesKayak { get; }
        bool SupportsPredatorAmbush { get; }
        float JerkCooldownDuration { get; }

        WeatherType RollInitialWeather(IRandomProvider rng);
        FishSpecies PickSpecies(PlayerState player, SonarController sonar, float kayakX, IRandomProvider rng, out bool sonarHit, out bool forcedBoss);
        void GetLureHudText(out string label, out string hint, out string logMessage);
        LureTickOutcome TickWorkingLure(ref LureWorkState state, ref float castDistance, bool isFrenzy, bool primaryHeld, float dt);
        JerkOutcome PerformJerk(ref LureWorkState state);
        Vector2 GetCastWaterTarget(float castDistance, float kayakX);
        Vector2 GetPlayerPosition();
        Vector2 GetFishPosition(float fishDistance, float castDistance, float kayakX, float timeNow);
        float GetLureVisualSinkOffset(float lureDepth);
    }

    public abstract class FishingModalityBase : IFishingModalityStrategy
    {
        public abstract FishingLocation Location { get; }
        public abstract FishingModality Modality { get; }
        public abstract string BackgroundSpritePath { get; }
        public virtual bool UsesWorkingLurePhase => false;
        public virtual bool HasRockHazard => false;
        public virtual float RockDistanceLimit => 999f;
        public virtual bool UsesSonar => false;
        public virtual bool UsesKayak => false;
        public virtual bool SupportsPredatorAmbush => false;
        public virtual float JerkCooldownDuration => FishingBalanceConfig.EgingJerkCooldown;

        public abstract WeatherType RollInitialWeather(IRandomProvider rng);

        public virtual FishSpecies PickSpecies(PlayerState player, SonarController sonar, float kayakX, IRandomProvider rng, out bool sonarHit, out bool forcedBoss)
        {
            sonarHit = false;
            forcedBoss = false;
            return PickWeightedCommonSpecies(Location, player.equippedBaitId, rng);
        }

        public virtual void GetLureHudText(out string label, out string hint, out string logMessage)
        {
            label = "";
            hint = "";
            logMessage = "";
        }

        public virtual LureTickOutcome TickWorkingLure(ref LureWorkState state, ref float castDistance, bool isFrenzy, bool primaryHeld, float dt)
        {
            return LureTickOutcome.Continue;
        }

        public virtual JerkOutcome PerformJerk(ref LureWorkState state)
        {
            return new JerkOutcome(false, "", Color.white);
        }

        public abstract Vector2 GetCastWaterTarget(float castDistance, float kayakX);

        public virtual Vector2 GetPlayerPosition() => new Vector2(440f, -350f);

        public virtual Vector2 GetFishPosition(float fishDistance, float castDistance, float kayakX, float timeNow)
        {
            float norm = Mathf.Clamp01(fishDistance / 105f);
            Vector2 farTarget = GetCastWaterTarget(castDistance, kayakX);
            Vector2 nearShore = Location == FishingLocation.Playa
                ? new Vector2(-120f, -68f)
                : (Location == FishingLocation.Acantilados ? new Vector2(-150f, -185f) : new Vector2(-95f, -195f));
            return Vector2.Lerp(nearShore, farTarget, norm) + new Vector2(0f, Mathf.Sin(timeNow * 7.5f) * 10f);
        }

        public virtual float GetLureVisualSinkOffset(float lureDepth) => 0f;

        protected static FishSpecies PickWeightedCommonSpecies(FishingLocation loc, string equippedBaitId, IRandomProvider rng)
        {
            FishSpecies[] pool = GameCatalog.GetCommonSpeciesArrayForLocation(loc);
            if (pool.Length == 0) return GameCatalog.Species[0];

            int totalWeight = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                totalWeight += (pool[i].ceboPreferidoId == equippedBaitId) ? 3 : 1;
            }

            int pick = rng.Range(0, totalWeight);
            int acc = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                acc += (pool[i].ceboPreferidoId == equippedBaitId) ? 3 : 1;
                if (pick < acc) return pool[i];
            }
            return pool[pool.Length - 1];
        }
    }

    public sealed class SurfcastingModality : FishingModalityBase
    {
        public override FishingLocation Location => FishingLocation.Playa;
        public override FishingModality Modality => FishingModality.Surfcasting;
        public override string BackgroundSpritePath => "Art/bg_playa";

        public override WeatherType RollInitialWeather(IRandomProvider rng)
        {
            return rng.NextFloat() < 0.30f ? WeatherType.LunaLlena : WeatherType.Despejado;
        }

        public override Vector2 GetCastWaterTarget(float castDistance, float kayakX)
        {
            float castNorm = Mathf.InverseLerp(FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance, castDistance);
            float bx = Mathf.Lerp(-170f, -760f, castNorm);
            float by = Mathf.Lerp(-55f, 35f, castNorm);
            float shoreSafe = (-105f + 0.28f * bx) + 45f;
            return new Vector2(bx, Mathf.Clamp(by, shoreSafe, 52f));
        }

        public override Vector2 GetPlayerPosition() => new Vector2(440f, -350f);
    }

    public sealed class EgingModality : FishingModalityBase
    {
        public override FishingLocation Location => FishingLocation.Espigon;
        public override FishingModality Modality => FishingModality.Eging;
        public override string BackgroundSpritePath => "Art/bg_espigon";
        public override bool UsesWorkingLurePhase => true;
        public override bool HasRockHazard => true;
        public override float RockDistanceLimit => FishingBalanceConfig.EspigonRockDistanceLimit;
        public override float JerkCooldownDuration => FishingBalanceConfig.EgingJerkCooldown;

        public override WeatherType RollInitialWeather(IRandomProvider rng)
        {
            return rng.NextFloat() < 0.50f ? WeatherType.LunaLlena : WeatherType.Despejado;
        }

        public override void GetLureHudText(out string label, out string hint, out string logMessage)
        {
            label = "EGING — PROFUNDIDAD DEL PAJARITO (¡NO TOQUES EL FONDO!)";
            hint = "Pulsa [E], [Clic Izq.] o TIRÓN con ritmo para elevar el señuelo y atraer cefalópodos";
            logMessage = "Da tirones rítmicos [E / Clic Izq.] antes de que el pajarito toque las rocas del fondo.";
        }

        public override LureTickOutcome TickWorkingLure(ref LureWorkState state, ref float castDistance, bool isFrenzy, bool primaryHeld, float dt)
        {
            state.Depth += dt * FishingBalanceConfig.EgingSinkSpeed;
            state.GaugeValue = Mathf.Clamp01(state.Depth);
            state.IsDanger = state.Depth > FishingBalanceConfig.LureDangerDepthThreshold;
            state.IsActiveMove = false;

            if (state.Depth >= 1.0f)
            {
                state.StrikeRatePerSec = 0f;
                return LureTickOutcome.SnaggedBottom;
            }

            bool inSweet = state.Depth >= FishingBalanceConfig.EgingSweetSpotMin && state.Depth <= FishingBalanceConfig.EgingSweetSpotMax;
            if (inSweet)
            {
                state.Attraction = Mathf.Clamp01(state.Attraction + dt * (isFrenzy ? FishingBalanceConfig.EgingAttractionFrenzy : FishingBalanceConfig.EgingAttractionNormal));
            }

            if (state.Attraction >= FishingBalanceConfig.EgingMinAttractionToStrike && inSweet)
            {
                float frenzyMult = isFrenzy ? 1.70f : 1.0f;
                state.StrikeRatePerSec = FishingBalanceConfig.EgingMaxBiteRatePerSec * state.Attraction * frenzyMult;
            }
            else
            {
                state.StrikeRatePerSec = 0f;
            }

            return LureTickOutcome.Continue;
        }

        public override JerkOutcome PerformJerk(ref LureWorkState state)
        {
            bool sweetSpot = state.Depth >= FishingBalanceConfig.EgingJerkSweetMin && state.Depth <= FishingBalanceConfig.EgingJerkSweetMax;
            state.Depth = Mathf.Max(0.12f, state.Depth - FishingBalanceConfig.EgingJerkLift);
            state.Attraction = Mathf.Clamp01(state.Attraction + (sweetSpot ? FishingBalanceConfig.EgingJerkSweetGain : FishingBalanceConfig.EgingJerkNormalGain));
            state.GaugeValue = Mathf.Clamp01(state.Depth);
            return new JerkOutcome(
                true,
                sweetSpot ? "¡TIRÓN PERFECTO! (+Prob.)" : "Tirón",
                sweetSpot ? new Color(0.75f, 0.55f, 1f) : Color.cyan);
        }

        public override Vector2 GetCastWaterTarget(float castDistance, float kayakX)
        {
            float castNorm = Mathf.InverseLerp(FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance, castDistance);
            return new Vector2(Mathf.Lerp(-120f, -740f, castNorm), Mathf.Lerp(-180f, -65f, castNorm));
        }

        public override Vector2 GetPlayerPosition() => new Vector2(695f, -260f);
        public override float GetLureVisualSinkOffset(float lureDepth) => -lureDepth * 140f;
    }

    public sealed class SpinningModality : FishingModalityBase
    {
        public override FishingLocation Location => FishingLocation.Acantilados;
        public override FishingModality Modality => FishingModality.Spinning;
        public override string BackgroundSpritePath => "Art/bg_acantilados";
        public override bool UsesWorkingLurePhase => true;
        public override bool HasRockHazard => true;
        public override float RockDistanceLimit => FishingBalanceConfig.AcantiladosRockDistanceLimit;
        public override bool SupportsPredatorAmbush => true;
        public override float JerkCooldownDuration => FishingBalanceConfig.SpinningJerkCooldown;

        public override WeatherType RollInitialWeather(IRandomProvider rng)
        {
            return rng.NextFloat() < 0.55f ? WeatherType.Tormenta : WeatherType.CambioMarea;
        }

        public override void GetLureHudText(out string label, out string hint, out string logMessage)
        {
            label = "SPINNING — VIDA DEL SEÑUELO (↑ PROBABILIDAD DE PICADA)";
            hint = "Recoge (Clic Izq.) para que no se hunda + tirones [E] para dar vida al señuelo";
            logMessage = "Recoge (Clic Izq.) para evitar enrocar y da tirones [E] para aumentar la probabilidad de ataque.";
        }

        public override LureTickOutcome TickWorkingLure(ref LureWorkState state, ref float castDistance, bool isFrenzy, bool primaryHeld, float dt)
        {
            if (primaryHeld)
            {
                castDistance = Mathf.Max(FishingBalanceConfig.SpinningMinCastDistance, castDistance - dt * FishingBalanceConfig.SpinningRetrieveSpeed);
                // Al recoger, el minnow nada a media agua y no toca el fondo
                state.Depth = Mathf.MoveTowards(state.Depth, FishingBalanceConfig.SpinningSwimTargetDepth, dt * FishingBalanceConfig.SpinningSwimLiftSpeed);

                if (state.LureLife < FishingBalanceConfig.SpinningLifeSteadyTarget)
                {
                    state.LureLife = Mathf.MoveTowards(state.LureLife, FishingBalanceConfig.SpinningLifeSteadyTarget, dt * 0.42f);
                }
                else
                {
                    // El extra de vida ganado con tirones [E] decae suavemente para premiar el ritmo activo
                    state.LureLife = Mathf.MoveTowards(state.LureLife, FishingBalanceConfig.SpinningLifeSteadyTarget, dt * FishingBalanceConfig.SpinningLifeDecayActive);
                }
            }
            else
            {
                // Si dejas de recoger, el senuelo se hunde hacia las rocas ocultas del fondo
                state.Depth += dt * FishingBalanceConfig.SpinningSinkSpeed;
                state.LureLife = Mathf.Max(0f, state.LureLife - dt * FishingBalanceConfig.SpinningLifeDecayIdle);
            }

            state.IsDanger = state.Depth > FishingBalanceConfig.LureDangerDepthThreshold;
            state.IsActiveMove = primaryHeld;
            state.GaugeValue = Mathf.Clamp01(state.LureLife);

            if (state.Depth >= 1.0f)
            {
                state.StrikeRatePerSec = 0f;
                return LureTickOutcome.SnaggedBottom;
            }

            if (castDistance <= FishingBalanceConfig.SpinningShoreStopDistance)
            {
                state.StrikeRatePerSec = 0f;
                return LureTickOutcome.RetrievedToShore;
            }

            // Picada probabilistica real: 0% si el senuelo esta muerto, mucho mayor al darle vida con [E]
            if (state.LureLife < 0.12f)
            {
                state.StrikeRatePerSec = 0f;
            }
            else
            {
                float qualityFactor = 0.22f + 0.78f * (state.LureLife * state.LureLife);
                float frenzyMult = isFrenzy ? 1.75f : 1.0f;
                state.StrikeRatePerSec = FishingBalanceConfig.SpinningMaxBiteRatePerSec * qualityFactor * frenzyMult;
            }

            return LureTickOutcome.Continue;
        }

        public override JerkOutcome PerformJerk(ref LureWorkState state)
        {
            state.Depth = Mathf.Max(0.14f, state.Depth - FishingBalanceConfig.SpinningJerkLift);
            state.LureLife = Mathf.Clamp01(state.LureLife + FishingBalanceConfig.SpinningJerkLifeGain);
            state.GaugeValue = state.LureLife;
            bool peakLife = state.LureLife >= 0.78f;
            return new JerkOutcome(
                true,
                peakLife ? "¡PASEANTE VIVO! (+Prob.)" : "Tirón",
                peakLife ? new Color(0.35f, 1f, 0.78f) : new Color(0.55f, 0.90f, 1f));
        }

        public override Vector2 GetCastWaterTarget(float castDistance, float kayakX)
        {
            float castNorm = Mathf.InverseLerp(FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance, castDistance);
            return new Vector2(Mathf.Lerp(-180f, -760f, castNorm), Mathf.Lerp(-210f, -90f, castNorm));
        }

        public override Vector2 GetPlayerPosition() => new Vector2(745f, -106f);
        public override float GetLureVisualSinkOffset(float lureDepth) => -lureDepth * 120f;
    }

    public sealed class KayakModality : FishingModalityBase
    {
        public override FishingLocation Location => FishingLocation.AltaMar;
        public override FishingModality Modality => FishingModality.Kayak;
        public override string BackgroundSpritePath => "Art/bg_kayak";
        public override bool UsesSonar => true;
        public override bool UsesKayak => true;
        public override bool SupportsPredatorAmbush => true;

        public override WeatherType RollInitialWeather(IRandomProvider rng)
        {
            return WeatherType.Tormenta;
        }

        public override FishSpecies PickSpecies(PlayerState player, SonarController sonar, float kayakX, IRandomProvider rng, out bool sonarHit, out bool forcedBoss)
        {
            if (sonar != null && sonar.TryFindMarkUnderKayak(kayakX, out bool isBoss))
            {
                sonarHit = true;
                if (isBoss)
                {
                    forcedBoss = true;
                    return GameCatalog.GetSpecies("boss_atun");
                }
                forcedBoss = false;
                return rng.NextFloat() < 0.55f
                    ? GameCatalog.GetSpecies("fish_bacoreta")
                    : GameCatalog.GetSpecies("fish_serviola");
            }

            return base.PickSpecies(player, sonar, kayakX, rng, out sonarHit, out forcedBoss);
        }

        public override Vector2 GetCastWaterTarget(float castDistance, float kayakX)
        {
            float castNorm = Mathf.InverseLerp(FishingBalanceConfig.CastMinDistance, FishingBalanceConfig.CastMaxDistance, castDistance);
            float tx = Mathf.Clamp(kayakX - Mathf.Lerp(120f, 340f, castNorm), -820f, 440f);
            return new Vector2(tx, -210f);
        }

        public override Vector2 GetFishPosition(float fishDistance, float castDistance, float kayakX, float timeNow)
        {
            float norm = Mathf.Clamp01(fishDistance / 105f);
            float fx = Mathf.Clamp(Mathf.Lerp(kayakX - 110f, kayakX - 420f, norm), -820f, 440f);
            float fy = Mathf.Lerp(-215f, -355f, norm) + Mathf.Sin(timeNow * 7.5f) * 12f;
            return new Vector2(fx, fy);
        }
    }

    public static class FishingModalityFactory
    {
        private static readonly SurfcastingModality Surfcasting = new SurfcastingModality();
        private static readonly EgingModality Eging = new EgingModality();
        private static readonly SpinningModality Spinning = new SpinningModality();
        private static readonly KayakModality Kayak = new KayakModality();

        public static IFishingModalityStrategy Get(FishingLocation location)
        {
            switch (location)
            {
                case FishingLocation.Playa: return Surfcasting;
                case FishingLocation.Espigon: return Eging;
                case FishingLocation.Acantilados: return Spinning;
                default: return Kayak;
            }
        }
    }
}

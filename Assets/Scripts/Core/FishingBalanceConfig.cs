namespace NightCast.Core
{
    public readonly struct PredatorAmbushRule
    {
        public readonly FishingLocation Location;
        public readonly float TriggerChance;
        public readonly float BossChance;
        public readonly string BossSpeciesId;
        public readonly string CommonPredatorId;

        public PredatorAmbushRule(
            FishingLocation location,
            float triggerChance,
            float bossChance,
            string bossSpeciesId,
            string commonPredatorId)
        {
            Location = location;
            TriggerChance = triggerChance;
            BossChance = bossChance;
            BossSpeciesId = bossSpeciesId;
            CommonPredatorId = commonPredatorId;
        }
    }

    /// <summary>
    /// Parametros centralizados de balanceo y fisicas de pesca (elimina magic numbers dispersos).
    /// </summary>
    public static class FishingBalanceConfig
    {
        // Simulacion y ciclo nocturno
        public const float MaxDeltaTime = 0.05f;
        public const float NightStartHour = 21.0f;
        public const float DawnEndHour = 30.0f;
        public const float GameHoursPerSecond = 0.028f;

        // Tension y roturas (GDD)
        public const float RodBreakBrakeThreshold = 0.98f;
        public const float RodBreakActionMultiplier = 1.50f;
        public const float CriticalTensionThreshold = 1.0f;
        public const float CriticalBreakDuration = 1.0f;
        public const float CriticalRecoveryRate = 1.5f;
        public const float DegradingTensionThreshold = 0.76f;
        public const float OptimalTensionThreshold = 0.75f;

        // Desgarro de tentaculos (Nivel 2 - Eging)
        public const float CephalopodBossTearThreshold = 0.68f;
        public const float CephalopodNormalTearThreshold = 0.76f;
        public const float TentacleTearDuration = 1.05f;
        public const float TentacleRecoveryRate = 1.4f;
        public const float TentacleWarningProgress = 0.20f;

        // Rocas sumergidas (Niveles 2 y 3)
        public const float RockAbrasionBaseRate = 0.72f;
        public const float RockMaxResistance = 0.90f;
        public const float RockRecoveryRate = 0.35f;
        public const float EspigonRockDistanceLimit = 78f;
        public const float AcantiladosRockDistanceLimit = 68f;

        // Estabilidad del Kayak (Nivel 4)
        public const float KayakStormTorqueMult = 1.25f;
        public const float KayakMinStabilityDamp = 0.55f;
        public const float KayakBrakeDeadzone = 0.35f;
        public const float KayakHullRecoveryRate = 0.95f;
        public const float KayakBalanceInputPower = 1.15f;
        public const float KayakDangerTiltThreshold = 0.62f;
        public const float KayakMoveSpeed = 290f;
        public const float KayakMinX = -540f;
        public const float KayakMaxX = 340f;
        public const float KayakFightDragSpeed = 22f;

        // Fases de lance y combate
        public const float CastChargeRate = 62f;
        public const float CastMinHoldToRelease = 3f;
        public const float CastMinDistance = 18f;
        public const float CastMaxDistance = 100f;
        public const float CastFlightDuration = 0.85f;
        public const float FightResolutionDelay = 2.3f;
        public const float QuickEscapeDelay = 1.8f;
        public const float CapsizeTransitionDelay = 2.0f;
        public const float BrakeStep = 0.08f;
        public const float InitialBrakeLevel = 0.50f;
        public const float PlayerPullForce = 22f;
        public const float OptimalStaminaDrainRate = 16f;
        public const float TiredReelSpeedMultiplier = 1.45f;
        public const float OptimalRodWearPerSec = 4.2f;
        public const float MismatchRodWearPerSec = 6.8f;
        public const float ExpensiveRodRepairThreshold = 50f;

        // Trabajo de senuelo (Eging / Spinning)
        public const float JerkCooldownDuration = 0.35f;
        public const float RodJerkAnimationStrength = 24f;
        public const float HookJerkAnimationStrength = 30f;
        public const float RodJerkRecoverySpeed = 65f;
        public const float EgingSinkSpeed = 0.21f;
        public const float EgingSweetSpotMin = 0.30f;
        public const float EgingSweetSpotMax = 0.82f;
        public const float EgingJerkSweetMin = 0.42f;
        public const float EgingJerkSweetMax = 0.85f;
        public const float EgingJerkLift = 0.32f;
        public const float EgingAttractionNormal = 0.20f;
        public const float EgingAttractionFrenzy = 0.34f;
        public const float SpinningRetrieveSpeed = 5.2f;
        public const float SpinningAttractionNormal = 0.27f;
        public const float SpinningAttractionFrenzy = 0.46f;
        public const float SpinningMinCastDistance = 8f;
        public const float SpinningShoreStopDistance = 9f;

        // Eventos dinamicos
        public const float FrenzyDuration = 60f;
        public const float FrenzyFirstCheckMin = 24f;
        public const float FrenzyFirstCheckMax = 40f;
        public const float FrenzyNextCheckMin = 45f;
        public const float FrenzyNextCheckMax = 75f;
        public const float LightningFirstMin = 5f;
        public const float LightningFirstMax = 11f;
        public const float LightningIntervalMin = 7f;
        public const float LightningIntervalMax = 16f;
        public const float AmbushInitialDelay = 3.2f;
        public const float AmbushDistanceRatio = 0.65f;
        public const float AmbushAddedDistance = 26f;

        // IA de peces
        public const float WeatherAggressionBoost = 1.25f;
        public const float MonsterChanceNormal = 0.12f;
        public const float MonsterChanceFrenzy = 0.18f;
        public const float MonsterBossReplaceChance = 0.55f;
        public const float MonsterForceBoost = 1.28f;
        public const float MonsterPriceBoost = 1.45f;
        public const float BossStaminaMult = 7.5f;
        public const float NormalStaminaMult = 5.4f;
        public const float AmbushStaminaMult = 6.8f;
        public const float TiredStaminaRefillRatio = 0.28f;
        public const float PoorHookEscapeCheckInterval = 2.2f;
        public const float PoorHookEscapeChance = 0.22f;
        public const float SpinningBiteWindow = 1.55f;
        public const float DefaultBiteWindow = 2.15f;
        public const float LateralFlipChance = 0.45f;

        // Sonda (Nivel 4)
        public const float SonarSweepDegreesPerSec = 110f;
        public const float SonarPingInterval = 3.2f;
        public const int SonarMaxMarks = 7;
        public const float SonarBossSpawnChance = 0.24f;
        public const float SonarDriftSpeed = 26f;
        public const float SonarHitHalfWidth = 120f;
        public const float SonarDespawnRelativeX = -1200f;
        public const float SonarRadarHalfRange = 760f;

        public static readonly PredatorAmbushRule[] PredatorAmbushes = new PredatorAmbushRule[]
        {
            new PredatorAmbushRule(
                FishingLocation.Acantilados,
                triggerChance: 0.16f,
                bossChance: 0.35f,
                bossSpeciesId: "boss_llampuga",
                commonPredatorId: "fish_palometon"),
            new PredatorAmbushRule(
                FishingLocation.AltaMar,
                triggerChance: 0.16f,
                bossChance: 0.35f,
                bossSpeciesId: "boss_atun",
                commonPredatorId: "fish_serviola")
        };

        public static bool TryGetAmbushRule(FishingLocation location, out PredatorAmbushRule rule)
        {
            for (int i = 0; i < PredatorAmbushes.Length; i++)
            {
                if (PredatorAmbushes[i].Location == location)
                {
                    rule = PredatorAmbushes[i];
                    return true;
                }
            }
            rule = default;
            return false;
        }
    }
}

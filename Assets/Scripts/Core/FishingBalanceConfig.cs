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
    /// Parametros centralizados de balanceo y fisicas de pesca (calibrados v1.1 mediante simulacion Monte Carlo).
    /// </summary>
    public static class FishingBalanceConfig
    {
        // Simulacion y ciclo nocturno
        public const float MaxDeltaTime = 0.05f;
        public const float NightStartHour = 21.0f;
        public const float DawnEndHour = 30.0f;
        public const float GameHoursPerSecond = 0.028f;

        // Tension y roturas (GDD + correccion bug rotura de cana en N4)
        public const float RodBreakBrakeThreshold = 0.98f;
        public const float RodBreakEffectiveMultiplier = 1.25f;
        public const float CriticalTensionThreshold = 1.0f;
        public const float CriticalBreakDuration = 0.85f;
        public const float CriticalRecoveryRate = 1.5f;
        public const float DegradingTensionThreshold = 0.76f;
        public const float OptimalTensionThreshold = 0.75f;

        // Desgarro de tentaculos (Nivel 2 - Eging)
        public const float CephalopodBossTearThreshold = 0.64f;
        public const float CephalopodNormalTearThreshold = 0.72f;
        public const float TentacleTearDuration = 1.05f;
        public const float TentacleRecoveryRate = 1.4f;
        public const float TentacleWarningProgress = 0.20f;

        // Rocas sumergidas (Niveles 2 y 3 — invisibles bajo el agua, aviso de enroque por proximidad)
        public const float RockAbrasionBaseRate = 0.72f;
        public const float RockMaxResistance = 0.90f;
        public const float RockRecoveryRate = 0.35f;
        public const float RockProximityWarningMargin = 14f;
        public const float EspigonRockDistanceLimit = 92f;
        public const float AcantiladosRockDistanceLimit = 88f;

        // Estabilidad del Kayak (Nivel 4)
        public const float KayakStormTorqueMult = 1.25f;
        public const float KayakMinStabilityDamp = 0.55f;
        public const float KayakBrakeDeadzone = 0.35f;
        public const float KayakHullRecoveryRate = 0.95f;
        public const float KayakBalanceInputPower = 1.15f;
        public const float KayakLateralForceDivisor = 185f;
        public const float KayakDangerTiltThreshold = 0.62f;
        public const float KayakMoveSpeed = 290f;
        public const float KayakMinX = -540f;
        public const float KayakMaxX = 340f;
        public const float KayakFightDragSpeed = 22f;

        // Fases de lance y combate (incluye freno efectivo contra exploit Freno 0%)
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
        public const float MinBrakeToEngageDrag = 0.10f;
        public const float MinEffectiveBrakeRatio = 0.55f;
        public const float PlayerPullForce = 26f;
        public const float NormalWearTensionThreshold = 0.30f;
        public const float NormalCombatRodWearPerSec = 0.55f;
        public const float OptimalRodWearPerSec = 5.5f;
        public const float MismatchRodWearPerSec = 9.5f;
        public const float ExpensiveRodRepairThreshold = 80f;

        // Lances sin picada, distancia y tamano de pieza (evita exploit de lance corto)
        public const float DryCastChanceMinDistance = 0.42f;
        public const float DryCastChanceMaxDistance = 0.06f;
        public const float CastShortWaitMult = 1.45f;
        public const float CastLongWaitMult = 0.72f;
        public const float MinCastNormForBossOrMonster = 0.32f;
        public const float DeepCastMonsterMult = 1.35f;
        public const float ShortCastWeightCapRatio = 0.40f;
        public const float DeepCastWeightFloorRatio = 0.38f;
        public const float DeepCastTrophyThreshold = 0.78f;
        public const float DeepCastTrophyBonus = 1.15f;
        public const float WorkingLureShortCastMult = 0.62f;
        public const float WorkingLureLongCastMult = 1.18f;

        // Trabajo de senuelo (Eging / Spinning)
        public const float EgingJerkCooldown = 0.65f;
        public const float SpinningJerkCooldown = 0.75f;
        public const float RodJerkAnimationStrength = 24f;
        public const float HookJerkAnimationStrength = 30f;
        public const float RodJerkRecoverySpeed = 65f;
        public const float EgingSinkSpeed = 0.23f;
        public const float EgingSweetSpotMin = 0.30f;
        public const float EgingSweetSpotMax = 0.82f;
        public const float EgingJerkSweetMin = 0.42f;
        public const float EgingJerkSweetMax = 0.85f;
        public const float EgingJerkLift = 0.32f;
        public const float EgingJerkSweetGain = 0.11f;
        public const float EgingJerkNormalGain = 0.03f;
        public const float EgingAttractionNormal = 0.035f;
        public const float EgingAttractionFrenzy = 0.065f;
        public const float EgingMinAttractionToStrike = 0.18f;
        public const float EgingMaxBiteRatePerSec = 0.28f;
        public const float SpinningRetrieveSpeed = 4.4f;
        public const float SpinningSinkSpeed = 0.16f;
        public const float SpinningSwimLiftSpeed = 0.34f;
        public const float SpinningSwimTargetDepth = 0.30f;
        public const float SpinningJerkLift = 0.16f;
        public const float SpinningLifeSteadyTarget = 0.54f;
        public const float SpinningLifeDecayIdle = 0.28f;
        public const float SpinningLifeDecayActive = 0.10f;
        public const float SpinningJerkLifeGain = 0.28f;
        public const float SpinningMaxBiteRatePerSec = 0.23f;
        public const float LureDangerDepthThreshold = 0.72f;
        public const float SpinningMinCastDistance = 8f;
        public const float SpinningShoreStopDistance = 9f;

        // Eventos dinamicos (Frenesi ~22% uptime)
        public const float FrenzyDuration = 35f;
        public const float FrenzyFirstCheckMin = 60f;
        public const float FrenzyFirstCheckMax = 95f;
        public const float FrenzyNextCheckMin = 105f;
        public const float FrenzyNextCheckMax = 150f;
        public const float LightningFirstMin = 5f;
        public const float LightningFirstMax = 11f;
        public const float LightningIntervalMin = 7f;
        public const float LightningIntervalMax = 16f;
        public const float AmbushInitialDelay = 3.2f;
        public const float AmbushDistanceRatio = 0.65f;
        public const float AmbushAddedDistance = 26f;

        // IA de peces y tiempos de reaccion
        public const float WaitBiteMin = 5.8f;
        public const float WaitBiteMax = 11.8f;
        public const float WeatherAggressionBoost = 1.25f;
        public const float MonsterChanceNormal = 0.07f;
        public const float MonsterChanceFrenzy = 0.13f;
        public const float MonsterBossReplaceChance = 0.55f;
        public const float MonsterForceBoost = 1.28f;
        public const float MonsterPriceBoost = 1.45f;
        public const float BossStaminaMult = 7.5f;
        public const float NormalStaminaMult = 5.4f;
        public const float AmbushStaminaMult = 6.8f;
        public const float TiredStaminaRefillRatio = 0.28f;
        public const float PoorHookEscapeCheckInterval = 1.30f;
        public const float PoorHookEscapeChance = 0.42f;
        public const float SpinningBiteWindow = 0.92f;
        public const float DefaultBiteWindow = 1.18f;
        public const float HookPerfectMinProgress = 0.42f;
        public const float HookPerfectMaxProgress = 0.78f;
        public const float HookGoodMinProgress = 0.24f;
        public const float HookGoodMaxProgress = 0.88f;
        public const float HookInstantMissHighProgress = 0.94f;
        public const float HookInstantMissLowProgress = 0.10f;
        public const float HookInstantMissChance = 0.30f;
        public const float PerfectHookStaminaDrainRatio = 0.22f;
        public const float PerfectHookDistanceBonus = 0.15f;
        public const float PerfectHookMoneyMult = 1.15f;
        public const float PoorHookDistancePenalty = 0.18f;
        public const float NibblePrematureHookChance = 0.20f;
        public const float LateralFlipChance = 0.45f;

        // Economia y progresion
        public const float StreakStep = 0.10f;
        public const float StreakCap = 2.5f;
        public const float WeightDiminishingThreshold = 3.0f;
        public const float WeightDiminishingExponent = 0.72f;
        public const float HookReflexBonusPerLevel = 0.035f;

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

namespace NightCast.Core.AI
{
    /// <summary>
    /// Estrategia ponderada de transicion de combate por arquetipo de especie (patron unity-strategy-pattern).
    /// Elimina el solapamiento de umbrales de probabilidad del antiguo ProcessFightingState().
    /// </summary>
    public interface IFishBehaviorStrategy
    {
        FishAI.FSMState SelectNextCombatState(
            FishSpecies species,
            float currentStamina,
            float weatherAggressionMult,
            IRandomProvider rng,
            out float duration);
    }

    public sealed class StandardFishBehaviorStrategy : IFishBehaviorStrategy
    {
        public FishAI.FSMState SelectNextCombatState(
            FishSpecies species,
            float currentStamina,
            float weatherAggressionMult,
            IRandomProvider rng,
            out float duration)
        {
            if (currentStamina <= 0f)
            {
                duration = 3.6f / weatherAggressionMult;
                return FishAI.FSMState.Fighting_Tired;
            }

            // Pesos exclusivos que suman 1.00: Run 46%, Headshake 34%, Tired 20%
            float roll = rng.NextFloat();
            if (roll < 0.46f)
            {
                duration = rng.Range(1.4f, 2.8f);
                return FishAI.FSMState.Fighting_Run;
            }
            if (roll < 0.80f)
            {
                duration = rng.Range(1.3f, 2.3f);
                return FishAI.FSMState.Fighting_Headshake;
            }

            duration = rng.Range(1.9f, 2.8f) / weatherAggressionMult;
            return FishAI.FSMState.Fighting_Tired;
        }
    }

    public sealed class CephalopodBehaviorStrategy : IFishBehaviorStrategy
    {
        public FishAI.FSMState SelectNextCombatState(
            FishSpecies species,
            float currentStamina,
            float weatherAggressionMult,
            IRandomProvider rng,
            out float duration)
        {
            if (currentStamina <= 0f)
            {
                duration = 3.6f / weatherAggressionMult;
                return FishAI.FSMState.Fighting_Tired;
            }

            // Pesos exclusivos que suman 1.00: Jet 44%, Run 22%, Headshake 18%, Tired 16%
            float roll = rng.NextFloat();
            if (roll < 0.44f)
            {
                duration = rng.Range(1.4f, 2.4f);
                return FishAI.FSMState.Fighting_Jet;
            }
            if (roll < 0.66f)
            {
                duration = rng.Range(1.3f, 2.4f);
                return FishAI.FSMState.Fighting_Run;
            }
            if (roll < 0.84f)
            {
                duration = rng.Range(1.2f, 2.1f);
                return FishAI.FSMState.Fighting_Headshake;
            }

            duration = rng.Range(1.9f, 2.8f) / weatherAggressionMult;
            return FishAI.FSMState.Fighting_Tired;
        }
    }

    public sealed class AcrobaticPredatorBehaviorStrategy : IFishBehaviorStrategy
    {
        public FishAI.FSMState SelectNextCombatState(
            FishSpecies species,
            float currentStamina,
            float weatherAggressionMult,
            IRandomProvider rng,
            out float duration)
        {
            if (currentStamina <= 0f)
            {
                duration = 3.6f / weatherAggressionMult;
                return FishAI.FSMState.Fighting_Tired;
            }

            // Pesos exclusivos que suman 1.00: Jump 28%, Run 34%, Headshake 24%, Tired 14%
            float roll = rng.NextFloat();
            if (roll < 0.28f)
            {
                duration = 1.15f;
                return FishAI.FSMState.Fighting_Jump;
            }
            if (roll < 0.62f)
            {
                duration = rng.Range(1.4f, 2.6f);
                return FishAI.FSMState.Fighting_Run;
            }
            if (roll < 0.86f)
            {
                duration = rng.Range(1.3f, 2.2f);
                return FishAI.FSMState.Fighting_Headshake;
            }

            duration = rng.Range(1.8f, 2.6f) / weatherAggressionMult;
            return FishAI.FSMState.Fighting_Tired;
        }
    }

    public static class FishBehaviorStrategyFactory
    {
        private static readonly StandardFishBehaviorStrategy Standard = new StandardFishBehaviorStrategy();
        private static readonly CephalopodBehaviorStrategy Cephalopod = new CephalopodBehaviorStrategy();
        private static readonly AcrobaticPredatorBehaviorStrategy Acrobatic = new AcrobaticPredatorBehaviorStrategy();

        public static IFishBehaviorStrategy CreateFor(FishSpecies species)
        {
            if (species.esCefalopodo) return Cephalopod;
            if (species.saltaAgua) return Acrobatic;
            return Standard;
        }
    }
}

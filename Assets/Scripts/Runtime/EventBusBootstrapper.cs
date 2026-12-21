using UnityEngine;
using NightCast.Core.Events;

namespace NightCast.Runtime
{
    /// <summary>
    /// Garantiza limpieza automatica de EventBus al iniciar/salir de Play Mode
    /// incluso cuando Domain Reload esta desactivado en Unity 6.
    /// </summary>
    public static class EventBusBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEventBuses()
        {
            EventBusRegistry.ClearAll();
        }
    }
}

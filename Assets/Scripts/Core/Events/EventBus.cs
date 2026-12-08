using System;
using System.Collections.Generic;

namespace NightCast.Core.Events
{
    /// <summary>
    /// Interfaz marcador para eventos tipados de cero asignacion (usar readonly struct).
    /// </summary>
    public interface IGameEvent { }

    public interface IEventBinding<T> where T : struct, IGameEvent
    {
        Action<T> OnEvent { get; set; }
        Action OnEventNoArgs { get; set; }
    }

    public sealed class EventBinding<T> : IEventBinding<T> where T : struct, IGameEvent
    {
        private Action<T> _onEvent;
        private Action _onEventNoArgs;

        Action<T> IEventBinding<T>.OnEvent
        {
            get => _onEvent;
            set => _onEvent = value;
        }

        Action IEventBinding<T>.OnEventNoArgs
        {
            get => _onEventNoArgs;
            set => _onEventNoArgs = value;
        }

        public EventBinding(Action<T> onEvent)
        {
            _onEvent = onEvent;
        }

        public EventBinding(Action onEventNoArgs)
        {
            _onEventNoArgs = onEventNoArgs;
        }
    }

    /// <summary>
    /// Registro central para limpiar todos los canales EventBus&lt;T&gt; al salir de Play Mode
    /// o reiniciar el subsistema sin Domain Reload (patron unity-event-bus).
    /// </summary>
    public static class EventBusRegistry
    {
        private static readonly List<Action> ClearActions = new List<Action>(16);

        internal static void RegisterBus(Action clearAction)
        {
            if (clearAction != null && !ClearActions.Contains(clearAction))
            {
                ClearActions.Add(clearAction);
            }
        }

        public static void ClearAll()
        {
            for (int i = 0; i < ClearActions.Count; i++)
            {
                ClearActions[i]?.Invoke();
            }
        }
    }

    /// <summary>
    /// Bus de eventos generico O(1) en C# puro. Seguro frente a reentrancia y desuscripcion durante Raise.
    /// </summary>
    public static class EventBus<T> where T : struct, IGameEvent
    {
        private static readonly List<IEventBinding<T>> Bindings = new List<IEventBinding<T>>(4);
        private static readonly List<IEventBinding<T>> Snapshot = new List<IEventBinding<T>>(4);

        static EventBus()
        {
            EventBusRegistry.RegisterBus(Clear);
        }

        public static void Register(IEventBinding<T> binding)
        {
            if (binding != null && !Bindings.Contains(binding))
            {
                Bindings.Add(binding);
            }
        }

        public static void Deregister(IEventBinding<T> binding)
        {
            if (binding != null)
            {
                Bindings.Remove(binding);
            }
        }

        public static void Raise(T @event)
        {
            int count = Bindings.Count;
            if (count == 0) return;

            Snapshot.Clear();
            for (int i = 0; i < count; i++)
            {
                Snapshot.Add(Bindings[i]);
            }

            for (int i = 0; i < Snapshot.Count; i++)
            {
                var binding = Snapshot[i];
                binding.OnEvent?.Invoke(@event);
                binding.OnEventNoArgs?.Invoke();
            }
            Snapshot.Clear();
        }

        public static void Clear()
        {
            Bindings.Clear();
            Snapshot.Clear();
        }
    }
}

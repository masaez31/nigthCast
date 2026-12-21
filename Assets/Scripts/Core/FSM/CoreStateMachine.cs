using System;
using System.Collections.Generic;

namespace NightCast.Core.FSM
{
    public interface ICoreState
    {
        void OnEnter();
        void Tick(float dt);
        void OnExit();
    }

    public interface IPredicate
    {
        bool Evaluate();
    }

    public sealed class FuncPredicate : IPredicate
    {
        private readonly Func<bool> _func;

        public FuncPredicate(Func<bool> func)
        {
            _func = func ?? throw new ArgumentNullException(nameof(func));
        }

        public bool Evaluate() => _func();
    }

    public interface ITransition
    {
        ICoreState To { get; }
        IPredicate Condition { get; }
    }

    public sealed class Transition : ITransition
    {
        public ICoreState To { get; }
        public IPredicate Condition { get; }

        public Transition(ICoreState to, IPredicate condition)
        {
            To = to;
            Condition = condition;
        }
    }

    /// <summary>
    /// Maquina de estados finita generica en C# puro (patron unity-fsm).
    /// </summary>
    public sealed class CoreStateMachine
    {
        private StateNode _current;
        private readonly Dictionary<Type, StateNode> _nodes = new Dictionary<Type, StateNode>();
        private readonly List<ITransition> _anyTransitions = new List<ITransition>();

        public ICoreState CurrentState => _current?.State;

        public void RegisterState(ICoreState state)
        {
            GetOrAddNode(state);
        }

        public void SetState(ICoreState state)
        {
            var nextNode = GetOrAddNode(state);
            _current?.State?.OnExit();
            _current = nextNode;
            _current.State?.OnEnter();
        }

        public void ChangeState(ICoreState state)
        {
            var nextNode = GetOrAddNode(state);
            if (_current != null && ReferenceEquals(nextNode.State, _current.State)) return;

            _current?.State?.OnExit();
            _current = nextNode;
            _current.State?.OnEnter();
        }

        public void Tick(float dt)
        {
            if (_current == null) return;

            var transition = GetTransition();
            if (transition != null)
            {
                ChangeState(transition.To);
            }

            _current.State?.Tick(dt);
        }

        public void AddTransition(ICoreState from, ICoreState to, IPredicate condition)
        {
            GetOrAddNode(from).AddTransition(GetOrAddNode(to).State, condition);
        }

        public void AddAnyTransition(ICoreState to, IPredicate condition)
        {
            _anyTransitions.Add(new Transition(GetOrAddNode(to).State, condition));
        }

        private ITransition GetTransition()
        {
            for (int i = 0; i < _anyTransitions.Count; i++)
            {
                if (_anyTransitions[i].Condition.Evaluate()) return _anyTransitions[i];
            }

            var transitions = _current.Transitions;
            for (int i = 0; i < transitions.Count; i++)
            {
                if (transitions[i].Condition.Evaluate()) return transitions[i];
            }

            return null;
        }

        private StateNode GetOrAddNode(ICoreState state)
        {
            var type = state.GetType();
            if (!_nodes.TryGetValue(type, out StateNode node))
            {
                node = new StateNode(state);
                _nodes[type] = node;
            }
            return node;
        }

        private sealed class StateNode
        {
            public ICoreState State { get; }
            public List<ITransition> Transitions { get; } = new List<ITransition>();

            public StateNode(ICoreState state)
            {
                State = state;
            }

            public void AddTransition(ICoreState to, IPredicate condition)
            {
                Transitions.Add(new Transition(to, condition));
            }
        }
    }

    /// <summary>
    /// Temporizador determinista (reemplaza MonoBehaviour.Invoke/CancelInvoke).
    /// Solo avanza cuando su propietario recibe Tick(dt), pausandose automaticamente con modales.
    /// </summary>
    public sealed class CountdownTimer
    {
        private float _initialDuration;
        private float _remaining;

        public bool IsRunning { get; private set; }
        public float Remaining => _remaining;
        public float InitialDuration => _initialDuration;
        public float Progress => _initialDuration > 0f ? CoreMath.Clamp01(_remaining / _initialDuration) : 0f;
        public bool IsFinished => !IsRunning && _remaining <= 0f;

        public event Action OnCompleted;

        public CountdownTimer(float initialDuration = 0f)
        {
            _initialDuration = CoreMath.Max(0f, initialDuration);
            _remaining = 0f;
            IsRunning = false;
        }

        public void Start(float duration)
        {
            _initialDuration = CoreMath.Max(0f, duration);
            _remaining = _initialDuration;
            IsRunning = _initialDuration > 0f;
            if (!IsRunning)
            {
                OnCompleted?.Invoke();
            }
        }

        public void Cancel()
        {
            IsRunning = false;
            _remaining = 0f;
        }

        public void Subtract(float seconds, float minRemaining = 0f)
        {
            if (!IsRunning) return;
            _remaining -= seconds;
            if (_remaining < minRemaining) _remaining = minRemaining;
        }

        public bool Tick(float dt)
        {
            if (!IsRunning) return false;
            if (dt > 0f) _remaining -= dt;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                IsRunning = false;
                OnCompleted?.Invoke();
                return true;
            }
            return false;
        }
    }
}

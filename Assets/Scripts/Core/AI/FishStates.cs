using NightCast.Core.FSM;

namespace NightCast.Core.AI
{
    internal interface IFishFSMState : ICoreState
    {
        FishAI.FSMState StateId { get; }
        bool CanDrainStamina { get; }
        float ComputePullForce(float baseForce, float timeNow);
        string BehaviorLabel { get; }
    }

    internal abstract class FishStateBase : IFishFSMState
    {
        protected readonly FishAI Context;

        protected FishStateBase(FishAI context)
        {
            Context = context;
        }

        public abstract FishAI.FSMState StateId { get; }
        public virtual bool CanDrainStamina => false;
        public virtual string BehaviorLabel => "";
        public virtual float ComputePullForce(float baseForce, float timeNow) => 0f;

        public virtual void OnEnter() { }
        public virtual void Tick(float dt) { }
        public virtual void OnExit() { }
    }

    internal sealed class FishIdleState : FishStateBase
    {
        public FishIdleState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Idle;

        public override void Tick(float dt)
        {
            if (Context.TickStateTimer(dt))
            {
                Context.HandleIdleOrNibbleTimerExpired();
            }
        }
    }

    internal sealed class FishNibblingState : FishStateBase
    {
        public FishNibblingState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Nibbling;

        public override void Tick(float dt)
        {
            if (Context.TickStateTimer(dt))
            {
                Context.HandleIdleOrNibbleTimerExpired();
            }
        }
    }

    internal sealed class FishBiteState : FishStateBase
    {
        public FishBiteState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Bite;

        public override void Tick(float dt)
        {
            if (Context.TickStateTimer(dt))
            {
                Context.Resolve(FishAI.Resolution.Escaped);
            }
        }
    }

    internal abstract class FishFightingStateBase : FishStateBase
    {
        protected FishFightingStateBase(FishAI context) : base(context) { }

        public override void OnEnter()
        {
            Context.SetJumpHeightNormalized(0f);
        }

        public override void Tick(float dt)
        {
            if (StateId != FishAI.FSMState.Fighting_Tired && Context.CheckPoorHookEscape(dt))
            {
                return;
            }

            if (Context.TickStateTimer(dt))
            {
                Context.TransitionToNextCombatState();
            }
        }
    }

    internal sealed class FishRunState : FishFightingStateBase
    {
        public FishRunState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Fighting_Run;
        public override bool CanDrainStamina => true;
        public override string BehaviorLabel => "EMBESTIDA";
        public override float ComputePullForce(float baseForce, float timeNow) => baseForce * 1.05f;
    }

    internal sealed class FishHeadshakeState : FishFightingStateBase
    {
        public FishHeadshakeState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Fighting_Headshake;
        public override bool CanDrainStamina => true;
        public override string BehaviorLabel => "CABECEO ERRÁTICO";

        public override float ComputePullForce(float baseForce, float timeNow)
        {
            float spike = 0.60f + CoreMath.Abs(CoreMath.Sin(timeNow * 14.5f)) * 0.85f;
            return baseForce * spike;
        }
    }

    internal sealed class FishJetState : FishFightingStateBase
    {
        public FishJetState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Fighting_Jet;
        public override bool CanDrainStamina => true;
        public override string BehaviorLabel => "CHORRO PROPULSIVO";

        public override float ComputePullForce(float baseForce, float timeNow)
        {
            float sin = CoreMath.Max(0f, CoreMath.Sin(timeNow * 6.5f));
            float pulse = 0.55f + 0.65f * CoreMath.Pow(sin, 2f);
            return baseForce * pulse;
        }
    }

    internal sealed class FishJumpState : FishStateBase
    {
        private float _elapsed;
        private float _duration = 1.15f;

        public FishJumpState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Fighting_Jump;
        public override string BehaviorLabel => "¡SALTO FUERA DEL AGUA!";
        public override float ComputePullForce(float baseForce, float timeNow) => baseForce * 0.12f;

        public override void OnEnter()
        {
            _elapsed = 0f;
            _duration = CoreMath.Max(0.25f, Context.CurrentStateDuration);
            Context.SetJumpHeightNormalized(0f);
        }

        public override void Tick(float dt)
        {
            _elapsed += dt;
            float jt = CoreMath.Clamp01(_elapsed / _duration);
            Context.SetJumpHeightNormalized(CoreMath.Sin(jt * CoreMath.Pi));

            if (Context.TickStateTimer(dt))
            {
                Context.SetJumpHeightNormalized(0f);
                // Tras caer del salto da un tiron violento inmediato
                Context.EnterRunAfterJump();
            }
        }

        public override void OnExit()
        {
            Context.SetJumpHeightNormalized(0f);
        }
    }

    internal sealed class FishTiredState : FishFightingStateBase
    {
        private bool _refillStaminaOnExit;

        public FishTiredState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Fighting_Tired;
        public override string BehaviorLabel => "FATIGADO — ¡RECOGE!";
        public override float ComputePullForce(float baseForce, float timeNow) => baseForce * 0.22f;

        public override void OnEnter()
        {
            base.OnEnter();
            _refillStaminaOnExit = Context.IsExhausted;
        }

        public override void OnExit()
        {
            if (_refillStaminaOnExit)
            {
                Context.RefillTiredStamina();
            }
        }
    }

    internal sealed class FishResolvedState : FishStateBase
    {
        public FishResolvedState(FishAI context) : base(context) { }
        public override FishAI.FSMState StateId => FishAI.FSMState.Resolved;

        public override void OnEnter()
        {
            Context.SetJumpHeightNormalized(0f);
        }
    }
}

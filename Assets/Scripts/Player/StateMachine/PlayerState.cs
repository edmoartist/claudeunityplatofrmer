namespace Platformer.Player.StateMachine
{
    /// <summary>
    /// Base class for every movement state. States are lightweight, allocated
    /// once at startup, and reused. They read intent from input, mutate the
    /// controller's velocity, and request transitions — they never call
    /// <c>CharacterController.Move</c> directly (the controller applies motion
    /// exactly once per frame after the active state has run).
    /// </summary>
    public abstract class PlayerState
    {
        protected readonly PlayerController p;

        protected PlayerInputHandler input => p.Input;
        protected MovementConfig cfg => p.Config;
        protected PlayerMotor motor => p.Motor;
        protected PlayerStateMachine sm => p.StateMachine;

        protected PlayerState(PlayerController player)
        {
            p = player;
        }

        /// <summary>Human-readable name for debugging / on-screen HUD.</summary>
        public virtual string Name => GetType().Name;

        /// <summary>Called once when this state becomes active.</summary>
        public virtual void Enter() { }

        /// <summary>Called once when leaving this state.</summary>
        public virtual void Exit() { }

        /// <summary>Per-frame logic. Set velocities and request transitions here.</summary>
        public virtual void Tick(float dt) { }
    }
}

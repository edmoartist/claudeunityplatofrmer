using System;

namespace Platformer.Player.StateMachine
{
    /// <summary>
    /// Minimal, allocation-free finite state machine. Holds the active state and
    /// drives Enter/Exit transitions. Transition requests are deferred to the end
    /// of the tick so a state can safely call <see cref="ChangeState"/> mid-update.
    /// </summary>
    public class PlayerStateMachine
    {
        public PlayerState Current { get; private set; }
        public PlayerState Previous { get; private set; }

        private PlayerState _pending;
        public float TimeInState { get; private set; }

        /// <summary>Raised after every successful transition (state). Handy for HUD/FX.</summary>
        public event Action<PlayerState> StateChanged;

        public void Initialize(PlayerState entry)
        {
            Current = entry;
            TimeInState = 0f;
            entry.Enter();
            StateChanged?.Invoke(entry);
        }

        /// <summary>Queue a transition; applied at the end of the current tick.</summary>
        public void ChangeState(PlayerState next)
        {
            if (next == null || next == Current) return;
            _pending = next;
        }

        public void Tick(float dt)
        {
            Current?.Tick(dt);
            TimeInState += dt;

            if (_pending != null)
            {
                Previous = Current;
                Current.Exit();
                Current = _pending;
                _pending = null;
                TimeInState = 0f;
                Current.Enter();
                StateChanged?.Invoke(Current);
            }
        }
    }
}

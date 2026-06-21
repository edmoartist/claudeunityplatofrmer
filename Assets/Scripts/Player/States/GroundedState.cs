using UnityEngine;
using Platformer.Player.StateMachine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Shared behaviour for any state that assumes the character is on the ground:
    /// it keeps the body stuck to slopes, detects walking off ledges (handing the
    /// player to <see cref="FallState"/> with coyote time intact) and forces a
    /// slide when the slope is too steep to stand on.
    /// </summary>
    public abstract class GroundedState : PlayerState
    {
        protected GroundedState(PlayerController player) : base(player) { }

        /// <summary>
        /// Run common grounded housekeeping. Returns true if a transition was
        /// requested, in which case the calling state should return immediately.
        /// </summary>
        protected bool HandleCommonGroundedTransitions()
        {
            if (!motor.IsGrounded)
            {
                sm.ChangeState(p.Fall);
                return true;
            }

            // Too steep to stand: slide downhill.
            if (motor.GroundAngle > cfg.autoSlideAngle && !(this is SlideState))
            {
                sm.ChangeState(p.Slide);
                return true;
            }

            p.StickToGround();
            return false;
        }
    }
}

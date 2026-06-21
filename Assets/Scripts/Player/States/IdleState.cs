using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>Standing still: brake to a stop and watch for any action.</summary>
    public class IdleState : GroundedState
    {
        public IdleState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(false);
        }

        public override void Tick(float dt)
        {
            if (HandleCommonGroundedTransitions()) return;

            p.Brake(cfg.runBraking, dt);

            if (TryStartGroundActions()) return;

            if (input.MoveMagnitude > 0.1f)
                sm.ChangeState(p.Run);
        }

        /// <summary>Shared jump/crouch/slide entry checks used by idle and run.</summary>
        protected bool TryStartGroundActions()
        {
            if (input.JumpBuffered && (motor.IsGrounded || p.CoyoteAvailable))
            {
                // Crouch + jump from a near standstill = backflip.
                if (input.CrouchHeld && p.PlanarSpeed < cfg.walkSpeedThreshold)
                    p.EnterBackflip();
                else
                    p.EnterJump();
                return true;
            }

            if (input.CrouchHeld)
            {
                sm.ChangeState(p.Crouch);
                return true;
            }

            if (input.DivePressedThisFrame && p.PlanarSpeed > cfg.walkSpeedThreshold)
            {
                sm.ChangeState(p.Slide);
                return true;
            }

            return false;
        }
    }
}

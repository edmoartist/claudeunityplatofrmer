using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Fast, low-friction slide for slopes, low gaps and route chaining. Gains
    /// speed downhill, bleeds speed on the flat, ducks the collider, and can be
    /// cancelled straight into a long jump — the bread-and-butter speed combo.
    /// </summary>
    public class SlideState : GroundedState
    {
        public SlideState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(true);
            // Give a small forward boost in the current heading on entry.
            Vector3 dir = p.PlanarSpeed > 0.5f ? p.PlanarVelocity.normalized : p.Facing;
            p.PlanarVelocity += dir * cfg.slideEntryBoost;
            p.SnapFacing(dir);
        }

        public override void Exit()
        {
            if (motor.HasHeadroom()) motor.SetCrouched(false);
        }

        public override void Tick(float dt)
        {
            // Note: do NOT use HandleCommonGroundedTransitions here — steep slopes
            // should keep us sliding rather than re-entering the slide.
            if (!motor.IsGrounded)
            {
                sm.ChangeState(p.Fall);
                return;
            }
            p.StickToGround();

            // Long jump out of a slide.
            if (input.JumpBuffered)
            {
                p.EnterLongJump();
                return;
            }

            // Accelerate downhill on slopes.
            Vector3 downhill = motor.SlopeDownhill;
            bool onSlope = motor.GroundAngle > 5f;
            if (onSlope)
            {
                float steepness = Mathf.Sin(motor.GroundAngle * Mathf.Deg2Rad);
                p.PlanarVelocity += downhill * (cfg.slopeSlideAccel * steepness * dt);
                if (p.PlanarSpeed > 0.1f) p.SnapFacing(p.PlanarVelocity.normalized);
            }
            else
            {
                // Friction on the flat.
                p.Brake(cfg.slideFriction, dt);
            }

            // Resolve out of the slide when slow on flat ground (or crouch released).
            bool steepHold = onSlope && motor.GroundAngle > cfg.autoSlideAngle;
            if (!steepHold && p.PlanarSpeed <= cfg.slideExitSpeed)
            {
                if (input.CrouchHeld) sm.ChangeState(p.Crouch);
                else sm.ChangeState(p.Idle);
            }
        }
    }
}

using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Crouch modifier state. Lowers the collider and gates the launch moves:
    ///   - Jump while moving fast -> long jump.
    ///   - Jump from a standstill  -> backflip.
    ///   - Dive button while moving -> slide.
    /// Slow stick movement crawls; releasing crouch stands back up if there is room.
    /// </summary>
    public class CrouchState : GroundedState
    {
        public CrouchState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(true);
        }

        public override void Exit()
        {
            // Only un-crouch the collider here if there is headroom; states that
            // need the lowered collider (slide) manage it themselves.
            if (motor.HasHeadroom()) motor.SetCrouched(false);
        }

        public override void Tick(float dt)
        {
            if (HandleCommonGroundedTransitions()) return;

            if (input.JumpBuffered)
            {
                if (p.PlanarSpeed >= cfg.walkSpeedThreshold)
                    p.EnterLongJump();
                else
                    p.EnterBackflip();
                return;
            }

            if (input.DivePressedThisFrame && p.PlanarSpeed > cfg.walkSpeedThreshold)
            {
                sm.ChangeState(p.Slide);
                return;
            }

            // Crawl: capped, low-speed movement.
            Vector3 moveDir = p.GetMoveDirection();
            if (input.MoveMagnitude > 0.1f)
            {
                p.Accelerate(moveDir, cfg.crawlSpeed, cfg.runAcceleration, dt);
                p.FaceDirection(moveDir, dt);
            }
            else
            {
                p.Brake(cfg.runBraking, dt);
            }

            // Release crouch -> stand up when possible.
            if (!input.CrouchHeld && motor.HasHeadroom())
            {
                sm.ChangeState(input.MoveMagnitude > 0.1f ? p.Run : p.Idle);
            }
        }
    }
}

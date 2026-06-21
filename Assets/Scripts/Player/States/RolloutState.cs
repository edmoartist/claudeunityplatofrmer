using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Momentum-preserving landing roll after dives, long jumps and fast slope
    /// exits. Keeps movement flowing: holding a direction steers the roll, and a
    /// jump out of the roll launches cleanly. Resolves to run/idle when finished.
    /// </summary>
    public class RolloutState : GroundedState
    {
        public RolloutState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(true);
            p.PlanarVelocity *= cfg.rolloutSpeedRetention;
            if (p.PlanarSpeed > 0.1f) p.SnapFacing(p.PlanarVelocity.normalized);
            p.VisualFx.Spin(Vector3.right, 1f, cfg.rolloutDuration);
        }

        public override void Exit()
        {
            if (motor.HasHeadroom()) motor.SetCrouched(false);
        }

        public override void Tick(float dt)
        {
            if (HandleCommonGroundedTransitions()) return;

            // Cancel the roll with a jump (preserves the flow into a hop).
            if (input.JumpBuffered)
            {
                p.EnterJump();
                return;
            }

            // Gentle steering, light friction.
            Vector3 moveDir = p.GetMoveDirection();
            if (moveDir.sqrMagnitude > 0.0001f)
                p.FaceDirection(moveDir, dt, cfg.turnSpeed * 0.5f);
            p.Brake(cfg.runBraking * 0.4f, dt);

            if (sm.TimeInState >= cfg.rolloutDuration)
                sm.ChangeState(p.PlanarSpeed > cfg.walkSpeedThreshold ? p.Run : p.Idle);
        }
    }
}

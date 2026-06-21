using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Transient cling to a wall. Not a sticky default — it clamps descent and
    /// gives a short window to convert into a punchy <see cref="WallKickState"/>.
    /// Press away or wait out the window to drop off cleanly.
    /// </summary>
    public class WallSlideState : AirborneState
    {
        public WallSlideState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            // Cling: kill horizontal drift and face into the wall.
            p.PlanarVelocity = Vector3.zero;
            p.SnapFacing(-motor.WallNormal);
            if (p.VerticalVelocity < 0f) p.VerticalVelocity = 0f;
        }

        public override void Tick(float dt)
        {
            // Wall kick.
            if (input.JumpBuffered)
            {
                p.EnterWallKick();
                return;
            }

            // Re-probe the wall along our facing (into the surface).
            motor.UpdateWallSensor(p.Facing);

            bool pressingAway = Vector3.Dot(p.GetMoveDirection(), motor.WallNormal) > 0.4f;
            bool timedOut = sm.TimeInState >= cfg.wallSlideMaxTime;

            if (!motor.IsTouchingWall || pressingAway || timedOut || motor.IsGrounded)
            {
                if (motor.IsGrounded) sm.ChangeState(p.Idle);
                else sm.ChangeState(p.Fall);
                return;
            }

            // Clamp descent to the wall-slide speed.
            p.VerticalVelocity += cfg.gravity * dt;
            if (p.VerticalVelocity < cfg.wallSlideSpeed) p.VerticalVelocity = cfg.wallSlideSpeed;
        }
    }
}

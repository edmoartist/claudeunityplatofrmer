using UnityEngine;
using Platformer.Player.StateMachine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Snappy recovery grab for near-misses. The character hangs at a computed
    /// position with three exits:
    ///   - Up / Jump  -> fast climb onto the ledge.
    ///   - Crouch     -> drop back into a fall.
    ///   - Jump + away -> push off (wall-kick style).
    /// </summary>
    public class LedgeGrabState : PlayerState
    {
        private Vector3 _hangPosition;
        private Vector3 _wallNormal;
        private bool _climbing;

        public LedgeGrabState(PlayerController player) : base(player) { }

        /// <summary>Configure the grab target before transitioning in.</summary>
        public void Setup(Vector3 hangPosition, Vector3 wallNormal)
        {
            _hangPosition = hangPosition;
            _wallNormal = wallNormal;
        }

        public override void Enter()
        {
            _climbing = false;
            p.PlanarVelocity = Vector3.zero;
            p.VerticalVelocity = 0f;
            p.SnapFacing(-_wallNormal);

            // Snap to the hang position via the controller's move (skin-safe).
            Vector3 delta = _hangPosition - p.transform.position;
            motor.Controller.Move(delta);
        }

        public override void Tick(float dt)
        {
            if (_climbing)
            {
                // Rise until grounded on top, then resolve to standing.
                p.VerticalVelocity = cfg.ledgeClimbUpSpeed;
                p.PlanarVelocity = -_wallNormal * 1.5f; // nudge over the lip
                if (motor.IsGrounded && sm.TimeInState > 0.1f)
                {
                    p.VerticalVelocity = 0f;
                    sm.ChangeState(p.Idle);
                }
                return;
            }

            // Drop off.
            if (input.CrouchPressedThisFrame)
            {
                p.VerticalVelocity = 0f;
                sm.ChangeState(p.Fall);
                return;
            }

            // Push off into a wall kick when pressing away + jump.
            if (input.JumpBuffered && Vector3.Dot(p.GetMoveDirection(), _wallNormal) > 0.4f)
            {
                motor.UpdateWallSensor(-_wallNormal);
                p.EnterWallKick();
                return;
            }

            // Climb up: jump, up-stick, or any forward press into the wall.
            bool climbInput = input.JumpBuffered
                              || input.Move.y > 0.4f
                              || Vector3.Dot(p.GetMoveDirection(), -_wallNormal) > 0.4f;
            if (climbInput)
            {
                input.ConsumeJumpBuffer();
                _climbing = true;
                return;
            }

            // Hold the hang pose.
            p.PlanarVelocity = Vector3.zero;
            p.VerticalVelocity = 0f;
        }
    }
}

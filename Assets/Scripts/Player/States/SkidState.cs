using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Brief, expressive skid after a hard direction reversal at speed. Keeps the
    /// old facing while braking hard; jumping during the skid yields a side flip,
    /// which is the signature payoff of the reversal.
    /// </summary>
    public class SkidState : GroundedState
    {
        public SkidState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(false);
            p.SkidActive = true;
        }

        public override void Exit()
        {
            p.SkidActive = false;
        }

        public override void Tick(float dt)
        {
            if (HandleCommonGroundedTransitions()) return;

            // Side flip out of the skid.
            if (input.JumpBuffered)
            {
                p.EnterSideFlip();
                return;
            }

            // Long jump / slide can also cancel a skid.
            if (input.DivePressedThisFrame)
            {
                sm.ChangeState(p.Slide);
                return;
            }

            p.Brake(cfg.skidDeceleration, dt);

            bool aligned = Vector3.Dot(p.Facing, p.GetMoveDirection()) > 0.2f;
            if (p.PlanarSpeed <= cfg.skidExitSpeed || sm.TimeInState >= cfg.skidMaxTime || aligned)
            {
                sm.ChangeState(input.MoveMagnitude > 0.1f ? p.Run : p.Idle);
            }
        }
    }
}

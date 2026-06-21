using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Analog locomotion: acceleration and braking scaled by stick pressure, with
    /// hard-reversal detection that hands off to <see cref="SkidState"/>.
    /// </summary>
    public class RunState : IdleState
    {
        public RunState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            motor.SetCrouched(false);
            p.SkidActive = false;
        }

        public override void Tick(float dt)
        {
            if (HandleCommonGroundedTransitions()) return;
            if (TryStartGroundActions()) return;

            Vector3 moveDir = p.GetMoveDirection();
            float pressure = input.MoveMagnitude;

            if (pressure < 0.1f)
            {
                p.Brake(cfg.runBraking, dt);
                if (p.PlanarSpeed < 0.05f) sm.ChangeState(p.Idle);
                return;
            }

            // Hard reversal at speed -> skid.
            if (p.PlanarSpeed > cfg.skidMinSpeed &&
                Vector3.Dot(p.Facing, moveDir) < cfg.skidDotThreshold)
            {
                sm.ChangeState(p.Skid);
                return;
            }

            float targetSpeed = cfg.maxRunSpeed * pressure;
            p.Accelerate(moveDir, targetSpeed, cfg.runAcceleration, dt);
            p.FaceDirection(moveDir, dt);
            // Planar velocity stays horizontal; the motor's ground-stick keeps us
            // hugging ramps within the walkable angle.
        }
    }
}

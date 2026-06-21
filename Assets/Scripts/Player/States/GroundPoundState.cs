using UnityEngine;
using Platformer.Player.StateMachine;
using Platformer.World;

namespace Platformer.Player.States
{
    /// <summary>
    /// Heavy downward slam with three phases:
    ///   1. Hang   — a short freeze at the top for readability.
    ///   2. Slam   — locked vertical plunge.
    ///   3. Rebound window — a perfectly-timed jump after impact launches a
    ///      boosted bounce; otherwise we settle to idle/run.
    /// Also triggers <see cref="StompTarget"/>s and acts on buttons/cracked floors.
    /// </summary>
    public class GroundPoundState : PlayerState
    {
        private enum Phase { Hang, Slam, Rebound }
        private Phase _phase;
        private float _phaseTimer;

        public GroundPoundState(PlayerController player) : base(player) { }

        public override void Enter()
        {
            _phase = Phase.Hang;
            _phaseTimer = 0f;
            p.PlanarVelocity = Vector3.zero;
            p.VerticalVelocity = 0f;
            p.VisualFx.Spin(Vector3.right, 0.5f, cfg.groundPoundHangTime);
        }

        public override void Tick(float dt)
        {
            _phaseTimer += dt;

            switch (_phase)
            {
                case Phase.Hang:
                    p.PlanarVelocity = Vector3.zero;
                    p.VerticalVelocity = 0f;
                    if (_phaseTimer >= cfg.groundPoundHangTime)
                    {
                        _phase = Phase.Slam;
                        p.VerticalVelocity = cfg.groundPoundSpeed;
                    }
                    break;

                case Phase.Slam:
                    p.PlanarVelocity = Vector3.zero;
                    p.VerticalVelocity = cfg.groundPoundSpeed;
                    if (motor.IsGrounded)
                    {
                        TriggerImpact();
                        _phase = Phase.Rebound;
                        _phaseTimer = 0f;
                        p.VerticalVelocity = 0f;
                    }
                    break;

                case Phase.Rebound:
                    p.StickToGround();
                    // Timed jump after impact = boosted rebound (mastery move).
                    if (input.JumpBuffered)
                    {
                        p.ResetJumpChain();
                        p.VerticalVelocity = cfg.groundPoundReboundSpeed;
                        input.ConsumeJumpBuffer();
                        sm.ChangeState(p.Jump);
                        return;
                    }
                    if (_phaseTimer >= cfg.groundPoundReboundWindow)
                        sm.ChangeState(input.MoveMagnitude > 0.1f ? p.Run : p.Idle);
                    break;
            }
        }

        private void TriggerImpact()
        {
            if (motor.GroundCollider == null) return;

            // Stompable target directly beneath us.
            var stomp = motor.GroundCollider.GetComponentInParent<StompTarget>();
            if (stomp != null && stomp.CanBeStomped)
                stomp.OnStomped(p.gameObject);

            // Generic "pound reactable" surfaces (buttons, cracked floors).
            var reactable = motor.GroundCollider.GetComponentInParent<IGroundPoundReactable>();
            reactable?.OnGroundPound(p.gameObject);
        }
    }
}

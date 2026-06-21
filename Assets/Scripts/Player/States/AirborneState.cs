using UnityEngine;
using Platformer.Player.StateMachine;
using Platformer.World;

namespace Platformer.Player.States
{
    /// <summary>
    /// Shared behaviour for every airborne state: gravity, optional air control,
    /// and the rich set of mid-air branch points (dive, ground pound, wall slide,
    /// ledge grab) plus landing resolution including stomp bounces and rollouts.
    ///
    /// Subclasses tune behaviour via the virtual flags rather than re-implementing
    /// the plumbing, which keeps every air move consistent.
    /// </summary>
    public abstract class AirborneState : PlayerState
    {
        protected AirborneState(PlayerController player) : base(player) { }

        // --- Tuning hooks --------------------------------------------------
        protected virtual float GravityMultiplier => 1f;
        protected virtual float AirControl => 1f;                // 0..1 scale of cfg.airAcceleration
        protected virtual bool AllowDive => true;
        protected virtual bool AllowGroundPound => true;
        protected virtual bool AllowWallInteract => true;
        protected virtual bool AllowLedgeGrab => true;
        /// <summary>Hard landings at/above rollout speed roll instead of stopping.</summary>
        protected virtual bool AllowRolloutLanding => false;

        public override void Tick(float dt)
        {
            // 1) Branch points that can interrupt the fall.
            if (HandleAirActions()) return;

            // 2) Standard air physics.
            ApplyAirControl(dt);
            p.ApplyGravity(dt, GravityMultiplier);

            // 3) Wall / ledge sensing.
            if (HandleWallAndLedge()) return;

            // 4) Landing.
            if (motor.IsGrounded && p.VerticalVelocity <= 0.01f)
            {
                ResolveLanding();
            }
        }

        /// <summary>Dive / ground pound inputs. Returns true if a transition occurred.</summary>
        protected virtual bool HandleAirActions()
        {
            if (AllowGroundPound && input.CrouchPressedThisFrame)
            {
                p.EnterGroundPound();
                return true;
            }
            if (AllowDive && input.DivePressedThisFrame)
            {
                p.EnterDive();
                return true;
            }
            return false;
        }

        protected void ApplyAirControl(float dt)
        {
            Vector3 dir = p.GetMoveDirection();
            if (dir.sqrMagnitude < 0.0001f) return;
            float accel = cfg.airAcceleration * Mathf.Clamp01(AirControl);
            p.Accelerate(dir, cfg.maxRunSpeed, accel, dt);
            p.FaceDirection(dir, dt);
        }

        protected virtual bool HandleWallAndLedge()
        {
            if (AllowLedgeGrab && p.VerticalVelocity <= 2f &&
                motor.TryDetectLedge(p.Facing, out Vector3 hang, out Vector3 wallN))
            {
                p.LedgeGrab.Setup(hang, wallN);
                sm.ChangeState(p.LedgeGrab);
                return true;
            }

            if (AllowWallInteract && motor.IsTouchingWall && p.VerticalVelocity < 0f)
            {
                // Only stick to the wall if we are moving/holding into it.
                Vector3 into = -motor.WallNormal;
                if (Vector3.Dot(p.GetMoveDirection(), into) > 0.3f || Vector3.Dot(p.PlanarVelocity, into) > 0.3f)
                {
                    sm.ChangeState(p.WallSlide);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Decide what happens when the feet touch the ground.</summary>
        protected virtual void ResolveLanding()
        {
            // Stomp bounce: did we come down on a stompable target?
            if (motor.GroundCollider != null)
            {
                var stomp = motor.GroundCollider.GetComponentInParent<StompTarget>();
                if (stomp != null && stomp.CanBeStomped)
                {
                    stomp.OnStomped(p.gameObject);
                    p.StompBounce(input.JumpHeld);
                    return;
                }
            }

            if (AllowRolloutLanding && p.PlanarSpeed >= cfg.rolloutEntrySpeed)
            {
                sm.ChangeState(p.Rollout);
                return;
            }

            sm.ChangeState(p.PlanarSpeed > cfg.walkSpeedThreshold ? p.Run : p.Idle);
        }
    }
}

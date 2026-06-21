using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// The default rising jump. Adds variable height (releasing the button early
    /// cuts the rise) on top of the shared air behaviour, and records a landing
    /// timestamp so the rhythm chain can continue on the next jump.
    /// </summary>
    public class JumpState : AirborneState
    {
        public JumpState(PlayerController player) : base(player) { }

        protected override bool AllowRolloutLanding => false;

        public override void Tick(float dt)
        {
            // Variable jump height: cut the rise when the button is released.
            if (input.JumpReleasedThisFrame && p.VerticalVelocity > 0f)
                p.VerticalVelocity *= cfg.jumpCutMultiplier;

            base.Tick(dt);
        }

        protected override void ResolveLanding()
        {
            // Remember the landing so a quick follow-up jump advances the chain.
            p.NotifyJumpLanded();
            base.ResolveLanding();
        }
    }
}

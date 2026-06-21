namespace Platformer.Player.States
{
    /// <summary>
    /// Free fall — entered by walking off a ledge or after a jump's apex. Honors
    /// coyote time: a buffered jump shortly after leaving the ground still counts
    /// as a grounded jump (or backflip when crouched).
    /// </summary>
    public class FallState : AirborneState
    {
        public FallState(PlayerController player) : base(player) { }

        public override void Tick(float dt)
        {
            // Coyote-time jump.
            if (input.JumpBuffered && p.CoyoteAvailable)
            {
                if (input.CrouchHeld && p.PlanarSpeed < cfg.walkSpeedThreshold)
                    p.EnterBackflip();
                else
                    p.EnterJump();
                return;
            }

            base.Tick(dt);
        }
    }
}

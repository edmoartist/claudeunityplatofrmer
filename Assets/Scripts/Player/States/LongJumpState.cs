namespace Platformer.Player.States
{
    /// <summary>
    /// Low, fast distance jump launched from a slide or crouch-run. Momentum is
    /// committed (limited air control) and a fast landing rolls out to keep the
    /// flow going.
    /// </summary>
    public class LongJumpState : AirborneState
    {
        public LongJumpState(PlayerController player) : base(player) { }

        protected override float AirControl => cfg.committedAirControl;
        protected override bool AllowRolloutLanding => true;
        protected override bool AllowDive => true;       // can dive out of a long jump
        protected override bool AllowGroundPound => true;

        public override void Enter()
        {
            // Forward barrel spin for visual flavour.
            p.VisualFx.Spin(UnityEngine.Vector3.right, 1f, 0.6f);
        }
    }
}

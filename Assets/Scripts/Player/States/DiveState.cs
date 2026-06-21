namespace Platformer.Player.States
{
    /// <summary>
    /// Forward air burst / belly flop. Extends jumps, closes gaps and bonks
    /// enemies; commits to a downward arc and lands into a rollout. Cannot be
    /// re-dived, but can still ground-pound to cancel downward fast.
    /// </summary>
    public class DiveState : AirborneState
    {
        public DiveState(PlayerController player) : base(player) { }

        protected override float GravityMultiplier => cfg.diveGravityMultiplier;
        protected override float AirControl => cfg.committedAirControl;
        protected override bool AllowDive => false;       // already diving
        protected override bool AllowGroundPound => true;
        protected override bool AllowRolloutLanding => true;

        public override void Enter()
        {
            p.VisualFx.Spin(UnityEngine.Vector3.right, 0.5f, 0.4f);
        }
    }
}

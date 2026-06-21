using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// High vertical recovery jump from a crouched standstill. Drifts slightly
    /// backward and grants modest air control for steering onto overhead ledges.
    /// </summary>
    public class BackflipState : AirborneState
    {
        public BackflipState(PlayerController player) : base(player) { }

        protected override float AirControl => 0.5f;
        protected override bool AllowDive => true;

        public override void Enter()
        {
            // Backward flip around the local right axis.
            p.VisualFx.Spin(Vector3.left, 1f, 0.55f);
        }
    }
}

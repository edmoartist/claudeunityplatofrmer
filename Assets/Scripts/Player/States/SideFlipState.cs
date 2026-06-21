using UnityEngine;

namespace Platformer.Player.States
{
    /// <summary>
    /// Fast reversal jump out of a skid: high and redirected into the newly
    /// pressed direction. Great for vertical gain plus a lateral switchback.
    /// </summary>
    public class SideFlipState : AirborneState
    {
        public SideFlipState(PlayerController player) : base(player) { }

        protected override float AirControl => 0.6f;

        public override void Enter()
        {
            p.VisualFx.Spin(Vector3.left, 1f, 0.5f);
        }
    }
}

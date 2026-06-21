namespace Platformer.Player.States
{
    /// <summary>
    /// The rebound off a wall: velocity is set on entry by
    /// <see cref="PlayerController.EnterWallKick"/>. Air control is suppressed for
    /// a brief lock so the kick reads as committed, then full control returns.
    /// Touching another wall while falling allows wall-to-wall chains.
    /// </summary>
    public class WallKickState : AirborneState
    {
        public WallKickState(PlayerController player) : base(player) { }

        // No control during the lock, full control afterwards.
        protected override float AirControl => sm.TimeInState < cfg.wallKickLockTime ? 0f : 1f;
        protected override bool AllowWallInteract => sm.TimeInState >= cfg.wallKickLockTime;

        public override void Enter()
        {
            p.VisualFx.Spin(UnityEngine.Vector3.up, 0.5f, cfg.wallKickLockTime);
        }
    }
}

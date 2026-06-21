using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Thin, reliable physics layer on top of Unity's <see cref="CharacterController"/>.
    ///
    /// Responsibilities:
    ///  - Apply a velocity (collide-and-slide is handled by CharacterController).
    ///  - Provide robust, explicit ground / wall / ceiling / ledge sensing that
    ///    does not rely on the flaky <c>CharacterController.isGrounded</c>.
    ///  - Expose collider resizing for crouch/slide.
    ///
    /// All higher-level "feel" lives in the state machine; this class only knows
    /// about geometry.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        private CharacterController _cc;
        private MovementConfig _cfg;

        private float _standingHeight;
        private Vector3 _standingCenter;

        // --- Ground state ---
        public bool IsGrounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float GroundAngle { get; private set; }
        public Collider GroundCollider { get; private set; }

        // --- Wall state ---
        public bool IsTouchingWall { get; private set; }
        public Vector3 WallNormal { get; private set; }
        public Collider WallCollider { get; private set; }

        // --- Ceiling ---
        public bool IsTouchingCeiling { get; private set; }

        public CharacterController Controller => _cc;
        public float Radius => _cc.radius;
        public Vector3 Bottom => transform.position;          // feet (center configured at +height/2)
        public Vector3 Center => transform.position + _cc.center;

        public void Initialize(MovementConfig config)
        {
            _cfg = config;
            _cc = GetComponent<CharacterController>();
            _standingHeight = _cc.height;
            _standingCenter = _cc.center;
        }

        /// <summary>Move by a world-space velocity for this frame and refresh sensors.</summary>
        public void Move(Vector3 velocity, float dt)
        {
            CollisionFlags flags = _cc.Move(velocity * dt);
            IsTouchingCeiling = (flags & CollisionFlags.Above) != 0;
            UpdateGroundSensor();
        }

        /// <summary>Probe for ground beneath the feet using a forgiving sphere cast.</summary>
        private void UpdateGroundSensor()
        {
            float radius = Mathf.Max(0.05f, _cc.radius - _cc.skinWidth);
            Vector3 origin = transform.position + Vector3.up * _cc.radius;
            float distance = _cc.radius + _cfg.groundProbeDistance;

            if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, distance,
                    _cfg.groundMask, QueryTriggerInteraction.Ignore))
            {
                GroundNormal = hit.normal;
                GroundAngle = Vector3.Angle(hit.normal, Vector3.up);
                GroundCollider = hit.collider;
                IsGrounded = GroundAngle <= _cfg.maxWalkableAngle;
            }
            else
            {
                IsGrounded = false;
                GroundNormal = Vector3.up;
                GroundAngle = 0f;
                GroundCollider = null;
            }
        }

        /// <summary>Probe forward for a wall suitable for wall-kick / slide.</summary>
        public void UpdateWallSensor(Vector3 direction)
        {
            IsTouchingWall = false;
            WallCollider = null;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.y = 0f;
            direction.Normalize();

            float radius = Mathf.Max(0.05f, _cc.radius - _cc.skinWidth);
            Vector3 origin = Center;
            float distance = _cc.radius + _cfg.wallProbeDistance;

            if (Physics.SphereCast(origin, radius, direction, out RaycastHit hit, distance,
                    _cfg.groundMask, QueryTriggerInteraction.Ignore))
            {
                float angle = Vector3.Angle(hit.normal, Vector3.up);
                if (angle > _cfg.maxWalkableAngle && angle < 120f)
                {
                    IsTouchingWall = true;
                    WallNormal = hit.normal;
                    WallCollider = hit.collider;
                }
            }
        }

        /// <summary>
        /// Detect a grabbable ledge ahead: a wall at hand height with a walkable
        /// top surface just above it and clear space for the body.
        /// </summary>
        public bool TryDetectLedge(Vector3 facing, out Vector3 hangPosition, out Vector3 wallNormal)
        {
            hangPosition = default;
            wallNormal = default;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f) return false;
            facing.Normalize();

            // 1) There must be a wall at hand height directly ahead.
            Vector3 handOrigin = transform.position + Vector3.up * _cfg.ledgeReachHeight;
            if (!Physics.Raycast(handOrigin, facing, out RaycastHit wallHit,
                    _cc.radius + _cfg.ledgeProbeForward, _cfg.groundMask, QueryTriggerInteraction.Ignore))
                return false;

            // 2) The space just above the hand must be clear (so there is an edge).
            Vector3 aboveOrigin = handOrigin + Vector3.up * 0.5f;
            if (Physics.Raycast(aboveOrigin, facing, _cc.radius + _cfg.ledgeProbeForward,
                    _cfg.groundMask, QueryTriggerInteraction.Ignore))
                return false;

            // 3) There must be a walkable top surface to stand on.
            Vector3 topProbe = handOrigin + Vector3.up * 0.6f + facing * (_cc.radius + _cfg.ledgeProbeForward * 0.5f);
            if (!Physics.Raycast(topProbe, Vector3.down, out RaycastHit topHit, 0.9f,
                    _cfg.groundMask, QueryTriggerInteraction.Ignore))
                return false;
            if (Vector3.Angle(topHit.normal, Vector3.up) > _cfg.maxWalkableAngle)
                return false;

            wallNormal = new Vector3(wallHit.normal.x, 0f, wallHit.normal.z).normalized;
            // Hang slightly below the top edge, offset away from the wall by the body radius.
            hangPosition = new Vector3(
                topHit.point.x + wallNormal.x * _cc.radius,
                topHit.point.y - _standingHeight,
                topHit.point.z + wallNormal.z * _cc.radius);
            return true;
        }

        /// <summary>Project a planar velocity onto the current ground plane (smooth slopes).</summary>
        public Vector3 ProjectOnGround(Vector3 planarVelocity)
        {
            if (!IsGrounded) return planarVelocity;
            return Vector3.ProjectOnPlane(planarVelocity, GroundNormal);
        }

        /// <summary>Downhill direction of the current slope (zero on flat ground).</summary>
        public Vector3 SlopeDownhill
        {
            get
            {
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, GroundNormal);
                return down.sqrMagnitude > 0.0001f ? down.normalized : Vector3.zero;
            }
        }

        // --- Crouch / collider resize -------------------------------------

        public void SetCrouched(bool crouched)
        {
            if (crouched)
            {
                float h = _standingHeight * _cfg.crouchHeightFraction;
                _cc.height = h;
                _cc.center = new Vector3(_standingCenter.x, h * 0.5f, _standingCenter.z);
            }
            else
            {
                _cc.height = _standingHeight;
                _cc.center = _standingCenter;
            }
        }

        /// <summary>True if there is room to stand back up.</summary>
        public bool HasHeadroom()
        {
            float radius = Mathf.Max(0.05f, _cc.radius - _cc.skinWidth);
            Vector3 origin = transform.position + Vector3.up * _cc.radius;
            float distance = _standingHeight - _cc.radius;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
                _cfg.groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}

using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Central, designer-facing tuning data for the entire movement kit.
    /// Every number that affects feel lives here so the controller code stays
    /// declarative and the game can be tuned without recompiling.
    ///
    /// Create one via Assets > Create > Platformer > Movement Config, or let
    /// <see cref="Bootstrap.GameBootstrap"/> generate a default at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "MovementConfig", menuName = "Platformer/Movement Config", order = 0)]
    public class MovementConfig : ScriptableObject
    {
        [Header("Analog Run")]
        [Tooltip("Top planar speed at full stick deflection.")]
        public float maxRunSpeed = 8.5f;
        [Tooltip("Speed below which we are considered 'walking' (used by backflip gating).")]
        public float walkSpeedThreshold = 2.5f;
        [Tooltip("Ground acceleration toward the target speed (units/s^2).")]
        public float runAcceleration = 70f;
        [Tooltip("Ground deceleration when there is no input (braking).")]
        public float runBraking = 60f;
        [Tooltip("How fast the character rotates to face the move direction (deg/s).")]
        public float turnSpeed = 900f;

        [Header("Skid Turn")]
        [Tooltip("Dot(facing, inputDir) below this counts as a hard reversal.")]
        public float skidDotThreshold = -0.4f;
        [Tooltip("Minimum speed required to trigger a skid instead of a snap turn.")]
        public float skidMinSpeed = 5f;
        [Tooltip("Deceleration applied while skidding.")]
        public float skidDeceleration = 55f;
        [Tooltip("Below this speed the skid resolves back into run/idle.")]
        public float skidExitSpeed = 1.5f;
        [Tooltip("Hard cap on skid duration so it can never feel sticky.")]
        public float skidMaxTime = 0.35f;

        [Header("Air Control")]
        [Tooltip("Horizontal acceleration available while airborne.")]
        public float airAcceleration = 35f;
        [Tooltip("Multiplier applied to air control in 'committed' moves (long jump, dive).")]
        [Range(0f, 1f)] public float committedAirControl = 0.25f;

        [Header("Gravity")]
        public float gravity = -32f;
        [Tooltip("Extra gravity multiplier while falling for a snappier arc.")]
        public float fallGravityMultiplier = 1.5f;
        [Tooltip("Terminal downward speed.")]
        public float maxFallSpeed = -45f;

        [Header("Single Jump")]
        [Tooltip("Take-off vertical speed for the first jump in a chain.")]
        public float jumpSpeed = 13f;
        [Tooltip("When jump is released early, vertical velocity is multiplied by this (variable height).")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
        [Tooltip("Grace period after leaving a ledge during which a jump still counts (coyote time).")]
        public float coyoteTime = 0.1f;
        [Tooltip("How early a jump press is remembered before landing (jump buffering).")]
        public float jumpBufferTime = 0.12f;

        [Header("Rhythm Jump Chain")]
        [Tooltip("Take-off speed for the second jump in a chain.")]
        public float doubleJumpSpeed = 15f;
        [Tooltip("Take-off speed for the expressive third jump.")]
        public float tripleJumpSpeed = 18f;
        [Tooltip("Window after landing during which the next jump continues the chain.")]
        public float chainWindow = 0.18f;
        [Tooltip("Minimum planar speed required to advance the chain (must keep moving).")]
        public float chainMoveThreshold = 4f;

        [Header("Long Jump")]
        public float longJumpForwardSpeed = 15f;
        public float longJumpUpSpeed = 8f;

        [Header("Backflip")]
        public float backflipUpSpeed = 17f;
        public float backflipBackSpeed = 5f;

        [Header("Side Flip")]
        public float sideFlipUpSpeed = 16f;
        public float sideFlipForwardSpeed = 7f;

        [Header("Dive / Belly Flop")]
        public float diveForwardSpeed = 17f;
        public float diveUpSpeed = 4.5f;
        [Tooltip("Gravity multiplier during a dive for a committed downward arc.")]
        public float diveGravityMultiplier = 1.3f;

        [Header("Rollout")]
        [Tooltip("Planar speed at/above which a hard landing becomes a rollout.")]
        public float rolloutEntrySpeed = 9f;
        public float rolloutDuration = 0.45f;
        [Tooltip("Speed multiplier preserved through the roll.")]
        [Range(0f, 1.2f)] public float rolloutSpeedRetention = 0.95f;

        [Header("Wall Kick")]
        [Tooltip("Vertical speed gained from a wall kick.")]
        public float wallKickUpSpeed = 14f;
        [Tooltip("Speed pushed away from the wall.")]
        public float wallKickAwaySpeed = 11f;
        [Tooltip("Window during which the wall slide allows a kick before giving up.")]
        public float wallSlideMaxTime = 1.2f;
        [Tooltip("Downward speed while sliding on a wall (clamped).")]
        public float wallSlideSpeed = -4f;
        [Tooltip("How long air control is suppressed right after a kick.")]
        public float wallKickLockTime = 0.18f;

        [Header("Ledge Grab")]
        public float ledgeClimbUpSpeed = 6f;
        [Tooltip("Vertical reach (from feet) at which we probe for a grabbable ledge.")]
        public float ledgeReachHeight = 1.7f;
        [Tooltip("Forward distance used when probing for a ledge.")]
        public float ledgeProbeForward = 0.6f;

        [Header("Slide")]
        public float slideEntryBoost = 2.5f;
        public float slideFriction = 8f;
        [Tooltip("Below this speed a slide resolves back to crouch/idle.")]
        public float slideExitSpeed = 2.5f;
        [Tooltip("Extra acceleration gained per unit of downhill slope steepness.")]
        public float slopeSlideAccel = 28f;

        [Header("Crouch")]
        [Tooltip("Movement speed cap while crouch-walking (crawling).")]
        public float crawlSpeed = 2.5f;
        [Tooltip("Collider height while crouched/sliding, as a fraction of standing height.")]
        [Range(0.3f, 1f)] public float crouchHeightFraction = 0.5f;

        [Header("Slopes")]
        [Tooltip("Ground angle (deg) above which the character automatically slides.")]
        public float autoSlideAngle = 42f;
        [Tooltip("Ground angle (deg) above which a surface is treated as a wall.")]
        public float maxWalkableAngle = 55f;

        [Header("Ground Pound")]
        [Tooltip("Hang time at the top of a ground pound before slamming.")]
        public float groundPoundHangTime = 0.18f;
        [Tooltip("Downward slam speed.")]
        public float groundPoundSpeed = -38f;
        [Tooltip("Window after impact during which a jump becomes a boosted rebound.")]
        public float groundPoundReboundWindow = 0.22f;
        [Tooltip("Take-off speed of a perfectly-timed ground pound rebound.")]
        public float groundPoundReboundSpeed = 20f;

        [Header("Stomp Bounce")]
        [Tooltip("Bounce speed when landing on a stompable target (tap).")]
        public float stompBounceSpeed = 12f;
        [Tooltip("Bounce speed when the jump button is held on contact.")]
        public float stompBounceHeldSpeed = 17f;

        [Header("Grab / Throw")]
        public float grabRange = 1.4f;
        public float throwForwardSpeed = 12f;
        public float throwUpSpeed = 4f;

        [Header("Collision / Sensors")]
        [Tooltip("Layers treated as solid world geometry for ground/wall/ledge probing.")]
        public LayerMask groundMask = ~0;
        [Tooltip("Small downward probe distance used to confirm grounding.")]
        public float groundProbeDistance = 0.18f;
        [Tooltip("Forward probe distance used to detect walls.")]
        public float wallProbeDistance = 0.12f;
        [Tooltip("Downward velocity applied while grounded to keep the controller stuck to slopes.")]
        public float groundStickSpeed = -4f;
    }
}

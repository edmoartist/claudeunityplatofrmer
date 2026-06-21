using UnityEngine;
using Platformer.Player.StateMachine;
using Platformer.Player.States;

namespace Platformer.Player
{
    /// <summary>
    /// The heart of the character. Owns the motor, input, carry system and the
    /// state machine, holds shared runtime data (velocity, facing, jump-chain
    /// bookkeeping) and exposes a small, well-defined helper API that the states
    /// compose into moves.
    ///
    /// Execution model (deliberately simple and deterministic):
    ///   1. Sample input.
    ///   2. Tick the active state (mutates PlanarVelocity / VerticalVelocity).
    ///   3. Apply motion to the motor exactly once.
    ///   4. Update visuals.
    /// Everything runs in <see cref="Update"/> with a clamped delta time, which
    /// is the standard, well-behaved pattern for CharacterController platformers.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Configuration")]
        public MovementConfig Config;

        [Header("References")]
        [Tooltip("Transform that is visually rotated/squashed. Defaults to the first child.")]
        public Transform Visual;
        [Tooltip("Camera used for camera-relative movement. Defaults to Camera.main.")]
        public Transform CameraTransform;

        // --- Components -----------------------------------------------------
        public PlayerMotor Motor { get; private set; }
        public PlayerInputHandler Input { get; private set; }
        public PlayerCarry Carry { get; private set; }
        public PlayerVisual VisualFx { get; private set; }
        public PlayerStateMachine StateMachine { get; private set; }

        // --- Shared runtime kinematics -------------------------------------
        /// <summary>Horizontal velocity on the XZ plane (Y is always 0).</summary>
        public Vector3 PlanarVelocity;
        /// <summary>Vertical velocity, integrated separately from planar motion.</summary>
        public float VerticalVelocity;
        /// <summary>Normalized facing direction on the ground plane.</summary>
        public Vector3 Facing = Vector3.forward;

        public float PlanarSpeed => PlanarVelocity.magnitude;

        // --- Coyote / chain bookkeeping ------------------------------------
        public float LastGroundedTime { get; private set; } = -99f;
        public int JumpChainStep;
        public float LastJumpLandTime { get; private set; } = -99f;
        /// <summary>Set true while skidding so a jump becomes a side flip.</summary>
        public bool SkidActive;

        // --- State instances (allocated once) ------------------------------
        public IdleState Idle;
        public RunState Run;
        public SkidState Skid;
        public CrouchState Crouch;
        public SlideState Slide;
        public JumpState Jump;
        public FallState Fall;
        public LongJumpState LongJump;
        public BackflipState Backflip;
        public SideFlipState SideFlip;
        public DiveState Dive;
        public WallSlideState WallSlide;
        public WallKickState WallKick;
        public GroundPoundState GroundPound;
        public LedgeGrabState LedgeGrab;
        public RolloutState Rollout;

        private void Awake()
        {
            if (Config == null)
            {
                Config = ScriptableObject.CreateInstance<MovementConfig>();
                Debug.LogWarning("[PlayerController] No MovementConfig assigned; using runtime defaults.");
            }

            Motor = GetComponent<PlayerMotor>();
            Input = GetComponent<PlayerInputHandler>();
            Motor.Initialize(Config);
            Input.Configure(Config);

            Carry = GetComponent<PlayerCarry>();
            if (Carry == null) Carry = gameObject.AddComponent<PlayerCarry>();
            Carry.Initialize(this);

            if (Visual == null && transform.childCount > 0)
                Visual = transform.GetChild(0);
            VisualFx = new PlayerVisual(this, Visual);

            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;

            BuildStateMachine();
        }

        private void BuildStateMachine()
        {
            StateMachine = new PlayerStateMachine();

            Idle = new IdleState(this);
            Run = new RunState(this);
            Skid = new SkidState(this);
            Crouch = new CrouchState(this);
            Slide = new SlideState(this);
            Jump = new JumpState(this);
            Fall = new FallState(this);
            LongJump = new LongJumpState(this);
            Backflip = new BackflipState(this);
            SideFlip = new SideFlipState(this);
            Dive = new DiveState(this);
            WallSlide = new WallSlideState(this);
            WallKick = new WallKickState(this);
            GroundPound = new GroundPoundState(this);
            LedgeGrab = new LedgeGrabState(this);
            Rollout = new RolloutState(this);

            StateMachine.Initialize(Idle);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); // clamp to avoid tunneling on hitches

            Input.Tick(dt);
            Motor.UpdateWallSensor(PlanarVelocity.sqrMagnitude > 0.1f ? PlanarVelocity : Facing);

            StateMachine.Tick(dt);

            ApplyMotion(dt);

            if (Motor.IsGrounded) LastGroundedTime = Time.time;

            Carry.Tick();
            VisualFx.Tick(dt);
        }

        /// <summary>Apply the combined planar + vertical velocity to the motor.</summary>
        private void ApplyMotion(float dt)
        {
            Vector3 velocity = PlanarVelocity;
            velocity.y = VerticalVelocity;
            Motor.Move(velocity, dt);
        }

        // ===================================================================
        //  Helper API used by states
        // ===================================================================

        /// <summary>World-space, camera-relative desired move direction from the stick.</summary>
        public Vector3 GetMoveDirection()
        {
            Vector2 move = Input.Move;
            if (move.sqrMagnitude < 0.0001f) return Vector3.zero;

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (CameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(CameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(CameraTransform.right, Vector3.up).normalized;
            }
            return (forward * move.y + right * move.x).normalized;
        }

        /// <summary>Accelerate the planar velocity toward a target speed in a direction.</summary>
        public void Accelerate(Vector3 direction, float targetSpeed, float accel, float dt)
        {
            Vector3 target = direction * targetSpeed;
            PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, target, accel * dt);
        }

        /// <summary>Brake the planar velocity toward zero.</summary>
        public void Brake(float decel, float dt)
        {
            PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, Vector3.zero, decel * dt);
        }

        /// <summary>Integrate gravity into the vertical velocity.</summary>
        public void ApplyGravity(float dt, float multiplier = 1f)
        {
            float g = Config.gravity * multiplier;
            if (VerticalVelocity < 0f) g *= Config.fallGravityMultiplier;
            VerticalVelocity += g * dt;
            if (VerticalVelocity < Config.maxFallSpeed) VerticalVelocity = Config.maxFallSpeed;
        }

        /// <summary>Keep the controller pressed into the ground/slopes.</summary>
        public void StickToGround()
        {
            VerticalVelocity = Config.groundStickSpeed;
        }

        /// <summary>Smoothly rotate <see cref="Facing"/> toward a direction.</summary>
        public void FaceDirection(Vector3 direction, float dt, float turnSpeedOverride = -1f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.Normalize();
            float speed = (turnSpeedOverride >= 0f ? turnSpeedOverride : Config.turnSpeed) * Mathf.Deg2Rad * dt;
            Facing = Vector3.RotateTowards(Facing, direction, speed, 1f).normalized;
        }

        public void SnapFacing(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) Facing = direction.normalized;
        }

        // --- Chain / coyote ------------------------------------------------

        public bool CoyoteAvailable => Time.time - LastGroundedTime <= Config.coyoteTime;

        public void NotifyJumpLanded()
        {
            LastJumpLandTime = Time.time;
        }

        public void ResetJumpChain()
        {
            JumpChainStep = 0;
        }

        // ===================================================================
        //  Move entry points (single source of truth for take-off velocities)
        // ===================================================================

        /// <summary>Standard jump, advancing the rhythm chain when timed while moving.</summary>
        public void EnterJump()
        {
            bool keepChain = Time.time - LastJumpLandTime <= Config.chainWindow
                             && PlanarSpeed >= Config.chainMoveThreshold
                             && JumpChainStep < 3;
            JumpChainStep = keepChain ? JumpChainStep + 1 : 1;

            VerticalVelocity = JumpChainStep switch
            {
                2 => Config.doubleJumpSpeed,
                3 => Config.tripleJumpSpeed,
                _ => Config.jumpSpeed,
            };
            Input.ConsumeJumpBuffer();
            StateMachine.ChangeState(Jump);
        }

        public void EnterLongJump()
        {
            ResetJumpChain();
            Vector3 dir = PlanarSpeed > 0.5f ? PlanarVelocity.normalized : Facing;
            SnapFacing(dir);
            PlanarVelocity = dir * Config.longJumpForwardSpeed;
            VerticalVelocity = Config.longJumpUpSpeed;
            Input.ConsumeJumpBuffer();
            StateMachine.ChangeState(LongJump);
        }

        public void EnterBackflip()
        {
            ResetJumpChain();
            PlanarVelocity = -Facing * Config.backflipBackSpeed;
            VerticalVelocity = Config.backflipUpSpeed;
            Input.ConsumeJumpBuffer();
            StateMachine.ChangeState(Backflip);
        }

        public void EnterSideFlip()
        {
            ResetJumpChain();
            // Redirect into the freshly-pressed direction (the reversal).
            Vector3 dir = GetMoveDirection();
            if (dir.sqrMagnitude < 0.0001f) dir = -Facing;
            SnapFacing(dir);
            PlanarVelocity = dir * Config.sideFlipForwardSpeed;
            VerticalVelocity = Config.sideFlipUpSpeed;
            Input.ConsumeJumpBuffer();
            StateMachine.ChangeState(SideFlip);
        }

        public void EnterDive()
        {
            ResetJumpChain();
            Vector3 dir = PlanarSpeed > 0.5f ? PlanarVelocity.normalized : Facing;
            SnapFacing(dir);
            PlanarVelocity = dir * Config.diveForwardSpeed;
            VerticalVelocity = Mathf.Max(VerticalVelocity, Config.diveUpSpeed);
            StateMachine.ChangeState(Dive);
        }

        public void EnterGroundPound()
        {
            ResetJumpChain();
            PlanarVelocity = Vector3.zero;
            VerticalVelocity = 0f;
            StateMachine.ChangeState(GroundPound);
        }

        public void EnterWallKick()
        {
            ResetJumpChain();
            Vector3 away = Motor.WallNormal;
            away.y = 0f;
            away.Normalize();
            SnapFacing(away);
            PlanarVelocity = away * Config.wallKickAwaySpeed;
            VerticalVelocity = Config.wallKickUpSpeed;
            Input.ConsumeJumpBuffer();
            StateMachine.ChangeState(WallKick);
        }

        /// <summary>Bounce off a stomped target; height depends on whether jump is held.</summary>
        public void StompBounce(bool jumpHeld)
        {
            VerticalVelocity = jumpHeld ? Config.stompBounceHeldSpeed : Config.stompBounceSpeed;
            StateMachine.ChangeState(Jump);
        }

        // ===================================================================
        //  External control (combat / respawn)
        // ===================================================================

        /// <summary>Knock the player back and into the air (hazard hits, enemy contact).</summary>
        public void ApplyKnockback(Vector3 horizontalDir, float force, float up)
        {
            horizontalDir.y = 0f;
            if (horizontalDir.sqrMagnitude > 0.0001f)
            {
                horizontalDir.Normalize();
                PlanarVelocity = horizontalDir * force;
                SnapFacing(-horizontalDir);
            }
            VerticalVelocity = up;
            ResetJumpChain();
            StateMachine.ChangeState(Fall);
        }

        /// <summary>Hard-teleport (respawn) — safely repositions the CharacterController.</summary>
        public void Teleport(Vector3 position, Vector3 facing)
        {
            PlanarVelocity = Vector3.zero;
            VerticalVelocity = 0f;
            SnapFacing(facing.sqrMagnitude > 0.0001f ? facing : Vector3.forward);

            CharacterController cc = Motor.Controller;
            bool wasEnabled = cc.enabled;
            cc.enabled = false;          // CharacterController overrides transform writes while enabled
            transform.position = position;
            cc.enabled = wasEnabled;

            StateMachine.ChangeState(Idle);
        }
    }
}

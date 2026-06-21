using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Single source of truth for player intent. Reads raw device input once per
    /// frame and exposes clean, edge-detected, buffered signals that states can
    /// query without worrying about polling order.
    ///
    /// Uses Unity's legacy Input axes ("Horizontal"/"Vertical") for analog move
    /// and configurable <see cref="KeyCode"/>s for actions, so the project runs
    /// without any additional input-package setup.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Bindings")]
        public KeyCode jumpKey = KeyCode.Space;
        public KeyCode crouchKey = KeyCode.LeftControl;
        public KeyCode diveKey = KeyCode.LeftShift;
        public KeyCode grabKey = KeyCode.E;

        /// <summary>Raw analog move on the ground plane, magnitude clamped to 1.</summary>
        public Vector2 Move { get; private set; }
        public float MoveMagnitude { get; private set; }

        // Jump --------------------------------------------------------------
        public bool JumpHeld { get; private set; }
        public bool JumpReleasedThisFrame { get; private set; }
        private float _jumpBufferCounter;

        // Crouch ------------------------------------------------------------
        public bool CrouchHeld { get; private set; }
        public bool CrouchPressedThisFrame { get; private set; }

        // Dive --------------------------------------------------------------
        public bool DiveHeld { get; private set; }
        public bool DivePressedThisFrame { get; private set; }

        // Grab --------------------------------------------------------------
        public bool GrabPressedThisFrame { get; private set; }

        private float _jumpBufferTime = 0.12f;

        /// <summary>Configure buffer length from the movement config.</summary>
        public void Configure(MovementConfig config)
        {
            _jumpBufferTime = config.jumpBufferTime;
        }

        /// <summary>Sample devices. Call once per frame before ticking states.</summary>
        public void Tick(float dt)
        {
            Vector2 raw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (raw.sqrMagnitude > 1f) raw.Normalize();
            Move = raw;
            MoveMagnitude = raw.magnitude;

            JumpHeld = Input.GetKey(jumpKey);
            JumpReleasedThisFrame = Input.GetKeyUp(jumpKey);
            if (Input.GetKeyDown(jumpKey)) _jumpBufferCounter = _jumpBufferTime;
            else _jumpBufferCounter -= dt;

            CrouchHeld = Input.GetKey(crouchKey);
            CrouchPressedThisFrame = Input.GetKeyDown(crouchKey);

            DiveHeld = Input.GetKey(diveKey);
            DivePressedThisFrame = Input.GetKeyDown(diveKey);

            GrabPressedThisFrame = Input.GetKeyDown(grabKey);
        }

        /// <summary>True if a jump was pressed within the buffer window.</summary>
        public bool JumpBuffered => _jumpBufferCounter > 0f;

        /// <summary>Consume the buffered jump so it can only trigger one action.</summary>
        public void ConsumeJumpBuffer() => _jumpBufferCounter = 0f;
    }
}

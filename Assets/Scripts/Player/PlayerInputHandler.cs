using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Single source of truth for player intent. Reads named axes/buttons from
    /// Unity's Input Manager once per frame and exposes clean, edge-detected,
    /// buffered signals that states can query without worrying about polling
    /// order or device type.
    ///
    /// Bindings are defined in ProjectSettings/InputManager.asset for both
    /// keyboard/mouse and a generic gamepad, so the same code drives either:
    ///   Move  = Horizontal/Vertical (WASD/arrows or left stick)
    ///   Jump  = "Jump"   (Space / A)
    ///   Crouch= "Crouch" (Ctrl / B)
    ///   Dive  = "Dive"   (Shift / X)
    ///   Grab  = "Grab"   (E / Y)
    ///   Pause = "Pause"  (Esc / Start)
    ///   Look  = "Look X/Y" (right stick) and Mouse X/Y
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Tooltip("Radial dead zone applied to the analog move stick.")]
        public float moveDeadZone = 0.18f;

        /// <summary>Raw analog move on the ground plane, magnitude clamped to 1.</summary>
        public Vector2 Move { get; private set; }
        public float MoveMagnitude { get; private set; }

        // Look (right stick rate + mouse delta) ----------------------------
        public Vector2 StickLook { get; private set; }
        public Vector2 MouseLook { get; private set; }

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

        // Grab / Pause ------------------------------------------------------
        public bool GrabPressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }

        /// <summary>When false, all intent reads as neutral (used by menus/pause).</summary>
        public bool Enabled { get; set; } = true;

        private float _jumpBufferTime = 0.12f;

        public void Configure(MovementConfig config)
        {
            _jumpBufferTime = config.jumpBufferTime;
        }

        public void Tick(float dt)
        {
            // Pause is always polled so it works even when control is disabled.
            PausePressedThisFrame = GetButtonDownSafe("Pause");

            if (!Enabled)
            {
                Move = Vector2.zero;
                MoveMagnitude = 0f;
                StickLook = MouseLook = Vector2.zero;
                JumpHeld = CrouchHeld = DiveHeld = false;
                JumpReleasedThisFrame = CrouchPressedThisFrame = DivePressedThisFrame = GrabPressedThisFrame = false;
                _jumpBufferCounter = 0f;
                return;
            }

            Vector2 raw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            // Radial dead zone removes stick drift; rescale so motion past the
            // dead zone still reaches full magnitude.
            float mag = raw.magnitude;
            if (mag < moveDeadZone)
            {
                raw = Vector2.zero;
                mag = 0f;
            }
            else
            {
                raw = raw.normalized * Mathf.InverseLerp(moveDeadZone, 1f, Mathf.Min(mag, 1f));
                mag = raw.magnitude;
            }
            Move = raw;
            MoveMagnitude = Mathf.Clamp01(mag);

            StickLook = new Vector2(GetAxisSafe("Look X"), GetAxisSafe("Look Y"));
            MouseLook = new Vector2(GetAxisSafe("Mouse X"), GetAxisSafe("Mouse Y"));

            JumpHeld = GetButtonSafe("Jump");
            JumpReleasedThisFrame = GetButtonUpSafe("Jump");
            if (GetButtonDownSafe("Jump")) _jumpBufferCounter = _jumpBufferTime;
            else _jumpBufferCounter -= dt;

            CrouchHeld = GetButtonSafe("Crouch");
            CrouchPressedThisFrame = GetButtonDownSafe("Crouch");

            DiveHeld = GetButtonSafe("Dive");
            DivePressedThisFrame = GetButtonDownSafe("Dive");

            GrabPressedThisFrame = GetButtonDownSafe("Grab");
        }

        public bool JumpBuffered => _jumpBufferCounter > 0f;
        public void ConsumeJumpBuffer() => _jumpBufferCounter = 0f;

        // --- Defensive wrappers: never throw if a binding is missing -------
        private static bool GetButtonSafe(string n) { try { return Input.GetButton(n); } catch { return false; } }
        private static bool GetButtonDownSafe(string n) { try { return Input.GetButtonDown(n); } catch { return false; } }
        private static bool GetButtonUpSafe(string n) { try { return Input.GetButtonUp(n); } catch { return false; } }
        private static float GetAxisSafe(string n) { try { return Input.GetAxis(n); } catch { return 0f; } }
    }
}

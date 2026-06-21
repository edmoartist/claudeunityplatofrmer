using UnityEngine;

namespace Platformer.CameraRig
{
    /// <summary>
    /// Lightweight third-person orbit camera. Follows a target, orbits with the
    /// right stick (gamepad) or right-mouse drag (keyboard/mouse), and softly
    /// pushes out of geometry. Deliberately dependency-free so the project runs
    /// without Cinemachine; swap it later if desired.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

        [Header("Distance")]
        public float distance = 8f;
        public float minDistance = 2f;

        [Header("Orbit")]
        public float yaw = 0f;
        public float pitch = 18f;
        public float minPitch = -10f;
        public float maxPitch = 70f;

        [Header("Look settings (driven by SaveData.GameSettings)")]
        public float mouseSensitivity = 3f;
        public float stickSensitivity = 200f;
        public bool invertY = false;
        [Tooltip("If true, mouse look requires holding RMB. With a locked cursor in play, leave false.")]
        public bool requireRmbForMouse = false;

        [Header("Smoothing")]
        public float followLerp = 12f;
        public LayerMask collisionMask = ~0;

        /// <summary>When false the camera follows but does not accept look input.</summary>
        public bool LookEnabled = true;

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            if (LookEnabled)
            {
                float invert = invertY ? -1f : 1f;

                // Mouse (optionally gated behind RMB so the cursor stays usable).
                if (!requireRmbForMouse || Input.GetMouseButton(1))
                {
                    yaw += SafeAxis("Mouse X") * mouseSensitivity;
                    pitch -= SafeAxis("Mouse Y") * mouseSensitivity * invert;
                }

                // Right stick (rate based, frame-rate independent).
                yaw += SafeAxis("Look X") * stickSensitivity * dt;
                pitch -= SafeAxis("Look Y") * stickSensitivity * dt * invert;
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = target.position + targetOffset;
            Vector3 desired = focus - rotation * Vector3.forward * distance;

            // Pull in if something is between the focus and the camera.
            if (Physics.SphereCast(focus, 0.3f, (desired - focus).normalized,
                    out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                float castDist = Mathf.Max(minDistance, hit.distance);
                desired = focus - rotation * Vector3.forward * castDist;
            }

            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followLerp * dt));
            transform.rotation = rotation;
        }

        public void ApplySettings(float sensitivity, bool invert)
        {
            mouseSensitivity = 3f * sensitivity;
            stickSensitivity = 200f * sensitivity;
            invertY = invert;
        }

        private static float SafeAxis(string n) { try { return Input.GetAxis(n); } catch { return 0f; } }
    }
}

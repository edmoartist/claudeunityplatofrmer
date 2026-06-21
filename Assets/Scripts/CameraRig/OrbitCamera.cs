using UnityEngine;

namespace Platformer.CameraRig
{
    /// <summary>
    /// Lightweight third-person orbit camera. Follows a target, orbits with the
    /// mouse, and softly pushes out of geometry. Deliberately dependency-free so
    /// the project runs without Cinemachine; swap it later if desired.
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
        public float mouseSensitivity = 3f;

        [Header("Smoothing")]
        public float followLerp = 12f;
        public LayerMask collisionMask = ~0;

        private void LateUpdate()
        {
            if (target == null) return;

            if (Input.GetMouseButton(1) || Input.GetKey(KeyCode.LeftAlt))
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = target.position + targetOffset;
            Vector3 desired = focus - rotation * Vector3.forward * distance;

            // Pull in if something is between the focus and the camera.
            float castDist = distance;
            if (Physics.SphereCast(focus, 0.3f, (desired - focus).normalized,
                    out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                castDist = Mathf.Max(minDistance, hit.distance);
                desired = focus - rotation * Vector3.forward * castDist;
            }

            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followLerp * Time.deltaTime));
            transform.rotation = rotation;
        }
    }
}

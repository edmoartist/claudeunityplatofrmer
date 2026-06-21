using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Drives the cosmetic transform: yaw toward facing, plus lightweight
    /// procedural "juice" (spin for flips/rolls, squash-and-stretch). Purely
    /// visual — it never affects physics, so it can be swapped for an animator
    /// later without touching the movement code.
    /// </summary>
    public class PlayerVisual
    {
        private readonly PlayerController _p;
        private readonly Transform _t;
        private readonly Vector3 _baseScale;

        // Spin animation (used by flips / rollout / dive).
        private float _spinRemaining;
        private float _spinSpeed;
        private Vector3 _spinAxisLocal;

        public PlayerVisual(PlayerController player, Transform visual)
        {
            _p = player;
            _t = visual;
            _baseScale = visual != null ? visual.localScale : Vector3.one;
        }

        /// <summary>Kick off a full-rotation spin around a local axis over a duration.</summary>
        public void Spin(Vector3 localAxis, float turns, float duration)
        {
            if (duration <= 0f) return;
            _spinAxisLocal = localAxis.normalized;
            _spinRemaining = duration;
            _spinSpeed = turns * 360f / duration;
        }

        public void Tick(float dt)
        {
            if (_t == null) return;

            // Face the movement direction (yaw only).
            if (_p.Facing.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(_p.Facing, Vector3.up);
                _t.rotation = Quaternion.Slerp(_t.rotation, target, 1f - Mathf.Exp(-18f * dt));
            }

            // Overlay an active spin (flips, rolls) in local space.
            if (_spinRemaining > 0f)
            {
                _t.Rotate(_spinAxisLocal, _spinSpeed * dt, Space.Self);
                _spinRemaining -= dt;
            }

            // Squash / stretch from vertical velocity for a touch of life.
            float v = Mathf.Clamp(_p.VerticalVelocity, -20f, 20f) / 20f;
            float stretch = 1f + v * 0.12f;
            float squash = 1f - v * 0.12f;
            Vector3 target3 = new Vector3(_baseScale.x * squash, _baseScale.y * stretch, _baseScale.z * squash);
            _t.localScale = Vector3.Lerp(_t.localScale, target3, 1f - Mathf.Exp(-12f * dt));
        }
    }
}

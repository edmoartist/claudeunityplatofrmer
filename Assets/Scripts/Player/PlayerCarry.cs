using UnityEngine;
using Platformer.World;

namespace Platformer.Player
{
    /// <summary>
    /// Grab / carry / throw system. Lives alongside the controller and runs
    /// independently of the movement state machine so the player can hold an
    /// object through any move. Press grab near a <see cref="Grabbable"/> to pick
    /// it up; press again to throw it in the facing direction.
    /// </summary>
    public class PlayerCarry : MonoBehaviour
    {
        private PlayerController _p;
        private Transform _holdPoint;
        private Grabbable _held;

        public bool IsCarrying => _held != null;

        public void Initialize(PlayerController player)
        {
            _p = player;
            if (_holdPoint == null)
            {
                var go = new GameObject("HoldPoint");
                _holdPoint = go.transform;
                _holdPoint.SetParent(transform, false);
                _holdPoint.localPosition = new Vector3(0f, 1.1f, 0.8f);
            }
        }

        public void Tick()
        {
            if (_p.Input.GrabPressedThisFrame)
            {
                if (_held != null) Throw();
                else TryGrab();
            }

            if (_held != null)
            {
                // Keep the hold point in front of the current facing.
                _holdPoint.localPosition = new Vector3(0f, 1.1f, 0.8f);
                _holdPoint.position = transform.position + _p.Facing * 0.8f + Vector3.up * 1.1f;
            }
        }

        private void TryGrab()
        {
            Collider[] hits = Physics.OverlapSphere(
                transform.position + _p.Facing * 0.6f + Vector3.up * 0.8f,
                _p.Config.grabRange);

            Grabbable best = null;
            float bestDot = -1f;
            foreach (Collider c in hits)
            {
                var g = c.GetComponentInParent<Grabbable>();
                if (g == null || g.IsHeld) continue;
                Vector3 to = (g.transform.position - transform.position);
                to.y = 0f;
                float dot = Vector3.Dot(_p.Facing, to.normalized);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = g;
                }
            }

            if (best != null)
            {
                _held = best;
                _held.OnGrabbed(_holdPoint);
            }
        }

        private void Throw()
        {
            Vector3 velocity = _p.Facing * _p.Config.throwForwardSpeed
                               + Vector3.up * _p.Config.throwUpSpeed
                               + _p.PlanarVelocity;
            _held.OnReleased(velocity);
            _held = null;
        }
    }
}

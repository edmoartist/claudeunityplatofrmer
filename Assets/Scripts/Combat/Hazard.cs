using UnityEngine;
using Platformer.Player;
using Platformer.Rendering;

namespace Platformer.Combat
{
    /// <summary>
    /// A trigger volume that damages actors that enter/remain inside it (spikes,
    /// lava, saws). Applies knockback to the player and respects a re-hit cooldown
    /// so standing in it ticks at a fair rate rather than every frame.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hazard : MonoBehaviour
    {
        public int damage = 1;
        [Tooltip("Seconds between repeated hits while overlapping.")]
        public float retickInterval = 1f;
        public float knockbackForce = 10f;
        public float knockbackUp = 8f;

        private float _nextHitTime;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => TryHit(other);
        private void OnTriggerStay(Collider other) => TryHit(other);

        private void TryHit(Collider other)
        {
            if (Time.time < _nextHitTime) return;

            var health = other.GetComponentInParent<Health>();
            if (health == null || health.IsDead || health.IsInvulnerable) return;

            if (health.TakeDamage(damage))
            {
                _nextHitTime = Time.time + retickInterval;
                VFXFactory.CreateBurst(other.transform.position, new Color(1f, 0.4f, 0.3f), 8, 0.4f);

                var player = other.GetComponentInParent<PlayerController>();
                if (player != null)
                {
                    Vector3 dir = player.transform.position - transform.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.001f) dir = -player.Facing;
                    player.ApplyKnockback(dir.normalized, knockbackForce, knockbackUp);
                }
            }
        }
    }
}

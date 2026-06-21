using UnityEngine;

namespace Platformer.Combat
{
    /// <summary>
    /// Instant-death trigger volume — typically a large flat box under the level
    /// to catch falls into the void. Kills any actor with <see cref="Health"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health != null && !health.IsDead) health.Kill();
        }
    }
}

using UnityEngine;
using UnityEngine.Events;

namespace Platformer.Combat
{
    /// <summary>
    /// Reusable hit-point container for any damageable actor (player, enemies,
    /// breakables). Handles clamping, temporary invulnerability after a hit, and
    /// exposes UnityEvents so UI/FX/AI can react without hard references.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [Min(1)] public int maxHealth = 3;
        [Tooltip("Seconds of invulnerability granted after taking damage (0 = none).")]
        public float invulnerabilityTime = 1f;

        // Initialized inline: generic UnityEvents are not serialized by Unity and
        // would otherwise be null when the component is added at runtime.
        [Header("Events")]
        public UnityEvent<int> HealthChanged = new UnityEvent<int>();   // current health
        public UnityEvent<int> Damaged = new UnityEvent<int>();         // amount of the last hit
        public UnityEvent Died = new UnityEvent();
        public UnityEvent Revived = new UnityEvent();

        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool IsInvulnerable => _invulnTimer > 0f;
        public float Normalized => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        private float _invulnTimer;

        private void Awake()
        {
            Current = maxHealth;
        }

        private void Update()
        {
            if (_invulnTimer > 0f) _invulnTimer -= Time.deltaTime;
        }

        /// <summary>Apply damage. Ignored while dead or invulnerable. Returns true if it landed.</summary>
        public bool TakeDamage(int amount)
        {
            if (IsDead || IsInvulnerable || amount <= 0) return false;
            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount);
            HealthChanged?.Invoke(Current);
            if (Current <= 0) Died?.Invoke();
            else if (invulnerabilityTime > 0f) _invulnTimer = invulnerabilityTime;
            return true;
        }

        /// <summary>Bypass invulnerability and kill outright (kill zones, etc.).</summary>
        public void Kill()
        {
            if (IsDead) return;
            Current = 0;
            HealthChanged?.Invoke(Current);
            Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            HealthChanged?.Invoke(Current);
        }

        /// <summary>Restore to full and clear death state (used on respawn).</summary>
        public void Revive()
        {
            Current = maxHealth;
            _invulnTimer = 0f;
            HealthChanged?.Invoke(Current);
            Revived?.Invoke();
        }
    }
}

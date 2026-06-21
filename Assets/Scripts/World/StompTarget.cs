using UnityEngine;
using UnityEngine.Events;
using Platformer.Combat;
using Platformer.Rendering;

namespace Platformer.World
{
    /// <summary>
    /// Marks an object as stompable. Landing on it from above (or ground pounding
    /// it) triggers <see cref="OnStomped"/>, which the player reads to award a
    /// bounce. Default behaviour squashes and disables the object; designers can
    /// also hook <see cref="Stomped"/> for custom reactions.
    /// </summary>
    public class StompTarget : MonoBehaviour
    {
        [Tooltip("Can this target currently be stomped?")]
        public bool CanBeStomped = true;
        [Tooltip("If a Health component is present, route the stomp through it (lethal hit) " +
                 "and let that object handle its own death visuals.")]
        public bool routeToHealth = true;
        [Tooltip("Damage dealt to Health when routing (0 = instant kill).")]
        public int stompDamage = 0;
        [Tooltip("Destroy the object after being stomped (otherwise it is disabled). Ignored when routing to Health.")]
        public bool destroyOnStomp = false;
        [Tooltip("Seconds to play the squash before disabling/destroying.")]
        public float squashTime = 0.15f;

        public UnityEvent<GameObject> Stomped;

        private bool _consumed;
        private Health _health;

        private void Awake()
        {
            _health = GetComponentInParent<Health>();
        }

        public void OnStomped(GameObject source)
        {
            if (_consumed) return;
            _consumed = true;
            CanBeStomped = false;
            Stomped?.Invoke(source);

            VFXFactory.CreateImpactRing(transform.position, new Color(1f, 0.9f, 0.5f));

            // Prefer the shared health pipeline (enemies handle their own death).
            if (routeToHealth && _health != null)
            {
                if (stompDamage > 0) _health.TakeDamage(stompDamage);
                else _health.Kill();
                return;
            }

            if (squashTime > 0f) StartCoroutine(SquashAndRemove());
            else Remove();
        }

        private System.Collections.IEnumerator SquashAndRemove()
        {
            Vector3 from = transform.localScale;
            Vector3 to = new Vector3(from.x * 1.4f, from.y * 0.1f, from.z * 1.4f);
            float t = 0f;
            while (t < squashTime)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(from, to, t / squashTime);
                yield return null;
            }
            Remove();
        }

        private void Remove()
        {
            if (destroyOnStomp) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
    }
}

using UnityEngine;
using Platformer.Core;
using Platformer.Player;

namespace Platformer.Gameplay
{
    /// <summary>
    /// A pickup (coin / star). Persists by id so it stays collected across saves,
    /// and re-appears on New Game via the <see cref="GameManager.SessionReset"/>
    /// event. Spins for readability.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Collectible : MonoBehaviour
    {
        [Tooltip("Stable unique id. Auto-generated from position if left empty.")]
        public string id;
        public int value = 1;
        public float spinSpeed = 90f;
        public float bobAmplitude = 0.15f;
        public float bobSpeed = 2f;

        private Vector3 _basePosition;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(id))
                id = $"col_{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.y)}_{Mathf.RoundToInt(transform.position.z)}";

            _basePosition = transform.position;

            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.SessionReset += HandleSessionReset;
                if (gm.IsCollected(id)) gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.SessionReset -= HandleSessionReset;
        }

        private void HandleSessionReset()
        {
            transform.position = _basePosition;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            if (bobAmplitude > 0f)
            {
                Vector3 p = _basePosition;
                p.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
                transform.position = p;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.CollectItem(id, value))
            {
                gameObject.SetActive(false);
            }
        }
    }
}

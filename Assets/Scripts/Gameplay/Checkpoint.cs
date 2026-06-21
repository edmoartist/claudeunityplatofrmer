using UnityEngine;
using Platformer.Core;
using Platformer.Player;

namespace Platformer.Gameplay
{
    /// <summary>
    /// Trigger volume that becomes the player's respawn point when first touched.
    /// Registers its location with the <see cref="GameManager"/> so a saved run
    /// can resolve "last checkpoint" back to a world position.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Stable unique id. Auto-generated from position if left empty.")]
        public string id;
        [Tooltip("Offset from this transform where the player respawns.")]
        public Vector3 spawnOffset = Vector3.zero;
        public Vector3 respawnFacing = Vector3.forward;

        [Header("Visuals")]
        public Color inactiveColor = new Color(0.5f, 0.5f, 0.55f);
        public Color activeColor = new Color(0.3f, 0.8f, 0.4f);

        private Renderer _renderer;
        private bool _active;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(id))
                id = $"cp_{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.z)}";

            _renderer = GetComponentInChildren<Renderer>();
            ApplyColor(inactiveColor);

            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.RegisterCheckpointLocation(id, transform.position + spawnOffset, respawnFacing);
                if (gm.Save != null && gm.Save.lastCheckpointId == id) MarkActive(silent: true);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_active) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            MarkActive(silent: false);
        }

        private void MarkActive(bool silent)
        {
            _active = true;
            ApplyColor(activeColor);
            GameManager.Instance?.ActivateCheckpoint(id, transform.position + spawnOffset, respawnFacing);
        }

        private void ApplyColor(Color c)
        {
            if (_renderer != null) _renderer.material.color = c;
        }
    }
}

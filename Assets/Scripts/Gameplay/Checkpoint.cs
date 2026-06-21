using UnityEngine;
using Platformer.Core;
using Platformer.Player;
using Platformer.Rendering;
using Platformer.World;

namespace Platformer.Gameplay
{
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

            if (!silent)
                VFXFactory.CreateBurst(transform.position + Vector3.up * 1f, activeColor, 16, 0.8f);

            ApplyMaterial();
            GameManager.Instance?.ActivateCheckpoint(id, transform.position + spawnOffset, respawnFacing);
        }

        private void ApplyColor(Color c)
        {
            if (_renderer != null) _renderer.material.color = c;
        }

        private void ApplyMaterial()
        {
            if (_renderer != null)
                _renderer.sharedMaterial = MaterialFactory.CreateEmissive(
                    activeColor, activeColor, 1.2f, 0.6f);
        }
    }
}

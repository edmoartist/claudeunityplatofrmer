using UnityEngine;
using UnityEngine.Events;
using Platformer.Rendering;

namespace Platformer.World
{
    /// <summary>
    /// A floor button / cracked tile that reacts to a ground pound. Depresses
    /// visually and fires <see cref="Pressed"/> so designers can wire it to
    /// doors, platforms, etc.
    /// </summary>
    public class PoundButton : MonoBehaviour, IGroundPoundReactable
    {
        public UnityEvent Pressed;
        public float depressDepth = 0.15f;

        private Vector3 _up;
        private bool _down;

        private void Awake()
        {
            _up = transform.position;
        }

        public void OnGroundPound(GameObject source)
        {
            if (_down) return;
            _down = true;
            transform.position = _up + Vector3.down * depressDepth;
            VFXFactory.CreateImpactRing(transform.position, new Color(0.3f, 0.6f, 1f));
            VFXFactory.CreateDustPuff(transform.position, 1.5f);
            Pressed?.Invoke();
        }
    }
}

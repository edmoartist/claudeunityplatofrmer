using UnityEngine;
using UnityEngine.Events;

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
            Pressed?.Invoke();
        }
    }
}

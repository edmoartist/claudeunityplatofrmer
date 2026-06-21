using UnityEngine;

namespace Platformer.World
{
    /// <summary>
    /// Minimal patrolling target for proving stomp bounces and dive bonks. Walks
    /// back and forth between two points; pair with a <see cref="StompTarget"/>
    /// (auto-added) so the player can bounce off it.
    /// </summary>
    [RequireComponent(typeof(StompTarget))]
    public class SimpleEnemy : MonoBehaviour
    {
        public float patrolDistance = 4f;
        public float speed = 2f;

        private Vector3 _origin;
        private int _dir = 1;

        private void Start()
        {
            _origin = transform.position;
        }

        private void Update()
        {
            transform.position += Vector3.right * (_dir * speed * Time.deltaTime);
            if (Mathf.Abs(transform.position.x - _origin.x) >= patrolDistance)
                _dir = -_dir;
        }
    }
}

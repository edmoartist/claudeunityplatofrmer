using UnityEngine;

namespace Platformer.World
{
    /// <summary>
    /// A physics object the player can pick up and throw. While held it becomes
    /// kinematic and parents to the carrier's hold point; on release it regains
    /// physics and inherits the throw velocity.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        public bool IsHeld { get; private set; }

        private Rigidbody _rb;
        private Transform _originalParent;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void OnGrabbed(Transform holdPoint)
        {
            IsHeld = true;
            _originalParent = transform.parent;
            _rb.isKinematic = true;
            _rb.detectCollisions = false;
            transform.SetParent(holdPoint, worldPositionStays: false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void OnReleased(Vector3 velocity)
        {
            IsHeld = false;
            transform.SetParent(_originalParent, worldPositionStays: true);
            _rb.isKinematic = false;
            _rb.detectCollisions = true;
            _rb.velocity = velocity;
        }
    }
}

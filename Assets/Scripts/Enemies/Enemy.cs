using System.Collections;
using UnityEngine;
using Platformer.Core;
using Platformer.Combat;
using Platformer.Player;
using Platformer.World;
using Platformer.Rendering;

namespace Platformer.Enemies
{
    /// <summary>
    /// A grounded patrol enemy with a compact perception-driven AI:
    /// Patrol → Chase (player seen within range and in line of sight) →
    /// Attack (contact damage on a cooldown) → back to Chase/Patrol when the
    /// player escapes. Moves with a <see cref="CharacterController"/> and gravity.
    ///
    /// It carries <see cref="Health"/> and a <see cref="StompTarget"/>, so the
    /// player can defeat it by stomping or ground-pounding from above; contact
    /// from the side damages the player instead.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public class Enemy : MonoBehaviour
    {
        private enum AIState { Patrol, Chase, Attack, Dead }

        [Header("Movement")]
        public float patrolDistance = 4f;
        public float patrolSpeed = 2f;
        public float chaseSpeed = 4.5f;
        public float gravity = -25f;
        public float turnSpeed = 540f;

        [Header("Perception")]
        public float detectRadius = 8f;
        public float loseRadius = 12f;
        public float attackRange = 1.7f;
        [Tooltip("Layers that block line of sight. Defaults to everything.")]
        public LayerMask sightMask = ~0;

        [Header("Combat")]
        public int attackDamage = 1;
        public float attackCooldown = 1.2f;
        public float knockbackForce = 11f;
        public float knockbackUp = 7f;

        private CharacterController _cc;
        private Health _health;
        private AIState _state = AIState.Patrol;
        private Vector3 _origin;
        private int _patrolDir = 1;
        private float _verticalVel;
        private float _nextAttackTime;
        private PlayerController _player;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _health = GetComponent<Health>();
            _health.Died.AddListener(OnDeath);

            if (GetComponent<StompTarget>() == null)
                gameObject.AddComponent<StompTarget>();
        }

        private void Start()
        {
            _origin = transform.position;
            _player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Only act during active play; otherwise just settle under gravity.
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                Move(Vector3.zero, 0f, dt);
                return;
            }

            if (_state == AIState.Dead) { Move(Vector3.zero, 0f, dt); return; }

            if (_player == null && GameManager.Instance != null) _player = GameManager.Instance.Player;

            Vector3 toPlayer = _player != null ? _player.transform.position - transform.position : Vector3.zero;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = _player != null ? toPlayer.magnitude : Mathf.Infinity;

            switch (_state)
            {
                case AIState.Patrol:
                    Patrol(dt);
                    if (_player != null && dist < detectRadius && CanSeePlayer()) _state = AIState.Chase;
                    break;

                case AIState.Chase:
                    if (_player == null || dist > loseRadius) { _state = AIState.Patrol; break; }
                    if (dist <= attackRange) { _state = AIState.Attack; break; }
                    Move(flat, chaseSpeed, dt);
                    break;

                case AIState.Attack:
                    if (_player == null || dist > attackRange * 1.25f) { _state = AIState.Chase; break; }
                    Move(flat, 0f, dt); // face the player, hold position
                    TryAttack();
                    break;
            }
        }

        private void Patrol(float dt)
        {
            float offset = transform.position.x - _origin.x;
            if (offset > patrolDistance) _patrolDir = -1;
            else if (offset < -patrolDistance) _patrolDir = 1;
            Move(Vector3.right * _patrolDir, patrolSpeed, dt);
        }

        private void Move(Vector3 horizontalDir, float speed, float dt)
        {
            _verticalVel = (_cc.isGrounded && _verticalVel < 0f) ? -2f : _verticalVel + gravity * dt;

            Vector3 velocity = Vector3.zero;
            if (horizontalDir.sqrMagnitude > 0.0001f)
            {
                horizontalDir.y = 0f;
                horizontalDir.Normalize();
                velocity = horizontalDir * speed;

                Quaternion target = Quaternion.LookRotation(horizontalDir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
            }
            velocity.y = _verticalVel;
            _cc.Move(velocity * dt);
        }

        private void TryAttack()
        {
            if (Time.time < _nextAttackTime || _player == null) return;
            if (PlayerIsAbove()) return; // they're stomping us — let the stomp resolve

            var health = _player.GetComponent<Health>();
            if (health != null && health.TakeDamage(attackDamage))
            {
                Vector3 dir = _player.transform.position - transform.position;
                _player.ApplyKnockback(dir, knockbackForce, knockbackUp);
                _nextAttackTime = Time.time + attackCooldown;
            }
        }

        private bool PlayerIsAbove()
        {
            return _player.transform.position.y > transform.position.y + _cc.height * 0.4f;
        }

        private bool CanSeePlayer()
        {
            Vector3 flat = _player.transform.position - transform.position;
            flat.y = 0f;
            Vector3 dir = flat.sqrMagnitude > 0.0001f ? flat.normalized : transform.forward;

            Vector3 eye = transform.position + Vector3.up * 1f + dir * (_cc.radius + 0.15f);
            Vector3 targetPoint = _player.transform.position + Vector3.up * 0.5f;

            if (Physics.Linecast(eye, targetPoint, out RaycastHit hit, sightMask, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() != null;
            return true; // nothing in the way
        }

        private void OnDeath()
        {
            if (_state == AIState.Dead) return;
            _state = AIState.Dead;
            StartCoroutine(DeathSequence());
        }

        private IEnumerator DeathSequence()
        {
            VFXFactory.CreateBurst(transform.position + Vector3.up * 0.5f, new Color(0.85f, 0.3f, 0.3f), 16, 0.7f);
            VFXFactory.CreateDustPuff(transform.position);

            Vector3 from = transform.localScale;
            Vector3 to = new Vector3(from.x * 1.3f, from.y * 0.1f, from.z * 1.3f);
            float t = 0f;
            const float dur = 0.2f;
            while (t < dur)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(from, to, t / dur);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}

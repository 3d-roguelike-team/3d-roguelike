using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Enemies.Fodder
{
    /// <summary>
    /// The Fodder's ranged shot. Flies straight and sweeps a sphere each frame, so it can't tunnel through thin
    /// walls at high speed. It damages the first <see cref="IDamageable"/> it touches and is destroyed on any hit.
    /// Speed, damage, lifetime and radius come from <see cref="FodderDefinition"/> via <see cref="Launch"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FodderProjectile : MonoBehaviour
    {
        [Tooltip("What the projectile collides with: Player and level geometry. Leave Enemy out so it can't hit other enemies.")]
        [SerializeField] private LayerMask _hitMask;

        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _radius;
        private float _destroyTime;
        private Transform _owner;
        private object _source;
        private bool _launched;

        public void Launch(Vector3 direction, float speed, float damage, float lifetime, float radius, Transform owner, object source)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _radius = radius;
            _owner = owner;
            _source = source;
            _destroyTime = Time.time + lifetime;
            _launched = true;
            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

            if (_hitMask.value == 0)
            {
                Debug.LogWarning($"{name}: Hit Mask is empty, so this projectile will never hit anything.", this);
            }
        }

        private void Update()
        {
            if (!_launched)
            {
                return;
            }

            if (Time.time >= _destroyTime)
            {
                Destroy(gameObject);
                return;
            }

            float step = _speed * Time.deltaTime;
            Vector3 position = transform.position;

            if (Physics.SphereCast(position, _radius, _direction, out RaycastHit hit, step, _hitMask, QueryTriggerInteraction.Ignore)
                && !IsOwner(hit.collider))
            {
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && !damageable.IsDead)
                {
                    damageable.TakeDamage(_damage, hit.point, hit.normal, _source);
                }

                Destroy(gameObject);
                return;
            }

            transform.position = position + _direction * step;
        }

        private bool IsOwner(Collider other)
        {
            return _owner != null && other.transform.IsChildOf(_owner);
        }
    }
}

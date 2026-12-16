using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// One cannonball in flight. Created by CannonGun; you never add this by hand.
    ///
    /// It moves itself a step each frame and sweeps a small sphere along that step, so even a fast ball can't
    /// pass through a thin wall or enemy between frames. No Rigidbody, so physics settings can't change how it flies.
    /// On the first thing it touches it tells the cannon to burst there. Normally it then removes itself.
    /// With Ricochet balls it may bounce instead: it bursts (full blast, every item triggers again), then carries on
    /// along its mirrored path. Each bounce counts as a fresh shot, so it gets the full range again.
    /// If it flies its full range without touching anything, it just disappears.
    /// </summary>
    public class CannonBall : MonoBehaviour
    {
        private const int MaxSweepHits = 16;
        private static readonly RaycastHit[] SweepBuffer = new RaycastHit[MaxSweepHits];

        private CannonGun _owner;
        private Vector3 _velocity;
        private float _gravity;
        private float _radius;
        private float _distanceLeft;
        private float _maxDistance;
        private LayerMask _hitMask;
        private Transform _ignoreRoot;
        private float _ricochetChance;
        private int _ricochetsLeft;

        public static CannonBall Launch(CannonGun owner, Vector3 position, Vector3 velocity, float gravity, float radius,
            float maxDistance, LayerMask hitMask, Transform ignoreRoot, GameObject visualPrefab,
            float ricochetChance = 0f, int maxRicochets = 0)
        {
            var go = new GameObject("Cannonball");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));

            var ball = go.AddComponent<CannonBall>();
            ball._owner = owner;
            ball._velocity = velocity;
            ball._gravity = gravity;
            ball._radius = radius;
            ball._distanceLeft = maxDistance;
            ball._maxDistance = maxDistance;
            ball._hitMask = hitMask;
            ball._ignoreRoot = ignoreRoot;
            ball._ricochetChance = Mathf.Clamp01(ricochetChance);
            ball._ricochetsLeft = Mathf.Max(0, maxRicochets);

            if (visualPrefab != null)
            {
                Instantiate(visualPrefab, go.transform, false);
            }
            else
            {
                AddPlaceholderVisual(go.transform, radius);
            }

            // The player may be standing in a wall or an enemy when firing: burst right away in that case.
            ball.CheckStartOverlap();
            return ball;
        }

        private void Update()
        {
            if (_owner == null)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;
            _velocity += Vector3.down * (_gravity * dt);
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance <= 0f)
            {
                return;
            }

            Vector3 direction = step / distance;
            if (TrySweep(transform.position, direction, distance, out RaycastHit hit))
            {
                // Center the burst where the ball's surface touched.
                _owner.Detonate(hit.collider, hit.point);

                if (!TryRicochet(hit, direction))
                {
                    _owner = null;
                    Destroy(gameObject);
                }

                return;
            }

            transform.position += step;
            transform.rotation = Quaternion.LookRotation(direction);
            _distanceLeft -= distance;
            if (_distanceLeft <= 0f)
            {
                Destroy(gameObject);
            }
        }

        // Ricochet balls: each bounce rolls the chance again, up to the hard limit.
        // The ball bounces off whatever it hit (wall, floor or enemy) like a mirror, keeping its speed.
        private bool TryRicochet(RaycastHit hit, Vector3 direction)
        {
            if (_owner == null)
            {
                return false;
            }

            if (_ricochetsLeft <= 0)
            {
                return false;
            }

            if (Random.value >= _ricochetChance)
            {
                return false;
            }

            _ricochetsLeft--;
            // Each bounce is treated like a new shot from that spot, so it gets the full range again.
            _distanceLeft = _maxDistance;
            Vector3 normal = hit.normal.sqrMagnitude > 0.0001f ? hit.normal : -direction;
            _velocity = Vector3.Reflect(_velocity, normal);

            // Start the next leg just off the surface, so it doesn't instantly hit the same thing again.
            transform.position = transform.position + direction * hit.distance + normal * 0.02f;
            if (_velocity.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(_velocity);
            }

            return true;
        }


        private bool TrySweep(Vector3 from, Vector3 direction, float distance, out RaycastHit closest)
        {
            closest = default;
            int count = Physics.SphereCastNonAlloc(from, _radius, direction, SweepBuffer, distance, _hitMask,
                QueryTriggerInteraction.Ignore);

            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = SweepBuffer[i];
                // Never hit the player who fired it.
                if (IsOwnCollider(hit.collider) || hit.distance <= 0f)
                {
                    // distance 0 = already overlapping at the start; CheckStartOverlap handles that case.
                    continue;
                }

                if (hit.distance < best)
                {
                    best = hit.distance;
                    closest = hit;
                    found = true;
                }
            }

            return found;
        }

        private void CheckStartOverlap()
        {
            Collider[] overlaps = Physics.OverlapSphere(transform.position, _radius, _hitMask, QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (!IsOwnCollider(overlap))
                {
                    Burst(overlap, transform.position);
                    return;
                }
            }
        }

        private bool IsOwnCollider(Collider collider)
        {
            return _ignoreRoot != null && collider.transform.IsChildOf(_ignoreRoot);
        }

        private void Burst(Collider struck, Vector3 point)
        {
            if (_owner != null)
            {
                _owner.Detonate(struck, point);
            }

            _owner = null;
            Destroy(gameObject);
        }

        // Shared by every placeholder ball, so firing never creates new materials.
        private static Material _trailMaterial;
        private static MaterialPropertyBlock _darkColor;

        // Stand-in look until a real model exists: a dark sphere (no collider) with a short trail so its path is easy to follow.
        private static void AddPlaceholderVisual(Transform parent, float radius)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Visual";
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(parent, false);
            sphere.transform.localScale = Vector3.one * (radius * 2f);

            if (_darkColor == null)
            {
                var dark = new Color(0.15f, 0.15f, 0.15f);
                _darkColor = new MaterialPropertyBlock();
                _darkColor.SetColor("_BaseColor", dark); // URP
                _darkColor.SetColor("_Color", dark);     // built-in pipeline
            }

            sphere.GetComponent<Renderer>().SetPropertyBlock(_darkColor);

            if (_trailMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }

                if (shader == null)
                {
                    return;
                }

                _trailMaterial = new Material(shader);
            }

            var trail = parent.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trailMaterial;
            trail.time = 0.25f;
            trail.startWidth = radius * 1.5f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.1f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.startColor = new Color(1f, 0.85f, 0.6f, 0.6f);
            trail.endColor = new Color(1f, 0.85f, 0.6f, 0f);
        }
    }
}

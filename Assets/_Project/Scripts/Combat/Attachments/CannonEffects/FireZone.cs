using System.Collections.Generic;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// One burning patch on the floor (Hot balls). Created by HotBallsEffect; you never add this by hand.
    /// Twice a second it damages every enemy standing in it. Enemies that step out stop taking patch damage right
    /// away. It does NOT burn anyone: only the blast itself applies the burn. Removes itself when its time is up.
    /// </summary>
    public class FireZone : MonoBehaviour
    {
        private const float TickInterval = 0.5f;
        private const int MaxTargets = 64;
        // Everything except the Player layer (6), so standing in your own fire patch doesn't hurt you.
        private const int TargetMask = ~(1 << 6);

        private static readonly Collider[] OverlapBuffer = new Collider[MaxTargets];
        private static readonly List<IDamageable> InsideThisTick = new List<IDamageable>(MaxTargets);

        /// <summary>
        /// Turned off by EffectVisuals/FireZoneVisual while it's active, so the orange placeholder disc isn't drawn
        /// under the real fire art. Delete that component and the disc comes back.
        /// </summary>
        public static bool ShowPlaceholderDisc = true;

        // Shared see-through material for the placeholder disc, so patches never create new materials.
        private static Material _placeholderMaterial;

        private AttachmentInventory _inventory;
        private HotBallsEffect _effect;
        private Vector3 _normal;
        private float _radius;
        private float _height;
        private float _damagePerTick;
        private float _endTime;
        private float _nextTick;

        public static FireZone Create(AttachmentInventory inventory, HotBallsEffect effect, Vector3 center,
            Vector3 normal, float radius, float duration, float height, float damagePerSecond, GameObject visualPrefab)
        {
            var go = new GameObject("FirePatch");
            go.transform.SetPositionAndRotation(center, Quaternion.FromToRotation(Vector3.up, normal));

            var zone = go.AddComponent<FireZone>();
            zone._inventory = inventory;
            zone._effect = effect;
            zone._normal = normal;
            zone._radius = radius;
            zone._height = height;
            zone._damagePerTick = damagePerSecond * TickInterval;
            zone._endTime = Time.time + duration;
            zone._nextTick = Time.time; // hurt anyone already standing in it right away

            if (visualPrefab != null)
            {
                GameObject visual = Instantiate(visualPrefab, go.transform, false);
                visual.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            }
            else if (ShowPlaceholderDisc)
            {
                AddPlaceholderVisual(go.transform, radius);
            }

            CombatEffectEvents.RaiseFireZoneStarted(center, normal, radius, duration);
            return zone;
        }

        private void Update()
        {
            if (Time.time >= _endTime || _inventory == null)
            {
                Destroy(gameObject);
                return;
            }

            if (Time.time < _nextTick)
            {
                return;
            }

            _nextTick += TickInterval;
            DamageEveryoneInside();
        }

        private void DamageEveryoneInside()
        {
            Vector3 center = transform.position;
            // A sphere big enough to hold the whole patch cylinder; the exact check is below.
            float searchRadius = Mathf.Sqrt(_radius * _radius + _height * _height);
            int count = Physics.OverlapSphereNonAlloc(center + _normal * (_height * 0.5f), searchRadius, OverlapBuffer,
                TargetMask, QueryTriggerInteraction.Ignore);

            InsideThisTick.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider collider = OverlapBuffer[i];
                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || InsideThisTick.Contains(target) || !IsInside(collider))
                {
                    continue;
                }

                InsideThisTick.Add(target);
            }

            foreach (IDamageable target in InsideThisTick)
            {
                if ((target as Object) == null || target.IsDead)
                {
                    continue;
                }

                var enemy = (Component)target;
                _inventory.DealItemDamage(target, _damagePerTick, enemy.transform.position, _effect.CanKill,
                    DamageSource.Fire);
            }
        }

        // Inside = some part of the enemy's collider is over the patch circle and within its height above the floor.
        private bool IsInside(Collider collider)
        {
            Vector3 center = transform.position;
            Vector3 closest = collider.ClosestPoint(center + _normal * Mathf.Min(0.5f, _height * 0.5f));
            Vector3 offset = closest - center;
            float above = Vector3.Dot(offset, _normal);
            if (above < -0.5f || above > _height)
            {
                return false;
            }

            Vector3 alongFloor = offset - _normal * above;
            return alongFloor.sqrMagnitude <= _radius * _radius;
        }

        private static void AddPlaceholderVisual(Transform parent, float radius)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Visual";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(parent, false);
            // A cylinder is 2 units tall, so 0.01 height = a 2 cm thick disc, lifted so it doesn't flicker with the floor.
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);

            var renderer = disc.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (_placeholderMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    return;
                }

                _placeholderMaterial = new Material(shader);
                // URP Unlit: switch to see-through.
                _placeholderMaterial.SetFloat("_Surface", 1f);
                _placeholderMaterial.SetFloat("_Blend", 0f);
                _placeholderMaterial.SetFloat("_ZWrite", 0f);
                _placeholderMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _placeholderMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _placeholderMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _placeholderMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                _placeholderMaterial.SetColor("_BaseColor", new Color(1f, 0.45f, 0.1f, 0.45f));
            }

            renderer.sharedMaterial = _placeholderMaterial;
        }
    }
}

using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Hot balls (cannon item). Two parts:
    ///   1. Burn: every enemy hit by the blast burns for Burn Duration (default 7.5 damage/s for 5 s, +3.5/s per extra copy).
    ///   2. Fire patch: where the blast touches a FLOOR (flat ground or a ramp, never a wall), a burning patch appears for
    ///      Patch Duration. Its size is wherever the blast sphere met the floor, so it grows with blast-size upgrades.
    ///      Enemies standing in it take Patch damage (default 15/s, +7/s per extra copy) only while inside, and it stops
    ///      the moment they step out. The patch never applies or refreshes the burn; only the blast does. An enemy hit
    ///      by the blast AND standing in the patch takes both, and keeps its burn after leaving the patch.
    /// Burns and patches can kill (turn off Can Kill to stop at 1 health like Envy). Cross eyes ring can crit all of it.
    ///
    /// Floors are found by surface angle, not by tags or layers (the maps have none): anything tilted less than
    /// Max Floor Angle from flat counts as floor.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_HotBalls", menuName = "Roguelike/Combat/Cannon Effects/Hot Balls")]
    public class HotBallsEffect : AttachmentEffect
    {
        [Header("Burn status (damage per second)")]
        [SerializeField] private float _burnAtOneCopy = 7.5f;
        [SerializeField] private float _burnPerExtraCopy = 3.5f;
        [Min(0.1f)] [SerializeField] private float _burnDuration = 5f;

        [Header("Fire patch on the floor (damage per second while standing in it)")]
        [SerializeField] private float _patchAtOneCopy = 15f;
        [SerializeField] private float _patchPerExtraCopy = 7f;
        [Min(0.1f)] [SerializeField] private float _patchDuration = 5f;
        // How tall the patch counts as, above the floor. Enemies whose body is within this height are "standing in it".
        [Min(0.1f)] [SerializeField] private float _patchHeight = 2f;
        // Patches smaller than this (the blast only grazed the floor) aren't made.
        [Min(0f)] [SerializeField] private float _minPatchRadius = 0.3f;

        [Header("Floors")]
        // Surfaces tilted less than this from flat are floors (ramps included). Steeper = wall, no fire.
        [Range(0f, 89f)] [SerializeField] private float _maxFloorAngle = 50f;
        // What counts as ground. Everything by default; enemies and the player are always ignored.
        [SerializeField] private LayerMask _groundMask = ~0;

        [Header("Rules")]
        [SerializeField] private bool _canKill = true;

        [Header("Look (optional)")]
        // Shown on the patch. Build it about 1 unit wide, lying flat (Y up); it gets scaled to the patch.
        // Empty = a plain see-through orange disc.
        [SerializeField] private GameObject _patchVisualPrefab;

        private static readonly RaycastHit[] GroundBuffer = new RaycastHit[16];

        public float BurnDuration => _burnDuration;
        public bool CanKill => _canKill;

        public float BurnDamagePerSecond(int stacks) => Scaled(_burnAtOneCopy, _burnPerExtraCopy, stacks);

        public override void OnCannonHit(AttachmentInventory inventory, in CannonHit hit, int stacks)
        {
            if (hit.Target.IsDead)
            {
                return;
            }

            EnemyAfflictions.GetOrAdd(hit.TargetComponent)
                .ApplyBurn(inventory, BurnDamagePerSecond(stacks), _burnDuration, _canKill);
        }

        public override void OnCannonBlast(AttachmentInventory inventory, Vector3 center, float radius, int stacks)
        {
            if (!TryFindFloor(inventory, center, radius, out Vector3 floorPoint, out Vector3 floorNormal))
            {
                return;
            }

            // The blast is a sphere. Where it meets the floor plane it makes a circle; that circle is the patch.
            float heightAboveFloor = Vector3.Dot(center - floorPoint, floorNormal);
            float patchRadiusSqr = radius * radius - heightAboveFloor * heightAboveFloor;
            if (patchRadiusSqr < _minPatchRadius * _minPatchRadius)
            {
                return;
            }

            // Put the patch center right under the blast, on the floor plane.
            Vector3 patchCenter = center - floorNormal * heightAboveFloor;
            float patchRadius = Mathf.Sqrt(patchRadiusSqr);

            FireZone.Create(inventory, this, patchCenter, floorNormal, patchRadius, _patchDuration, _patchHeight,
                Scaled(_patchAtOneCopy, _patchPerExtraCopy, stacks), _patchVisualPrefab);
        }

        // Looks straight down from the blast for the nearest floor, skipping enemies and the player.
        private bool TryFindFloor(AttachmentInventory inventory, Vector3 center, float radius, out Vector3 point,
            out Vector3 normal)
        {
            point = default;
            normal = Vector3.up;

            // Start slightly above, so a blast that's exactly on the floor still finds it.
            Vector3 origin = center + Vector3.up * 0.25f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, GroundBuffer, radius + 0.25f, _groundMask,
                QueryTriggerInteraction.Ignore);

            Transform player = inventory.transform.root;
            float minUp = Mathf.Cos(_maxFloorAngle * Mathf.Deg2Rad);
            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = GroundBuffer[i];
                if (hit.distance >= best || hit.collider.GetComponentInParent<IDamageable>() != null ||
                    hit.collider.transform.IsChildOf(player))
                {
                    continue;
                }

                best = hit.distance;
                point = hit.point;
                normal = hit.normal;
                found = true;
            }

            // The nearest thing below is too steep (a wall's edge, a pillar's slope): no fire.
            return found && normal.y >= minUp;
        }
    }
}

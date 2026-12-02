using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// One of the shop room's three pillars (DESIGN 6.5). Run puts an item on it; buying from any pillar sinks
    /// all three into the floor. <see cref="ItemAnchor"/> is where the item is shown.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopPillar : MonoBehaviour
    {
        [Tooltip("Where the item for sale sits, on top of the pillar.")]
        [SerializeField] private Transform _itemAnchor;

        [Tooltip("How far the pillar sinks, in meters. At least its height, so it ends up hidden in the floor.")]
        [SerializeField, Min(0f)] private float _sinkDepth = 1.9f;

        [Tooltip("Seconds the pillar takes to sink.")]
        [SerializeField, Min(0.01f)] private float _sinkDuration = 0.8f;

        private Vector3 _raisedPosition;
        private float _sunk;
        private bool _sinking;

        public Transform ItemAnchor => _itemAnchor;

        private void Awake()
        {
            _raisedPosition = transform.localPosition;
            enabled = false;
        }

        /// <summary>Starts sinking into the floor. Its colliders turn off straight away so it can't block anyone.</summary>
        public void Sink()
        {
            if (_sinking)
            {
                return;
            }

            _sinking = true;
            foreach (Collider part in GetComponentsInChildren<Collider>())
            {
                part.enabled = false;
            }

            enabled = true;
        }

        private void Update()
        {
            _sunk = Mathf.MoveTowards(_sunk, 1f, Time.deltaTime / _sinkDuration);
            transform.localPosition = _raisedPosition + Vector3.down * (_sinkDepth * Mathf.SmoothStep(0f, 1f, _sunk));
            if (_sunk >= 1f)
            {
                enabled = false;
            }
        }
    }
}

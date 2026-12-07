using System;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// A blocker for one doorway. Its moving parts slide from their closed position (as placed in the prefab)
    /// by an offset to open, which covers portcullis and sliding doors. An invisible blocker covers the whole
    /// doorway whenever the door is closing or closed, so nothing slips through while it animates.
    /// The room generator places doors and decides when they open.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Door : MonoBehaviour
    {
        [Serializable]
        private struct Part
        {
            [Tooltip("The moving piece. Its position in the prefab is the closed position.")]
            public Transform Transform;

            [Tooltip("How far it moves to open, in its parent's space (meters).")]
            public Vector3 OpenOffset;
        }

        [Tooltip("Without one, the door opens and closes instantly.")]
        [SerializeField] private DoorDefinition _definition;

        [Tooltip("Invisible collider covering the doorway. On while the door is closing or closed.")]
        [SerializeField] private Collider _blocker;

        [SerializeField] private Part[] _parts = Array.Empty<Part>();

        private Vector3[] _closedPositions;
        private float _openAmount;
        private float _target;

        private void Awake()
        {
            _closedPositions = new Vector3[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
            {
                _closedPositions[i] = _parts[i].Transform.localPosition;
            }

            // Doors start closed and only need Update while moving.
            enabled = false;
        }

        public void Open()
        {
            MoveTo(1f);
        }

        public void Close()
        {
            MoveTo(0f);
        }

        private void MoveTo(float target)
        {
            _target = target;
            UpdateBlocker();
            enabled = true;
        }

        private void Update()
        {
            float duration = _definition != null ? _definition.MoveDuration : 0f;
            _openAmount = duration > 0f
                ? Mathf.MoveTowards(_openAmount, _target, Time.deltaTime / duration)
                : _target;

            float eased = Mathf.SmoothStep(0f, 1f, _openAmount);
            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i].Transform.localPosition = _closedPositions[i] + _parts[i].OpenOffset * eased;
            }

            UpdateBlocker();
            if (Mathf.Approximately(_openAmount, _target))
            {
                enabled = false;
            }
        }

        private void UpdateBlocker()
        {
            if (_blocker != null)
            {
                // Closing: solid at once, and the parts just catch up visually. Opening: passable once nearly open.
                _blocker.enabled = _target < 0.5f || _openAmount < 0.9f;
            }
        }
    }
}

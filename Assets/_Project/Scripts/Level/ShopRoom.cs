using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// The shop room's three pillars (DESIGN 6.5, ADR 0004). One purchase per shop: once anything is bought,
    /// every pillar sinks. Run decides what's for sale and handles buying; the exit opening is the generator's job.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Room))]
    public sealed class ShopRoom : MonoBehaviour
    {
        [Tooltip("Filled in automatically from child ShopPillars when the prefab is edited, in the order they appear.")]
        [SerializeField] private ShopPillar[] _pillars = Array.Empty<ShopPillar>();

        public IReadOnlyList<ShopPillar> Pillars => _pillars;

        /// <summary>Sinks every pillar. Called once an item has been bought (hooked up with the shop events, #79).</summary>
        public void SinkPillars()
        {
            foreach (ShopPillar pillar in _pillars)
            {
                if (pillar != null)
                {
                    pillar.Sink();
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _pillars = GetComponentsInChildren<ShopPillar>(true);
        }
#endif
    }
}

using UnityEngine;

namespace Roguelike.Enemies
{
    /// <summary>
    /// Tuning for the floating damage numbers shown over an enemy's head when it loses health.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageNumbers_Default", menuName = "Roguelike/Enemies/Damage Number Definition")]
    public class DamageNumberDefinition : ScriptableObject
    {
        [Header("Timing")]
        [Tooltip("Seconds a number stays on screen before it is gone.")]
        [SerializeField, Min(0.1f)] private float _lifetime = 1.5f;

        [Tooltip("Fraction of the lifetime spent fading out at the end.")]
        [SerializeField, Range(0f, 1f)] private float _fadeFraction = 0.4f;

        [Header("Motion")]
        [Tooltip("How far a number floats up over its life, in world units.")]
        [SerializeField] private float _riseDistance = 1f;

        [Tooltip("Height above the top of the enemy's collider where numbers start.")]
        [SerializeField] private float _heightAboveHead = 0.4f;

        [Tooltip("Random sideways spread so numbers from quick hits don't sit on top of each other.")]
        [SerializeField] private float _sideJitter = 0.35f;

        [Tooltip("Hits closer together than this (seconds) stack upward.")]
        [SerializeField] private float _stackWindow = 0.2f;

        [SerializeField] private float _stackStep = 0.35f;

        [Header("Look")]
        [SerializeField] private float _fontSize = 6f;
        [SerializeField] private Color _color = Color.white;

        [Tooltip("A hit that takes at least this fraction of max health counts as a big hit.")]
        [SerializeField, Range(0f, 1f)] private float _bigHitFraction = 0.25f;

        [SerializeField] private Color _bigHitColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private float _bigHitSizeMultiplier = 1.4f;
        [SerializeField] private Color _outlineColor = new Color(0f, 0f, 0f, 0.85f);

        public float Lifetime => _lifetime;
        public float FadeFraction => _fadeFraction;
        public float RiseDistance => _riseDistance;
        public float HeightAboveHead => _heightAboveHead;
        public float SideJitter => _sideJitter;
        public float StackWindow => _stackWindow;
        public float StackStep => _stackStep;
        public float FontSize => _fontSize;
        public Color Color => _color;
        public float BigHitFraction => _bigHitFraction;
        public Color BigHitColor => _bigHitColor;
        public float BigHitSizeMultiplier => _bigHitSizeMultiplier;
        public Color OutlineColor => _outlineColor;
    }
}

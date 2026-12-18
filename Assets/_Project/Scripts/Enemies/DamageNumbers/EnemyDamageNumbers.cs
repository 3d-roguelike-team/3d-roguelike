using UnityEngine;

namespace Roguelike.Enemies
{
    /// <summary>
    /// Shows a floating number over this enemy's head each time it loses health, Borderlands style.
    /// Works for any enemy with an <see cref="EnemyHealth"/>, including bosses. Shows the damage actually
    /// taken (after shields), so the number always matches the health bar.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyDamageNumbers : MonoBehaviour
    {
        [SerializeField] private DamageNumberDefinition _definition;

        [Tooltip("Optional. Collider whose top is used as the head height. Defaults to the first collider on this enemy.")]
        [SerializeField] private Collider _headCollider;

        private EnemyHealth _health;
        private Camera _camera;
        private float _lastHealth;
        private float _lastHitTime = -10f;
        private int _stackCount;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            if (_headCollider == null)
            {
                _headCollider = GetComponentInChildren<Collider>();
            }
        }

        private void OnEnable()
        {
            _lastHealth = _health.CurrentHealth;
            _health.HealthChanged += OnHealthChanged;
        }

        private void OnDisable()
        {
            _health.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(float current, float max)
        {
            float damage = _lastHealth - current;
            _lastHealth = current;

            if (_definition == null || damage <= 0.001f)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            _stackCount = Time.time - _lastHitTime <= _definition.StackWindow ? _stackCount + 1 : 0;
            _lastHitTime = Time.time;

            Vector3 position = HeadPosition() + Vector3.up * (_definition.HeightAboveHead + _definition.StackStep * _stackCount);
            if (_camera != null)
            {
                position += _camera.transform.right * Random.Range(-_definition.SideJitter, _definition.SideJitter);
            }

            bool bigHit = max > 0f && damage >= max * _definition.BigHitFraction;
            Color color = bigHit ? _definition.BigHitColor : _definition.Color;
            float size = _definition.FontSize * (bigHit ? _definition.BigHitSizeMultiplier : 1f);
            string label = Mathf.CeilToInt(damage).ToString() + (bigHit ? "!" : string.Empty);

            DamageNumberPopup.Spawn(position, label, color, size, _definition.OutlineColor, _definition, _camera);
        }

        private Vector3 HeadPosition()
        {
            if (_headCollider != null)
            {
                Bounds bounds = _headCollider.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            }

            return transform.position + Vector3.up * 2f;
        }
    }
}

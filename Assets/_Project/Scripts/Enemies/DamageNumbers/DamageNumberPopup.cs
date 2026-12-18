using UnityEngine;

namespace Roguelike.Enemies
{
    /// <summary>
    /// One floating damage number: faces the camera, rises, fades out, then destroys itself.
    /// Created by <see cref="EnemyDamageNumbers"/>; not placed in scenes by hand.
    /// Uses Unity's built-in 3D text, so it needs no font asset, canvas or extra package reference.
    /// </summary>
    public class DamageNumberPopup : MonoBehaviour
    {
        // Built-in text is rendered at a high font size and scaled down so it stays sharp.
        private const int RenderFontSize = 96;
        private const float WorldUnitsPerFontPoint = 0.1f / RenderFontSize;

        private static Font _font;

        private TextMesh _text;
        private TextMesh _shadow;
        private Camera _camera;
        private Vector3 _start;
        private float _riseDistance;
        private float _lifetime;
        private float _fadeFraction;
        private float _age;
        private Color _color;
        private Color _shadowColor;

        public static DamageNumberPopup Spawn(Vector3 position, string label, Color color, float fontSize,
            Color outlineColor, DamageNumberDefinition definition, Camera camera)
        {
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var go = new GameObject("DamageNumber");
            go.transform.position = position;

            var popup = go.AddComponent<DamageNumberPopup>();
            float characterSize = fontSize * WorldUnitsPerFontPoint;
            popup._shadow = CreateText(go.transform, "Shadow", label, outlineColor, characterSize,
                new Vector3(characterSize * 2f, -characterSize * 2f, 0.01f), 0);
            popup._text = CreateText(go.transform, "Text", label, color, characterSize, Vector3.zero, 1);
            popup._camera = camera;
            popup._start = position;
            popup._riseDistance = definition.RiseDistance;
            popup._lifetime = definition.Lifetime;
            popup._fadeFraction = definition.FadeFraction;
            popup._color = color;
            popup._shadowColor = outlineColor;
            popup.FaceCamera();
            return popup;
        }

        private static TextMesh CreateText(Transform parent, string name, string label, Color color,
            float characterSize, Vector3 localOffset, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;

            var text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.text = label;
            text.fontSize = RenderFontSize;
            text.characterSize = characterSize;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _font.material;
            renderer.sortingOrder = sortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            float t = _age / _lifetime;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position = _start + Vector3.up * (_riseDistance * t);

            // Quick pop in, then fade out over the last part of the lifetime.
            float pop = t < 0.08f ? Mathf.Lerp(1.4f, 1f, t / 0.08f) : 1f;
            transform.localScale = Vector3.one * pop;

            float fadeStart = 1f - _fadeFraction;
            float alpha = t <= fadeStart || _fadeFraction <= 0f ? 1f : 1f - (t - fadeStart) / _fadeFraction;
            _text.color = WithAlpha(_color, alpha);
            _shadow.color = WithAlpha(_shadowColor, alpha);

            FaceCamera();
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private void FaceCamera()
        {
            if (_camera != null)
            {
                transform.rotation = _camera.transform.rotation;
            }
        }
    }
}

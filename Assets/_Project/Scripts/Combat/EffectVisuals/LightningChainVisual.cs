using System.Collections.Generic;
using Roguelike.Combat.Attachments;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Lightning bolt: a crackling pixel-art chain from enemy to enemy each time lightning jumps,
    /// plus a bolt from the sky onto the first enemy.
    ///
    /// The chain is a Line Renderer that repeats the Frames texture along its length, so any length looks right.
    /// To swap the art: draw a horizontal strip that tiles left-to-right (e.g. 32x8 px), import it with
    /// Filter Mode = Point, Wrap Mode = Repeat, Compression = None, and drop it into Frames.
    /// Several frames are cycled for a crackle. Or set your own Material Override.
    /// Delete this component to remove the visual.
    /// </summary>
    public class LightningChainVisual : MonoBehaviour
    {
        [Header("Art")]
        [Tooltip("Tiling chain textures. Cycled through for a crackle effect.")]
        [SerializeField] private Texture2D[] _frames;
        [Tooltip("Optional. If empty, uses Sprites/Default (works in Built-in and URP).")]
        [SerializeField] private Material _materialOverride;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private float _framesPerSecond = 20f;

        [Header("Shape (Unity units)")]
        [SerializeField] private float _width = 0.3f;
        [Tooltip("How much world length one repeat of the texture covers (one zigzag segment). Match the art's shape: 32x8 px at width 0.3 = 1.2.")]
        [SerializeField] private float _tileLength = 1.2f;
        [Tooltip("Lightning is raised by this much, since enemy positions are usually at their feet.")]
        [SerializeField] private float _heightOffset = 1f;
        [Tooltip("How far the zigzag points wander sideways. 0 = straight line.")]
        [SerializeField] private float _jaggedness = 0.25f;

        [Header("Timing")]
        [SerializeField] private float _duration = 0.35f;

        [Header("Strike from the sky (first hit)")]
        [Tooltip("0 turns the sky bolt off.")]
        [SerializeField] private float _strikeHeight = 6f;

        private const int MaxPoints = 64;

        private class Bolt
        {
            public LineRenderer Line;
            public Vector3 From;
            public Vector3 To;
            public float StartTime;
            public int LastFrame = -1;
            public bool Active;
        }

        private readonly List<Bolt> _bolts = new List<Bolt>();
        private readonly Vector3[] _points = new Vector3[MaxPoints];
        private MaterialPropertyBlock _properties;
        private Material _material;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            _material = _materialOverride != null ? _materialOverride : new Material(Shader.Find("Sprites/Default"));

            if (_frames != null)
            {
                foreach (Texture2D frame in _frames)
                {
                    if (frame != null)
                    {
                        // Keeps pixels crisp and lets the chain repeat, even if the import settings were missed.
                        frame.filterMode = FilterMode.Point;
                        frame.wrapMode = TextureWrapMode.Repeat;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (_materialOverride == null && _material != null)
            {
                Destroy(_material);
            }
        }

        private void OnEnable()
        {
            CombatEffectEvents.LightningStruck += OnStruck;
            CombatEffectEvents.LightningJumped += OnJumped;
        }

        private void OnDisable()
        {
            CombatEffectEvents.LightningStruck -= OnStruck;
            CombatEffectEvents.LightningJumped -= OnJumped;
        }

        private void OnStruck(Vector3 position)
        {
            if (_strikeHeight <= 0f)
            {
                return;
            }

            Vector3 target = position + Vector3.up * _heightOffset;
            Vector2 drift = Random.insideUnitCircle * 1.5f;
            Vector3 sky = target + new Vector3(drift.x, _strikeHeight, drift.y);
            Spawn(sky, target);
        }

        private void OnJumped(Vector3 from, Vector3 to)
        {
            Vector3 lift = Vector3.up * _heightOffset;
            Spawn(from + lift, to + lift);
        }

        private void Spawn(Vector3 from, Vector3 to)
        {
            Bolt bolt = GetFreeBolt();
            bolt.From = from;
            bolt.To = to;
            bolt.StartTime = Time.time;
            bolt.LastFrame = -1;
            bolt.Active = true;
            bolt.Line.gameObject.SetActive(true);
            UpdateBolt(bolt);
        }

        private void Update()
        {
            foreach (Bolt bolt in _bolts)
            {
                if (bolt.Active)
                {
                    UpdateBolt(bolt);
                }
            }
        }

        private void UpdateBolt(Bolt bolt)
        {
            float age = Time.time - bolt.StartTime;
            if (age >= _duration)
            {
                bolt.Active = false;
                bolt.Line.gameObject.SetActive(false);
                return;
            }

            // Fade out over the bolt's life.
            Color color = _color;
            color.a *= 1f - age / _duration;
            bolt.Line.startColor = color;
            bolt.Line.endColor = color;

            // New frame: new texture and a new zigzag, so the chain crackles.
            int frame = Mathf.FloorToInt(age * _framesPerSecond);
            if (frame == bolt.LastFrame)
            {
                return;
            }

            bolt.LastFrame = frame;
            SetZigzag(bolt);

            bolt.Line.GetPropertyBlock(_properties);
            if (_frames != null && _frames.Length > 0 && _frames[frame % _frames.Length] != null)
            {
                _properties.SetTexture(MainTexId, _frames[frame % _frames.Length]);
            }
            bolt.Line.SetPropertyBlock(_properties);
        }

        private void SetZigzag(Bolt bolt)
        {
            Vector3 delta = bolt.To - bolt.From;
            float length = delta.magnitude;
            int count = Mathf.Clamp(Mathf.CeilToInt(length / Mathf.Max(0.05f, _tileLength)) + 1, 2, MaxPoints);

            // Zigzag sideways as seen from the camera, so the wiggle is always visible.
            Camera camera = Camera.main;
            Vector3 viewDirection = camera != null ? camera.transform.forward : Vector3.forward;
            Vector3 side = Vector3.Cross(delta, viewDirection);
            side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 point = bolt.From + delta * t;
                bool isEnd = i == 0 || i == count - 1;
                _points[i] = isEnd ? point : point + side * Random.Range(-_jaggedness, _jaggedness);
            }

            bolt.Line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                bolt.Line.SetPosition(i, _points[i]);
            }
        }

        private Bolt GetFreeBolt()
        {
            foreach (Bolt existing in _bolts)
            {
                if (!existing.Active)
                {
                    return existing;
                }
            }

            var go = new GameObject("LightningBolt");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            // One texture repeat per zigzag segment. Works with any shader, no tiling setup needed.
            line.textureMode = LineTextureMode.RepeatPerSegment;
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            line.widthMultiplier = _width;
            line.sharedMaterial = _material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            var bolt = new Bolt { Line = line };
            _bolts.Add(bolt);
            return bolt;
        }
    }
}

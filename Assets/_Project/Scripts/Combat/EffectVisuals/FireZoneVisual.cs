using System.Collections.Generic;
using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Hot balls ground fire: one solid burning patch drawn flat on the floor, exactly the size of the real fire
    /// patch, with small pixel flames standing around its rim (tall at the back, low at the front, so the patch
    /// stays visible) and a few embers.
    ///
    /// The art is drawn in code at a fixed Pixels Per Unit, so the rim and flames keep the same pixel size on any
    /// patch: a bigger fire is just a bigger patch with more flames. Colors are in the Inspector.
    /// To use real art instead, put a prefab in Prefab Override (built 1 unit wide; it's scaled to the patch).
    /// Delete this component to remove the visual (the orange placeholder disc comes back).
    /// </summary>
    public class FireZoneVisual : MonoBehaviour
    {
        [Tooltip("If set, this prefab is shown instead of the drawn patch. Build it 1 unit wide, lying flat.")]
        [SerializeField] private GameObject _prefabOverride;

        [Header("Size and timing")]
        [Tooltip("Art pixels per Unity unit. Higher = smaller pixels.")]
        [SerializeField] private float _pixelsPerUnit = 16f;
        [SerializeField] private float _framesPerSecond = 8f;
        [Tooltip("Lifts the patch off the floor so it doesn't flicker with it.")]
        [SerializeField] private float _floorOffset = 0.03f;

        [Header("Flames")]
        [Tooltip("Pixels between flames around the rim.")]
        [SerializeField] private float _flameSpacingPixels = 4.5f;
        [Tooltip("Multiplies every flame's height.")]
        [SerializeField] private float _flameHeightScale = 0.85f;
        [SerializeField] private int _embers = 4;

        [Header("Colors")]
        [SerializeField] private Color _outline = new Color32(222, 72, 38, 255);
        [SerializeField] private Color _rim = new Color32(252, 178, 58, 255);
        [SerializeField] private Color _rimHot = new Color32(255, 226, 110, 255);
        [SerializeField] private Color _body = new Color32(198, 70, 44, 255);
        [SerializeField] private Color _bodyLight = new Color32(222, 104, 56, 255);
        [SerializeField] private Color _core = new Color32(232, 112, 56, 255);
        [SerializeField] private Color _coreHot = new Color32(246, 146, 66, 255);
        [SerializeField] private Color _flameBase = new Color32(255, 232, 140, 255);
        [SerializeField] private Color _flameLow = new Color32(253, 190, 80, 255);
        [SerializeField] private Color _flameHigh = new Color32(243, 130, 56, 255);
        [SerializeField] private Color _flameTip = new Color32(222, 76, 42, 255);

        private const int Frames = 4;
        private const int MaxFlameHeight = 16;
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int[] Flicker = { 0, 2, 1, -1 };

        private class Patch
        {
            public GameObject Root;
            public Renderer Ground;
            public Texture2D[] GroundFrames;
            public Vector3 Center;
            public Vector3 Normal;
            public float RadiusPixels;
            public float EndTime;
            public float StartTime;
            public int LastFrame = -1;
            public Renderer[] Flames;
            public float[] FlameAngles;
            public int[] FlameExtra;
            public Renderer[] Embers;
            public Vector3[] EmberStarts;
        }

        private readonly List<Patch> _patches = new List<Patch>();
        private readonly Dictionary<int, Texture2D[]> _groundCache = new Dictionary<int, Texture2D[]>();
        private readonly Texture2D[] _flameTextures = new Texture2D[MaxFlameHeight + 1];
        private Texture2D _emberTexture;
        private Material _material;
        private MaterialPropertyBlock _properties;

        private void OnEnable()
        {
            CombatEffectEvents.FireZoneStarted += OnFireZoneStarted;
            FireZone.ShowPlaceholderDisc = false;
        }

        private void OnDisable()
        {
            CombatEffectEvents.FireZoneStarted -= OnFireZoneStarted;
            FireZone.ShowPlaceholderDisc = true;
            foreach (Patch patch in _patches)
            {
                if (patch.Root != null)
                {
                    Destroy(patch.Root);
                }
            }

            _patches.Clear();
        }

        private void OnDestroy()
        {
            foreach (Texture2D[] frames in _groundCache.Values)
            {
                foreach (Texture2D texture in frames)
                {
                    Destroy(texture);
                }
            }

            foreach (Texture2D texture in _flameTextures)
            {
                if (texture != null)
                {
                    Destroy(texture);
                }
            }

            if (_emberTexture != null)
            {
                Destroy(_emberTexture);
            }

            if (_material != null)
            {
                Destroy(_material);
            }
        }

        private void OnFireZoneStarted(Vector3 center, Vector3 normal, float radius, float duration)
        {
            if (radius <= 0f || duration <= 0f)
            {
                return;
            }

            Quaternion flat = Quaternion.LookRotation(normal);   // a Quad's face points along its Z axis
            var root = new GameObject("FirePatchVisual");
            root.transform.position = center + normal * _floorOffset;

            if (_prefabOverride != null)
            {
                GameObject visual = Instantiate(_prefabOverride, root.transform, false);
                visual.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
                visual.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
                Destroy(root, duration);
                return;
            }

            EnsureShared();
            var patch = new Patch
            {
                Root = root,
                Center = root.transform.position,
                Normal = normal,
                RadiusPixels = Mathf.Max(4f, radius * _pixelsPerUnit),
                StartTime = Time.time,
                EndTime = Time.time + duration,
            };

            int radiusPixels = Mathf.RoundToInt(patch.RadiusPixels);
            if (!_groundCache.TryGetValue(radiusPixels, out patch.GroundFrames))
            {
                patch.GroundFrames = DrawGround(radiusPixels);
                _groundCache[radiusPixels] = patch.GroundFrames;
            }

            // Ground: one quad lying on the floor, covering exactly the patch circle.
            patch.Ground = CreateQuad("Ground", root.transform);
            float textureUnits = patch.GroundFrames[0].width / _pixelsPerUnit;
            patch.Ground.transform.rotation = flat;
            patch.Ground.transform.localScale = new Vector3(textureUnits, textureUnits, 1f);

            // Flames: one every few pixels around the rim, so a bigger patch gets more of them.
            var rng = new System.Random(radiusPixels * 31 + _patches.Count);
            int count = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * patch.RadiusPixels / _flameSpacingPixels));
            patch.Flames = new Renderer[count];
            patch.FlameAngles = new float[count];
            patch.FlameExtra = new int[count];
            for (int i = 0; i < count; i++)
            {
                patch.FlameAngles[i] = i * 2f * Mathf.PI / count;
                patch.FlameExtra[i] = rng.Next(0, 5);
                patch.Flames[i] = CreateQuad("Flame", root.transform);
            }

            patch.Embers = new Renderer[_embers];
            patch.EmberStarts = new Vector3[_embers];
            for (int i = 0; i < _embers; i++)
            {
                patch.Embers[i] = CreateQuad("Ember", root.transform);
                patch.Embers[i].transform.localScale = Vector3.one / _pixelsPerUnit;
                SetTexture(patch.Embers[i], _emberTexture);
                float angle = (float)rng.NextDouble() * 2f * Mathf.PI;
                float distance = (float)rng.NextDouble() * radius * 0.9f;
                patch.EmberStarts[i] = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            }

            _patches.Add(patch);
            UpdatePatch(patch, true);
        }

        private void LateUpdate()
        {
            for (int i = _patches.Count - 1; i >= 0; i--)
            {
                Patch patch = _patches[i];
                if (patch.Root == null || Time.time >= patch.EndTime)
                {
                    if (patch.Root != null)
                    {
                        Destroy(patch.Root);
                    }

                    _patches.RemoveAt(i);
                    continue;
                }

                UpdatePatch(patch, false);
            }
        }

        private void UpdatePatch(Patch patch, bool force)
        {
            Camera camera = Camera.main;
            Vector3 cameraForward = camera != null ? camera.transform.forward : Vector3.forward;
            Vector3 flatForward = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            flatForward = flatForward.sqrMagnitude > 0.0001f ? flatForward.normalized : Vector3.forward;
            Quaternion facing = Quaternion.LookRotation(flatForward);   // upright, facing the camera

            float elapsed = Time.time - patch.StartTime;
            int frame = Mathf.FloorToInt(elapsed * _framesPerSecond);
            bool newFrame = force || frame != patch.LastFrame;
            patch.LastFrame = frame;

            if (newFrame)
            {
                SetTexture(patch.Ground, patch.GroundFrames[frame % Frames]);
            }

            // Rim directions on the floor plane.
            Vector3 axisA = Vector3.Cross(patch.Normal, Vector3.forward);
            if (axisA.sqrMagnitude < 0.001f)
            {
                axisA = Vector3.Cross(patch.Normal, Vector3.right);
            }

            axisA.Normalize();
            Vector3 axisB = Vector3.Cross(patch.Normal, axisA);
            float radiusUnits = (patch.RadiusPixels - 1f) / _pixelsPerUnit;

            for (int i = 0; i < patch.Flames.Length; i++)
            {
                float angle = patch.FlameAngles[i];
                Vector3 direction = axisA * Mathf.Cos(angle) + axisB * Mathf.Sin(angle);
                Renderer flame = patch.Flames[i];

                // Far side of the patch (from the camera) = tall flames, near side = low, so the patch stays visible.
                float back = Vector3.Dot(Vector3.ProjectOnPlane(direction, Vector3.up).normalized, flatForward);
                int baseHeight = Mathf.FloorToInt(1f + 8f * Mathf.Pow(Mathf.Max(0f, back), 0.7f))
                                 + (back > -0.3f ? patch.FlameExtra[i] : 0);
                int flicker = Flicker[(i + frame) % 4] + ((i * 7 + frame) % 9 == 0 ? 2 : 0);
                int height = Mathf.Clamp(Mathf.RoundToInt((baseHeight + flicker) * _flameHeightScale), 1, MaxFlameHeight);

                Transform t = flame.transform;
                t.rotation = facing;
                t.localScale = new Vector3(3f / _pixelsPerUnit, height / _pixelsPerUnit, 1f);
                // Bottom of the flame sits on the rim.
                t.position = patch.Center + direction * radiusUnits + Vector3.up * (height * 0.5f / _pixelsPerUnit);
                if (newFrame)
                {
                    SetTexture(flame, _flameTextures[height]);
                }
            }

            // Embers drift up over the patch and loop.
            float rise = 14f / _pixelsPerUnit;
            for (int i = 0; i < patch.Embers.Length; i++)
            {
                float t = Mathf.Repeat(elapsed * 0.6f + i / (float)Mathf.Max(1, patch.Embers.Length), 1f);
                Transform ember = patch.Embers[i].transform;
                ember.rotation = facing;
                ember.position = patch.Center + patch.EmberStarts[i] + Vector3.up * (4f / _pixelsPerUnit + rise * t);
            }
        }

        // ---------- Drawing ----------

        private void EnsureShared()
        {
            if (_material == null)
            {
                _material = new Material(Shader.Find("Sprites/Default"));
                _properties = new MaterialPropertyBlock();
            }

            if (_flameTextures[1] == null)
            {
                for (int h = 1; h <= MaxFlameHeight; h++)
                {
                    _flameTextures[h] = DrawFlame(h);
                }

                _emberTexture = NewTexture(1, 1);
                _emberTexture.SetPixel(0, 0, _flameHigh);
                _emberTexture.Apply();
            }
        }

        private Texture2D[] DrawGround(int radiusPixels)
        {
            int size = radiusPixels * 2 + 2;
            float center = size / 2f - 0.5f;
            var rng = new System.Random(radiusPixels);
            const int BlobCount = 7;
            var blobs = new Vector4[BlobCount];
            for (int i = 0; i < BlobCount; i++)
            {
                blobs[i] = new Vector4((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f,
                    0.18f + (float)rng.NextDouble() * 0.17f, (float)rng.NextDouble() * 6.28f);
            }

            var frames = new Texture2D[Frames];
            var pixels = new Color32[size * size];
            for (int f = 0; f < Frames; f++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - center) / radiusPixels;
                        float dy = (y - center) / radiusPixels;
                        float e = Mathf.Sqrt(dx * dx + dy * dy);
                        Color color = Color.clear;
                        if (e < 1f)
                        {
                            float edge = (1f - e) * radiusPixels;   // pixels from the edge
                            if (edge < 1f || (edge >= 3f && edge < 4f))
                            {
                                color = _outline;
                            }
                            else if (edge < 3f)
                            {
                                color = (x + f) % 7 == 0 ? _rimHot : _rim;
                            }
                            else
                            {
                                color = _body;
                                foreach (Vector4 blob in blobs)
                                {
                                    float mx = blob.x * 0.7f + 0.12f * Mathf.Sin(blob.w + f * 1.5708f);
                                    float my = blob.y * 0.7f + 0.12f * Mathf.Cos(blob.w + f * 1.5708f);
                                    if ((dx - mx) * (dx - mx) + (dy - my) * (dy - my) < blob.z * blob.z)
                                    {
                                        color = _bodyLight;
                                    }
                                }

                                if (e < 0.55f)
                                {
                                    color = e < 0.3f ? _coreHot : _core;
                                }
                            }
                        }

                        pixels[y * size + x] = color;
                    }
                }

                Texture2D texture = NewTexture(size, size);
                texture.SetPixels32(pixels);
                texture.Apply();
                frames[f] = texture;
            }

            return frames;
        }

        // A 3 px wide flame tongue: pale at the bottom to red at the tip, narrowing as it goes up.
        private Texture2D DrawFlame(int height)
        {
            Texture2D texture = NewTexture(3, height);
            for (int k = 0; k < height; k++)
            {
                float u = k / (float)height;
                Color color = u < 0.3f ? _flameBase : u < 0.55f ? _flameLow : u < 0.8f ? _flameHigh : _flameTip;
                int width = u < 0.35f ? 3 : u < 0.7f ? 2 : 1;
                for (int x = 0; x < 3; x++)
                {
                    bool filled = width == 3 || (width == 2 && x <= 1) || (width == 1 && x == 1);
                    texture.SetPixel(x, k, filled ? color : Color.clear);
                }
            }

            texture.Apply();
            return texture;
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
        }

        private Renderer CreateQuad(string name, Transform parent)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            var renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void SetTexture(Renderer renderer, Texture2D texture)
        {
            renderer.GetPropertyBlock(_properties);
            _properties.SetTexture(MainTexId, texture);
            renderer.SetPropertyBlock(_properties);
        }
    }
}

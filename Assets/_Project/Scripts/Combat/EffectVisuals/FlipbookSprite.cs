using System;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// One pooled effect instance: plays a SpriteEffectLook at a spot, or stuck to an enemy, then hides itself.
    /// Visual components create and reuse these. You never add this by hand.
    /// </summary>
    public class FlipbookSprite : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private SpriteEffectLook _look;
        private GameObject _prefabInstance;
        private ParticleSystem[] _particles;

        private float _startTime;
        private float _endTime;
        private bool _loop;
        private Transform _follow;
        private bool _isFollowing;
        private Vector3 _followOffset;
        private Action<FlipbookSprite> _finished;
        private Vector3 _basePosition;

        public bool IsPlaying => gameObject.activeSelf;

        public static FlipbookSprite Create(Transform parent, SpriteEffectLook look, Action<FlipbookSprite> finished)
        {
            var go = new GameObject("EffectSprite");
            go.transform.SetParent(parent, false);
            var sprite = go.AddComponent<FlipbookSprite>();
            sprite._look = look;
            sprite._finished = finished;

            if (look.PrefabOverride != null)
            {
                sprite._prefabInstance = Instantiate(look.PrefabOverride, go.transform, false);
                sprite._particles = sprite._prefabInstance.GetComponentsInChildren<ParticleSystem>(true);
            }
            else
            {
                sprite._renderer = go.AddComponent<SpriteRenderer>();
                sprite._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sprite._renderer.receiveShadows = false;
            }

            go.SetActive(false);
            return sprite;
        }

        /// <param name="sizeMultiplier">Multiplies the look's World Size (for example, bigger explosions).</param>
        /// <param name="loop">Loop the frames until lifetime runs out (or forever if lifetime is infinity).</param>
        /// <param name="follow">Optional enemy to stick to. The effect ends when it's destroyed or disabled.</param>
        public void Play(Vector3 position, float sizeMultiplier, Color tint, bool loop, float lifetime,
            Transform follow = null, Vector3 followOffset = default)
        {
            _startTime = Time.time;
            _endTime = Time.time + lifetime;
            _loop = loop;
            _follow = follow;
            _isFollowing = follow != null;
            _followOffset = followOffset;

            _basePosition = _isFollowing ? follow.position + followOffset : position;
            PlaceInFrontOfEnemy();

            float size = _look.WorldSize * sizeMultiplier;
            if (_renderer != null)
            {
                _renderer.color = tint;
                _renderer.sprite = _look.HasFrames ? _look.Frames[0] : null;
                float spriteSize = _renderer.sprite != null
                    ? Mathf.Max(_renderer.sprite.bounds.size.x, _renderer.sprite.bounds.size.y)
                    : 1f;
                transform.localScale = Vector3.one * (size / Mathf.Max(0.0001f, spriteSize));
            }
            else
            {
                transform.localScale = Vector3.one * size;
            }

            gameObject.SetActive(true);
            FaceCamera();

            if (_particles != null)
            {
                foreach (ParticleSystem particles in _particles)
                {
                    particles.Clear(false);
                    particles.Play(false);
                }
            }
        }

        /// <summary>Keeps a looping effect alive for longer (used when poison is refreshed).</summary>
        public void ExtendTo(float lifetimeFromNow)
        {
            _endTime = Mathf.Max(_endTime, Time.time + lifetimeFromNow);
        }

        public void Stop()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            gameObject.SetActive(false);
            _follow = null;
            _finished?.Invoke(this);
        }

        private void LateUpdate()
        {
            if (Time.time >= _endTime)
            {
                Stop();
                return;
            }

            if (_isFollowing)
            {
                // "== null" also catches enemies that Unity already destroyed.
                if (_follow == null || !_follow.gameObject.activeInHierarchy)
                {
                    Stop();
                    return;
                }

                _basePosition = _follow.position + _followOffset;
            }

            PlaceInFrontOfEnemy();

            if (_renderer != null && _look.HasFrames)
            {
                float elapsed = Time.time - _startTime;
                int frame = _loop
                    ? Mathf.FloorToInt(elapsed * _look.FramesPerSecond) % _look.Frames.Length
                    : _look.GetOneShotFrame(elapsed);
                _renderer.sprite = _look.Frames[frame];
            }

            FaceCamera();
        }

        private void PlaceInFrontOfEnemy()
        {
            Camera camera = Camera.main;
            if (camera == null || _look.TowardCamera <= 0f)
            {
                transform.position = _basePosition;
                return;
            }

            Vector3 toCamera = camera.transform.position - _basePosition;
            float distance = toCamera.magnitude;
            // Never push it past the camera when the player is right up against the enemy.
            float push = Mathf.Min(_look.TowardCamera, distance * 0.5f);
            transform.position = distance > 0.0001f ? _basePosition + toCamera / distance * push : _basePosition;
        }

        private void FaceCamera()
        {
            if (!_look.FaceCamera)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                transform.rotation = camera.transform.rotation;
            }
        }
    }
}

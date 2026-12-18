using UnityEngine;
using UnityEngine.Audio;

namespace Roguelike.Combat
{
    /// <summary>
    /// Plays a weapon's fire sound (from its WeaponDefinition) every shot. Shots overlap, so a fast crossbow layers
    /// its sounds instead of restarting one. Put it on the same object as a CrossbowGun or CannonGun.
    /// The cannon sounds when the ball actually leaves (after Launch Delay), so it lines up with the Shoot animation.
    /// Sounds are 2D, because the weapon is at the player's camera.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponFireAudio : MonoBehaviour
    {
        [Tooltip("Shots are spread over this many audio sources. Each shot gets its own pitch, and changing a source's " +
                 "pitch also bends sounds still ringing on it, so more sources keep overlapping shots clean.")]
        [SerializeField, Range(1, 16)] private int _sources = 4;

        [Tooltip("Optional mixer group (e.g. SFX), for a volume setting later.")]
        [SerializeField] private AudioMixerGroup _output;

        private CrossbowGun _crossbow;
        private CannonGun _cannon;
        private AudioSource[] _audioSources;
        private int _nextSource;

        private void Awake()
        {
            _crossbow = GetComponent<CrossbowGun>();
            _cannon = GetComponent<CannonGun>();

            if (_crossbow == null && _cannon == null)
            {
                Debug.LogError($"{name}: WeaponFireAudio needs a CrossbowGun or CannonGun on the same object.", this);
                enabled = false;
                return;
            }

            _audioSources = new AudioSource[_sources];
            for (int i = 0; i < _audioSources.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.outputAudioMixerGroup = _output;
                _audioSources[i] = source;
            }
        }

        private void OnEnable()
        {
            if (_crossbow != null)
            {
                _crossbow.Fired += PlayFireSound;
            }

            if (_cannon != null)
            {
                _cannon.BallLaunched += PlayFireSound;
            }
        }

        private void OnDisable()
        {
            if (_crossbow != null)
            {
                _crossbow.Fired -= PlayFireSound;
            }

            if (_cannon != null)
            {
                _cannon.BallLaunched -= PlayFireSound;
            }
        }

        private void PlayFireSound()
        {
            WeaponDefinition definition = _crossbow != null ? _crossbow.Definition : _cannon.Definition;
            if (definition == null || definition.FireSound == null)
            {
                return;
            }

            AudioSource source = _audioSources[_nextSource];
            _nextSource = (_nextSource + 1) % _audioSources.Length;

            float variation = definition.FirePitchVariation;
            source.pitch = 1f + Random.Range(-variation, variation);

            // PlayOneShot doesn't stop what's already playing, so rapid shots stack.
            source.PlayOneShot(definition.FireSound, definition.FireVolume);
        }
    }
}

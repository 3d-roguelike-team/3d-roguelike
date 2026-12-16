using System;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// What one effect looks like. Everything a teammate needs to swap is here, in the Inspector:
    /// - Quick swap: drop new frames into Frames (pixel art: import as Sprite, Filter Mode = Point, Compression = None).
    /// - Full swap: put any prefab (particles, mesh, animated sprite) in Prefab Override. The frames are then ignored.
    /// </summary>
    [Serializable]
    public class SpriteEffectLook
    {
        [Tooltip("If set, this prefab is shown instead of the frames below. Build it about 1 unit big; it gets scaled to World Size.")]
        public GameObject PrefabOverride;

        [Tooltip("Animation frames, played in order.")]
        public Sprite[] Frames;

        [Min(0.1f)] public float FramesPerSecond = 12f;

        [Tooltip("How big it looks, in Unity units (the larger side of the sprite).")]
        [Min(0.01f)] public float WorldSize = 1f;

        public Color Tint = Color.white;

        [Tooltip("Moves the effect this far toward the camera so it draws in front of the enemy's sprite instead of inside it.")]
        [Min(0f)] public float TowardCamera = 0.5f;

        [Tooltip("Turn to face the camera every frame (right for flat pixel sprites).")]
        public bool FaceCamera = true;

        [Tooltip("Prefab Override only: how long one-shot effects stay before being hidden, in seconds.")]
        [Min(0.05f)] public float PrefabLifetime = 1f;

        [Tooltip("One-shot effects only: pause on this frame (counting from 0) for Hold Seconds, so it's easy to see. -1 = no pause.")]
        public int HoldFrame = -1;
        [Min(0f)] public float HoldSeconds = 0f;

        public bool HasFrames => Frames != null && Frames.Length > 0;

        public bool HasHold => HasFrames && HoldFrame >= 0 && HoldFrame < Frames.Length && HoldSeconds > 0f;

        /// <summary>How long one pass through the frames takes, including any hold.</summary>
        public float OneShotDuration => PrefabOverride != null
            ? PrefabLifetime
            : (HasFrames ? Frames.Length / FramesPerSecond + (HasHold ? HoldSeconds : 0f) : 0.1f);

        /// <summary>Which frame to show this long after a one-shot effect started (no looping).</summary>
        public int GetOneShotFrame(float elapsed)
        {
            if (HasHold)
            {
                float holdStart = (HoldFrame + 1) / FramesPerSecond;
                if (elapsed >= holdStart)
                {
                    if (elapsed < holdStart + HoldSeconds)
                    {
                        return HoldFrame;
                    }

                    elapsed -= HoldSeconds;
                }
            }

            return Mathf.Min(Mathf.FloorToInt(elapsed * FramesPerSecond), Frames.Length - 1);
        }
    }
}

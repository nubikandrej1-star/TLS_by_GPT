using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TLS.Graphics
{
    /// <summary>
    /// Generates and draws the low-resolution darkness mask used by the
    /// player flashlight. Light-blocking rectangles cast hard-edged 2D shadows.
    /// </summary>
    public sealed class LightingEngine : IDisposable
    {
        private readonly Texture2D _mask;
        private readonly Color[] _maskPixels;

        public double LastGenerationMilliseconds { get; private set; }
        public int PixelsProcessed { get; private set; }

        public LightingEngine(GraphicsDevice graphicsDevice, int maskWidth, int maskHeight)
        {
            if (maskWidth <= 0) throw new ArgumentOutOfRangeException(nameof(maskWidth));
            if (maskHeight <= 0) throw new ArgumentOutOfRangeException(nameof(maskHeight));

            _mask = new Texture2D(graphicsDevice, maskWidth, maskHeight, false, SurfaceFormat.Color);
            _maskPixels = new Color[maskWidth * maskHeight];

            for (int i = 0; i < _maskPixels.Length; i++)
                _maskPixels[i] = new Color(3, 7, 13, 224);

            _mask.SetData(_maskPixels);
        }

        public void Draw(
            SpriteBatch spriteBatch,
            Rectangle destination,
            Vector2 lightOrigin,
            Vector2 aimDirection,
            bool enabled,
            IReadOnlyList<Rectangle> blockers,
            bool regenerate = true)
        {
            if (regenerate)
                GenerateMask(destination.Width, destination.Height, lightOrigin, aimDirection, enabled, blockers);

            spriteBatch.Draw(_mask, destination, Color.White);
        }

        public void GenerateMask(
            int screenWidth,
            int screenHeight,
            Vector2 lightOrigin,
            Vector2 aimDirection,
            bool enabled,
            IReadOnlyList<Rectangle> blockers)
        {
            if (screenWidth <= 0) throw new ArgumentOutOfRangeException(nameof(screenWidth));
            if (screenHeight <= 0) throw new ArgumentOutOfRangeException(nameof(screenHeight));
            if (blockers == null) throw new ArgumentNullException(nameof(blockers));

            int maskWidth = _mask.Width;
            int maskHeight = _mask.Height;
            if (aimDirection.LengthSquared() < 1f)
                aimDirection = Vector2.UnitX;
            else
                aimDirection.Normalize();

            const float range = 225f;
            const float coneCosine = 0.78f;
            long started = Stopwatch.GetTimestamp();

            for (int y = 0; y < maskHeight; y++)
            {
                for (int x = 0; x < maskWidth; x++)
                {
                    byte alpha = 224;
                    if (enabled)
                    {
                        Vector2 point = new Vector2(
                            (x + 0.5f) * screenWidth / maskWidth,
                            (y + 0.5f) * screenHeight / maskHeight);
                        Vector2 offset = point - lightOrigin;
                        float distance = offset.Length();

                        if (distance < range && distance > 0.001f)
                        {
                            float dot = Vector2.Dot(offset / distance, aimDirection);
                            if (dot > coneCosine && !IsOccluded(lightOrigin, point, blockers))
                            {
                                float cone = MathHelper.Clamp(
                                    (dot - coneCosine) / (1f - coneCosine), 0f, 1f);
                                cone = cone * cone * (3f - 2f * cone);

                                float radial = 1f - distance / range;
                                radial = radial * radial * (3f - 2f * radial);
                                alpha = (byte)(224f - cone * radial * 167f);
                            }
                        }
                        else if (distance <= 0.001f)
                        {
                            alpha = 34;
                        }
                    }

                    _maskPixels[y * maskWidth + x] = new Color(3, 7, 13, (int)alpha);
                }
            }

            _mask.SetData(_maskPixels);
            PixelsProcessed = _maskPixels.Length;
            LastGenerationMilliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        }

        /// <summary>
        /// Returns true when a blocker lies between the light source and target.
        /// The blocker surface itself remains illuminated.
        /// </summary>
        public static bool IsOccluded(
            Vector2 lightOrigin,
            Vector2 target,
            IReadOnlyList<Rectangle> blockers)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                Rectangle blocker = blockers[i];
                if (blocker.Width <= 0 || blocker.Height <= 0 ||
                    blocker.Contains(lightOrigin.ToPoint()) ||
                    blocker.Contains(target.ToPoint()))
                    continue;

                Vector2 delta = target - lightOrigin;
                float minimum = 0f;
                float maximum = 1f;

                if (ClipAxis(lightOrigin.X, delta.X, blocker.Left, blocker.Right,
                        ref minimum, ref maximum) &&
                    ClipAxis(lightOrigin.Y, delta.Y, blocker.Top, blocker.Bottom,
                        ref minimum, ref maximum) &&
                    maximum >= 0.0001f && minimum <= 0.9999f)
                    return true;
            }

            return false;
        }

        private static bool ClipAxis(
            float origin,
            float delta,
            float minimumBound,
            float maximumBound,
            ref float minimum,
            ref float maximum)
        {
            if (Math.Abs(delta) < 0.0001f)
                return origin >= minimumBound && origin <= maximumBound;

            float first = (minimumBound - origin) / delta;
            float second = (maximumBound - origin) / delta;
            if (first > second)
            {
                float swap = first;
                first = second;
                second = swap;
            }

            minimum = Math.Max(minimum, first);
            maximum = Math.Min(maximum, second);
            return minimum <= maximum;
        }

        public void Dispose() => _mask.Dispose();
    }
}
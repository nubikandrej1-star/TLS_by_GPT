using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.Graphics.Lighting;
using NumericsVector2 = System.Numerics.Vector2;

namespace TLS.Graphics;

/// <summary>
/// Renders the world, a geometry-derived light mask, and a darkness layer into
/// separate targets. UI is intentionally left to the caller after composition.
/// </summary>
public sealed class LightingRenderer : IDisposable
{
    public const float DefaultDarknessOpacity = 0.86f;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly RenderTarget2D _worldTarget;
    private readonly RenderTarget2D _lightMaskTarget;
    private readonly RenderTarget2D _darknessTarget;
    private readonly Texture2D _whitePixel;
    private readonly BasicEffect _maskEffect;
    private readonly BlendState _darknessRevealBlend;
    private bool _disposed;

    public int Width { get; }
    public int Height { get; }

    public LightingRenderer(GraphicsDevice graphicsDevice, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        ValidateDimensions(width, height);

        _graphicsDevice = graphicsDevice;
        Width = width;
        Height = height;

        _worldTarget = CreateTarget(graphicsDevice, width, height);
        _lightMaskTarget = CreateTarget(graphicsDevice, width, height);
        _darknessTarget = CreateTarget(graphicsDevice, width, height);

        _whitePixel = new Texture2D(graphicsDevice, 1, 1);
        _whitePixel.SetData(new[] { Color.White });

        _maskEffect = new BasicEffect(graphicsDevice)
        {
            VertexColorEnabled = true,
            TextureEnabled = false,
            World = Matrix.Identity,
            View = Matrix.Identity,
            Projection = Matrix.CreateOrthographicOffCenter(0, width, height, 0, 0, 1)
        };

        // Preserve darkness RGB and attenuate only its alpha using the light mask.
        _darknessRevealBlend = new BlendState
        {
            ColorSourceBlend = Blend.Zero,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.InverseSourceAlpha,
            ColorWriteChannels = ColorWriteChannels.Alpha
        };
    }

    public static void ValidateDimensions(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Render-target width must be greater than zero.");
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Render-target height must be greater than zero.");
    }

    /// <summary>
    /// Returns the remaining darkness alpha after applying a light-mask alpha value.
    /// </summary>
    public static float GetRemainingDarknessAlpha(float darknessOpacity, float lightMaskAlpha)
    {
        if (!float.IsFinite(darknessOpacity) || !float.IsFinite(lightMaskAlpha))
            throw new ArgumentException("Darkness and mask alpha values must be finite.");

        return Math.Clamp(darknessOpacity, 0f, 1f) *
               (1f - Math.Clamp(lightMaskAlpha, 0f, 1f));
    }

    public void Render(
        SpriteBatch spriteBatch,
        Action<SpriteBatch> drawWorld,
        NumericsVector2 lightPosition,
        float lightRadius,
        IReadOnlyList<PolygonBlocker> blockers,
        float worldScale = 1f,
        float coneDirectionRadians = 0f,
        float coneHalfAngleRadians = MathF.PI)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(drawWorld);
        ArgumentNullException.ThrowIfNull(blockers);
        if (!float.IsFinite(worldScale) || worldScale <= 0f)
            throw new ArgumentOutOfRangeException(nameof(worldScale), "World scale must be finite and greater than zero.");

        _graphicsDevice.SetRenderTarget(_worldTarget);
        _graphicsDevice.Clear(Color.Black);
        spriteBatch.Begin(sortMode: SpriteSortMode.FrontToBack, transformMatrix: Matrix.CreateScale(worldScale));
        drawWorld(spriteBatch);
        spriteBatch.End();

        NumericsVector2 scaledLightPosition = lightPosition * worldScale;
        var scaledBlockers = new List<PolygonBlocker>(blockers.Count);
        foreach (PolygonBlocker blocker in blockers)
        {
            var scaledVertices = new NumericsVector2[blocker.Vertices.Count];
            for (int i = 0; i < blocker.Vertices.Count; i++)
                scaledVertices[i] = blocker.Vertices[i] * worldScale;
            scaledBlockers.Add(new PolygonBlocker(scaledVertices));
        }

        if (!float.IsFinite(lightRadius) || lightRadius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(lightRadius), "Light radius must be finite and greater than zero.");

        IReadOnlyList<NumericsVector2> visibilityPolygon =
            LightProfileMaskBuilder.BuildCone(
                scaledLightPosition,
                lightRadius * worldScale,
                scaledBlockers,
                coneDirectionRadians,
                coneHalfAngleRadians);

        _graphicsDevice.SetRenderTarget(_lightMaskTarget);
        _graphicsDevice.Clear(Color.Transparent);
        DrawVisibilityPolygon(visibilityPolygon, scaledLightPosition, lightRadius * worldScale);

        _graphicsDevice.SetRenderTarget(_darknessTarget);
        _graphicsDevice.Clear(Color.Transparent);
        spriteBatch.Begin(blendState: BlendState.Opaque);
        spriteBatch.Draw(
            _whitePixel,
            new Rectangle(0, 0, Width, Height),
            Color.Black * DefaultDarknessOpacity);
        spriteBatch.End();

        spriteBatch.Begin(blendState: _darknessRevealBlend);
        spriteBatch.Draw(_lightMaskTarget, Vector2.Zero, Color.White);
        spriteBatch.End();

        _graphicsDevice.SetRenderTarget(null);
        spriteBatch.Begin(blendState: BlendState.Opaque);
        spriteBatch.Draw(_worldTarget, Vector2.Zero, Color.White);
        spriteBatch.End();

        spriteBatch.Begin(blendState: BlendState.AlphaBlend);
        spriteBatch.Draw(_darknessTarget, Vector2.Zero, Color.White);
        spriteBatch.End();
    }

    /// <summary>Returns smooth radial attenuation in the range [0, 1].</summary>
    public static float GetRadialFalloffAlpha(float distance, float radius)
    {
        if (!float.IsFinite(distance))
            throw new ArgumentOutOfRangeException(nameof(distance), "Distance must be finite.");
        if (!float.IsFinite(radius) || radius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be finite and greater than zero.");

        float normalizedDistance = Math.Clamp(distance / radius, 0f, 1f);
        const float falloffStart = 0.62f;
        float t = Math.Clamp((normalizedDistance - falloffStart) / (1f - falloffStart), 0f, 1f);
        float smooth = t * t * (3f - 2f * t);
        return 1f - smooth;
    }

    private void DrawVisibilityPolygon(
        IReadOnlyList<NumericsVector2> polygon,
        NumericsVector2 origin,
        float radius)
    {
        if (polygon.Count < 3)
            return;

        var vertices = new VertexPositionColor[polygon.Count * 3];
        var center = new Vector3(origin.X, origin.Y, 0f);

        for (int i = 0; i < polygon.Count; i++)
        {
            NumericsVector2 first = polygon[i];
            NumericsVector2 second = polygon[(i + 1) % polygon.Count];
            int offset = i * 3;

            vertices[offset] = new VertexPositionColor(center, Color.White);
            vertices[offset + 1] = new VertexPositionColor(
                new Vector3(first.X, first.Y, 0f), GetFalloffColor(first, origin, radius));
            vertices[offset + 2] = new VertexPositionColor(
                new Vector3(second.X, second.Y, 0f), GetFalloffColor(second, origin, radius));
        }

        RasterizerState previousRasterizer = _graphicsDevice.RasterizerState;
        BlendState previousBlend = _graphicsDevice.BlendState;

        try
        {
            _graphicsDevice.RasterizerState = RasterizerState.CullNone;
            _graphicsDevice.BlendState = BlendState.Opaque;

            foreach (EffectPass pass in _maskEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _graphicsDevice.DrawUserPrimitives(
                    PrimitiveType.TriangleList,
                    vertices,
                    0,
                    polygon.Count);
            }
        }
        finally
        {
            _graphicsDevice.RasterizerState = previousRasterizer;
            _graphicsDevice.BlendState = previousBlend;
        }
    }

    private static Color GetFalloffColor(NumericsVector2 point, NumericsVector2 origin, float radius)
    {
        float distance = NumericsVector2.Distance(point, origin);
        byte alpha = (byte)MathF.Round(GetRadialFalloffAlpha(distance, radius) * 255f);
        return new Color(255, 255, 255, alpha);
    }

    private static RenderTarget2D CreateTarget(GraphicsDevice graphicsDevice, int width, int height) =>
        new(
            graphicsDevice,
            width,
            height,
            false,
            SurfaceFormat.Color,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents);

    public void Dispose()
    {
        if (_disposed)
            return;

        _worldTarget.Dispose();
        _lightMaskTarget.Dispose();
        _darknessTarget.Dispose();
        _whitePixel.Dispose();
        _maskEffect.Dispose();
        _darknessRevealBlend.Dispose();
        _disposed = true;
    }
}

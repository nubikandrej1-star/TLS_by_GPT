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

        _worldTarget = CreateTarget(width, height);
        _lightMaskTarget = CreateTarget(width, height);
        _darknessTarget = CreateTarget(width, height);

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

        // The mask's alpha removes darkness from the darkness target. RGB is
        // preserved here; only destination alpha is modified.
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
    /// Returns the expected remaining darkness alpha after applying a light-mask
    /// alpha value. This mirrors the GPU blend operation used by this renderer.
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
        IReadOnlyList<PolygonBlocker> blockers)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(drawWorld);
        ArgumentNullException.ThrowIfNull(blockers);

        _graphicsDevice.SetRenderTarget(_worldTarget);
        _graphicsDevice.Clear(Color.Black);
        spriteBatch.Begin(sortMode: SpriteSortMode.FrontToBack);
        drawWorld(spriteBatch);
        spriteBatch.End();

        IReadOnlyList<NumericsVector2> visibilityPolygon =
            LightProfileMaskBuilder.Build(lightPosition, lightRadius, blockers);

        _graphicsDevice.SetRenderTarget(_lightMaskTarget);
        _graphicsDevice.Clear(Color.Transparent);
        DrawVisibilityPolygon(visibilityPolygon, lightPosition);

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

    private void DrawVisibilityPolygon(
        IReadOnlyList<NumericsVector2> polygon,
        NumericsVector2 origin)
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
                new Vector3(first.X, first.Y, 0f), Color.White);
            vertices[offset + 2] = new VertexPositionColor(
                new Vector3(second.X, second.Y, 0f), Color.White);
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

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    private static readonly float[] FalloffRingFractions = { 0.62f, 0.70f, 0.78f, 0.86f, 0.93f, 1f };

    private readonly GraphicsDevice _graphicsDevice;
    private readonly RenderTarget2D _worldTarget;
    private readonly RenderTarget2D _lightMaskTarget;
    private readonly RenderTarget2D _darknessTarget;
    private readonly Texture2D _whitePixel;
    private readonly BasicEffect _maskEffect;
    private readonly BlendState _darknessRevealBlend;
    private readonly List<VertexPositionColor> _visibilityVertices = new();
    private VertexPositionColor[] _visibilityMesh = Array.Empty<VertexPositionColor>();
    private ReadOnlyCollection<PolygonBlocker>? _cachedBlockerSource;
    private IReadOnlyList<PolygonBlocker> _cachedScaledBlockers = Array.Empty<PolygonBlocker>();
    private float _cachedWorldScale;
    private Microsoft.Xna.Framework.Vector2 _cachedWorldOffset;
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
        float coneHalfAngleRadians = MathF.PI,
        Microsoft.Xna.Framework.Vector2 worldOffset = default,
        float darknessOpacity = DefaultDarknessOpacity,
        IReadOnlyList<RoomLightSource>? additionalLights = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(drawWorld);
        ArgumentNullException.ThrowIfNull(blockers);
        if (!float.IsFinite(worldScale) || worldScale <= 0f)
            throw new ArgumentOutOfRangeException(nameof(worldScale), "World scale must be finite and greater than zero.");
        if (!float.IsFinite(worldOffset.X) || !float.IsFinite(worldOffset.Y))
            throw new ArgumentOutOfRangeException(nameof(worldOffset), "World offset must be finite.");
        if (!float.IsFinite(darknessOpacity) || darknessOpacity < 0f || darknessOpacity > 1f)
            throw new ArgumentOutOfRangeException(nameof(darknessOpacity), "Darkness opacity must be between zero and one.");

        Matrix worldTransform = Matrix.CreateScale(worldScale) *
            Matrix.CreateTranslation(worldOffset.X, worldOffset.Y, 0f);

        _graphicsDevice.SetRenderTarget(_worldTarget);
        _graphicsDevice.Clear(Color.Black);
        spriteBatch.Begin(sortMode: SpriteSortMode.FrontToBack, transformMatrix: worldTransform);
        drawWorld(spriteBatch);
        spriteBatch.End();

        NumericsVector2 scaledLightPosition = lightPosition * worldScale +
            new NumericsVector2(worldOffset.X, worldOffset.Y);
        IReadOnlyList<PolygonBlocker> scaledBlockers =
            GetScaledBlockers(blockers, worldScale, worldOffset);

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
        DrawVisibilityPolygon(
            visibilityPolygon,
            scaledLightPosition,
            lightRadius * worldScale,
            coneHalfAngleRadians >= MathF.PI - 0.0001f,
            intensity: 1f);

        if (additionalLights != null)
        {
            foreach (RoomLightSource source in additionalLights)
            {
                if (!float.IsFinite(source.Position.X) || !float.IsFinite(source.Position.Y) ||
                    !float.IsFinite(source.Radius) || source.Radius <= 0f ||
                    !float.IsFinite(source.Intensity) || source.Intensity <= 0f || source.Intensity > 1f)
                    throw new ArgumentException("Additional light sources must have finite positions, positive radii and intensity in (0, 1].", nameof(additionalLights));

                NumericsVector2 sourcePosition = source.Position * worldScale +
                    new NumericsVector2(worldOffset.X, worldOffset.Y);
                float scaledRadius = source.Radius * worldScale;
                IReadOnlyList<NumericsVector2> sourcePolygon = LightProfileMaskBuilder.BuildCone(
                    sourcePosition, scaledRadius, scaledBlockers, 0f, MathF.PI);
                DrawVisibilityPolygon(sourcePolygon, sourcePosition, scaledRadius,
                    closeLoop: true, intensity: source.Intensity);
            }
        }

        _graphicsDevice.SetRenderTarget(_darknessTarget);
        _graphicsDevice.Clear(Color.Transparent);
        spriteBatch.Begin(blendState: BlendState.Opaque);
        spriteBatch.Draw(
            _whitePixel,
            new Rectangle(0, 0, Width, Height),
            Color.Black * darknessOpacity);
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

    private IReadOnlyList<PolygonBlocker> GetScaledBlockers(
        IReadOnlyList<PolygonBlocker> blockers,
        float worldScale,
        Microsoft.Xna.Framework.Vector2 worldOffset)
    {
        // StationRoom exposes its immutable blocker cache through ReadOnlyCollection.
        // Reuse transformed polygons while the room and presentation transform stay
        // unchanged; arbitrary caller-owned collections are rebuilt to avoid stale data.
        if (blockers is ReadOnlyCollection<PolygonBlocker> readOnlyBlockers &&
            ReferenceEquals(readOnlyBlockers, _cachedBlockerSource) &&
            _cachedWorldScale == worldScale &&
            _cachedWorldOffset == worldOffset)
        {
            return _cachedScaledBlockers;
        }

        var scaled = new List<PolygonBlocker>(blockers.Count);
        foreach (PolygonBlocker blocker in blockers)
        {
            var scaledVertices = new NumericsVector2[blocker.Vertices.Count];
            for (int i = 0; i < blocker.Vertices.Count; i++)
                scaledVertices[i] = blocker.Vertices[i] * worldScale +
                    new NumericsVector2(worldOffset.X, worldOffset.Y);
            scaled.Add(new PolygonBlocker(scaledVertices));
        }

        if (blockers is ReadOnlyCollection<PolygonBlocker> immutableSource)
        {
            _cachedBlockerSource = immutableSource;
            _cachedWorldScale = worldScale;
            _cachedWorldOffset = worldOffset;
            _cachedScaledBlockers = scaled.AsReadOnly();
            return _cachedScaledBlockers;
        }

        _cachedBlockerSource = null;
        _cachedScaledBlockers = Array.Empty<PolygonBlocker>();
        return scaled;
    }

    /// <summary>
    /// Returns the number of adjacent boundary segments used by the light mesh.
    /// A cone is an open arc; a circular light closes its final segment.
    /// </summary>
    public static int GetVisibilitySegmentCount(int pointCount, bool closeLoop)
    {
        if (pointCount < 2)
            throw new ArgumentOutOfRangeException(nameof(pointCount), "At least two visibility points are required.");
        return closeLoop ? pointCount : pointCount - 1;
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
        float radius,
        bool closeLoop,
        float intensity)
    {
        if (polygon.Count < 2)
            return;

        // Concentric rings sample the smoothstep curve. A single center-to-edge
        // triangle would interpolate linearly and would not preserve the intended
        // radial attenuation profile.
        List<VertexPositionColor> vertices = _visibilityVertices;
        vertices.Clear();
        int requiredCapacity =
            polygon.Count * (1 + 2 * (FalloffRingFractions.Length - 1)) * 3;
        if (vertices.Capacity < requiredCapacity)
            vertices.Capacity = requiredCapacity;

        var center = new VertexPositionColor(
            new Vector3(origin.X, origin.Y, 0f), new Color(255, 255, 255, (int)MathF.Round(255f * intensity)));

        // Flashlight visibility is an open arc. Closing it creates a false
        // triangle behind the player and illuminates the region outside the cone.
        int segmentCount = GetVisibilitySegmentCount(polygon.Count, closeLoop);
        for (int i = 0; i < segmentCount; i++)
        {
            NumericsVector2 first = polygon[i];
            NumericsVector2 second = polygon[(i + 1) % polygon.Count];

            VertexPositionColor firstInner = GetRingVertex(first, origin, radius, FalloffRingFractions[0], intensity);
            VertexPositionColor secondInner = GetRingVertex(second, origin, radius, FalloffRingFractions[0], intensity);
            AddTriangle(vertices, center, firstInner, secondInner);

            for (int ring = 0; ring < FalloffRingFractions.Length - 1; ring++)
            {
                VertexPositionColor firstInnerRing = GetRingVertex(first, origin, radius, FalloffRingFractions[ring], intensity);
                VertexPositionColor secondInnerRing = GetRingVertex(second, origin, radius, FalloffRingFractions[ring], intensity);
                VertexPositionColor firstOuterRing = GetRingVertex(first, origin, radius, FalloffRingFractions[ring + 1], intensity);
                VertexPositionColor secondOuterRing = GetRingVertex(second, origin, radius, FalloffRingFractions[ring + 1], intensity);

                AddTriangle(vertices, firstInnerRing, firstOuterRing, secondOuterRing);
                AddTriangle(vertices, firstInnerRing, secondOuterRing, secondInnerRing);
            }
        }

        RasterizerState previousRasterizer = _graphicsDevice.RasterizerState;
        BlendState previousBlend = _graphicsDevice.BlendState;

        try
        {
            _graphicsDevice.RasterizerState = RasterizerState.CullNone;
            _graphicsDevice.BlendState = BlendState.Additive;

            if (_visibilityMesh.Length < vertices.Count)
                Array.Resize(ref _visibilityMesh, vertices.Count);
            vertices.CopyTo(_visibilityMesh, 0);

            foreach (EffectPass pass in _maskEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _graphicsDevice.DrawUserPrimitives(
                    PrimitiveType.TriangleList,
                    _visibilityMesh,
                    0,
                    vertices.Count / 3);
            }
        }
        finally
        {
            _graphicsDevice.RasterizerState = previousRasterizer;
            _graphicsDevice.BlendState = previousBlend;
        }
    }

    private static VertexPositionColor GetRingVertex(
        NumericsVector2 boundaryPoint,
        NumericsVector2 origin,
        float radius,
        float ringFraction,
        float intensity)
    {
        NumericsVector2 ray = boundaryPoint - origin;
        float distance = ray.Length();
        if (distance <= 1e-5f)
            return new VertexPositionColor(new Vector3(origin.X, origin.Y, 0f), new Color(255, 255, 255, (int)MathF.Round(255f * intensity)));

        float ringDistance = MathF.Min(distance, radius * ringFraction);
        NumericsVector2 position = origin + ray / distance * ringDistance;
        byte alpha = (byte)MathF.Round(GetRadialFalloffAlpha(ringDistance, radius) * intensity * 255f);
        return new VertexPositionColor(
            new Vector3(position.X, position.Y, 0f),
            new Color(255, 255, 255, (int)alpha));
    }

    private static void AddTriangle(
        List<VertexPositionColor> vertices,
        VertexPositionColor first,
        VertexPositionColor second,
        VertexPositionColor third)
    {
        vertices.Add(first);
        vertices.Add(second);
        vertices.Add(third);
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

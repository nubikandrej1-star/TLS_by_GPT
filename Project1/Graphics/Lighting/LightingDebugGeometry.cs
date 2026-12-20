using System;
using System.Collections.Generic;
using System.Numerics;

namespace TLS.Graphics.Lighting;

/// <summary>Pure coordinate and primitive helpers shared by the lighting debug overlay and its tests.</summary>
public static class LightingDebugGeometry
{
    public static Vector2 TransformToViewport(Vector2 worldPoint, float worldScale, Vector2 worldOffset)
    {
        if (!IsFinite(worldPoint) || !IsFinite(worldOffset))
            throw new ArgumentException("Debug geometry coordinates must be finite.");
        if (!float.IsFinite(worldScale) || worldScale <= 0f)
            throw new ArgumentOutOfRangeException(nameof(worldScale), "World scale must be finite and greater than zero.");

        return worldPoint * worldScale + worldOffset;
    }

    /// <summary>Returns a closed polyline: the final point repeats the first point.</summary>
    public static IReadOnlyList<Vector2> CreateCircle(Vector2 center, float radius, int segmentCount = 48)
    {
        if (!IsFinite(center))
            throw new ArgumentException("Circle center must be finite.", nameof(center));
        if (!float.IsFinite(radius) || radius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(radius), "Circle radius must be finite and greater than zero.");
        if (segmentCount < 3)
            throw new ArgumentOutOfRangeException(nameof(segmentCount), "A circle requires at least three segments.");

        var points = new Vector2[segmentCount + 1];
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = MathF.Tau * i / segmentCount;
            points[i] = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
        }
        points[segmentCount] = points[0];
        return Array.AsReadOnly(points);
    }

    private static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
}

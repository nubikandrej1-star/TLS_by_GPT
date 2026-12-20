using System;
using System.Numerics;
using TLS.Graphics.Lighting;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class LightingDebugGeometryTests
{
    [Fact]
    public void TransformToViewport_AppliesScaleBeforeOffset()
    {
        Vector2 result = LightingDebugGeometry.TransformToViewport(
            new Vector2(10, 20), 2.5f, new Vector2(100, 40));

        Assert.Equal(new Vector2(125, 90), result);
    }

    [Fact]
    public void CreateCircle_ReturnsClosedPolylineAtRequestedRadius()
    {
        IReadOnlyList<Vector2> points = LightingDebugGeometry.CreateCircle(new Vector2(5, 7), 12, 16);

        Assert.Equal(17, points.Count);
        Assert.Equal(points[0], points[^1]);
        Assert.InRange(Vector2.Distance(new Vector2(5, 7), points[4]), 11.999f, 12.001f);
    }

    [Fact]
    public void CreateCircle_RejectsInvalidDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LightingDebugGeometry.CreateCircle(Vector2.Zero, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => LightingDebugGeometry.CreateCircle(Vector2.Zero, 10, 2));
    }

    [Fact]
    public void TransformToViewport_RejectsNonFiniteScale()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            LightingDebugGeometry.TransformToViewport(Vector2.Zero, float.NaN, Vector2.Zero));
    }
}

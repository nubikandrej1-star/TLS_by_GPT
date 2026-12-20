using System.Numerics;
using TLS.Graphics.Lighting;
using TLS.Graphics;
using Xunit;

namespace TLS.Tests.Lighting;

public sealed class LightingGeometryTests
{
    private static PolygonBlocker Square(float left = 0, float top = 0, float right = 2, float bottom = 2) =>
        new(new[]
        {
            new Vector2(left, top),
            new Vector2(right, top),
            new Vector2(right, bottom),
            new Vector2(left, bottom)
        });

    [Fact]
    public void SourceInsideBlocker_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(new Vector2(1, 1), new Vector2(4, 1), new[] { Square() }));

    [Fact]
    public void TargetInsideBlocker_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(new Vector2(-1, 1), new Vector2(1, 1), new[] { Square() }));

    [Fact]
    public void RayParallelToEdgeOutsideBlocker_RemainsVisible() =>
        Assert.False(LightingGeometry.IsOccluded(new Vector2(-1, -1), new Vector2(3, -1), new[] { Square() }));

    [Fact]
    public void SegmentTravellingAlongBoundary_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(new Vector2(-1, 0), new Vector2(3, 0), new[] { Square() }));

    [Fact]
    public void TouchingOnlyOneCorner_DoesNotOcclude() =>
        Assert.False(LightingGeometry.IsOccluded(new Vector2(-1, 1), new Vector2(1, -1), new[] { Square() }));

    [Fact]
    public void OverlappingBlockers_OccludeWhenEitherBlocksSegment()
    {
        var blockers = new[] { Square(0, 0, 2, 2), Square(1, 0, 3, 2) };
        Assert.True(LightingGeometry.IsOccluded(new Vector2(-1, 1), new Vector2(4, 1), blockers));
    }

    [Fact]
    public void ProfileMask_ContainsBaseRaysAndVertexSamples()
    {
        IReadOnlyList<Vector2> mask = LightProfileMaskBuilder.Build(
            new Vector2(-2, 1), 10, new[] { Square() }, baseRayCount: 16);

        Assert.True(mask.Count > 16);
        Assert.All(mask, point => Assert.True(Vector2.Distance(new Vector2(-2, 1), point) <= 10.001f));
    }

    [Fact]
    public void ProfileRayCollinearWithBlockerEdge_StopsAtFirstBoundaryPoint()
    {
        IReadOnlyList<Vector2> mask = LightProfileMaskBuilder.Build(
            new Vector2(-2, 0), 10, new[] { Square() }, baseRayCount: 4);

        Assert.InRange(Vector2.Distance(mask[0], Vector2.Zero), 0f, 0.001f);
    }

    [Fact]
    public void ProfileMask_IsEmptyWhenLightStartsInsideBlocker() =>
        Assert.Empty(LightProfileMaskBuilder.Build(new Vector2(1, 1), 10, new[] { Square() }));

    [Fact]
    public void DirectionalCone_StaysWithinAngularBoundaries()
    {
        const float direction = 0.35f;
        const float halfAngle = 0.55f;
        IReadOnlyList<Vector2> points = LightProfileMaskBuilder.BuildCone(
            Vector2.Zero, 12f, Array.Empty<PolygonBlocker>(), direction, halfAngle, baseRayCount: 24);

        Assert.Equal(25, points.Count);
        Assert.All(points, point =>
        {
            float angle = MathF.Atan2(point.Y, point.X);
            float delta = MathF.Atan2(MathF.Sin(angle - direction), MathF.Cos(angle - direction));
            Assert.InRange(delta, -halfAngle - 1e-5f, halfAngle + 1e-5f);
            Assert.InRange(point.Length(), 11.99f, 12.01f);
        });
    }

    [Fact]
    public void DirectionalCone_IncludesBothBoundaryRaysAcrossAngleWrap()
    {
        const float direction = MathF.PI - 0.08f;
        const float halfAngle = 0.35f;
        IReadOnlyList<Vector2> points = LightProfileMaskBuilder.BuildCone(
            Vector2.Zero, 9f, Array.Empty<PolygonBlocker>(), direction, halfAngle, baseRayCount: 12);

        Assert.Equal(13, points.Count);
        float firstAngle = MathF.Atan2(points[0].Y, points[0].X);
        float lastAngle = MathF.Atan2(points[^1].Y, points[^1].X);
        float firstDelta = MathF.Atan2(MathF.Sin(firstAngle - direction), MathF.Cos(firstAngle - direction));
        float lastDelta = MathF.Atan2(MathF.Sin(lastAngle - direction), MathF.Cos(lastAngle - direction));
        Assert.Equal(-halfAngle, firstDelta, 4);
        Assert.Equal(halfAngle, lastDelta, 4);
    }

    [Fact]
    public void DirectionalCone_LightInsideBlockerReturnsEmptyMask()
    {
        Assert.Empty(LightProfileMaskBuilder.BuildCone(
            new Vector2(1f, 1f), 10f, new[] { Square() }, 0f, MathF.PI / 4f));
    }

    [Fact]
    public void DirectionalCone_DoesNotIlluminateBehindThePlayer()
    {
        IReadOnlyList<Vector2> points = LightProfileMaskBuilder.BuildCone(
            Vector2.Zero, 10f, Array.Empty<PolygonBlocker>(), 0f, MathF.PI / 4f, baseRayCount: 16);

        Assert.All(points, point => Assert.True(point.X > 0f));
    }

    [Fact]
    public void DirectionalCone_StillStopsAtBlockerGeometry()
    {
        var blocker = Square(3f, -1f, 4f, 1f);
        IReadOnlyList<Vector2> points = LightProfileMaskBuilder.BuildCone(
            Vector2.Zero, 10f, new[] { blocker }, 0f, MathF.PI / 4f, baseRayCount: 24);

        Assert.Contains(points, point => point.X <= 3.001f && MathF.Abs(point.Y) < 0.2f);
    }

    [Theory]
    [InlineData(0f, 10f, 1f)]
    [InlineData(5f, 10f, 1f)]
    [InlineData(8f, 10f, 0.539f)]
    [InlineData(10f, 10f, 0f)]
    [InlineData(12f, 10f, 0f)]
    public void RadialFalloff_IsSmoothAndClamped(float distance, float radius, float expected)
    {
        Assert.Equal(expected, LightingRenderer.GetRadialFalloffAlpha(distance, radius), 2);
    }

    private static PolygonBlocker ConcaveLShape() =>
        new(new[]
        {
            new Vector2(0, 0),
            new Vector2(4, 0),
            new Vector2(4, 1),
            new Vector2(1, 1),
            new Vector2(1, 4),
            new Vector2(0, 4)
        });

    [Fact]
    public void ConcavePolygon_NotchDoesNotBlockSegment()
    {
        Assert.False(LightingGeometry.IsOccluded(
            new Vector2(2, 2), new Vector2(3, 3), new[] { ConcaveLShape() }));
    }

    [Fact]
    public void ConcavePolygon_ArmBlocksSegment()
    {
        Assert.True(LightingGeometry.IsOccluded(
            new Vector2(-1, 2), new Vector2(2, 2), new[] { ConcaveLShape() }));
    }

    [Fact]
    public void ZeroLengthSegmentOutsideBlocker_IsNotOccluded()
    {
        Assert.False(LightingGeometry.IsOccluded(
            new Vector2(-1, -1), new Vector2(-1, -1), new[] { Square() }));
    }

    [Fact]
    public void InvalidBlocker_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new PolygonBlocker(new[] { Vector2.Zero, Vector2.One }));

    [Fact]
    public void RepeatedAdjacentVertex_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new PolygonBlocker(new[]
        {
            Vector2.Zero, new Vector2(2, 0), new Vector2(2, 0),
            new Vector2(2, 2), new Vector2(0, 2)
        }));

    [Fact]
    public void ZeroAreaPolygon_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new PolygonBlocker(new[]
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 0),
            new Vector2(3, 0)
        }));

    [Fact]
    public void SelfIntersectingBowTiePolygon_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new PolygonBlocker(new[]
        {
            new Vector2(0, 0), new Vector2(2, 2),
            new Vector2(0, 2), new Vector2(2, 0)
        }));

    [Fact]
    public void NonAdjacentTouchingEdges_AreRejected() =>
        Assert.Throws<ArgumentException>(() => new PolygonBlocker(new[]
        {
            new Vector2(0, 0), new Vector2(3, 0), new Vector2(3, 3),
            new Vector2(1, 0), new Vector2(0, 3)
        }));

    [Fact]
    public void ValidConcavePolygon_IsAccepted() =>
        Assert.NotNull(ConcaveLShape());

    [Fact]
    public void LightStartingOnBlockerBoundary_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(
            new Vector2(0, 1), new Vector2(-2, 1), new[] { Square() }));

    [Fact]
    public void TargetOnBlockerBoundary_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(
            new Vector2(-2, 1), new Vector2(0, 1), new[] { Square() }));

    [Fact]
    public void NearlyParallelSegmentCrossingBlocker_IsOccluded() =>
        Assert.True(LightingGeometry.IsOccluded(
            new Vector2(-1, 1.000001f), new Vector2(3, 0.999999f), new[] { Square() }));

    [Fact]
    public void NearlyParallelSegmentOutsideBlockerBeyondBoundaryTolerance_RemainsVisible() =>
        Assert.False(LightingGeometry.IsOccluded(
            new Vector2(-1, 2.0002f), new Vector2(3, 2.0003f), new[] { Square() }));
}



using System;
using TLS.Graphics;
using Xunit;

namespace TLS.Tests.Lighting;

public class LightingCompositionTests
{
    [Theory]
    [InlineData(5, false, 4)]
    [InlineData(5, true, 5)]
    public void VisibilityMesh_UsesOpenArcForFlashlightAndClosedLoopForOmnidirectionalLight(
        int pointCount, bool closeLoop, int expectedSegments)
    {
        Assert.Equal(expectedSegments, LightingRenderer.GetVisibilitySegmentCount(pointCount, closeLoop));
    }

    [Fact]
    public void VisibilityMesh_RejectsFewerThanTwoPoints() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LightingRenderer.GetVisibilitySegmentCount(1, closeLoop: false));

    [Theory]
    [InlineData(0.86f, 0f, 0.86f)]
    [InlineData(0.86f, 1f, 0f)]
    [InlineData(0.86f, 0.5f, 0.43f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(1f, 0f, 1f)]
    public void RemainingDarknessAlpha_RespectsMaskBoundaries(float darknessOpacity, float maskAlpha, float expected)
    {
        Assert.Equal(expected, LightingRenderer.GetRemainingDarknessAlpha(darknessOpacity, maskAlpha), 5);
    }

    [Theory]
    [InlineData(0, 180, "width")]
    [InlineData(320, 0, "height")]
    [InlineData(-1, 180, "width")]
    [InlineData(320, -1, "height")]
    public void ValidateDimensions_RejectsInvalidRenderTargets(int width, int height, string parameterName)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => LightingRenderer.ValidateDimensions(width, height));
        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void ValidateDimensions_AcceptsPositiveDimensions() =>
        LightingRenderer.ValidateDimensions(640, 360);

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void RadialFalloff_RejectsNonFiniteDistance(float distance) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LightingRenderer.GetRadialFalloffAlpha(distance, 10f));

    [Fact]
    public void RadialFalloff_RejectsInvalidRadius() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LightingRenderer.GetRadialFalloffAlpha(1f, 0f));

    [Fact]
    public void RemainingDarknessAlpha_RejectsNonFiniteValues() =>
        Assert.Throws<ArgumentException>(() =>
            LightingRenderer.GetRemainingDarknessAlpha(float.NaN, 1f));
}
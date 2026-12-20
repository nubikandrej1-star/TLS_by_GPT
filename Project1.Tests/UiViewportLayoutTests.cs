using System;
using Microsoft.Xna.Framework;
using TLS.UI;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class UiViewportLayoutTests
{
    [Theory]
    [InlineData(960, 540, 1f, 0, 0, 960, 540)]
    [InlineData(1920, 1080, 2f, 0, 0, 1920, 1080)]
    [InlineData(1024, 768, 1.0666667f, 0, 96, 1024, 576)]
    [InlineData(800, 600, 0.8333333f, 0, 75, 800, 450)]
    public void Create_FitsTheDesignCanvasWithoutDistortion(
        int width, int height, float expectedScale,
        int expectedX, int expectedY, int expectedWidth, int expectedHeight)
    {
        UiViewportLayout layout = UiViewportLayout.Create(width, height);

        Assert.InRange(MathF.Abs(layout.Scale - expectedScale), 0f, 0.0001f);
        Assert.Equal(
            new Rectangle(expectedX, expectedY, expectedWidth, expectedHeight),
            layout.DestinationBounds);
        Assert.True(layout.DestinationBounds.Left >= 0);
        Assert.True(layout.DestinationBounds.Top >= 0);
        Assert.True(layout.DestinationBounds.Right <= width);
        Assert.True(layout.DestinationBounds.Bottom <= height);
    }

    [Theory]
    [InlineData(960, 540)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 768)]
    [InlineData(800, 600)]
    public void Transform_MapsDesignCornersToCenteredViewportBounds(int width, int height)
    {
        UiViewportLayout layout = UiViewportLayout.Create(width, height);
        Vector2 topLeft = Vector2.Transform(Vector2.Zero, layout.Transform);
        Vector2 bottomRight = Vector2.Transform(
            new Vector2(UiViewportLayout.DesignWidth, UiViewportLayout.DesignHeight),
            layout.Transform);

        Assert.InRange(MathF.Abs(topLeft.X - layout.Offset.X), 0f, 0.001f);
        Assert.InRange(MathF.Abs(topLeft.Y - layout.Offset.Y), 0f, 0.001f);
        Assert.InRange(
            MathF.Abs(bottomRight.X - (layout.Offset.X + width - 2 * layout.Offset.X)),
            0f, 0.01f);
        Assert.InRange(
            MathF.Abs(bottomRight.Y - (layout.Offset.Y + height - 2 * layout.Offset.Y)),
            0f, 0.01f);
    }

    [Theory]
    [InlineData(0, 540)]
    [InlineData(960, 0)]
    [InlineData(-1, 540)]
    [InlineData(960, -1)]
    public void Create_RejectsInvalidViewportDimensions(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            UiViewportLayout.Create(width, height));
    }
}

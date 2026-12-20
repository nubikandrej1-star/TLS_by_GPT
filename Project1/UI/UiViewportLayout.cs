using System;
using Microsoft.Xna.Framework;

namespace TLS.UI;

/// <summary>
/// Fits the authored 960x540 menu and cinematic composition into any viewport
/// without stretching artwork or clipping the narrative UI.
/// </summary>
public sealed class UiViewportLayout
{
    public const int DesignWidth = 960;
    public const int DesignHeight = 540;

    public float Scale { get; }
    public Vector2 Offset { get; }
    public Matrix Transform { get; }
    public Rectangle DestinationBounds { get; }

    private UiViewportLayout(int viewportWidth, int viewportHeight)
    {
        Scale = Math.Min(
            viewportWidth / (float)DesignWidth,
            viewportHeight / (float)DesignHeight);

        Offset = new Vector2(
            (viewportWidth - DesignWidth * Scale) * 0.5f,
            (viewportHeight - DesignHeight * Scale) * 0.5f);

        Transform = Matrix.CreateScale(Scale) *
            Matrix.CreateTranslation(Offset.X, Offset.Y, 0f);

        DestinationBounds = new Rectangle(
            (int)MathF.Round(Offset.X),
            (int)MathF.Round(Offset.Y),
            (int)MathF.Round(DesignWidth * Scale),
            (int)MathF.Round(DesignHeight * Scale));
    }

    public static UiViewportLayout Create(int viewportWidth, int viewportHeight)
    {
        if (viewportWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(viewportWidth));
        if (viewportHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(viewportHeight));

        return new UiViewportLayout(viewportWidth, viewportHeight);
    }
}

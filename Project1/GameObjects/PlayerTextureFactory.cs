using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TLS.GameObjects
{
    /// <summary>
    /// Builds a compact four-direction pixel-art atlas at runtime. Every frame is
    /// 22x64 with a one-pixel transparent gutter inside a 24x64 cell, preserving
    /// the player's original world-space and collision dimensions.
    /// </summary>
    public static class PlayerTextureFactory
    {
        public const int FrameWidth = 22;
        public const int FrameHeight = 64;
        public const int CellWidth = 24;
        public const int FramesPerDirection = 4;
        public const int DirectionCount = 4;
        public const int TextureWidth = CellWidth * FramesPerDirection;
        public const int TextureHeight = FrameHeight * DirectionCount;

        private const int NorthRow = 0;
        private const int SouthRow = 1;
        private const int EastRow = 2;
        private const int WestRow = 3;

        // Kept as the canonical front-facing idle frame for existing callers.
        public static readonly Rectangle PlayerFrame = new Rectangle(1, SouthRow * FrameHeight, FrameWidth, FrameHeight);
        public static readonly Rectangle MarkerPixel = new Rectangle(10, SouthRow * FrameHeight + 10, 1, 1);

        public static Texture2D Create(GraphicsDevice graphicsDevice)
        {
            var texture = new Texture2D(graphicsDevice, TextureWidth, TextureHeight);
            texture.SetData(BuildPixels());
            return texture;
        }

        public static Rectangle GetFrameRectangle(PlayerFacingDirection direction, int frameIndex)
        {
            if ((uint)frameIndex >= FramesPerDirection)
                throw new System.ArgumentOutOfRangeException(nameof(frameIndex));

            int row = direction switch
            {
                PlayerFacingDirection.North => NorthRow,
                PlayerFacingDirection.South => SouthRow,
                PlayerFacingDirection.East => EastRow,
                PlayerFacingDirection.West => WestRow,
                _ => throw new System.ArgumentOutOfRangeException(nameof(direction))
            };

            return new Rectangle(frameIndex * CellWidth + 1, row * FrameHeight, FrameWidth, FrameHeight);
        }

        public static Color[] BuildPixels()
        {
            var pixels = new Color[TextureWidth * TextureHeight];
            for (int frame = 0; frame < FramesPerDirection; frame++)
            {
                DrawNorth(pixels, frame, NorthRow);
                DrawSouth(pixels, frame, SouthRow);
                DrawSide(pixels, frame, EastRow, false);
                DrawSide(pixels, frame, WestRow, true);
            }

            return pixels;
        }

        private static void DrawSouth(Color[] p, int frame, int row)
        {
            Palette c = new Palette();
            int bob = frame == 2 ? 1 : 0;
            int leftStep = frame == 1 ? -2 : frame == 3 ? 2 : 0;
            int rightStep = -leftStep;

            // Hood, exposed face, and respirator.
            Rect(p, frame, row, 5, 3 + bob, 14, 16, c.Outline);
            Rect(p, frame, row, 6, 3 + bob, 12, 2, c.HoodLight);
            Rect(p, frame, row, 4, 6 + bob, 16, 9, c.Hood);
            Rect(p, frame, row, 6, 7 + bob, 12, 9, c.Skin);
            Rect(p, frame, row, 6, 8 + bob, 12, 2, c.HoodLight);
            Rect(p, frame, row, 7, 10 + bob, 10, 6, c.Mask);
            Rect(p, frame, row, 8, 10 + bob, 2, 1, c.MaskLight);
            Rect(p, frame, row, 13, 10 + bob, 2, 1, c.MaskLight);
            Rect(p, frame, row, 9, 13 + bob, 1, 2, c.Outline);
            Rect(p, frame, row, 14, 13 + bob, 1, 2, c.Outline);
            Rect(p, frame, row, 8, 16 + bob, 8, 3, c.Strap);

            // Weatherproof coat, collar, seams, and radio harness.
            Rect(p, frame, row, 3, 18 + bob, 18, 27, c.Outline);
            Rect(p, frame, row, 4, 19 + bob, 16, 24, c.Coat);
            Rect(p, frame, row, 5, 19 + bob, 12, 3, c.HoodLight);
            Rect(p, frame, row, 4, 23 + bob, 3, 17, c.CoatShadow);
            Rect(p, frame, row, 17, 23 + bob, 2, 16, c.CoatShadow);
            Rect(p, frame, row, 8, 22 + bob, 1, 18, c.CoatLight);
            Rect(p, frame, row, 13, 22 + bob, 1, 18, c.CoatLight);
            Rect(p, frame, row, 10, 23 + bob, 2, 17, c.CoatShadow);
            Rect(p, frame, row, 9, 27 + bob, 4, 2, c.Strap);
            Rect(p, frame, row, 8, 31 + bob, 7, 2, c.Strap);
            Rect(p, frame, row, 9, 32 + bob, 4, 2, c.Amber);
            Rect(p, frame, row, 5, 39 + bob, 14, 4, c.CoatShadow);
            Rect(p, frame, row, 6, 41 + bob, 12, 2, c.CoatLight);

            // Arms swing in opposition to the legs.
            int armSwing = frame == 1 ? 2 : frame == 3 ? -2 : 0;
            Rect(p, frame, row, 1, 22 + bob + armSwing, 4, 17, c.Outline);
            Rect(p, frame, row, 2, 23 + bob + armSwing, 2, 13, c.Coat);
            Rect(p, frame, row, 1, 36 + bob + armSwing, 4, 5, c.Glove);
            Rect(p, frame, row, 18, 22 + bob - armSwing, 4, 17, c.Outline);
            Rect(p, frame, row, 19, 23 + bob - armSwing, 2, 13, c.Coat);
            Rect(p, frame, row, 18, 36 + bob - armSwing, 4, 5, c.Glove);
            Rect(p, frame, row, 17, 24 + bob, 4, 11, c.Hood);
            Rect(p, frame, row, 18, 26 + bob, 2, 2, c.CoatLight);
            Rect(p, frame, row, 18, 30 + bob, 1, 2, c.Amber);

            DrawLeg(p, frame, row, 4 + leftStep, 43 + bob, c.CoatShadow, c);
            DrawLeg(p, frame, row, 12 + rightStep, 43 + bob, c.Coat, c);
            Pixel(p, frame, row, 6, 24 + bob, c.CoatLight);
            Pixel(p, frame, row, 15, 24 + bob, c.CoatLight);
            Pixel(p, frame, row, 7, 36 + bob, c.Amber);
        }

        private static void DrawNorth(Color[] p, int frame, int row)
        {
            Palette c = new Palette();
            int bob = frame == 2 ? 1 : 0;
            int leftStep = frame == 1 ? -2 : frame == 3 ? 2 : 0;
            int rightStep = -leftStep;

            // Back of hood: no visible face, only a dark rim and fabric folds.
            Rect(p, frame, row, 5, 3 + bob, 14, 17, c.Outline);
            Rect(p, frame, row, 6, 4 + bob, 12, 12, c.Hood);
            Rect(p, frame, row, 7, 5 + bob, 10, 3, c.HoodLight);
            Rect(p, frame, row, 6, 14 + bob, 12, 4, c.CoatShadow);

            // Compact radio pack and its antenna are prominent from behind.
            Rect(p, frame, row, 7, 17 + bob, 8, 18, c.Outline);
            Rect(p, frame, row, 8, 18 + bob, 6, 15, c.Hood);
            Rect(p, frame, row, 9, 20 + bob, 4, 9, c.Coat);
            Rect(p, frame, row, 10, 18 + bob, 2, 2, c.Amber);
            Rect(p, frame, row, 11, 13 + bob, 1, 6, c.Outline);
            Rect(p, frame, row, 12, 12 + bob, 1, 4, c.CoatLight);

            Rect(p, frame, row, 3, 19 + bob, 18, 26, c.Outline);
            Rect(p, frame, row, 4, 20 + bob, 16, 23, c.Coat);
            Rect(p, frame, row, 5, 22 + bob, 2, 17, c.CoatShadow);
            Rect(p, frame, row, 17, 22 + bob, 2, 17, c.CoatShadow);
            Rect(p, frame, row, 7, 21 + bob, 1, 17, c.CoatLight);
            Rect(p, frame, row, 15, 21 + bob, 1, 17, c.CoatLight);
            Rect(p, frame, row, 9, 35 + bob, 4, 5, c.Strap);
            Rect(p, frame, row, 10, 36 + bob, 2, 3, c.Amber);

            int armSwing = frame == 1 ? 2 : frame == 3 ? -2 : 0;
            Rect(p, frame, row, 1, 22 + bob + armSwing, 4, 17, c.Outline);
            Rect(p, frame, row, 2, 23 + bob + armSwing, 2, 13, c.Coat);
            Rect(p, frame, row, 1, 36 + bob + armSwing, 4, 5, c.Glove);
            Rect(p, frame, row, 18, 22 + bob - armSwing, 4, 17, c.Outline);
            Rect(p, frame, row, 19, 23 + bob - armSwing, 2, 13, c.Coat);
            Rect(p, frame, row, 18, 36 + bob - armSwing, 4, 5, c.Glove);

            DrawLeg(p, frame, row, 4 + leftStep, 43 + bob, c.CoatShadow, c);
            DrawLeg(p, frame, row, 12 + rightStep, 43 + bob, c.Coat, c);
        }

        private static void DrawSide(Color[] p, int frame, int row, bool mirror)
        {
            Palette c = new Palette();
            int bob = frame == 2 ? 1 : 0;
            int frontLegStep = frame == 1 ? 3 : frame == 3 ? -2 : 0;
            int backLegStep = -frontLegStep;
            int armSwing = frame == 1 ? -2 : frame == 3 ? 2 : 0;

            // Profile hood and respirator point toward the direction of travel.
            Rect(p, frame, row, 7, 4 + bob, 12, 15, c.Outline, mirror);
            Rect(p, frame, row, 8, 5 + bob, 10, 11, c.Hood, mirror);
            Rect(p, frame, row, 13, 8 + bob, 6, 7, c.Skin, mirror);
            Rect(p, frame, row, 14, 11 + bob, 6, 4, c.Mask, mirror);
            Rect(p, frame, row, 17, 11 + bob, 2, 1, c.MaskLight, mirror);
            Rect(p, frame, row, 8, 15 + bob, 9, 4, c.CoatShadow, mirror);

            // Radio pack sits behind the shoulder; chest strap and utility pouch
            // remain visible in profile so left/right movement is not a flipped blank.
            Rect(p, frame, row, 3, 22 + bob, 6, 17, c.Outline, mirror);
            Rect(p, frame, row, 4, 23 + bob, 4, 13, c.Hood, mirror);
            Rect(p, frame, row, 8, 18 + bob, 11, 27, c.Outline, mirror);
            Rect(p, frame, row, 9, 19 + bob, 9, 24, c.Coat, mirror);
            Rect(p, frame, row, 9, 23 + bob, 2, 16, c.CoatShadow, mirror);
            Rect(p, frame, row, 15, 23 + bob, 1, 17, c.CoatLight, mirror);
            Rect(p, frame, row, 12, 28 + bob, 5, 3, c.Strap, mirror);
            Rect(p, frame, row, 13, 29 + bob, 3, 2, c.Amber, mirror);
            Rect(p, frame, row, 16, 23 + bob + armSwing, 4, 17, c.Outline, mirror);
            Rect(p, frame, row, 17, 24 + bob + armSwing, 2, 12, c.Coat, mirror);
            Rect(p, frame, row, 16, 36 + bob + armSwing, 4, 5, c.Glove, mirror);

            // Side-on gait separates the near and far boot silhouettes.
            Rect(p, frame, row, 8 + backLegStep, 43 + bob, 6, 14, c.Outline, mirror);
            Rect(p, frame, row, 9 + backLegStep, 44 + bob, 4, 12, c.CoatShadow, mirror);
            Rect(p, frame, row, 12 + frontLegStep, 43 + bob, 6, 14, c.Outline, mirror);
            Rect(p, frame, row, 13 + frontLegStep, 44 + bob, 4, 12, c.Coat, mirror);
            Rect(p, frame, row, 7 + backLegStep, 56 + bob, 7, 7, c.Outline, mirror);
            Rect(p, frame, row, 8 + backLegStep, 57 + bob, 5, 5, c.Boot, mirror);
            Rect(p, frame, row, 12 + frontLegStep, 56 + bob, 7, 7, c.Outline, mirror);
            Rect(p, frame, row, 13 + frontLegStep, 57 + bob, 5, 5, c.Boot, mirror);
            Pixel(p, frame, row, 14, 25 + bob, c.CoatLight, mirror);
            Pixel(p, frame, row, 15, 31 + bob, c.Amber, mirror);
        }

        private static void DrawLeg(Color[] p, int frame, int row, int x, int y, Color trousers, Palette c)
        {
            Rect(p, frame, row, x, y, 7, 15, c.Outline);
            Rect(p, frame, row, x + 1, y + 1, 5, 12, trousers);
            Rect(p, frame, row, x + 2, y + 5, 3, 1, c.CoatLight);
            Rect(p, frame, row, x, y + 13, 7, 7, c.Outline);
            Rect(p, frame, row, x + 1, y + 14, 5, 5, c.Boot);
            Rect(p, frame, row, x + 1, y + 18, 5, 1, c.CoatLight);
        }

        private static void Rect(Color[] p, int frame, int row, int x, int y, int width, int height, Color color, bool mirror = false)
        {
            for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++)
                Pixel(p, frame, row, px, py, color, mirror);
        }

        private static void Pixel(Color[] p, int frame, int row, int x, int y, Color color, bool mirror = false)
        {
            if (mirror)
                x = FrameWidth - 1 - x;

            if ((uint)x >= FrameWidth || (uint)y >= FrameHeight)
                return;

            int textureX = frame * CellWidth + 1 + x;
            int textureY = row * FrameHeight + y;
            p[textureY * TextureWidth + textureX] = color;
        }

        private sealed class Palette
        {
            public Color Outline { get; } = new Color(12, 22, 31);
            public Color Hood { get; } = new Color(25, 39, 49);
            public Color HoodLight { get; } = new Color(47, 66, 76);
            public Color Coat { get; } = new Color(54, 78, 88);
            public Color CoatLight { get; } = new Color(88, 116, 122);
            public Color CoatShadow { get; } = new Color(34, 53, 64);
            public Color Mask { get; } = new Color(111, 145, 148);
            public Color MaskLight { get; } = new Color(169, 194, 183);
            public Color Skin { get; } = new Color(155, 139, 119);
            public Color Strap { get; } = new Color(25, 38, 47);
            public Color Amber { get; } = new Color(196, 139, 76);
            public Color Glove { get; } = new Color(30, 43, 51);
            public Color Boot { get; } = new Color(18, 28, 37);
        }
    }
}

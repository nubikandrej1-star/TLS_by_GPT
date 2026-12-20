using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TLS.GameObjects
{
    /// <summary>
    /// Builds the survivor's 24x64 pixel-art sprite at runtime. The 22x64
    /// frame at x=1 preserves the source rectangle expected by the player object.
    /// </summary>
    public static class PlayerTextureFactory
    {
        public const int TextureWidth = 24;
        public const int TextureHeight = 64;
        public static readonly Rectangle PlayerFrame = new Rectangle(1, 0, 22, 64);

        public static Texture2D Create(GraphicsDevice graphicsDevice)
        {
            var texture = new Texture2D(graphicsDevice, TextureWidth, TextureHeight);
            texture.SetData(BuildPixels());
            return texture;
        }

        public static Color[] BuildPixels()
        {
            var pixels = new Color[TextureWidth * TextureHeight];
            DrawSurvivor(pixels);
            return pixels;
        }

        private static void DrawSurvivor(Color[] pixels)
        {
            Color outline = new Color(12, 22, 31);
            Color hood = new Color(25, 39, 49);
            Color hoodLight = new Color(47, 66, 76);
            Color coat = new Color(54, 78, 88);
            Color coatLight = new Color(88, 116, 122);
            Color coatShadow = new Color(34, 53, 64);
            Color mask = new Color(111, 145, 148);
            Color maskLight = new Color(169, 194, 183);
            Color skin = new Color(155, 139, 119);
            Color strap = new Color(25, 38, 47);
            Color amber = new Color(196, 139, 76);
            Color glove = new Color(30, 43, 51);
            Color boot = new Color(18, 28, 37);

            // Hood silhouette and face.
            Rect(pixels, 5, 3, 14, 16, outline);
            Rect(pixels, 6, 3, 12, 2, hoodLight);
            Rect(pixels, 4, 6, 16, 9, hood);
            Rect(pixels, 6, 7, 12, 9, skin);
            Rect(pixels, 6, 8, 12, 2, hoodLight);
            Rect(pixels, 7, 10, 10, 6, mask);
            Rect(pixels, 8, 10, 2, 1, maskLight);
            Rect(pixels, 13, 10, 2, 1, maskLight);
            Rect(pixels, 9, 13, 1, 2, outline);
            Rect(pixels, 14, 13, 1, 2, outline);
            Rect(pixels, 8, 16, 8, 3, strap);

            // Long weatherproof coat and shoulders.
            Rect(pixels, 3, 18, 18, 27, outline);
            Rect(pixels, 4, 19, 16, 24, coat);
            Rect(pixels, 5, 19, 12, 3, hoodLight);
            Rect(pixels, 4, 23, 3, 17, coatShadow);
            Rect(pixels, 17, 23, 2, 16, coatShadow);
            Rect(pixels, 8, 22, 1, 18, coatLight);
            Rect(pixels, 13, 22, 1, 18, coatLight);
            Rect(pixels, 10, 23, 2, 17, coatShadow);
            Rect(pixels, 9, 27, 4, 2, strap);
            Rect(pixels, 8, 31, 7, 2, strap);
            Rect(pixels, 9, 32, 4, 2, amber);
            Rect(pixels, 5, 39, 14, 4, coatShadow);
            Rect(pixels, 6, 41, 12, 2, coatLight);

            // Arms, cuffs, gloves, and a compact radio pack.
            Rect(pixels, 1, 22, 4, 17, outline);
            Rect(pixels, 2, 23, 2, 13, coat);
            Rect(pixels, 1, 36, 4, 5, glove);
            Rect(pixels, 18, 22, 4, 17, outline);
            Rect(pixels, 19, 23, 2, 13, coat);
            Rect(pixels, 18, 36, 4, 5, glove);
            Rect(pixels, 17, 24, 4, 11, hood);
            Rect(pixels, 18, 26, 2, 2, coatLight);
            Rect(pixels, 18, 30, 1, 2, amber);

            // Separate trouser legs and heavy boots.
            Rect(pixels, 4, 43, 7, 15, outline);
            Rect(pixels, 5, 44, 5, 12, coatShadow);
            Rect(pixels, 12, 43, 7, 15, outline);
            Rect(pixels, 13, 44, 5, 12, coat);
            Rect(pixels, 6, 48, 3, 1, coatLight);
            Rect(pixels, 14, 48, 3, 1, coatLight);
            Rect(pixels, 4, 56, 7, 7, outline);
            Rect(pixels, 5, 57, 5, 5, boot);
            Rect(pixels, 12, 56, 7, 7, outline);
            Rect(pixels, 13, 57, 5, 5, boot);
            Rect(pixels, 5, 61, 5, 1, coatLight);
            Rect(pixels, 13, 61, 5, 1, coatLight);

            // Tiny reflective stitching keeps the silhouette readable in darkness.
            Pixel(pixels, 6, 24, coatLight);
            Pixel(pixels, 15, 24, coatLight);
            Pixel(pixels, 7, 36, amber);
            Pixel(pixels, 16, 38, coatLight);
            Pixel(pixels, 8, 45, coatLight);
            Pixel(pixels, 15, 45, coatLight);
        }

        private static void Rect(Color[] pixels, int x, int y, int width, int height, Color color)
        {
            for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++)
                Pixel(pixels, px, py, color);
        }

        private static void Pixel(Color[] pixels, int x, int y, Color color)
        {
            int textureX = x + 1;
            if ((uint)textureX >= TextureWidth || (uint)y >= TextureHeight)
                return;

            pixels[y * TextureWidth + textureX] = color;
        }
    }
}
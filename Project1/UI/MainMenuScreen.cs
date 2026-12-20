using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TLS.UI
{
    /// <summary>Animated title screen for the station's first signal lock.</summary>
    public sealed class MainMenuScreen
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private float _time;

        public MainMenuScreen(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
        }

        public void Update(GameTime gameTime) =>
            _time += (float)gameTime.ElapsedGameTime.TotalSeconds;

        public void Draw(SpriteBatch batch, int width, int height)
        {
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            batch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(3, 7, 12));
            for (int i = 0; i < 18; i++)
            {
                int x = i * width / 15 - 55;
                int h = 80 + (i * 43 % 180);
                batch.Draw(_pixel, new Rectangle(x, height - h, 40 + i % 4 * 16, h), new Color(7, 14, 21));
                for (int j = 0; j < 5; j++)
                    if ((i + j * 3) % 4 == 0)
                        batch.Draw(_pixel, new Rectangle(x + 8 + j % 3 * 12, height - h + 17 + j * 19, 4, 5),
                            new Color(49, 83, 77, 90));
            }

            int towerX = width * 3 / 4;
            batch.Draw(_pixel, new Rectangle(towerX, height / 2 - 145, 4, 235), new Color(31, 47, 53));
            batch.Draw(_pixel, new Rectangle(towerX - 62, height / 2 - 120, 128, 3), new Color(47, 68, 70));
            batch.Draw(_pixel, new Rectangle(towerX - 2, height / 2 - 167, 8, 22), new Color(87, 129, 116));
            batch.Draw(_pixel, new Rectangle(towerX - 170, height / 2 + 85, 350, 5), new Color(13, 24, 29));

            float pulse = 0.5f + 0.5f * MathF.Sin(_time * 1.35f);
            for (int ring = 0; ring < 6; ring++)
            {
                int radius = 35 + ring * 33 + (int)(pulse * 12);
                for (int segment = 0; segment < 48; segment++)
                {
                    if ((segment + ring * 5) % 9 == 0) continue;
                    double angle = segment * Math.PI * 2 / 48.0;
                    int x = towerX + (int)(Math.Cos(angle) * radius);
                    int y = height / 2 - 155 + (int)(Math.Sin(angle) * radius * 0.58);
                    batch.Draw(_pixel, new Rectangle(x, y, 2, 2), new Color(76, 139, 122, 24 + ring * 12));
                }
            }

            for (int i = 0; i < 24; i++)
            {
                int y = (int)((i * 31 + _time * (7 + i % 3 * 3)) % height);
                int x = (i * 83 + (int)(Math.Sin(_time * 0.22f + i) * 14)) % width;
                batch.Draw(_pixel, new Rectangle(x, y, 1, 1), new Color(132, 159, 150, 55));
            }

            batch.Draw(_pixel, new Rectangle(54, 76, 3, 245), new Color(103, 160, 137, 190));
            batch.DrawString(_font, "FIELD ARCHIVE  /  04", new Vector2(72, 82), new Color(122, 164, 148));
            batch.DrawString(_font, "THE LAST", new Vector2(68, 128), new Color(220, 226, 215));
            batch.DrawString(_font, "SIGNAL", new Vector2(68, 164), new Color(220, 226, 215));
            batch.DrawString(_font, "97.3 MHz  //  CARRIER DETECTED", new Vector2(72, 218), new Color(133, 168, 153));
            batch.Draw(_pixel, new Rectangle(72, 254, 340, 1), new Color(75, 111, 102, 130));

            byte promptAlpha = (byte)(135 + 100 * pulse);
            batch.DrawString(_font, "ENTER  /  BEGIN", new Vector2(72, 286), new Color(225, 225, 209, promptAlpha));
            batch.DrawString(_font, "ESC  /  EXIT", new Vector2(72, 310), new Color(129, 148, 143, 200));
            batch.DrawString(_font, "ORIGINAL MENU SCORE  //  32 SEC LOOP", new Vector2(72, height - 38),
                new Color(81, 109, 105, 170));
            batch.End();
        }
    }
}
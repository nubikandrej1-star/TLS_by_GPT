using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.Systems;

namespace TLS.UI
{
    /// <summary>26-second prologue with an original generated score and timed sound-design cues.</summary>
    public sealed class IntroCutscene
    {
        public const float Duration = 26f;
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private readonly CinematicAudioSystem _audio;
        private readonly CutsceneMusic _music;
        private float _time;
        private static readonly (float Time, int Cue)[] Cues =
        {
            (0.8f, 0), (5.6f, 1), (11.0f, 2), (16.0f, 3), (22.0f, 1)
        };

        public IntroCutscene(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
            _audio = new CinematicAudioSystem();
            _music = new CutsceneMusic();
            _music.Play();
        }

        public bool IsComplete => _time >= Duration;

        public void Update(GameTime gameTime)
        {
            float previous = _time;
            _time = Math.Min(Duration, _time + (float)gameTime.ElapsedGameTime.TotalSeconds);
            foreach ((float time, int cue) in Cues)
                if (previous < time && _time >= time)
                    _audio.Play(cue);
            _audio.Update();
            if (IsComplete)
            {
                _audio.StopAll();
                _music.Stop();
            }
        }

        public void StopAudio()
        {
            _audio.StopAll();
            _music.Stop();
        }

        public void Dispose()
        {
            _audio.Dispose();
            _music.Dispose();
        }

        public void Draw(SpriteBatch batch, int width, int height)
        {
            // Clear the full physical viewport first; the authored composition is
            // then fitted into a centered 16:9 canvas with undistorted pixel art.
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            batch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(2, 5, 10));
            batch.End();

            UiViewportLayout layout = UiViewportLayout.Create(width, height);
            const int canvasWidth = UiViewportLayout.DesignWidth;
            const int canvasHeight = UiViewportLayout.DesignHeight;
            batch.Begin(
                samplerState: SamplerState.PointClamp,
                blendState: BlendState.AlphaBlend,
                transformMatrix: layout.Transform);
            batch.Draw(_pixel, new Rectangle(0, 0, canvasWidth, canvasHeight), new Color(2, 5, 10));




            float camera = MathF.Sin(_time * 0.19f) * 22f;
            DrawSkyline(batch, canvasWidth, canvasHeight, camera);
            if (_time < 5.5f)
                DrawStation(batch, canvasWidth, canvasHeight, camera);
            else if (_time < 10.5f)
                DrawControlRoom(batch, canvasWidth, canvasHeight);
            else if (_time < 15.5f)
                DrawBlackout(batch, canvasWidth, canvasHeight, camera);
            else if (_time < 20.5f)
                DrawSignal(batch, canvasWidth, canvasHeight);
            else
                DrawSilhouette(batch, canvasWidth, canvasHeight);

            DrawRainAndDust(batch, canvasWidth, canvasHeight);
            DrawInterference(batch, canvasWidth, canvasHeight);
            batch.Draw(_pixel, new Rectangle(0, 0, canvasWidth, 54), new Color(1, 4, 8, 205));
            batch.Draw(_pixel, new Rectangle(0, canvasHeight - 112, canvasWidth, 112), new Color(1, 4, 8, 232));
            DrawNarrative(batch, canvasWidth, canvasHeight);
            batch.End();
        
        }

        private void DrawSkyline(SpriteBatch batch, int width, int height, float camera)
        {
            batch.Draw(_pixel, new Rectangle(0, height / 2, width, height / 2), new Color(7, 13, 20));
            for (int i = 0; i < 13; i++)
            {
                int x = (int)(i * width / 11f - camera * (0.25f + i % 3 * 0.08f));
                int buildingHeight = 55 + (i * 37 % 115);
                batch.Draw(_pixel, new Rectangle(x, height / 2 - buildingHeight, 48 + i % 3 * 19, buildingHeight),
                    new Color(8 + i % 3 * 2, 16 + i % 4 * 2, 25 + i % 3 * 3));
                for (int w = 0; w < 3; w++)
                    for (int h = 0; h < buildingHeight / 17; h++)
                        if ((i * 7 + w * 3 + h * 5) % 9 == 0)
                            batch.Draw(_pixel, new Rectangle(x + 8 + w * 13, height / 2 - buildingHeight + 9 + h * 15, 4, 5),
                                new Color(116, 139, 127, 85));
            }
            batch.Draw(_pixel, new Rectangle(0, height / 2, width, 2), new Color(49, 69, 77, 110));
        }

        private void DrawStation(SpriteBatch batch, int width, int height, float camera)
        {
            int x = width / 2 - 105 + (int)camera;
            batch.Draw(_pixel, new Rectangle(x - 42, height - 184, 250, 120), new Color(10, 19, 26));
            batch.Draw(_pixel, new Rectangle(x - 26, height - 212, 218, 28), new Color(14, 25, 32));
            batch.Draw(_pixel, new Rectangle(x + 72, height - 310, 5, 98), new Color(35, 48, 55));
            batch.Draw(_pixel, new Rectangle(x + 26, height - 309, 96, 3), new Color(45, 61, 68));
            batch.Draw(_pixel, new Rectangle(x + 73, height - 330, 3, 22), new Color(68, 91, 96));
            batch.Draw(_pixel, new Rectangle(x - 10, height - 160, 44, 45), new Color(17, 32, 38));
            batch.Draw(_pixel, new Rectangle(x + 112, height - 162, 38, 47),
                new Color(90, 123, 113, (int)(100 + 45 * (0.5 + 0.5 * Math.Sin(_time * 3.1)))));
            batch.Draw(_pixel, new Rectangle(x - 55, height - 64, 285, 8), new Color(4, 8, 13));
            batch.Draw(_pixel, new Rectangle(x + 62, height - 222, 24, 10), new Color(115, 143, 132, 150));
        }

        private void DrawControlRoom(SpriteBatch batch, int width, int height)
        {
            batch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(5, 10, 16, 120));
            batch.Draw(_pixel, new Rectangle(width / 2 - 260, height / 2 - 105, 520, 230), new Color(14, 23, 29));
            batch.Draw(_pixel, new Rectangle(width / 2 - 232, height / 2 - 76, 464, 124), new Color(4, 11, 17));
            for (int i = 0; i < 5; i++)
            {
                int x = width / 2 - 214 + i * 87;
                batch.Draw(_pixel, new Rectangle(x, height / 2 - 58, 70, 76), new Color(11, 25, 30));
                batch.Draw(_pixel, new Rectangle(x + 5, height / 2 - 52, 60, 42),
                    new Color(17, 51 + i * 4, 55 + i * 3, 220));
                for (int line = 0; line < 4; line++)
                    batch.Draw(_pixel, new Rectangle(x + 10, height / 2 - 43 + line * 8, 35 + line % 2 * 14, 2),
                        new Color(99, 159, 142, 135));
                batch.Draw(_pixel, new Rectangle(x + 8, height / 2 + 27, 5, 5), new Color(175, 125, 77));
            }
            batch.Draw(_pixel, new Rectangle(width / 2 - 290, height / 2 + 83, 580, 13), new Color(24, 31, 35));
            batch.Draw(_pixel, new Rectangle(width / 2 - 190, height / 2 + 96, 380, 70), new Color(8, 13, 18));
        }

        private void DrawBlackout(SpriteBatch batch, int width, int height, float camera)
        {
            batch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(1, 4, 9, 155));
            for (int i = 0; i < 7; i++)
            {
                int x = (int)(i * width / 6f - camera * 0.4f);
                batch.Draw(_pixel, new Rectangle(x, height - 155 - i % 3 * 24, 4, 130 + i % 3 * 24),
                    new Color(19, 29, 34));
                batch.Draw(_pixel, new Rectangle(x - 8, height - 155 - i % 3 * 24, 22, 5), new Color(26, 38, 43));
            }
            float flicker = 0.5f + 0.5f * MathF.Sin(_time * 12.7f);
            if (flicker > 0.83f)
                batch.Draw(_pixel, new Rectangle(width / 2 - 125, height / 2 - 62, 250, 125),
                    new Color(91, 115, 107, 24));
            batch.Draw(_pixel, new Rectangle(width / 2 - 2, height / 2 - 30, 4, 60), new Color(95, 127, 118, 130));
        }

        private void DrawSignal(SpriteBatch batch, int width, int height)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin((_time - 25.5f) * 2.4f);
            int centerX = width / 2;
            int centerY = height / 2 - 15;
            for (int ring = 0; ring < 8; ring++)
            {
                int radius = 35 + ring * 31 + (int)(pulse * 16);
                int thickness = ring % 2 == 0 ? 2 : 1;
                for (int segment = 0; segment < 44; segment++)
                {
                    double angle = segment * Math.PI * 2.0 / 44.0;
                    if ((segment + ring * 3) % 7 == 0) continue;
                    int x = centerX + (int)(Math.Cos(angle) * radius);
                    int y = centerY + (int)(Math.Sin(angle) * radius * 0.55);
                    batch.Draw(_pixel, new Rectangle(x, y, thickness + 1, thickness), new Color(91, 157, 145, 65 + ring * 12));
                }
            }
            for (int i = 0; i < 5; i++)
            {
                int y = centerY - 45 + i * 22;
                int offset = (int)(Math.Sin(_time * 4.1f + i) * 25);
                batch.Draw(_pixel, new Rectangle(centerX - 210 + offset, y, 420 - i * 23, 2),
                    new Color(107, 178, 157, 65 + i * 17));
            }
            batch.Draw(_pixel, new Rectangle(centerX - 3, centerY - 3, 6, 6), new Color(174, 211, 183));
        }

        private void DrawSilhouette(SpriteBatch batch, int width, int height)
        {
            float reveal = Math.Clamp((_time - 20.5f) / 2.2f, 0f, 1f);
            int x = width / 2 - 14;
            int y = height - 195;
            Color shadow = new Color(2, 5, 9, (int)(235 * reveal));
            batch.Draw(_pixel, new Rectangle(x - 10, y, 20, 22), shadow);
            batch.Draw(_pixel, new Rectangle(x - 15, y + 23, 30, 65), shadow);
            batch.Draw(_pixel, new Rectangle(x - 23, y + 33, 9, 48), shadow);
            batch.Draw(_pixel, new Rectangle(x + 14, y + 33, 9, 48), shadow);
            batch.Draw(_pixel, new Rectangle(x - 13, y + 86, 11, 52), shadow);
            batch.Draw(_pixel, new Rectangle(x + 2, y + 86, 11, 52), shadow);
            batch.Draw(_pixel, new Rectangle(0, height - 45, width, 45), new Color(1, 3, 7, 210));
            batch.Draw(_pixel, new Rectangle(width / 2 - 180, height - 57, 360, 1), new Color(88, 132, 121, 100));
        }

        private void DrawRainAndDust(SpriteBatch batch, int width, int height)
        {
            for (int i = 0; i < 82; i++)
            {
                int x = (int)((i * 97 + _time * (22 + i % 5 * 7)) % width);
                int y = (int)((i * 53 + _time * (34 + i % 4 * 9)) % height);
                int length = 3 + i % 5;
                batch.Draw(_pixel, new Rectangle(x, y, 1, length), new Color(113, 145, 150, 38));
            }
            for (int i = 0; i < 22; i++)
            {
                int x = (int)((i * 137 + Math.Sin(_time * 0.4f + i) * 28 + width) % width);
                int y = (int)((i * 71 - _time * (3 + i % 3) + height * 4) % height);
                batch.Draw(_pixel, new Rectangle(x, y, 2, 2), new Color(149, 164, 153, 65));
            }
        }

        private void DrawInterference(SpriteBatch batch, int width, int height)
        {
            float strength = _time > 25f ? 0.65f : 0.22f;
            for (int i = 0; i < 10; i++)
            {
                int y = (int)((i * 61 + _time * (9 + i % 3 * 7)) % height);
                int x = (int)((Math.Sin(_time * 2.2f + i) * 0.5 + 0.5) * width * 0.35);
                int lineWidth = (int)(width * (0.25 + 0.55 * Math.Abs(Math.Sin(_time + i * 1.7))));
                batch.Draw(_pixel, new Rectangle(x, y, lineWidth, 1 + i % 2),
                    new Color(125, 174, 161, (int)(strength * 75)));
            }
        }

        private void DrawNarrative(SpriteBatch batch, int width, int height)
        {
            string header = "THE LAST SIGNAL  /  ARCHIVE FRAGMENT 04";
            string subtitle = _time < 5.5f
                ? "NORTH ATLANTIC  //  STATION 04  //  LAST LOG: 02:17"
                : _time < 10.5f
                    ? "THE EVACUATION ORDER WAS SIGNED. NO ONE REMEMBERS SIGNING IT."
                    : _time < 15.5f
                        ? "AT 02:17, EVERY CLOCK STOPPED. THE RECEIVER KEPT COUNTING."
                        : _time < 20.5f
                            ? "97.3 MHz  //  THE VOICE ON THE TAPE HAS NOT BEEN RECORDED YET."
                            : "THE FINAL ENTRY IS IN YOUR HANDWRITING. YOU HAVE NEVER BEEN HERE.";

            int alpha = (int)(150 + 90 * Math.Min(1f, Math.Min(_time % 5.5f, 5.5f - _time % 5.5f) / 0.7f));
            batch.DrawString(_font, header, new Vector2(34, 28), new Color(176, 207, 190, 235));
            batch.Draw(_pixel, new Rectangle(34, height - 100, width - 68, 1), new Color(99, 140, 130, 95));
            batch.Draw(_pixel, new Rectangle(34, height - 98, 3, 54), new Color(112, 171, 148, 190));
            batch.DrawString(_font, subtitle, new Vector2(48, height - 88), new Color(223, 227, 214, alpha));
            batch.DrawString(_font, "PRESS ENTER TO SKIP", new Vector2(width - 230, height - 27),
                new Color(202, 216, 205, 235));
            batch.Draw(_pixel, new Rectangle(34, height - 36, width - 68, 1), new Color(66, 90, 91, 90));
        }
    }
}
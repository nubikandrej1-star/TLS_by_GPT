using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TLS.Systems;

namespace TLS.UI
{
    public enum MainMenuAction { None, StartGame, ExitGame, SettingsChanged }

    /// <summary>Atmospheric title screen with keyboard navigation and persistent settings.</summary>
    public sealed class MainMenuScreen
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private float _time;
        private bool _settingsOpen;
        private int _selected;
        private static readonly string[] MainOptions = { "START", "SETTINGS", "EXIT" };
        private static readonly string[] SettingsOptions = { "LANGUAGE", "MASTER VOLUME", "DISPLAY", "BACK" };

        public MainMenuScreen(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
        }

        public MainMenuAction Update(GameTime gameTime, KeyboardState keyboard,
            KeyboardState previousKeyboard, GameSettings settings)
        {
            _time += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (Pressed(keyboard, previousKeyboard, Keys.Up))
                _selected = (_selected + (_settingsOpen ? SettingsOptions.Length : MainOptions.Length) - 1) %
                    (_settingsOpen ? SettingsOptions.Length : MainOptions.Length);
            if (Pressed(keyboard, previousKeyboard, Keys.Down))
                _selected = (_selected + 1) % (_settingsOpen ? SettingsOptions.Length : MainOptions.Length);

            if (_settingsOpen)
            {
                if (Pressed(keyboard, previousKeyboard, Keys.Escape))
                {
                    _settingsOpen = false;
                    _selected = 1;
                    return MainMenuAction.None;
                }

                if (_selected == 0 && (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                    Pressed(keyboard, previousKeyboard, Keys.Right) ||
                    Pressed(keyboard, previousKeyboard, Keys.Enter)))
                {
                    settings.Language = settings.Language == GameLanguage.English
                        ? GameLanguage.Ukrainian : GameLanguage.English;
                    return MainMenuAction.SettingsChanged;
                }
                if (_selected == 1 && (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                    Pressed(keyboard, previousKeyboard, Keys.Right)))
                {
                    float delta = keyboard.IsKeyDown(Keys.Left) ? -0.05f : 0.05f;
                    settings.MasterVolume = Math.Clamp(
                        MathF.Round((settings.MasterVolume + delta) * 20f) / 20f, 0f, 1f);
                    return MainMenuAction.SettingsChanged;
                }
                if (_selected == 2 && (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                    Pressed(keyboard, previousKeyboard, Keys.Right) ||
                    Pressed(keyboard, previousKeyboard, Keys.Enter)))
                {
                    settings.Fullscreen = !settings.Fullscreen;
                    return MainMenuAction.SettingsChanged;
                }
                if (_selected == 3 && Pressed(keyboard, previousKeyboard, Keys.Enter))
                {
                    _settingsOpen = false;
                    _selected = 1;
                }
                return MainMenuAction.None;
            }

            if (Pressed(keyboard, previousKeyboard, Keys.Enter))
            {
                if (_selected == 0) return MainMenuAction.StartGame;
                if (_selected == 1)
                {
                    _settingsOpen = true;
                    _selected = 0;
                }
                if (_selected == 2) return MainMenuAction.ExitGame;
            }
            return MainMenuAction.None;
        }

        public void Draw(SpriteBatch batch, int width, int height, GameSettings settings)
        {
            // Clear the full physical viewport first; the authored composition is
            // then fitted into a centered 16:9 canvas with undistorted pixel art.
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            batch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(3, 7, 12));
            batch.End();

            UiViewportLayout layout = UiViewportLayout.Create(width, height);
            const int canvasWidth = UiViewportLayout.DesignWidth;
            const int canvasHeight = UiViewportLayout.DesignHeight;
            batch.Begin(
                samplerState: SamplerState.PointClamp,
                blendState: BlendState.AlphaBlend,
                transformMatrix: layout.Transform);
            batch.Draw(_pixel, new Rectangle(0, 0, canvasWidth, canvasHeight), new Color(3, 7, 12));



            batch.Draw(_pixel, new Rectangle(0, canvasHeight / 3, canvasWidth, canvasHeight / 3), new Color(10, 23, 29, 75));
            int horizonY = canvasHeight * 3 / 4;
            batch.Draw(_pixel, new Rectangle(0, horizonY, canvasWidth, 2), new Color(55, 83, 78, 65));
            for (int band = 0; band < 7; band++)
            {
                int bandWidth = canvasWidth - band * canvasWidth / 10;
                batch.Draw(_pixel, new Rectangle((canvasWidth - bandWidth) / 2, horizonY - 18 + band * 5,
                    bandWidth, 1), new Color(61, 105, 91, 28 - band * 3));
            }
            for (int i = 0; i < 18; i++)
            {
                int x = i * canvasWidth / 15 - 55;
                int h = 80 + (i * 43 % 180);
                batch.Draw(_pixel, new Rectangle(x, canvasHeight - h, 40 + i % 4 * 16, h), new Color(7, 14, 21));
                for (int j = 0; j < 5; j++)
                    if ((i + j * 3) % 4 == 0)
                        batch.Draw(_pixel, new Rectangle(x + 8 + j % 3 * 12, canvasHeight - h + 17 + j * 19, 4, 5),
                            new Color(49, 83, 77, 90));
            }

            int towerX = canvasWidth * 3 / 4;
            batch.Draw(_pixel, new Rectangle(towerX, canvasHeight / 2 - 145, 4, 235), new Color(31, 47, 53));
            batch.Draw(_pixel, new Rectangle(towerX - 62, canvasHeight / 2 - 120, 128, 3), new Color(47, 68, 70));
            batch.Draw(_pixel, new Rectangle(towerX - 2, canvasHeight / 2 - 167, 8, 22), new Color(87, 129, 116));
            float beacon = 0.5f + 0.5f * MathF.Sin(_time * 1.8f);
            batch.Draw(_pixel, new Rectangle(towerX - 1, canvasHeight / 2 - 176, 6, 6),
                new Color(154, 190, 160, (int)(120 + beacon * 110)));
            for (int ray = 0; ray < 3; ray++)
            {
                int rayWidth = 150 + ray * 90;
                batch.Draw(_pixel, new Rectangle(towerX - rayWidth / 2, canvasHeight / 2 - 173 + ray * 3,
                    rayWidth, 1), new Color(102, 158, 133, (int)(18 + beacon * 18 - ray * 4)));
            }
            batch.Draw(_pixel, new Rectangle(towerX - 170, canvasHeight / 2 + 85, 350, 5), new Color(13, 24, 29));

            float pulse = 0.5f + 0.5f * MathF.Sin(_time * 1.35f);
            for (int ring = 0; ring < 6; ring++)
            {
                int radius = 35 + ring * 33 + (int)(pulse * 12);
                for (int segment = 0; segment < 48; segment++)
                {
                    if ((segment + ring * 5) % 9 == 0) continue;
                    double angle = segment * Math.PI * 2 / 48.0;
                    int x = towerX + (int)(Math.Cos(angle) * radius);
                    int y = canvasHeight / 2 - 155 + (int)(Math.Sin(angle) * radius * 0.58);
                    batch.Draw(_pixel, new Rectangle(x, y, 2, 2), new Color(76, 139, 122, 24 + ring * 12));
                }
            }
            for (int i = 0; i < 24; i++)
            {
                int y = (int)((i * 31 + _time * (7 + i % 3 * 3)) % canvasHeight);
                int x = (i * 83 + (int)(Math.Sin(_time * 0.22f + i) * 14)) % canvasWidth;
                batch.Draw(_pixel, new Rectangle(x, y, 1, 1), new Color(132, 159, 150, 55));
            }

            // Near-opaque text plate keeps typography readable over the animated skyline.
            batch.Draw(_pixel, new Rectangle(34, 48, 448, canvasHeight - 64), new Color(1, 5, 9, 242));
            batch.Draw(_pixel, new Rectangle(34, 48, 3, canvasHeight - 64), new Color(80, 133, 112, 220));
            batch.Draw(_pixel, new Rectangle(34, 48, 448, 2), new Color(80, 133, 112, 150));
            for (int scan = 0; scan < canvasHeight; scan += 5)
                batch.Draw(_pixel, new Rectangle(0, scan, canvasWidth, 1), new Color(125, 157, 150, 4));

            bool uk = settings.Language == GameLanguage.Ukrainian;
            batch.Draw(_pixel, new Rectangle(54, 76, 3, 245), new Color(103, 160, 137, 190));
            batch.DrawString(_font, uk ? "ПОЛЬОВИЙ АРХІВ  /  04" : "FIELD ARCHIVE  /  04",
                new Vector2(72, 82), new Color(122, 164, 148));
            batch.DrawString(_font, "THE LAST", new Vector2(70, 130), new Color(5, 10, 13, 210));
            batch.DrawString(_font, "SIGNAL", new Vector2(70, 166), new Color(5, 10, 13, 210));
            batch.DrawString(_font, "THE LAST", new Vector2(68, 128), new Color(220, 226, 215));
            batch.DrawString(_font, "SIGNAL", new Vector2(68, 164), new Color(220, 226, 215));
            batch.DrawString(_font, "97.3 MHz  //  CARRIER DETECTED", new Vector2(72, 218), new Color(133, 168, 153));
            batch.Draw(_pixel, new Rectangle(72, 254, 340, 1), new Color(75, 111, 102, 130));

            if (_settingsOpen)
            {
                DrawOption(batch, 0, 286, uk ? "МОВА" : "LANGUAGE",
                    settings.Language == GameLanguage.English ? "ENGLISH" : "УКРАЇНСЬКА", uk);
                DrawOption(batch, 1, 316, uk ? "ГУЧНІСТЬ" : "MASTER VOLUME",
                    $"{(int)MathF.Round(settings.MasterVolume * 100f)}%", uk);
                DrawOption(batch, 2, 346, uk ? "ЕКРАН" : "DISPLAY",
                    settings.Fullscreen ? (uk ? "ПОВНИЙ ЕКРАН" : "FULLSCREEN") :
                        (uk ? "ВІКОННИЙ" : "WINDOWED"), uk);
                DrawOption(batch, 3, 376, uk ? "НАЗАД" : "BACK", "", uk);
                batch.DrawString(_font, uk ? "← → ЗМІНИТИ    ENTER ПІДТВЕРДИТИ    ESC НАЗАД" :
                    "← → CHANGE    ENTER CONFIRM    ESC BACK",
                    new Vector2(72, 416), new Color(112, 140, 136));
            }
            else
            {
                string[] options = uk
                    ? new[] { "ПОЧАТИ ГРУ", "НАЛАШТУВАННЯ", "ВИХІД" }
                    : MainOptions;
                for (int i = 0; i < options.Length; i++)
                {
                    bool active = i == _selected;
                    int y = 286 + i * 34;
                    if (active)
                        batch.Draw(_pixel, new Rectangle(68, y - 3, 260, 27), new Color(21, 43, 46, 190));
                    batch.DrawString(_font, active ? ">  " + options[i] : "   " + options[i],
                        new Vector2(72, y), active ? new Color(225, 231, 216, (int)(180 + 75 * pulse)) :
                            new Color(176, 194, 184));
                }
                batch.DrawString(_font, uk ? "↑ ↓ ОБРАТИ    ENTER ПІДТВЕРДИТИ" :
                    "↑ ↓ SELECT    ENTER CONFIRM",
                    new Vector2(72, 398), new Color(112, 140, 136));
            }

            batch.DrawString(_font, uk ? "АВТОРСЬКА МУЗИКА МЕНЮ  //  ЦИКЛ 60 СЕК" :
                "ORIGINAL MENU SCORE  //  60 SEC LOOP", new Vector2(72, canvasHeight - 38),
                new Color(81, 109, 105, 170));
            batch.End();
        
        }

        private void DrawOption(SpriteBatch batch, int index, int y, string label, string value, bool uk)
        {
            bool active = index == _selected;
            if (active)
                batch.Draw(_pixel, new Rectangle(68, y - 3, 370, 27), new Color(21, 43, 46, 190));
            batch.DrawString(_font, (active ? ">  " : "   ") + label, new Vector2(72, y),
                active ? new Color(225, 231, 216) : new Color(119, 145, 139));
            if (!string.IsNullOrEmpty(value))
                batch.DrawString(_font, value, new Vector2(290, y),
                    active ? new Color(176, 207, 184) : new Color(112, 140, 136));
        }

        private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) =>
            current.IsKeyDown(key) && previous.IsKeyUp(key);
    }
}
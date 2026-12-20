using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TLS.UI
{
    /// <summary>Scrollable, mouse- and keyboard-driven pause interface.</summary>
    public sealed class PauseMenu
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private int _selectedTab;
        private int _scrollOffset;
        private int _lastWheel;
        private int _settingsSelection;

        private static readonly string[] Tabs = { "STATUS", "CONTROLS", "INVENTORY", "FIELD NOTES", "SETTINGS" };
        public bool ReturnToMainMenuRequested { get; private set; }
        public bool SettingsChanged { get; private set; }
        public bool SaveRequested { get; private set; }
        public bool LoadRequested { get; private set; }
        public bool ResumeRequested { get; private set; }

        public PauseMenu(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
        }

        public void Update(KeyboardState keyboard, KeyboardState previousKeyboard,
            MouseState mouse, MouseState previousMouse, int screenWidth, int screenHeight)
        {
            ReturnToMainMenuRequested = false;
            SettingsChanged = false;
            SaveRequested = false;
            LoadRequested = false;
            ResumeRequested = false;

            if (Pressed(keyboard, previousKeyboard, Keys.Right) ||
                Pressed(keyboard, previousKeyboard, Keys.Down) ||
                Pressed(keyboard, previousKeyboard, Keys.Tab))
            {
                _selectedTab = (_selectedTab + 1) % Tabs.Length;
                _scrollOffset = 0;
            }
            if (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                Pressed(keyboard, previousKeyboard, Keys.Up))
            {
                _selectedTab = (_selectedTab + Tabs.Length - 1) % Tabs.Length;
                _scrollOffset = 0;
            }

            int panelWidth = Math.Min(800, screenWidth - 32);
            int panelHeight = Math.Min(470, screenHeight - 32);
            int left = (screenWidth - panelWidth) / 2;
            int top = (screenHeight - panelHeight) / 2;
            int tabY = top + 76;
            int tabWidth = (panelWidth - 44) / Tabs.Length;

            if (mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released)
            {
                for (int i = 0; i < Tabs.Length; i++)
                {
                    if (new Rectangle(left + 22 + i * tabWidth, tabY, tabWidth - 5, 30).Contains(mouse.Position))
                    {
                        _selectedTab = i;
                        _scrollOffset = 0;
                    }
                }

                if (GetMainMenuButton(screenWidth, screenHeight).Contains(mouse.Position))
                    ReturnToMainMenuRequested = true;
                if (GetSaveButton(screenWidth, screenHeight).Contains(mouse.Position)) SaveRequested = true;
                if (GetLoadButton(screenWidth, screenHeight).Contains(mouse.Position)) LoadRequested = true;
                if (GetResumeButton(screenWidth, screenHeight).Contains(mouse.Position)) ResumeRequested = true;
            }

            int wheelDelta = mouse.ScrollWheelValue - _lastWheel;
            if (wheelDelta != 0 && new Rectangle(left + 12, tabY + 40, panelWidth - 24,
                panelHeight - 132).Contains(mouse.Position))
            {
                _scrollOffset = Math.Max(0, Math.Min(420, _scrollOffset - Math.Sign(wheelDelta) * 42));
            }
            _lastWheel = mouse.ScrollWheelValue;

            if (_selectedTab == 4)
            {
                if (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                    Pressed(keyboard, previousKeyboard, Keys.Right))
                {
                    _settingsSelection = (_settingsSelection + 1) % 3;
                }
            }
        }

        public void Draw(SpriteBatch batch, int screenWidth, int screenHeight, string location,
            string objective, bool powerRestored, bool terminalRead, bool signalFound,
            float health, float hunger, float battery, bool flashlightOn,
            string[] inventoryLines, bool fullscreen, float masterVolume)
        {
            batch.Draw(_pixel, new Rectangle(0, 0, screenWidth, screenHeight), new Color(1, 4, 8, 218));

            int panelWidth = Math.Min(800, screenWidth - 32);
            int panelHeight = Math.Min(470, screenHeight - 32);
            int left = (screenWidth - panelWidth) / 2;
            int top = (screenHeight - panelHeight) / 2;
            DrawRect(batch, new Rectangle(left, top, panelWidth, panelHeight), new Color(7, 13, 19, 250));
            DrawRect(batch, new Rectangle(left, top, panelWidth, 2), new Color(94, 145, 151));
            DrawRect(batch, new Rectangle(left, top, 2, panelHeight), new Color(94, 145, 151, 170));

            batch.DrawString(_font, "THE LAST SIGNAL", new Vector2(left + 24, top + 16), new Color(215, 225, 211));
            batch.DrawString(_font, "FIELD INTERFACE  /  PAUSED", new Vector2(left + 24, top + 43), new Color(105, 145, 140));
            batch.DrawString(_font, "ESC  RESUME", new Vector2(left + panelWidth - 160, top + 25), new Color(151, 174, 169));

            int tabY = top + 76;
            int tabWidth = (panelWidth - 44) / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int x = left + 22 + i * tabWidth;
                bool active = i == _selectedTab;
                DrawRect(batch, new Rectangle(x, tabY, tabWidth - 5, 30),
                    active ? new Color(24, 48, 54) : new Color(10, 20, 27));
                batch.DrawString(_font, Tabs[i], new Vector2(x + 9, tabY + 8),
                    active ? new Color(206, 220, 207) : new Color(105, 132, 136));
            }

            int contentTop = tabY + 44;
            int contentBottom = top + panelHeight - 62;
            DrawRect(batch, new Rectangle(left + 22, contentTop - 5, panelWidth - 44, 1), new Color(38, 62, 68));
            DrawRect(batch, new Rectangle(left + 22, contentBottom, panelWidth - 44, 1), new Color(38, 62, 68));

            int y = contentTop + 8 - _scrollOffset;
            if (_selectedTab == 0)
            {
                DrawRow(batch, "CURRENT LOCATION", location, left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "PRIMARY OBJECTIVE", objective, left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "POWER GRID", powerRestored ? "ONLINE" : "OFFLINE", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "CONTROL ROOM LOG", terminalRead ? "READ" : "NOT READ", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "RADIO SIGNAL", signalFound ? "LOCKED" : "NOT IDENTIFIED", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "HEALTH", ((int)health) + " / 100", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "HUNGER", ((int)hunger) + " / 100", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "FLASHLIGHT", ((int)battery) + "%  /  " + (flashlightOn ? "ON" : "OFF"),
                    left + 28, ref y, contentTop, contentBottom);
            }
            else if (_selectedTab == 1)
            {
                DrawRow(batch, "W  A  S  D", "Move", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "LEFT SHIFT", "Run", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "E", "Interact with world objects", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "1-6", "Select a hotbar slot", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "T", "Use / interact with selected inventory item", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "H", "Open equipment", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "F5", "Save checkpoint", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "F9", "Load checkpoint", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "ESC", "Resume / close pause menu", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "MOUSE WHEEL", "Scroll this panel", left + 28, ref y, contentTop, contentBottom);
            }
            else if (_selectedTab == 2)
            {
                DrawRow(batch, "CARRIED ITEMS", "Five available inventory slots", left + 28, ref y, contentTop, contentBottom);
                foreach (string line in inventoryLines)
                    DrawRow(batch, line, "", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "TIP", "Select a carried slot (2-6), then press T.", left + 28, ref y, contentTop, contentBottom);
            }
            else if (_selectedTab == 3)
            {
                DrawRow(batch, "CHAPTER ONE / STATION", "Field notes and current objectives", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "01", "Restore the generator to bring powered equipment online.", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "02", "Read the control-room terminal to identify the beacon frequency.", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "03", "Tune the shortwave receiver and lock onto the signal.", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "04", "Walls and heavy equipment obstruct the flashlight beam.", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "05", "Use food and medical kits only when their effect is needed.", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "FIELD RULE", "The radio reveals information that the environment cannot.", left + 28, ref y, contentTop, contentBottom);
            }
            else
            {
                DrawRow(batch, "DISPLAY", fullscreen ? "FULLSCREEN" : "WINDOWED", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "MASTER VOLUME", ((int)Math.Round(masterVolume * 100f)) + "%", left + 28, ref y, contentTop, contentBottom);
                DrawRow(batch, "SETTINGS", "Change display and audio in the main menu.", left + 28, ref y, contentTop, contentBottom);
            }

            batch.DrawString(_font, "↑ ↓ / TAB  SECTION     MOUSE WHEEL  SCROLL",
                new Vector2(left + 24, top + panelHeight - 47), new Color(88, 116, 121));
            DrawButton(batch, GetSaveButton(screenWidth, screenHeight), "SAVE (F5)");
            DrawButton(batch, GetLoadButton(screenWidth, screenHeight), "LOAD (F9)");
            DrawButton(batch, GetMainMenuButton(screenWidth, screenHeight), "MAIN MENU");
            DrawButton(batch, GetResumeButton(screenWidth, screenHeight), "RESUME");
        }

        private void DrawRow(SpriteBatch batch, string key, string value, int x, ref int y, int top, int bottom)
        {
            if (y >= top && y + 22 <= bottom)
            {
                batch.DrawString(_font, key, new Vector2(x, y), new Color(190, 207, 196));
                if (!string.IsNullOrEmpty(value))
                    batch.DrawString(_font, value, new Vector2(x + 230, y), new Color(133, 157, 155));
            }
            y += 34;
        }

        private void DrawButton(SpriteBatch batch, Rectangle bounds, string text)
        {
            DrawRect(batch, bounds, new Color(17, 38, 42, 245));
            DrawRect(batch, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), new Color(113, 165, 145));
            batch.DrawString(_font, text, new Vector2(bounds.X + 14, bounds.Y + 9), new Color(205, 220, 207));
        }

        private static int FooterTop(int height) => (height - Math.Min(470, height - 32)) / 2 + Math.Min(470, height - 32) - 42;
        private static int FooterLeft(int width) => (width - Math.Min(800, width - 32)) / 2 + 22;
        private static Rectangle GetSaveButton(int width, int height) => new Rectangle(FooterLeft(width), FooterTop(height), 132, 28);
        private static Rectangle GetLoadButton(int width, int height) => new Rectangle(FooterLeft(width) + 140, FooterTop(height), 132, 28);
        private static Rectangle GetMainMenuButton(int width, int height) => new Rectangle(FooterLeft(width) + 280, FooterTop(height), 150, 28);
        private static Rectangle GetResumeButton(int width, int height) => new Rectangle(FooterLeft(width) + 438, FooterTop(height), 150, 28);

        private void DrawRect(SpriteBatch batch, Rectangle bounds, Color color) => batch.Draw(_pixel, bounds, color);

        private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) =>
            current.IsKeyDown(key) && previous.IsKeyUp(key);
    }
}
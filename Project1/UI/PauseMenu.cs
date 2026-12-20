using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TLS.UI
{
    /// <summary>
    /// Keyboard- and mouse-navigable pause menu for the current station gameplay loop.
    /// </summary>
    public sealed class PauseMenu
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private int _selectedTab;

        private static readonly string[] Tabs = { "STATUS", "CONTROLS", "FIELD NOTES" };

        public PauseMenu(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel;
            _font = font;
        }

        public void Update(
            KeyboardState keyboard,
            KeyboardState previousKeyboard,
            MouseState mouse,
            MouseState previousMouse,
            int screenWidth,
            int screenHeight)
        {
            if (Pressed(keyboard, previousKeyboard, Keys.Right) ||
                Pressed(keyboard, previousKeyboard, Keys.Down) ||
                Pressed(keyboard, previousKeyboard, Keys.Tab))
                _selectedTab = (_selectedTab + 1) % Tabs.Length;

            if (Pressed(keyboard, previousKeyboard, Keys.Left) ||
                Pressed(keyboard, previousKeyboard, Keys.Up))
                _selectedTab = (_selectedTab + Tabs.Length - 1) % Tabs.Length;

            if (mouse.LeftButton == ButtonState.Pressed &&
                previousMouse.LeftButton == ButtonState.Released)
            {
                int width = 500;
                int left = (screenWidth - width) / 2;
                int tabY = (screenHeight - 310) / 2 + 82;
                for (int i = 0; i < Tabs.Length; i++)
                {
                    Rectangle tab = new Rectangle(left + 22 + i * 148, tabY, 132, 28);
                    if (tab.Contains(mouse.Position))
                        _selectedTab = i;
                }
            }
        }

        public void Draw(
            SpriteBatch batch,
            int screenWidth,
            int screenHeight,
            string location,
            string objective,
            bool powerRestored,
            bool terminalRead,
            bool signalFound)
        {
            batch.Draw(_pixel, new Rectangle(0, 0, screenWidth, screenHeight),
                new Color(1, 4, 8, 205));

            const int panelWidth = 500;
            const int panelHeight = 310;
            int left = (screenWidth - panelWidth) / 2;
            int top = (screenHeight - panelHeight) / 2;

            batch.Draw(_pixel, new Rectangle(left, top, panelWidth, panelHeight),
                new Color(7, 13, 19, 248));
            batch.Draw(_pixel, new Rectangle(left, top, panelWidth, 2), new Color(94, 145, 151));
            batch.Draw(_pixel, new Rectangle(left, top, 2, panelHeight), new Color(94, 145, 151, 170));
            batch.Draw(_pixel, new Rectangle(left, top + panelHeight - 1, panelWidth, 1), new Color(38, 65, 72));

            batch.DrawString(_font, "THE LAST SIGNAL", new Vector2(left + 22, top + 17),
                new Color(202, 216, 207));
            batch.DrawString(_font, "FIELD INTERFACE  /  PAUSED", new Vector2(left + 22, top + 43),
                new Color(105, 137, 140));
            batch.DrawString(_font, "ESC  CLOSE", new Vector2(left + 402, top + 22),
                new Color(151, 174, 169));

            int tabY = top + 82;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int tabX = left + 22 + i * 148;
                bool active = i == _selectedTab;
                Color fill = active ? new Color(24, 48, 54) : new Color(10, 20, 27);
                Color text = active ? new Color(206, 220, 207) : new Color(105, 132, 136);
                batch.Draw(_pixel, new Rectangle(tabX, tabY, 132, 28), fill);
                batch.Draw(_pixel, new Rectangle(tabX, tabY + 26, 132, 2),
                    active ? new Color(137, 181, 163) : new Color(34, 55, 61));
                batch.DrawString(_font, Tabs[i], new Vector2(tabX + 12, tabY + 7), text);
            }

            int contentTop = tabY + 48;
            batch.Draw(_pixel, new Rectangle(left + 22, contentTop, panelWidth - 44, 1),
                new Color(38, 62, 68));

            if (_selectedTab == 0)
                DrawStatus(batch, left, contentTop, location, objective, powerRestored, terminalRead, signalFound);
            else if (_selectedTab == 1)
                DrawControls(batch, left, contentTop);
            else
                DrawFieldNotes(batch, left, contentTop);

            batch.DrawString(_font, "ARROW KEYS / TAB   switch section",
                new Vector2(left + 22, top + panelHeight - 27), new Color(88, 116, 121));
        }

        private void DrawStatus(
            SpriteBatch batch,
            int left,
            int top,
            string location,
            string objective,
            bool powerRestored,
            bool terminalRead,
            bool signalFound)
        {
            DrawHeading(batch, "CURRENT RECORD", left + 24, top + 16);
            DrawLine(batch, "Location", location, left + 24, top + 38);
            DrawLine(batch, "Power", powerRestored ? "ONLINE" : "OFFLINE", left + 24, top + 64);
            DrawLine(batch, "Terminal", terminalRead ? "READ" : "UNREAD", left + 24, top + 90);
            DrawLine(batch, "Signal", signalFound ? "FOUND" : "UNKNOWN", left + 24, top + 116);
            batch.DrawString(_font, objective, new Vector2(left + 24, top + 148),
                new Color(143, 166, 157));
        }

        private void DrawControls(SpriteBatch batch, int left, int top)
        {
            DrawHeading(batch, "KEY BINDINGS", left + 24, top + 18);
            DrawLine(batch, "W  A  S  D", "Move", left + 24, top + 42);
            DrawLine(batch, "LEFT SHIFT", "Run", left + 24, top + 64);
            DrawLine(batch, "E", "Interact", left + 24, top + 86);
            DrawLine(batch, "F5", "Save checkpoint", left + 24, top + 108);
            DrawLine(batch, "F9", "Load checkpoint", left + 24, top + 130);
            DrawLine(batch, "H", "Equipment", left + 24, top + 152);\n            DrawLine(batch, "ESC", "Pause / close menu", left + 24, top + 174);
        }

        private void DrawFieldNotes(SpriteBatch batch, int left, int top)
        {
            DrawHeading(batch, "CHAPTER ONE", left + 24, top + 18);
            batch.DrawString(_font, "Restore the generator before using powered equipment.",
                new Vector2(left + 24, top + 46), new Color(135, 158, 154));
            batch.DrawString(_font, "Read the control-room terminal for the beacon frequency.",
                new Vector2(left + 24, top + 74), new Color(135, 158, 154));
            batch.DrawString(_font, "The receiver must be tuned before the signal can be locked.",
                new Vector2(left + 24, top + 102), new Color(135, 158, 154));
            batch.DrawString(_font, "The station's walls and heavy equipment obstruct light.",
                new Vector2(left + 24, top + 130), new Color(135, 158, 154));
        }

        private void DrawHeading(SpriteBatch batch, string text, int x, int y) =>
            batch.DrawString(_font, text, new Vector2(x, y), new Color(130, 169, 158));

        private void DrawLine(SpriteBatch batch, string key, string action, int x, int y)
        {
            batch.DrawString(_font, key, new Vector2(x, y), new Color(190, 207, 196));
            batch.DrawString(_font, action, new Vector2(x + 150, y), new Color(133, 157, 155));
        }

        private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) =>
            current.IsKeyDown(key) && previous.IsKeyUp(key);
    }
}

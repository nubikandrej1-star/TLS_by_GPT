using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.GameObjects;
using TLS.Systems;

namespace TLS.UI
{
    /// <summary>Owns gameplay HUD, radio overlay, and atmospheric screen-space drawing.</summary>
    public sealed class GameHud
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;

        public GameHud(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
        }

        public string GetObjectiveText(
            bool powerRestored, bool terminalRead, bool signalHeard, bool gameCompleted) =>
            gameCompleted
                ? "CHAPTER COMPLETE"
                : !powerRestored
                    ? "RESTORE POWER IN GENERATOR ROOM"
                    : !terminalRead
                        ? "READ THE TERMINAL IN CONTROL ROOM"
                        : !signalHeard
                            ? "TUNE THE RADIO IN RADIO ROOM"
                            : "LISTEN TO THE SIGNAL AGAIN";

        public void Draw(SpriteBatch batch, int width, int height, GameHudState state)
        {
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            DrawAtmosphere(batch, state.GameViewport, state.VisualTime);
            DrawTopHud(batch, width, state);
            if (state.InventoryOpen)
                DrawInventoryOverlay(batch, width, height, state);
            else if (state.IsRadioTuning)
                DrawRadioOverlay(batch, width, height, state.Radio);
            else
                DrawBottomHud(batch, width, height, state);
            batch.End();
        }

        private void DrawTopHud(SpriteBatch batch, int width, GameHudState state)
        {
            DrawPanel(batch, new Rectangle(0, 0, width, 44), new Color(5, 10, 15, 245));
            DrawPanel(batch, new Rectangle(0, 43, width, 1), new Color(74, 112, 115, 210));
            DrawPanel(batch, new Rectangle(12, 7, 2, 29), new Color(112, 173, 151));

            batch.DrawString(_font, "OBJECTIVE",
                new Vector2(22, 5), new Color(112, 158, 145));
            batch.DrawString(_font, GetObjectiveText(
                    state.PowerRestored, state.TerminalRead, state.SignalHeard, state.GameCompleted),
                new Vector2(22, 21), new Color(220, 226, 214));
            batch.DrawString(_font, state.Room.Name.ToUpperInvariant(),
                new Vector2(width - 380, 15), new Color(150, 174, 169));
            batch.DrawString(_font, state.PowerRestored ? "POWER  ONLINE" : "POWER  OFFLINE",
                new Vector2(width - 235, 15),
                state.PowerRestored ? new Color(126, 194, 145) : new Color(190, 126, 105));
            DrawMenuShortcut(batch, width);
        }

        private void DrawBottomHud(SpriteBatch batch, int width, int height, GameHudState state)
        {
            int top = height - 48;
            DrawPanel(batch, new Rectangle(0, top, width, 48), new Color(5, 10, 15, 245));
            DrawPanel(batch, new Rectangle(0, top, width, 1), new Color(74, 112, 115, 210));
            DrawPanel(batch, new Rectangle(width / 2 - 1, top + 9, 1, 30), new Color(54, 76, 79));

            if (state.MessageTime > 0f && !string.IsNullOrWhiteSpace(state.Message))
            {
                string[] lines = WrapText(state.Message, width * 0.47f);
                int lineCount = Math.Min(lines.Length, 2);
                for (int i = 0; i < lineCount; i++)
                    batch.DrawString(_font, lines[i],
                        new Vector2(16, top + 7 + i * _font.LineSpacing),
                        new Color(207, 218, 211));
            }
            else
            {
                batch.DrawString(_font, "WASD MOVE  SHIFT RUN  I INVENTORY",
                    new Vector2(16, top + 17), new Color(122, 145, 143));
            }

            RoomObject? target = state.Room.GetInteractable(state.Player.Bounds);
            string prompt = target == null
                ? "H  OPTIONS"
                : target.Type switch
                {
                    RoomObjectType.Generator => "E  RESTART GENERATOR",
                    RoomObjectType.Terminal => "E  READ TERMINAL",
                    RoomObjectType.Radio when !state.PowerRestored => "RESTORE POWER FIRST",
                    RoomObjectType.Radio when !state.TerminalRead => "READ CONTROL-ROOM LOG FIRST",
                    RoomObjectType.Radio => "E  TUNE RECEIVER",
                    RoomObjectType.Item => "E  PICK UP ITEM",
                    RoomObjectType.Door when target.RequiresPower && !state.PowerRestored => "DOOR LOCKED  ·  NO POWER",
                    RoomObjectType.Door => "E  OPEN DOOR",
                    _ => target.InteractionText
                };
            batch.DrawString(_font, "NEARBY",
                new Vector2(width / 2 + 18, top + 7), new Color(112, 158, 145));
            batch.DrawString(_font, prompt,
                new Vector2(width / 2 + 18, top + 23), new Color(222, 218, 197));
        }

        private void DrawInventoryOverlay(SpriteBatch batch, int width, int height, GameHudState state)
        {
            int panelWidth = Math.Min(560, width - 40);
            int left = (width - panelWidth) / 2;
            int top = Math.Max(55, (height - 270) / 2);
            DrawPanel(batch, new Rectangle(left, top, panelWidth, 270), new Color(4, 10, 15, 248));
            DrawPanel(batch, new Rectangle(left, top, panelWidth, 2), new Color(104, 157, 145));
            batch.DrawString(_font, "FIELD INVENTORY  /  " + state.Inventory.Count + " OF 8",
                new Vector2(left + 16, top + 12), new Color(190, 213, 197));
            for (int i = 0; i < InventoryComponent.Capacity; i++)
            {
                int x = left + 16 + (i % 4) * 132;
                int y = top + 48 + (i / 4) * 64;
                bool selected = i == state.SelectedInventorySlot;
                DrawPanel(batch, new Rectangle(x, y, 120, 52),
                    selected ? new Color(38, 58, 55) : new Color(15, 24, 29));
                DrawPanel(batch, new Rectangle(x, y, 2, 52),
                    selected ? new Color(123, 190, 155) : new Color(60, 83, 82));
                string itemId = state.Inventory.GetItem(i) ?? "EMPTY";
                string name = ItemCatalog.TryGet(itemId, out ItemDefinition item) ? item.DisplayName : itemId;
                batch.DrawString(_font, (i + 1) + ". " + name,
                    new Vector2(x + 8, y + 17), new Color(213, 219, 205));
            }

            batch.DrawString(_font, "EQUIPPED",
                new Vector2(left + 16, top + 184), new Color(119, 166, 150));
            batch.DrawString(_font, "F  FLASHLIGHT: " + EquippedName(state.Inventory, EquipmentSlot.Flashlight),
                new Vector2(left + 16, top + 205), new Color(208, 216, 204));
            batch.DrawString(_font, "R  RADIO: " + EquippedName(state.Inventory, EquipmentSlot.Radio),
                new Vector2(left + 280, top + 205), new Color(208, 216, 204));
            batch.DrawString(_font, "1-8 SELECT     F / R EQUIP OR UNEQUIP     I / ESC CLOSE",
                new Vector2(left + 16, top + 242), new Color(132, 157, 148));
        }

        private static string EquippedName(InventoryComponent inventory, EquipmentSlot slot)
        {
            string? id = inventory.GetEquipped(slot);
            return ItemCatalog.TryGet(id, out ItemDefinition item) ? item.DisplayName : "EMPTY";
        }

        private void DrawAtmosphere(SpriteBatch batch, Rectangle area, float visualTime)
        {
            batch.Draw(_pixel, area, new Color(8, 15, 25, 26));

            byte pulse = (byte)(4 + 3 * (0.5f + 0.5f * (float)Math.Sin(visualTime * 1.7f)));
            batch.Draw(_pixel, new Rectangle(area.X, area.Y, area.Width, 2),
                new Color(100, 145, 160, (int)pulse));

            for (int y = area.Y + 3; y < area.Bottom; y += 4)
                batch.Draw(_pixel, new Rectangle(area.X, y, area.Width, 1),
                    new Color(2, 7, 12, 18));

            int edge = Math.Max(12, area.Width / 18);
            for (int i = 0; i < 5; i++)
            {
                byte alpha = (byte)(10 + i * 4);
                int inset = i * edge / 5;
                int band = Math.Max(1, edge / 5);
                Color shade = new Color(1, 4, 9, (int)alpha);
                batch.Draw(_pixel, new Rectangle(area.X + inset, area.Y, band, area.Height), shade);
                batch.Draw(_pixel, new Rectangle(area.Right - inset - band, area.Y, band, area.Height), shade);
            }

            for (int i = 0; i < 18; i++)
            {
                float seed = i * 37.17f;
                float x = area.X + (float)(((seed * 19.0f + Math.Sin(visualTime * 0.18f + seed) * 13.0f) % area.Width + area.Width) % area.Width);
                float y = area.Y + (float)(((seed * 11.0f - visualTime * (5.0f + i % 4)) % area.Height + area.Height) % area.Height);
                batch.Draw(_pixel, new Rectangle((int)x, (int)y, 1, 1),
                    new Color(145, 170, 177, 48));
            }
        }

        private void DrawMenuShortcut(SpriteBatch batch, int width)
        {
            DrawPanel(batch, new Rectangle(width - 78, 5, 68, 32), new Color(8, 16, 22, 210));
            DrawPanel(batch, new Rectangle(width - 78, 5, 2, 32), new Color(90, 133, 143, 180));
            batch.DrawString(_font, "H",
                new Vector2(width - 68, 8), new Color(190, 211, 202, 230));
            batch.DrawString(_font, "MENU",
                new Vector2(width - 68, 23), new Color(135, 158, 157, 220));
        }

        private void DrawRadioOverlay(SpriteBatch batch, int width, int height, RadioSystem radio)
        {
            int top = height - 48;
            DrawPanel(batch, new Rectangle(0, top, width, 48), new Color(3, 8, 13, 250));
            DrawPanel(batch, new Rectangle(0, top, width, 1), new Color(94, 145, 151));
            int? target = radio.TargetFrequencyTenths;
            string targetText = target.HasValue
                ? (target.Value / 10).ToString() + "." + (target.Value % 10).ToString() + " MHz"
                : "UNKNOWN";

            batch.DrawString(_font, "SHORTWAVE RECEIVER  /  TARGET " + targetText,
                new Vector2(14, top + 5), new Color(151, 190, 177));
            batch.DrawString(_font, "DIAL  " + radio.CurrentFrequencyText + " MHz",
                new Vector2(14, top + 23), new Color(226, 232, 220));
            batch.DrawString(_font, "ACCURACY " + radio.TargetAccuracyPercent + "%",
                new Vector2(190, top + 23), new Color(177, 199, 185));

            DrawPanel(batch, new Rectangle(320, top + 27, 132, 8), new Color(34, 44, 48));
            int accuracyWidth = 132 * radio.TargetAccuracyPercent / 100;
            if (accuracyWidth > 0)
                DrawPanel(batch, new Rectangle(320, top + 27, accuracyWidth, 8),
                    new Color(105, 183, 145));

            string lockHint = radio.TargetAccuracyPercent >= 99
                ? "SIGNAL ALIGNED  ·  PRESS ENTER"
                : "A / D OR ARROWS  TUNE";
            batch.DrawString(_font, lockHint,
                new Vector2(470, top + 7), new Color(210, 213, 190));
            batch.DrawString(_font, "ENTER  LOCK     ESC  EXIT",
                new Vector2(470, top + 25), new Color(133, 158, 157));
        }

        private string[] WrapText(string text, float maxWidth)
        {
            var lines = new List<string>();
            string current = string.Empty;
            foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && _font.MeasureString(candidate).X > maxWidth)
                {
                    lines.Add(current);
                    current = word;
                }
                else current = candidate;
            }
            if (current.Length > 0) lines.Add(current);
            if (lines.Count <= 2) return lines.ToArray();
            lines[1] = lines[1].TrimEnd('.', ' ') + "...";
            return lines.GetRange(0, 2).ToArray();
        }

        private void DrawPanel(SpriteBatch batch, Rectangle bounds, Color color) =>
            batch.Draw(_pixel, bounds, color);
    }

    public readonly record struct GameHudState(
        StationRoom Room,
        Player Player,
        RadioSystem Radio,
        Rectangle GameViewport,
        bool IsRadioTuning,
        bool PowerRestored,
        bool TerminalRead,
        bool SignalHeard,
        bool GameCompleted,
        string Message,
        float MessageTime,
        float VisualTime,
        InventoryComponent Inventory,
        bool InventoryOpen,
        int SelectedInventorySlot);
}
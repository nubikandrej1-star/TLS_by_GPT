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
            DrawSurvivalBars(batch, state);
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
            // Reserve enough space for the survival meters below the status row.
            DrawPanel(batch, new Rectangle(0, 0, width, 78), new Color(5, 10, 15, 245));
            DrawPanel(batch, new Rectangle(0, 77, width, 1), new Color(74, 112, 115, 210));
            DrawPanel(batch, new Rectangle(12, 7, 2, 29), new Color(112, 173, 151));

            batch.DrawString(_font, "OBJECTIVE",
                new Vector2(22, 5), new Color(112, 158, 145));
            batch.DrawString(_font, GetObjectiveText(
                    state.PowerRestored, state.TerminalRead, state.SignalHeard, state.GameCompleted),
                new Vector2(22, 21), new Color(220, 226, 214));
            batch.DrawString(_font, state.Room.Name.ToUpperInvariant(),
                new Vector2(width - 570, 15), new Color(150, 174, 169));
            batch.DrawString(_font, state.PowerRestored ? "POWER  ONLINE" : "POWER  OFFLINE",
                new Vector2(width - 405, 15),
                state.PowerRestored ? new Color(126, 194, 145) : new Color(190, 126, 105));
            DrawMenuShortcut(batch, width);
            DrawFlashlightStatus(batch, width, state);
            DrawGeneratorStatus(batch, width, state);
        }



        private void DrawGeneratorStatus(SpriteBatch batch, int width, GameHudState state)
        {
            int x = width - 405;
            batch.DrawString(_font,
                state.GeneratorPowered ? "GENERATOR  " + (int)MathF.Round(state.GeneratorFuelFraction * 100f) + "%"
                                       : "GENERATOR  OFF",
                new Vector2(x, 31),
                state.GeneratorPowered ? new Color(126, 194, 145) : new Color(190, 126, 105));
        }

        private void DrawFlashlightStatus(SpriteBatch batch, int width, GameHudState state)
        {
            int x = width - 250;
            batch.DrawString(_font, "LIGHT " + (int)MathF.Round(state.FlashlightBattery) + "%",
                new Vector2(x, 5), state.FlashlightOn
                    ? new Color(192, 205, 174)
                    : new Color(112, 132, 130));

            DrawPanel(batch, new Rectangle(x, 27, 104, 5), new Color(32, 43, 44));
            int fill = (int)MathF.Round(104f * Math.Clamp(state.FlashlightBattery / 100f, 0f, 1f));
            if (fill > 0)
            {
                Color fillColor = state.FlashlightBattery <= 5f
                    ? new Color(190, 102, 82)
                    : new Color(111, 164, 133);
                DrawPanel(batch, new Rectangle(x, 27, fill, 5), fillColor);
            }

            batch.DrawString(_font, "T  " + (state.FlashlightOn ? "ON" : "OFF"),
                new Vector2(x + 112, 18),
                state.FlashlightIlluminating ? new Color(177, 198, 173) : new Color(112, 132, 130));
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
                batch.DrawString(_font, "WASD  MOVE     SHIFT  RUN",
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
                    RoomObjectType.Door when target.RequiresPower && !state.PowerRestored => "DOOR LOCKED  ·  NO POWER",
                    RoomObjectType.Door => "E  OPEN DOOR",
                    _ => target.InteractionText
                };
            batch.DrawString(_font, "NEARBY",
                new Vector2(width / 2 + 18, top + 7), new Color(112, 158, 145));
            batch.DrawString(_font, prompt,
                new Vector2(width / 2 + 18, top + 23), new Color(222, 218, 197));
        }


        private void DrawSurvivalBars(SpriteBatch batch, GameHudState state)
        {
            DrawPanel(batch, new Rectangle(14, 53, 130, 7), new Color(30, 38, 40));
            DrawPanel(batch, new Rectangle(14, 64, 130, 7), new Color(30, 38, 40));
            int hp = (int)MathF.Round(130f * Math.Clamp(state.Health / 100f, 0f, 1f));
            int hunger = (int)MathF.Round(130f * Math.Clamp(state.Hunger / 100f, 0f, 1f));
            if (hp > 0) DrawPanel(batch, new Rectangle(14, 53, hp, 7),
                state.Health <= 25f ? new Color(190, 88, 75) : new Color(115, 165, 132));
            if (hunger > 0) DrawPanel(batch, new Rectangle(14, 64, hunger, 7),
                state.Hunger <= 20f ? new Color(190, 135, 77) : new Color(145, 160, 125));
            batch.DrawString(_font, "HP " + (int)MathF.Round(state.Health),
                new Vector2(151, 49), new Color(205, 213, 201));
            batch.DrawString(_font, "HUNGER " + (int)MathF.Round(state.Hunger),
                new Vector2(151, 61), new Color(205, 213, 201));
        }

        private void DrawInventoryOverlay(SpriteBatch batch, int width, int height, GameHudState state)
        {
            // Keep the inventory as a compact side drawer instead of obscuring the
            // center of the world. Clamp it for smaller window sizes.
            int panelWidth = Math.Min(430, Math.Max(300, width - 32));
            int panelHeight = Math.Min(350, Math.Max(250, height - 32));
            int left = width - panelWidth - 16;
            int top = (height - panelHeight) / 2;
            DrawPanel(batch, new Rectangle(left, top, panelWidth, panelHeight), new Color(4, 10, 15, 246));
            DrawPanel(batch, new Rectangle(left, top, panelWidth, 2), new Color(105, 153, 145));
            batch.DrawString(_font, "FIELD INVENTORY", new Vector2(left + 20, top + 16),
                new Color(176, 205, 188));
            batch.DrawString(_font, "ARROWS SELECT   ENTER USE   I / ESC CLOSE",
                new Vector2(left + 20, top + 39), new Color(120, 145, 142));

            int selected = Math.Clamp(state.SelectedInventorySlot, 0, PlayerInventory.CarriedSlotCount);
            for (int i = 0; i < PlayerInventory.CarriedSlotCount + 1; i++)
            {
                int y = top + 76 + i * 35;
                bool active = i == selected;
                DrawPanel(batch, new Rectangle(left + 18, y, 225, 29),
                    active ? new Color(45, 68, 66, 235) : new Color(15, 25, 30, 220));
                ItemStack item = i == 0 ? state.Inventory.Flashlight : state.Inventory.CarriedItems[i - 1];
                string name = i == 0 ? "FLASHLIGHT" : "SLOT " + i;
                string value = item.IsEmpty ? "EMPTY" : item.Kind.ToString().ToUpperInvariant() + "  x" + item.Quantity;
                batch.DrawString(_font, (active ? "> " : "  ") + name + "   " + value,
                    new Vector2(left + 27, y + 7), active ? new Color(226, 231, 211) : new Color(155, 171, 165));
            }

            batch.DrawString(_font, "EQUIPMENT", new Vector2(left + 260, top + 76),
                new Color(176, 205, 188));
            EquipmentSlot[] slots = (EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));
            for (int i = 0; i < slots.Length; i++)
            {
                InventoryItemKind item = state.Inventory.Equipment[slots[i]];
                batch.DrawString(_font, slots[i].ToString().ToUpperInvariant(),
                    new Vector2(left + 260, top + 108 + i * 31), new Color(120, 145, 142));
                batch.DrawString(_font, item == InventoryItemKind.None ? "EMPTY" : item.ToString().ToUpperInvariant(),
                    new Vector2(left + 260, top + 121 + i * 31), new Color(207, 218, 203));
            }
            batch.DrawString(_font, "FOOD RESTORES HUNGER   MEDKIT RESTORES HP",
                new Vector2(left + 20, top + panelHeight - 30), new Color(143, 164, 150));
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
        float FlashlightBattery,
        bool FlashlightOn,
        bool FlashlightIlluminating,
        bool GeneratorPowered,
        float GeneratorFuelFraction,
        float Health,
        float Hunger,
        PlayerInventory Inventory,
        bool InventoryOpen,
        int SelectedInventorySlot);
}
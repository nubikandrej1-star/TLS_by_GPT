using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.GameObjects;
using TLS.Systems;

namespace TLS.UI
{
    /// <summary>Minimal HUD: world remains unobstructed; only a slim hotbar is persistent.</summary>
    public sealed class GameHud : IDisposable
    {
        private readonly Texture2D _pixel;
        private readonly SpriteFont _font;
        private readonly Dictionary<InventoryItemKind, Texture2D> _icons;

        public GameHud(Texture2D pixel, SpriteFont font)
        {
            _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
            _font = font ?? throw new ArgumentNullException(nameof(font));
            _icons = InventoryIconFactory.Create(pixel.GraphicsDevice);
        }

        public string GetObjectiveText(bool powerRestored, bool terminalRead, bool signalHeard, bool gameCompleted) =>
            gameCompleted ? "CHAPTER COMPLETE" : !powerRestored ? "RESTORE POWER IN GENERATOR ROOM" :
            !terminalRead ? "READ THE TERMINAL IN CONTROL ROOM" : !signalHeard ?
            "TUNE THE RADIO IN RADIO ROOM" : "LISTEN TO THE SIGNAL AGAIN";

        public void Draw(SpriteBatch batch, int width, int height, GameHudState state)
        {
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            DrawAtmosphere(batch, state.GameViewport, state.VisualTime);
            DrawTopHud(batch, width, state);
            DrawSurvivalBars(batch, state);
            if (state.IsRadioTuning) DrawRadioOverlay(batch, width, height, state.Radio);
            DrawHotbar(batch, width, height, state);
            if (state.EquipmentOpen) DrawEquipmentOverlay(batch, width, height, state);
            if (state.JournalOpen) DrawJournalOverlay(batch, width, height, state.JournalEntries);
            batch.End();
        }

        private void DrawTopHud(SpriteBatch batch, int width, GameHudState state)
        {
            DrawPanel(batch, new Rectangle(0, 0, width, 78), new Color(5, 10, 15, 232));
            DrawPanel(batch, new Rectangle(0, 77, width, 1), new Color(74, 112, 115, 180));
            batch.DrawString(_font, "OBJECTIVE", new Vector2(18, 5), new Color(112, 158, 145));
            batch.DrawString(_font, GetObjectiveText(state.PowerRestored, state.TerminalRead, state.SignalHeard, state.GameCompleted),
                new Vector2(18, 21), new Color(220, 226, 214));
            batch.DrawString(_font, state.CalendarLabel, new Vector2(18, 39), new Color(155, 183, 168));
            batch.DrawString(_font, state.Room.Name.ToUpperInvariant(), new Vector2(width - 570, 15), new Color(150, 174, 169));
            batch.DrawString(_font, state.PowerRestored ? "POWER ONLINE" : "POWER OFFLINE",
                new Vector2(width - 405, 15), state.PowerRestored ? new Color(126, 194, 145) : new Color(190, 126, 105));
            batch.DrawString(_font, state.GeneratorPowered
                ? "GENERATOR " + (int)MathF.Round(state.GeneratorFuelFraction * 100f) + "%"
                : "GENERATOR OFF", new Vector2(width - 405, 34),
                state.GeneratorPowered ? new Color(126, 194, 145) : new Color(190, 126, 105));
            batch.DrawString(_font, "LIGHT " + (int)MathF.Round(state.FlashlightBattery) + "%",
                new Vector2(width - 220, 8), state.FlashlightOn ? new Color(192, 205, 174) : new Color(112, 132, 130));
            DrawPanel(batch, new Rectangle(width - 220, 29, 105, 5), new Color(32, 43, 44));
            int fill = (int)MathF.Round(105f * Math.Clamp(state.FlashlightBattery / 100f, 0f, 1f));
            if (fill > 0) DrawPanel(batch, new Rectangle(width - 220, 29, fill, 5),
                state.FlashlightBattery <= 5f ? new Color(190, 102, 82) : new Color(111, 164, 133));
            batch.DrawString(_font, "ESC PAUSE", new Vector2(width - 100, 49), new Color(145, 165, 158));
        }

        private void DrawSurvivalBars(SpriteBatch batch, GameHudState state)
        {
            DrawPanel(batch, new Rectangle(14, 53, 110, 6), new Color(30, 38, 40));
            DrawPanel(batch, new Rectangle(14, 64, 110, 6), new Color(30, 38, 40));
            int hp = (int)MathF.Round(110f * Math.Clamp(state.Health / 100f, 0f, 1f));
            int hunger = (int)MathF.Round(110f * Math.Clamp(state.Hunger / 100f, 0f, 1f));
            if (hp > 0) DrawPanel(batch, new Rectangle(14, 53, hp, 6), state.Health <= 25f ? new Color(190, 88, 75) : new Color(115, 165, 132));
            if (hunger > 0) DrawPanel(batch, new Rectangle(14, 64, hunger, 6), state.Hunger <= 20f ? new Color(190, 135, 77) : new Color(145, 160, 125));
            batch.DrawString(_font, "HP " + (int)MathF.Round(state.Health), new Vector2(132, 49), new Color(205, 213, 201));
            batch.DrawString(_font, "FOOD " + (int)MathF.Round(state.Hunger), new Vector2(132, 61), new Color(205, 213, 201));
        }

        private void DrawHotbar(SpriteBatch batch, int width, int height, GameHudState state)
        {
            const int slotSize = 38, gap = 5;
            int count = PlayerInventory.CarriedSlotCount + 1;
            int total = count * slotSize + (count - 1) * gap;
            int left = (width - total) / 2;
            int top = height - slotSize - 9;
            for (int i = 0; i < count; i++)
            {
                bool active = i == state.SelectedInventorySlot;
                int x = left + i * (slotSize + gap);
                DrawPanel(batch, new Rectangle(x, top, slotSize, slotSize),
                    active ? new Color(54, 78, 70, 238) : new Color(5, 12, 17, 218));
                DrawPanel(batch, new Rectangle(x, top, slotSize, 1),
                    active ? new Color(157, 192, 153) : new Color(73, 95, 91));
                ItemStack item = i == 0 ? state.Inventory.Flashlight : state.Inventory.CarriedItems[i - 1];
                batch.DrawString(_font, (i + 1).ToString(), new Vector2(x + 3, top + 2), new Color(180, 194, 181));
                if (!item.IsEmpty && _icons.TryGetValue(item.Kind, out Texture2D? icon))
                {
                    batch.Draw(icon, new Rectangle(x + 10, top + 9, 19, 19), Color.White);
                    if (item.Quantity > 1)
                        batch.DrawString(_font, item.Quantity.ToString(), new Vector2(x + 25, top + 24), Color.White);
                }
            }
            batch.DrawString(_font, "1-6 SELECT   T USE ITEM   H GEAR",
                new Vector2((width - _font.MeasureString("1-6 SELECT   T LIGHT   H GEAR").X) / 2f, top - 16),
                new Color(146, 164, 153));
            if (state.MessageTime > 0f && !string.IsNullOrWhiteSpace(state.Message))
            {
                string message = state.Message;
                if (_font.MeasureString(message).X > width - 40)
                    message = message.Substring(0, Math.Min(message.Length, 65)) + "...";
                Vector2 size = _font.MeasureString(message);
                batch.DrawString(_font, message, new Vector2((width - size.X) / 2f, top - 34), new Color(207, 218, 211));
            }
            RoomObject? target = state.Room.GetInteractable(state.Player.Bounds);
            if (target != null)
            {
                string prompt = target.Type switch
                {
                    RoomObjectType.Generator => "E  RESTART GENERATOR",
                    RoomObjectType.Terminal => "E  READ TERMINAL",
                    RoomObjectType.Radio when !state.PowerRestored => "RESTORE POWER FIRST",
                    RoomObjectType.Radio when !state.TerminalRead => "READ CONTROL-ROOM LOG FIRST",
                    RoomObjectType.Radio => "E  TUNE RECEIVER",
                    RoomObjectType.Door when target.RequiresPower && !state.PowerRestored => "DOOR LOCKED  /  NO POWER",
                    RoomObjectType.Door => "E  OPEN DOOR",
                    _ => target.InteractionText
                };
                Vector2 size = _font.MeasureString(prompt);
                batch.DrawString(_font, prompt, new Vector2((width - size.X) / 2f, top - 50), new Color(222, 218, 197));
            }
        }

        private void DrawEquipmentOverlay(SpriteBatch batch, int width, int height, GameHudState state)
        {
            int panelWidth = 290, panelHeight = 245;
            int left = width - panelWidth - 14, top = 88;
            DrawPanel(batch, new Rectangle(left, top, panelWidth, panelHeight), new Color(4, 10, 15, 238));
            DrawPanel(batch, new Rectangle(left, top, 2, panelHeight), new Color(105, 153, 145));
            batch.DrawString(_font, "EQUIPMENT", new Vector2(left + 16, top + 12), new Color(176, 205, 188));
            batch.DrawString(_font, "H / ESC CLOSE", new Vector2(left + 16, top + 31), new Color(120, 145, 142));
            EquipmentSlot[] slots = (EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));
            for (int i = 0; i < slots.Length; i++)
            {
                InventoryItemKind item = state.Inventory.Equipment[slots[i]];
                int y = top + 61 + i * 34;
                batch.DrawString(_font, slots[i].ToString().ToUpperInvariant(), new Vector2(left + 16, y), new Color(120, 145, 142));
                if (item != InventoryItemKind.None && _icons.TryGetValue(item, out Texture2D? icon))
                    batch.Draw(icon, new Rectangle(left + 137, y - 2, 20, 20), Color.White);
                batch.DrawString(_font, item == InventoryItemKind.None ? "EMPTY" : item.ToString().ToUpperInvariant(),
                    new Vector2(left + 165, y), new Color(207, 218, 203));
            }
        }

        private void DrawJournalOverlay(
            SpriteBatch batch, int width, int height, IReadOnlyList<JournalEntry> entries)
        {
            int panelWidth = Math.Min(760, Math.Max(280, width - 32));
            int panelHeight = Math.Min(390, Math.Max(220, height - 100));
            int left = (width - panelWidth) / 2;
            int top = (height - panelHeight) / 2;

            DrawPanel(batch, new Rectangle(left, top, panelWidth, panelHeight), new Color(3, 9, 14, 247));
            DrawPanel(batch, new Rectangle(left, top, 3, panelHeight), new Color(108, 157, 145));
            DrawPanel(batch, new Rectangle(left + 18, top + 43, panelWidth - 36, 1), new Color(75, 105, 103, 180));
            batch.DrawString(_font, "FIELD NOTES / INVESTIGATION JOURNAL",
                new Vector2(left + 20, top + 15), new Color(181, 207, 190));
            batch.DrawString(_font, "J / ESC CLOSE",
                new Vector2(left + panelWidth - 145, top + 17), new Color(119, 145, 140));

            if (entries.Count == 0)
            {
                batch.DrawString(_font, "No discoveries recorded.",
                    new Vector2(left + 22, top + 68), new Color(150, 166, 158));
                return;
            }

            int visibleCount = Math.Min(5, entries.Count);
            float y = top + 57;
            for (int i = 0; i < visibleCount; i++)
            {
                JournalEntry entry = entries[entries.Count - 1 - i];
                string heading = entry.Title.ToUpperInvariant() + "  /  " + entry.Location.ToUpperInvariant();
                batch.DrawString(_font, FitText(heading, panelWidth - 44),
                    new Vector2(left + 22, y), new Color(164, 194, 177));
                batch.DrawString(_font, FitText(entry.Body, panelWidth - 44),
                    new Vector2(left + 22, y + 17), new Color(211, 218, 207));
                y += 58;
            }

            if (entries.Count > visibleCount)
            {
                string count = (entries.Count - visibleCount) + " OLDER NOTES";
                batch.DrawString(_font, count,
                    new Vector2(left + panelWidth - _font.MeasureString(count).X - 20, top + panelHeight - 24),
                    new Color(117, 140, 134));
            }
        }

        private string FitText(string value, float maxWidth)
        {
            string result = value;
            while (result.Length > 4 && _font.MeasureString(result).X > maxWidth)
                result = result.Substring(0, result.Length - 4) + "...";
            return result;
        }

        private void DrawRadioOverlay(SpriteBatch batch, int width, int height, RadioSystem radio)
        {
            int top = height - 112;
            DrawPanel(batch, new Rectangle(0, top, width, 55), new Color(3, 8, 13, 245));
            DrawPanel(batch, new Rectangle(0, top, width, 1), new Color(94, 145, 151));
            string target = radio.TargetFrequencyTenths.HasValue
                ? (radio.TargetFrequencyTenths.Value / 10) + "." + (radio.TargetFrequencyTenths.Value % 10) + " MHz" : "UNKNOWN";
            batch.DrawString(_font, "SHORTWAVE  /  TARGET " + target, new Vector2(14, top + 5), new Color(151, 190, 177));
            batch.DrawString(_font, "DIAL " + radio.CurrentFrequencyText + " MHz    ACCURACY " + radio.TargetAccuracyPercent + "%",
                new Vector2(14, top + 25), new Color(226, 232, 220));
            batch.DrawString(_font, radio.TargetAccuracyPercent >= 99 ? "SIGNAL ALIGNED  /  ENTER" : "A / D OR ARROWS TUNE",
                new Vector2(width - 270, top + 25), new Color(210, 213, 190));
        }

        private void DrawAtmosphere(SpriteBatch batch, Rectangle area, float visualTime)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            batch.Draw(_pixel, area, new Color(8, 15, 25, 18));
            byte pulse = (byte)(3 + 2 * (0.5f + 0.5f * (float)Math.Sin(visualTime * 1.7f)));
            batch.Draw(_pixel, new Rectangle(area.X, area.Y, area.Width, 1), new Color(100, 145, 160, (int)pulse));
        }

        private void DrawPanel(SpriteBatch batch, Rectangle bounds, Color color) => batch.Draw(_pixel, bounds, color);

        public void Dispose()
        {
            foreach (Texture2D icon in _icons.Values) icon.Dispose();
            _icons.Clear();
        }
    }

    public readonly record struct GameHudState(
        StationRoom Room, Player Player, RadioSystem Radio, Rectangle GameViewport,
        bool IsRadioTuning, bool PowerRestored, bool TerminalRead, bool SignalHeard, bool GameCompleted,
        string Message, float MessageTime, float VisualTime, float FlashlightBattery, bool FlashlightOn,
        bool FlashlightIlluminating, bool GeneratorPowered, float GeneratorFuelFraction, float Health, float Hunger,
        PlayerInventory Inventory, bool EquipmentOpen, int SelectedInventorySlot,
        bool JournalOpen, IReadOnlyList<JournalEntry> JournalEntries, string CalendarLabel);
}
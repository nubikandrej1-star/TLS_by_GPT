using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using TLS.GameObjects;
using TLS.Systems;

namespace The_Last_Signal
{
    /// <summary>Immutable snapshot of all persistent chapter-one gameplay state.</summary>
    public sealed class SaveData
    {
        private readonly ItemStack[] _carriedItems;
        private readonly InventoryItemKind[] _equipment;
        private readonly string[] _collectedWorldItemIds;

        public int RoomIndex { get; }
        public Vector2 PlayerPosition { get; }
        public bool PowerRestored { get; }
        public bool TerminalRead { get; }
        public bool SignalHeard { get; }
        public bool GameCompleted { get; }
        public float FlashlightBattery { get; }
        public bool FlashlightOn { get; }
        public float Health { get; }
        public float Hunger { get; }
        public float GeneratorFuelSeconds { get; }
        public ItemStack FlashlightItem { get; }
        public ItemStack[] CarriedItems => (ItemStack[])_carriedItems.Clone();
        public InventoryItemKind[] Equipment => (InventoryItemKind[])_equipment.Clone();
        public string[] CollectedWorldItemIds => (string[])_collectedWorldItemIds.Clone();

        public SaveData(
            int roomIndex, Vector2 playerPosition, bool powerRestored,
            bool terminalRead, bool signalHeard, bool gameCompleted,
            float flashlightBattery = 100f, bool flashlightOn = false,
            float health = PlayerSurvivalState.MaximumHealth,
            float hunger = PlayerSurvivalState.MaximumHunger,
            float generatorFuelSeconds = GeneratorPowerSystem.DefaultFuelSeconds,
            PlayerInventory? inventory = null,
            IEnumerable<string>? collectedWorldItemIds = null)
        {
            RoomIndex = roomIndex;
            PlayerPosition = playerPosition;
            PowerRestored = powerRestored;
            TerminalRead = terminalRead;
            SignalHeard = signalHeard;
            GameCompleted = gameCompleted;
            FlashlightBattery = flashlightBattery;
            FlashlightOn = flashlightOn;
            Health = health;
            Hunger = hunger;
            GeneratorFuelSeconds = generatorFuelSeconds;

            PlayerInventory source = inventory ?? new PlayerInventory();
            FlashlightItem = source.Flashlight;
            _carriedItems = new ItemStack[PlayerInventory.CarriedSlotCount];
            for (int i = 0; i < _carriedItems.Length; i++)
                _carriedItems[i] = source.CarriedItems[i];
            _collectedWorldItemIds = collectedWorldItemIds == null
                ? Array.Empty<string>()
                : new List<string>(collectedWorldItemIds).ToArray();
            _equipment = new InventoryItemKind[Enum.GetValues<EquipmentSlot>().Length];
            foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
                _equipment[(int)slot] = source.Equipment[slot];
        }
    }

    /// <summary>
    /// Writes TLS_SAVE_4 checkpoints and loads TLS_SAVE_1/2/3 with safe defaults.
    /// Validation completes before a snapshot is returned; writes replace atomically.
    /// </summary>
    public static class SaveManager
    {
        private const string SaveHeader = "TLS_SAVE_4";
        private const string LegacySaveHeader3 = "TLS_SAVE_3";
        private const string LegacySaveHeader2 = "TLS_SAVE_2";
        private const string LegacySaveHeader1 = "TLS_SAVE_1";
        private const int Version2LineCount = 10;
        private const int Version3LineCount = 30;
        private const int Version4MinimumLineCount = 31;

        public static bool TrySave(string path, SaveData data, int roomCount,
            int playerWidth, int playerHeight, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(path) || data == null ||
                !IsValid(data, roomCount, playerWidth, playerHeight))
            {
                errorMessage = "The current checkpoint contains invalid game state.";
                return false;
            }

            string? temporaryPath = null;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? directory = Path.GetDirectoryName(fullPath);
                if (string.IsNullOrEmpty(directory))
                {
                    errorMessage = "The save directory is invalid.";
                    return false;
                }

                Directory.CreateDirectory(directory);
                temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.WriteLine(SaveHeader);
                    writer.WriteLine(data.RoomIndex.ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PlayerPosition.X.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PlayerPosition.Y.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PowerRestored);
                    writer.WriteLine(data.TerminalRead);
                    writer.WriteLine(data.SignalHeard);
                    writer.WriteLine(data.GameCompleted);
                    writer.WriteLine(data.FlashlightBattery.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.FlashlightOn);
                    writer.WriteLine(data.Health.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.Hunger.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.GeneratorFuelSeconds.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(((int)data.FlashlightItem.Kind).ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine(data.FlashlightItem.Quantity.ToString(CultureInfo.InvariantCulture));

                    foreach (ItemStack item in data.CarriedItems)
                    {
                        writer.WriteLine(((int)item.Kind).ToString(CultureInfo.InvariantCulture));
                        writer.WriteLine(item.Quantity.ToString(CultureInfo.InvariantCulture));
                    }

                    foreach (InventoryItemKind item in data.Equipment)
                        writer.WriteLine(((int)item).ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine(data.CollectedWorldItemIds.Length.ToString(CultureInfo.InvariantCulture));
                    foreach (string id in data.CollectedWorldItemIds)
                        writer.WriteLine(id);

                    writer.Flush();
                    stream.Flush(true);
                }

                File.Move(temporaryPath, fullPath, true);
                temporaryPath = null;
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                exception is UnauthorizedAccessException || exception is ArgumentException ||
                exception is NotSupportedException)
            {
                errorMessage = "The checkpoint could not be written.";
                return false;
            }
            finally
            {
                if (temporaryPath != null)
                {
                    try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        public static bool TryLoad(string path, int roomCount, int playerWidth,
            int playerHeight, out SaveData? data, out string errorMessage)
        {
            data = null;
            errorMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                errorMessage = "The save path is invalid.";
                return false;
            }

            try
            {
                if (!File.Exists(path))
                {
                    errorMessage = "No save found. Press F5 to create one.";
                    return false;
                }

                string[] lines = File.ReadAllLines(path);
                bool v1 = lines.Length == 8 && lines[0] == LegacySaveHeader1;
                bool v2 = lines.Length == Version2LineCount && lines[0] == LegacySaveHeader2;
                bool v3 = lines.Length == Version3LineCount && lines[0] == LegacySaveHeader3;
                bool v4 = lines.Length >= Version4MinimumLineCount && lines[0] == SaveHeader;
                if (!v1 && !v2 && !v3 && !v4)
                {
                    errorMessage = "Save file is invalid or incompatible.";
                    return false;
                }

                if (!int.TryParse(lines[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int room) ||
                    !float.TryParse(lines[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                    !float.TryParse(lines[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
                    !bool.TryParse(lines[4], out bool power) ||
                    !bool.TryParse(lines[5], out bool terminal) ||
                    !bool.TryParse(lines[6], out bool signal) ||
                    !bool.TryParse(lines[7], out bool completed))
                {
                    errorMessage = "Save file contains invalid data.";
                    return false;
                }

                float battery = 100f;
                bool flashlightOn = false;
                if (v2 || v3 || v4)
                {
                    if (!float.TryParse(lines[8], NumberStyles.Float, CultureInfo.InvariantCulture, out battery) ||
                        !bool.TryParse(lines[9], out flashlightOn))
                    {
                        errorMessage = "Save file contains invalid flashlight data.";
                        return false;
                    }
                }

                float health = PlayerSurvivalState.MaximumHealth;
                float hunger = PlayerSurvivalState.MaximumHunger;
                float fuel = GeneratorPowerSystem.DefaultFuelSeconds;
                PlayerInventory inventory = new PlayerInventory();

                if (v3 || v4)
                {
                    if (!float.TryParse(lines[10], NumberStyles.Float, CultureInfo.InvariantCulture, out health) ||
                        !float.TryParse(lines[11], NumberStyles.Float, CultureInfo.InvariantCulture, out hunger) ||
                        !float.TryParse(lines[12], NumberStyles.Float, CultureInfo.InvariantCulture, out fuel) ||
                        !TryParseItem(lines[13], lines[14], out ItemStack flashlight) ||
                        !inventory.TrySetFlashlight(flashlight))
                    {
                        errorMessage = "Save file contains invalid survival, fuel, or flashlight-slot data.";
                        return false;
                    }

                    for (int i = 0; i < PlayerInventory.CarriedSlotCount; i++)
                    {
                        int offset = 15 + i * 2;
                        if (!TryParseItem(lines[offset], lines[offset + 1], out ItemStack item) ||
                            !inventory.TrySetCarried(i, item))
                        {
                            errorMessage = "Save file contains invalid carried inventory data.";
                            return false;
                        }
                    }

                    for (int i = 0; i < Enum.GetValues<EquipmentSlot>().Length; i++)
                    {
                        if (!int.TryParse(lines[25 + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int raw) ||
                            !Enum.IsDefined(typeof(InventoryItemKind), raw) ||
                            !inventory.TryEquip((EquipmentSlot)i, (InventoryItemKind)raw))
                        {
                            errorMessage = "Save file contains incompatible equipment data.";
                            return false;
                        }
                    }
                }

                var collectedWorldItemIds = new List<string>();
                if (v4)
                {
                    if (!int.TryParse(lines[30], NumberStyles.Integer, CultureInfo.InvariantCulture, out int collectedCount) ||
                        collectedCount < 0 || lines.Length != Version4MinimumLineCount + collectedCount)
                    {
                        errorMessage = "Save file contains invalid world pickup data.";
                        return false;
                    }

                    var uniqueIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < collectedCount; i++)
                    {
                        string id = lines[31 + i];
                        if (!WorldPickupState.IsValidId(id) || !uniqueIds.Add(id))
                        {
                            errorMessage = "Save file contains invalid or duplicate world pickup identifiers.";
                            return false;
                        }
                        collectedWorldItemIds.Add(id);
                    }
                }

                SaveData candidate = new SaveData(room, new Vector2(x, y), power,
                    terminal, signal, completed, battery, flashlightOn,
                    health, hunger, fuel, inventory, collectedWorldItemIds);

                if (!IsValid(candidate, roomCount, playerWidth, playerHeight))
                {
                    errorMessage = "Save file contains an invalid room or player state.";
                    return false;
                }

                data = candidate;
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                exception is UnauthorizedAccessException || exception is ArgumentException ||
                exception is NotSupportedException)
            {
                errorMessage = "The save file could not be read.";
                return false;
            }
        }

        private static bool TryParseItem(string kindText, string quantityText, out ItemStack item)
        {
            item = ItemStack.Empty;
            if (!int.TryParse(kindText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rawKind) ||
                !int.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantity) ||
                !Enum.IsDefined(typeof(InventoryItemKind), rawKind))
                return false;

            item = new ItemStack((InventoryItemKind)rawKind, quantity);
            return item.IsValid;
        }

        private static bool IsValid(SaveData data, int roomCount, int playerWidth, int playerHeight)
        {
            if (roomCount <= 0 || playerWidth <= 0 || playerHeight <= 0 ||
                data.RoomIndex < 0 || data.RoomIndex >= roomCount)
                return false;
            if (!float.IsFinite(data.FlashlightBattery) || data.FlashlightBattery < 0f ||
                data.FlashlightBattery > 100f || (data.FlashlightOn && data.FlashlightBattery <= 0f))
                return false;
            if (!float.IsFinite(data.Health) || data.Health < 0f || data.Health > PlayerSurvivalState.MaximumHealth ||
                !float.IsFinite(data.Hunger) || data.Hunger < 0f || data.Hunger > PlayerSurvivalState.MaximumHunger ||
                !float.IsFinite(data.GeneratorFuelSeconds) || data.GeneratorFuelSeconds < 0f ||
                data.GeneratorFuelSeconds > GeneratorPowerSystem.DefaultFuelSeconds ||
                (data.PowerRestored && data.GeneratorFuelSeconds <= 0f))
                return false;
            var uniqueWorldIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in data.CollectedWorldItemIds)
                if (!WorldPickupState.IsValidId(id) || !uniqueWorldIds.Add(id))
                    return false;

            if ((data.TerminalRead && !data.PowerRestored) ||
                (data.SignalHeard && !data.TerminalRead) ||
                (data.GameCompleted && !data.SignalHeard))
                return false;

            Vector2 position = data.PlayerPosition;
            if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
                return false;
            double right = (double)position.X + playerWidth;
            double bottom = (double)position.Y + playerHeight;
            if (position.X < StationRoom.BoundaryThickness || position.Y < StationRoom.BoundaryThickness ||
                right > StationRoom.RoomWidth - StationRoom.BoundaryThickness ||
                bottom > StationRoom.RoomHeight - StationRoom.BoundaryThickness)
                return false;

            PlayerInventory validation = new PlayerInventory();
            if (!validation.TrySetFlashlight(data.FlashlightItem))
                return false;
            ItemStack[] carried = data.CarriedItems;
            if (carried.Length != PlayerInventory.CarriedSlotCount)
                return false;
            for (int i = 0; i < carried.Length; i++)
                if (!validation.TrySetCarried(i, carried[i]))
                    return false;
            InventoryItemKind[] equipment = data.Equipment;
            if (equipment.Length != Enum.GetValues<EquipmentSlot>().Length)
                return false;
            for (int i = 0; i < equipment.Length; i++)
                if (!validation.TryEquip((EquipmentSlot)i, equipment[i]))
                    return false;
            return true;
        }
    }
}
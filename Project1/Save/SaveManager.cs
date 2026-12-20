using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using TLS.GameObjects;
using TLS.Systems;

namespace The_Last_Signal
{
    /// <summary>
    /// Immutable snapshot of the persistent gameplay state.
    /// </summary>
    public sealed class SaveData
    {
        public int RoomIndex { get; }
        public Vector2 PlayerPosition { get; }
        public bool PowerRestored { get; }
        public bool TerminalRead { get; }
        public bool SignalHeard { get; }
        public bool GameCompleted { get; }
        public IReadOnlyList<string?> InventoryItems { get; }
        public string? EquippedFlashlight { get; }
        public string? EquippedRadio { get; }
        public IReadOnlyList<string> CollectedWorldItemIds { get; }

        public SaveData(
            int roomIndex,
            Vector2 playerPosition,
            bool powerRestored,
            bool terminalRead,
            bool signalHeard,
            bool gameCompleted,
            IReadOnlyList<string?>? inventoryItems = null,
            string? equippedFlashlight = null,
            string? equippedRadio = null,
            IReadOnlyList<string>? collectedWorldItemIds = null)
        {
            RoomIndex = roomIndex;
            PlayerPosition = playerPosition;
            PowerRestored = powerRestored;
            TerminalRead = terminalRead;
            SignalHeard = signalHeard;
            GameCompleted = gameCompleted;
            InventoryItems = inventoryItems == null
                ? Array.AsReadOnly(new string?[InventoryComponent.Capacity])
                : Array.AsReadOnly(inventoryItems.ToArray());
            EquippedFlashlight = equippedFlashlight;
            EquippedRadio = equippedRadio;
            CollectedWorldItemIds = Array.AsReadOnly((collectedWorldItemIds ?? Array.Empty<string>()).ToArray());
        }
    }

    /// <summary>
    /// Reads and writes versioned TLS checkpoints (TLS_SAVE_1 through TLS_SAVE_3) without partially applying invalid data
    /// or overwriting a valid checkpoint until a complete replacement is ready.
    /// </summary>
    public static class SaveManager
    {
        private const string LegacySaveHeader = "TLS_SAVE_1";
        private const string VersionTwoHeader = "TLS_SAVE_2";
        private const string SaveHeader = "TLS_SAVE_3";
        private const int LegacyLineCount = 8;
        private const int VersionTwoLineCount = 8 + InventoryComponent.Capacity + 2;
        private const int WorldItemCountLine = VersionTwoLineCount;
        private const int MaximumWorldItems = 256;

        public static bool TrySave(
            string path,
            SaveData data,
            int roomCount,
            int playerWidth,
            int playerHeight,
            out string errorMessage)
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

                using (FileStream stream = new FileStream(
                    temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.WriteLine(SaveHeader);
                    writer.WriteLine(data.RoomIndex.ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PlayerPosition.X.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PlayerPosition.Y.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.PowerRestored.ToString());
                    writer.WriteLine(data.TerminalRead.ToString());
                    writer.WriteLine(data.SignalHeard.ToString());
                    writer.WriteLine(data.GameCompleted.ToString());
                    foreach (string? itemId in data.InventoryItems)
                        writer.WriteLine(itemId ?? "-");
                    writer.WriteLine(data.EquippedFlashlight ?? "-");
                    writer.WriteLine(data.EquippedRadio ?? "-");
                    writer.WriteLine(data.CollectedWorldItemIds.Count.ToString(CultureInfo.InvariantCulture));
                    foreach (string worldItemId in data.CollectedWorldItemIds)
                        writer.WriteLine(worldItemId);

                    writer.Flush();
                    stream.Flush(true);
                }

                // The temporary file is in the same directory, so replacement stays
                // on the same volume. The old checkpoint is not opened or truncated.
                File.Move(temporaryPath, fullPath, true);
                temporaryPath = null;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                errorMessage = "The checkpoint could not be written.";
                return false;
            }
            finally
            {
                if (temporaryPath != null)
                {
                    try
                    {
                        if (File.Exists(temporaryPath))
                            File.Delete(temporaryPath);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        public static bool TryLoad(
            string path,
            int roomCount,
            int playerWidth,
            int playerHeight,
            out SaveData? data,
            out string errorMessage)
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
                bool isLegacy = lines.Length == LegacyLineCount && lines[0] == LegacySaveHeader;
                bool isVersionTwo = lines.Length == VersionTwoLineCount && lines[0] == VersionTwoHeader;
                bool isCurrent = lines.Length > WorldItemCountLine &&
                                 lines[0] == SaveHeader &&
                                 int.TryParse(lines[WorldItemCountLine], NumberStyles.None,
                                     CultureInfo.InvariantCulture, out int worldItemCount) &&
                                 worldItemCount >= 0 && worldItemCount <= MaximumWorldItems &&
                                 lines.Length == WorldItemCountLine + 1 + worldItemCount;
                if (!isLegacy && !isVersionTwo && !isCurrent)
                {
                    errorMessage = "Save file is invalid or incompatible.";
                    return false;
                }

                if (!int.TryParse(lines[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int roomIndex) ||
                    !float.TryParse(lines[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                    !float.TryParse(lines[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
                    !bool.TryParse(lines[4], out bool powerRestored) ||
                    !bool.TryParse(lines[5], out bool terminalRead) ||
                    !bool.TryParse(lines[6], out bool signalHeard) ||
                    !bool.TryParse(lines[7], out bool gameCompleted))
                {
                    errorMessage = "Save file contains invalid data.";
                    return false;
                }

                SaveData candidate = new SaveData(
                    roomIndex,
                    new Vector2(x, y),
                    powerRestored,
                    terminalRead,
                    signalHeard,
                    gameCompleted,
                    isCurrent || isVersionTwo
                        ? lines.Skip(8).Take(InventoryComponent.Capacity).Select(ParseItemId).ToArray()
                        : null,
                    isCurrent || isVersionTwo ? ParseItemId(lines[16]) : isLegacy ? "flashlight" : null,
                    isCurrent || isVersionTwo ? ParseItemId(lines[17]) : isLegacy ? "radio" : null,
                    isCurrent ? lines.Skip(WorldItemCountLine + 1).ToArray() : null);

                if (!IsValid(candidate, roomCount, playerWidth, playerHeight))
                {
                    errorMessage = "Save file contains an invalid room or player position.";
                    return false;
                }

                data = candidate;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                errorMessage = "The save file could not be read.";
                return false;
            }
        }

        private static string? ParseItemId(string value) => value == "-" ? null : value;

        private static bool IsValid(
            SaveData data,
            int roomCount,
            int playerWidth,
            int playerHeight)
        {
            if (roomCount <= 0 || playerWidth <= 0 || playerHeight <= 0 ||
                data.InventoryItems.Count != InventoryComponent.Capacity)
                return false;

            foreach (string? itemId in data.InventoryItems)
                if (itemId != null && !ItemCatalog.TryGet(itemId, out _))
                    return false;

            if (data.CollectedWorldItemIds.Count > MaximumWorldItems ||
                data.CollectedWorldItemIds.Any(id => !WorldPickupState.IsValidId(id)) ||
                data.CollectedWorldItemIds.Distinct(StringComparer.Ordinal).Count() !=
                    data.CollectedWorldItemIds.Count)
                return false;

            if (data.EquippedFlashlight != null &&
                (!ItemCatalog.TryGet(data.EquippedFlashlight, out ItemDefinition flashlight) ||
                 flashlight.EquipmentSlot != EquipmentSlot.Flashlight))
                return false;

            if (data.EquippedRadio != null &&
                (!ItemCatalog.TryGet(data.EquippedRadio, out ItemDefinition radio) ||
                 radio.EquipmentSlot != EquipmentSlot.Radio))
                return false;

            if (data.RoomIndex < 0 || data.RoomIndex >= roomCount)
                return false;

            // These progression flags are only reachable in this order in chapter one.
            if ((data.TerminalRead && !data.PowerRestored) ||
                (data.SignalHeard && !data.TerminalRead) ||
                (data.GameCompleted && !data.SignalHeard))
                return false;

            Vector2 position = data.PlayerPosition;
            if (float.IsNaN(position.X) || float.IsInfinity(position.X) ||
                float.IsNaN(position.Y) || float.IsInfinity(position.Y))
                return false;

            double left = position.X;
            double top = position.Y;
            double right = left + playerWidth;
            double bottom = top + playerHeight;

            return left >= StationRoom.BoundaryThickness &&
                   top >= StationRoom.BoundaryThickness &&
                   right <= StationRoom.RoomWidth - StationRoom.BoundaryThickness &&
                   bottom <= StationRoom.RoomHeight - StationRoom.BoundaryThickness;
        }
    }
}
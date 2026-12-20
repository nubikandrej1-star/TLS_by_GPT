using System;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using TLS.GameObjects;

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
        public float FlashlightBattery { get; }
        public bool FlashlightOn { get; }

        public SaveData(
            int roomIndex,
            Vector2 playerPosition,
            bool powerRestored,
            bool terminalRead,
            bool signalHeard,
            bool gameCompleted,
            float flashlightBattery = 100f,
            bool flashlightOn = false)
        {
            RoomIndex = roomIndex;
            PlayerPosition = playerPosition;
            PowerRestored = powerRestored;
            TerminalRead = terminalRead;
            SignalHeard = signalHeard;
            GameCompleted = gameCompleted;
            FlashlightBattery = flashlightBattery;
            FlashlightOn = flashlightOn;
        }
    }

    /// <summary>
    /// Reads and writes TLS_SAVE_2 checkpoints while retaining TLS_SAVE_1 compatibility and without partially applying invalid data
    /// or overwriting a valid checkpoint until a complete replacement is ready.
    /// </summary>
    public static class SaveManager
    {
        private const string SaveHeader = "TLS_SAVE_2";
        private const string LegacySaveHeader = "TLS_SAVE_1";
        private const int ExpectedLineCount = 10;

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
                    writer.WriteLine(data.FlashlightBattery.ToString("R", CultureInfo.InvariantCulture));
                    writer.WriteLine(data.FlashlightOn.ToString());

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
                bool legacy = lines.Length == 8 && lines[0] == LegacySaveHeader;
                bool current = lines.Length == ExpectedLineCount && lines[0] == SaveHeader;
                if (!legacy && !current)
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

                float flashlightBattery = 100f;
                bool flashlightOn = false;
                if (current &&
                    (!float.TryParse(lines[8], NumberStyles.Float, CultureInfo.InvariantCulture, out flashlightBattery) ||
                     !bool.TryParse(lines[9], out flashlightOn)))
                {
                    errorMessage = "Save file contains invalid flashlight data.";
                    return false;
                }

                SaveData candidate = new SaveData(
                    roomIndex,
                    new Vector2(x, y),
                    powerRestored,
                    terminalRead,
                    signalHeard,
                    gameCompleted,
                    flashlightBattery,
                    flashlightOn);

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

        private static bool IsValid(
            SaveData data,
            int roomCount,
            int playerWidth,
            int playerHeight)
        {
            if (roomCount <= 0 || playerWidth <= 0 || playerHeight <= 0)
                return false;

            if (data.RoomIndex < 0 || data.RoomIndex >= roomCount)
                return false;

            if (!float.IsFinite(data.FlashlightBattery) || data.FlashlightBattery < 0f || data.FlashlightBattery > 100f || (data.FlashlightOn && data.FlashlightBattery <= 0f))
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
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework.Graphics;
using TLS.GameObjects;

namespace TLS.GameData
{
    /// <summary>Loads and validates room definitions stored outside gameplay code.</summary>
    public static class RoomDataLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static IReadOnlyList<StationRoom> LoadRooms(
            string directory,
            Texture2D pixel,
            Action<string>? warning = null)
        {
            var rooms = new List<StationRoom>();
            if (!Directory.Exists(directory))
            {
                warning?.Invoke($"Room data directory was not found: {directory}");
                return rooms;
            }

            var definitions = new List<RoomDefinition>();
            foreach (string file in Directory.EnumerateFiles(directory, "*.json")
                         .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    RoomDefinition? definition =
                        JsonSerializer.Deserialize<RoomDefinition>(File.ReadAllText(file), JsonOptions);

                    if (definition == null || string.IsNullOrWhiteSpace(definition.Name) ||
                        definition.Objects == null || definition.Objects.Count == 0)
                    {
                        warning?.Invoke($"Skipped invalid room definition: {file}");
                        continue;
                    }

                    bool invalidObject = definition.Objects.Any(item =>
                        item == null || string.IsNullOrWhiteSpace(item.Type) ||
                        !Enum.TryParse(item.Type, true, out RoomObjectType _) ||
                        item.Width <= 0 || item.Height <= 0 ||
                        item.X < 0 || item.Y < 0 ||
                        (long)item.X + item.Width > StationRoom.RoomWidth ||
                        (long)item.Y + item.Height > StationRoom.RoomHeight);

                    if (invalidObject)
                    {
                        warning?.Invoke($"Skipped room with invalid object data: {file}");
                        continue;
                    }

                    definitions.Add(definition);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                           ex is JsonException || ex is ArgumentException ||
                                           ex is InvalidDataException)
                {
                    warning?.Invoke($"Could not load room '{file}': {ex.Message}");
                }
            }

            foreach (RoomDefinition definition in definitions.OrderBy(item => item.Order))
                rooms.Add(new StationRoom(definition, pixel));

            return rooms;
        }
    }
}
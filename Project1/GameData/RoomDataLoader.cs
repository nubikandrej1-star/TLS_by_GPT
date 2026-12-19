using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework.Graphics;
using TLS.GameObjects;

namespace TLS.GameData
{
    /// <summary>Loads room definitions from JSON without embedding world layout in gameplay code.</summary>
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
            var definitions = new List<RoomDefinition>();
            if (!Directory.Exists(directory))
            {
                warning?.Invoke($"Room data directory was not found: {directory}");
                foreach (RoomDefinition definition in definitions.OrderBy(item => item.Order))
                rooms.Add(new StationRoom(definition, pixel));

            return rooms;
            }

            foreach (string file in Directory.EnumerateFiles(directory, "*.json").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    RoomDefinition? definition = JsonSerializer.Deserialize<RoomDefinition>(json, JsonOptions);
                    if (definition == null || string.IsNullOrWhiteSpace(definition.Name) || definition.Objects == null)
                    {
                        warning?.Invoke($"Skipped invalid room definition: {file}");
                        continue;
                    }

                    bool invalidObject = definition.Objects.Any(item =>
                        item == null || string.IsNullOrWhiteSpace(item.Type) ||
                        item.Width <= 0 || item.Height <= 0 ||
                        item.X < 0 || item.Y < 0 ||
                        item.X + item.Width > StationRoom.RoomWidth ||
                        item.Y + item.Height > StationRoom.RoomHeight);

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

            return rooms;
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework.Graphics;
using TLS.GameObjects;
using TLS.Systems;

namespace TLS.GameData
{
    /// <summary>Loads a map, its ordered room definitions, and each room's object data.</summary>
    public static class RoomDataLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static IReadOnlyList<StationRoom> LoadMap(
            string mapFile,
            string roomsDirectory,
            string objectsDirectory,
            Texture2D pixel,
            Action<string>? warning = null)
        {
            if (string.IsNullOrWhiteSpace(mapFile) || !File.Exists(mapFile))
            {
                warning?.Invoke($"Map definition was not found: {mapFile}");
                return Array.Empty<StationRoom>();
            }

            try
            {
                MapDefinition? map = ReadJson<MapDefinition>(mapFile);
                if (map == null || string.IsNullOrWhiteSpace(map.Name) ||
                    map.Rooms == null || map.Rooms.Count == 0)
                {
                    warning?.Invoke($"Invalid map definition: {mapFile}");
                    return Array.Empty<StationRoom>();
                }

                var rooms = new List<StationRoom>(map.Rooms.Count);
                var roomNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var roomFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var journalEntryIds = new HashSet<string>(StringComparer.Ordinal);

                foreach (string roomFileName in map.Rooms)
                {
                    if (!IsSafeJsonFileName(roomFileName) || !roomFiles.Add(roomFileName))
                    {
                        warning?.Invoke($"Map '{map.Name}' contains an invalid or duplicate room reference.");
                        return Array.Empty<StationRoom>();
                    }

                    string roomPath = Path.Combine(roomsDirectory, roomFileName);
                    RoomDefinition? room = ReadJson<RoomDefinition>(roomPath);
                    if (room == null || string.IsNullOrWhiteSpace(room.Name) ||
                        !IsSafeJsonFileName(room.ObjectsFile) ||
                        !roomNames.Add(room.Name))
                    {
                        warning?.Invoke($"Invalid room definition referenced by map '{map.Name}': {roomPath}");
                        return Array.Empty<StationRoom>();
                    }

                    string objectsPath = Path.Combine(objectsDirectory, room.ObjectsFile);
                    List<RoomObjectDefinition>? objects =
                        ReadJson<List<RoomObjectDefinition>>(objectsPath);
                    if (objects == null || objects.Count == 0 ||
                        !AreValidObjects(objects, map.Rooms.Count, journalEntryIds))
                    {
                        warning?.Invoke($"Invalid or missing object data for room '{room.Name}': {objectsPath}");
                        return Array.Empty<StationRoom>();
                    }

                    rooms.Add(new StationRoom(
                        new RoomDefinition { Name = room.Name, Objects = objects },
                        pixel));
                }

                return rooms;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is JsonException || ex is ArgumentException ||
                                       ex is InvalidDataException)
            {
                warning?.Invoke($"Could not load map '{mapFile}': {ex.Message}");
                return Array.Empty<StationRoom>();
            }
        }

        private static T? ReadJson<T>(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Referenced JSON file was not found.", path);

            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions);
        }

        private static bool IsSafeJsonFileName(string? fileName) =>
            !string.IsNullOrWhiteSpace(fileName) &&
            string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) &&
            string.Equals(Path.GetExtension(fileName), ".json", StringComparison.OrdinalIgnoreCase);

        private static bool AreValidObjects(
            IReadOnlyList<RoomObjectDefinition> objects,
            int roomCount,
            HashSet<string> journalEntryIds) =>
            objects.All(item =>
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Type) ||
                    !Enum.TryParse(item.Type, true, out RoomObjectType type) ||
                    !Enum.IsDefined(typeof(RoomObjectType), type) ||
                    item.Width <= 0 || item.Height <= 0 ||
                    item.X < 0 || item.Y < 0 ||
                    (long)item.X + item.Width > StationRoom.RoomWidth ||
                    (long)item.Y + item.Height > StationRoom.RoomHeight)
                    return false;

                if (type == RoomObjectType.Door)
                    return item.TargetRoom >= 0 && item.TargetRoom < roomCount &&
                           item.TargetX >= 0 && item.TargetX < StationRoom.RoomWidth &&
                           item.TargetY >= 0 && item.TargetY < StationRoom.RoomHeight;

                if (type == RoomObjectType.Item)
                {
                    if (!Enum.TryParse(item.ItemId, true, out InventoryItemKind itemKind) ||
                        !Enum.IsDefined(typeof(InventoryItemKind), itemKind) ||
                        itemKind == InventoryItemKind.None ||
                        itemKind == InventoryItemKind.Flashlight ||
                        itemKind == InventoryItemKind.Headwear ||
                        itemKind == InventoryItemKind.Jacket ||
                        itemKind == InventoryItemKind.Gloves ||
                        itemKind == InventoryItemKind.Boots ||
                        itemKind == InventoryItemKind.Accessory ||
                        string.IsNullOrWhiteSpace(item.ObjectId) ||
                        !WorldPickupState.IsValidId("room/" + item.ObjectId))
                        return false;
                }
                else if (!string.IsNullOrWhiteSpace(item.ItemId) ||
                         !string.IsNullOrWhiteSpace(item.ObjectId))
                {
                    return false;
                }

                bool hasLightMetadata = item.LightRadius != 0f || item.LightIntensity != 0f;
                if (hasLightMetadata &&
                    (type != RoomObjectType.GrowLamp || !item.RequiresPower ||
                     !float.IsFinite(item.LightRadius) || item.LightRadius < 16f || item.LightRadius > 240f ||
                     !float.IsFinite(item.LightIntensity) || item.LightIntensity <= 0f || item.LightIntensity > 0.75f))
                    return false;

                bool hasJournalMetadata =
                    !string.IsNullOrWhiteSpace(item.JournalEntryId) ||
                    !string.IsNullOrWhiteSpace(item.JournalTitle) ||
                    !string.IsNullOrWhiteSpace(item.JournalBody);
                if (hasJournalMetadata)
                {
                    string journalId = item.JournalEntryId?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(item.InteractionText) ||
                        string.IsNullOrWhiteSpace(journalId) || journalId.Length > 80 ||
                        string.IsNullOrWhiteSpace(item.JournalTitle) || item.JournalTitle.Trim().Length > 100 ||
                        string.IsNullOrWhiteSpace(item.JournalBody) || item.JournalBody.Trim().Length > 400 ||
                        !journalEntryIds.Add(journalId))
                        return false;
                }

                return true;
            });
    }
}
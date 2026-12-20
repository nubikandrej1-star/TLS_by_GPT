using System.Collections.Generic;

namespace TLS.GameData
{
    public sealed class MapDefinition
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Rooms { get; set; } = new();
    }

    public sealed class RoomDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string ObjectsFile { get; set; } = string.Empty;
        public List<RoomObjectDefinition> Objects { get; set; } = new();
    }

    public sealed class RoomObjectDefinition
    {
        public string Type { get; set; } = string.Empty;
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public byte ColorR { get; set; }
        public byte ColorG { get; set; }
        public byte ColorB { get; set; }
        public byte ColorA { get; set; } = 255;
        public bool BlocksMovement { get; set; }
        public bool BlocksLight { get; set; }
        public bool RequiresPower { get; set; }
        public int TargetRoom { get; set; } = -1;
        public int TargetX { get; set; }
        public int TargetY { get; set; }
        public string? InteractionText { get; set; }
        public string? JournalEntryId { get; set; }
        public string? JournalTitle { get; set; }
        public string? JournalBody { get; set; }
        public string? ItemId { get; set; }
        public string? ObjectId { get; set; }
        public float LightRadius { get; set; }
        public float LightIntensity { get; set; }
    }
}
using System.Collections.Generic;

namespace TLS.GameData
{
    public sealed class RoomDefinition
    {
        public string Name { get; set; } = string.Empty;
        public int Order { get; set; }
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
    }
}
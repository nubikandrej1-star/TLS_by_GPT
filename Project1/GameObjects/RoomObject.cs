using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TLS.GameObjects
{
    public enum RoomObjectType
    {
        Wall,
        Floor,
        Decoration,
        Door,
        Generator,
        Radio,
        Terminal,
        Item,
        Bed,
        Nightstand,
        Locker,
        Desk,
        Workbench,
        ServerRack,
        Shelf,
        Cabinet,
        Pipe,
        Planter,
        GrowLamp
    }

    public sealed class RoomObject
    {
        public RoomObjectType Type { get; }
        public Rectangle Bounds { get; }
        public Color Color { get; }
        public bool BlocksMovement { get; set; }
        public bool BlocksLight { get; set; }
        public bool RequiresPower { get; }
        public int TargetRoom { get; }
        public Vector2 TargetPosition { get; }
        public string InteractionText { get; }
        public string? JournalEntryId { get; }
        public string? JournalTitle { get; }
        public string? JournalBody { get; }
        public string? ItemId { get; }
        public string? WorldItemId { get; }
        public float LightRadius { get; }
        public float LightIntensity { get; }

        public RoomObject(
            RoomObjectType type,
            Rectangle bounds,
            Color color,
            bool blocksMovement = false,
            bool requiresPower = false,
            int targetRoom = -1,
            Vector2 targetPosition = default,
            string interactionText = "",
            bool blocksLight = false,
            string? itemId = null,
            string? worldItemId = null,
            string? journalEntryId = null,
            string? journalTitle = null,
            string? journalBody = null,
            float lightRadius = 0f,
            float lightIntensity = 0f)
        {
            Type = type;
            Bounds = bounds;
            Color = color;
            BlocksMovement = blocksMovement;
            RequiresPower = requiresPower;
            TargetRoom = targetRoom;
            TargetPosition = targetPosition;
            InteractionText = interactionText;
            JournalEntryId = journalEntryId?.Trim();
            JournalTitle = journalTitle?.Trim();
            JournalBody = journalBody?.Trim();
            BlocksLight = blocksLight;
            ItemId = itemId;
            WorldItemId = worldItemId;
            LightRadius = lightRadius;
            LightIntensity = lightIntensity;
        }

        /// <summary>Returns true only when this object explicitly requires restored station power.</summary>
        public bool IsPoweredByStation(bool stationPowerRestored) => RequiresPower && stationPowerRestored;
    }
}

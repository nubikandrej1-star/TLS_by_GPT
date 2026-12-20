using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.Graphics.Lighting;
using TLS.GameData;
using NumericsVector2 = System.Numerics.Vector2;

namespace TLS.GameObjects
{
    public sealed class StationRoom
    {
        private readonly List<RoomObject> _objects = new();
        private readonly List<RoomObject> _allObjects = new();
        private readonly List<string> _worldItemIds = new();
        private readonly Texture2D _pixel;
        private readonly IReadOnlyList<PolygonBlocker> _lightBlockers;
        private readonly IReadOnlyList<RoomLightSource> _poweredLightSources;

        public const int RoomWidth = 640;
        public const int RoomHeight = 360;
        public const int BoundaryThickness = 12;

        public string Name { get; }
        public IReadOnlyList<RoomObject> Objects => _objects;
        public bool PowerRestored { get; private set; }

        public StationRoom(RoomDefinition definition, Texture2D pixel)
        {
            Name = definition.Name;
            _pixel = pixel;

            foreach (RoomObjectDefinition item in definition.Objects)
            {
                if (!Enum.TryParse(item.Type, ignoreCase: true, out RoomObjectType type) ||
                    !Enum.IsDefined(typeof(RoomObjectType), type))
                    throw new InvalidDataException($"Room '{Name}' contains unknown object type '{item.Type}'.");

                string? worldItemId = type == RoomObjectType.Item
                    ? Name.Replace(' ', '-') + "/" + item.ObjectId
                    : null;
                var roomObject = new RoomObject(
                    type,
                    new Rectangle(item.X, item.Y, item.Width, item.Height),
                    new Color(item.ColorR, item.ColorG, item.ColorB, item.ColorA),
                    item.BlocksMovement,
                    item.RequiresPower,
                    item.TargetRoom,
                    new Vector2(item.TargetX, item.TargetY),
                    item.InteractionText ?? string.Empty,
                    item.BlocksLight,
                    item.ItemId,
                    worldItemId,
                    item.JournalEntryId,
                    item.JournalTitle,
                    item.JournalBody,
                    item.LightRadius,
                    item.LightIntensity);
                _objects.Add(roomObject);
                _allObjects.Add(roomObject);
                if (worldItemId != null)
                    _worldItemIds.Add(worldItemId);
            }

            var lightSources = new List<RoomLightSource>();
            foreach (RoomObject obj in _allObjects)
            {
                if (obj.Type != RoomObjectType.GrowLamp || !obj.RequiresPower || obj.LightRadius <= 0f || obj.LightIntensity <= 0f)
                    continue;

                lightSources.Add(new RoomLightSource(
                    new NumericsVector2(obj.Bounds.Center.X, obj.Bounds.Center.Y),
                    obj.LightRadius,
                    obj.LightIntensity));
            }
            _poweredLightSources = lightSources.AsReadOnly();

            // Room geometry is immutable after construction; build blocker polygons once
            // instead of allocating and validating them on every rendered frame.
            _lightBlockers = BuildLightBlockers();
        }

        public void SetPower(bool restored) => PowerRestored = restored;

        /// <summary>Returns local equipment lights only while station power is restored.</summary>
        public IReadOnlyList<RoomLightSource> GetActiveLightSources() =>
            PowerRestored ? _poweredLightSources : Array.Empty<RoomLightSource>();

        public bool TryRemoveObject(RoomObject target) => _objects.Remove(target);

        public IReadOnlyList<string> GetWorldItemIds() => _worldItemIds;

        public void RestoreWorldItems(IReadOnlyCollection<string> collectedIds)
        {
            var collected = new HashSet<string>(collectedIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            _objects.Clear();
            foreach (RoomObject obj in _allObjects)
            {
                if (obj.Type != RoomObjectType.Item ||
                    obj.WorldItemId == null ||
                    !collected.Contains(obj.WorldItemId))
                    _objects.Add(obj);
            }
        }

        /// <summary>Returns polygons for world objects explicitly marked as light blockers.</summary>
        public IReadOnlyList<PolygonBlocker> GetLightBlockers() => _lightBlockers;

        private IReadOnlyList<PolygonBlocker> BuildLightBlockers()
        {
            var blockers = new List<PolygonBlocker>();
            foreach (RoomObject obj in _objects)
            {
                Rectangle bounds = obj.Bounds;
                if (!obj.BlocksLight || bounds.Width <= 0 || bounds.Height <= 0)
                    continue;

                blockers.Add(new PolygonBlocker(new[]
                {
                    new NumericsVector2(bounds.Left, bounds.Top),
                    new NumericsVector2(bounds.Right, bounds.Top),
                    new NumericsVector2(bounds.Right, bounds.Bottom),
                    new NumericsVector2(bounds.Left, bounds.Bottom)
                }));
            }
            return blockers.AsReadOnly();
        }

        public bool Intersects(Rectangle rectangle)
        {
            foreach (RoomObject obj in _objects)
                if (obj.BlocksMovement && obj.Bounds.Intersects(rectangle))
                    return true;
            return false;
        }

        public RoomObject? GetInteractable(Rectangle playerBounds)
        {
            Rectangle area = playerBounds;
            area.Inflate(22, 22);

            foreach (RoomObject obj in _objects)
            {
                if (!area.Intersects(obj.Bounds)) continue;
                if (obj.Type == RoomObjectType.Generator && !PowerRestored) return obj;
                if (obj.Type == RoomObjectType.Terminal && PowerRestored) return obj;
                if (obj.Type == RoomObjectType.Radio) return obj;
                if (obj.Type == RoomObjectType.Item) return obj;
                // Keep locked doors discoverable so the HUD can explain why they
                // cannot be opened instead of silently reporting no interaction. 
                if (obj.Type == RoomObjectType.Door) return obj;
                if (!string.IsNullOrWhiteSpace(obj.InteractionText)) return obj;
            }
            return null;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // Paint the floor first, then its seams, then props. This keeps the
            // surface details visible without drawing them over furniture.
            foreach (RoomObject floor in _objects)
            {
                if (floor.Type == RoomObjectType.Floor)
                    DrawTexturedObject(spriteBatch, floor, floor.Color);
            }

            for (int x = 24; x < RoomWidth - 20; x += 32)
            {
                spriteBatch.Draw(_pixel, new Rectangle(x, 22, 18, 2), new Color(91, 104, 111, 125));
                spriteBatch.Draw(_pixel, new Rectangle(x, RoomHeight - 25, 18, 2), new Color(9, 12, 17, 145));
            }
            for (int y = 58; y < RoomHeight - 20; y += 32)
                spriteBatch.Draw(_pixel, new Rectangle(18, y, RoomWidth - 36, 1), new Color(70, 75, 82, 45));

            foreach (RoomObject obj in _objects)
            {
                if (obj.Type == RoomObjectType.Floor)
                    continue;

                Color color = obj.Color;
                if (obj.Type == RoomObjectType.Door && obj.RequiresPower && !PowerRestored)
                    color = new Color(105, 35, 42);
                else if (obj.Type == RoomObjectType.Generator)
                    color = PowerRestored ? new Color(85, 145, 105) : new Color(105, 91, 72);
                else if (obj.Type == RoomObjectType.Terminal)
                    color = obj.IsPoweredByStation(PowerRestored)
                        ? new Color(60, 130, 145)
                        : new Color(40, 48, 52);
                else if (obj.Type == RoomObjectType.Radio)
                    color = obj.IsPoweredByStation(PowerRestored)
                        ? new Color(100, 115, 122)
                        : new Color(55, 58, 62);
                else if (obj.Type == RoomObjectType.Item)
                    color = new Color(184, 157, 103);

                DrawTexturedObject(spriteBatch, obj, color);
            }
        }

        private void DrawTexturedObject(SpriteBatch batch, RoomObject obj, Color baseColor)
        {
            Rectangle b = obj.Bounds;
            batch.Draw(_pixel, b, baseColor);

            switch (obj.Type)
            {
                case RoomObjectType.Wall:
                    batch.Draw(_pixel, new Rectangle(b.X, b.Y, b.Width, 2), new Color(112, 119, 126, 115));
                    batch.Draw(_pixel, new Rectangle(b.X, b.Bottom - 2, b.Width, 2), new Color(5, 8, 12, 180));
                    break;

                case RoomObjectType.Door:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 3, b.Width - 6, b.Height - 6), new Color(28, 34, 40));
                    batch.Draw(_pixel, new Rectangle(b.X + 7, b.Y + 7, b.Width - 14, b.Height - 14), baseColor);
                    batch.Draw(_pixel, new Rectangle(b.Center.X - 2, b.Y + 9, 3, Math.Max(4, b.Height - 18)), new Color(25, 30, 35));
                    batch.Draw(_pixel, new Rectangle(b.Right - 12, b.Center.Y - 2, 4, 4), new Color(186, 153, 91));
                    for (int x = b.X + 5; x < b.Right - 5; x += 8)
                        batch.Draw(_pixel, new Rectangle(x, b.Bottom - 5, 4, 2), new Color(175, 139, 72, 190));
                    break;

                case RoomObjectType.Generator:
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 8, b.Width - 16, 15), new Color(27, 33, 38));
                    batch.Draw(_pixel, new Rectangle(b.X + 14, b.Y + 12, b.Width - 28, 5),
                        PowerRestored ? new Color(94, 196, 132) : new Color(160, 83, 57));
                    for (int x = b.X + 14; x < b.Right - 18; x += 12)
                        batch.Draw(_pixel, new Rectangle(x, b.Y + 34, 5, b.Height - 48), new Color(25, 31, 36));
                    batch.Draw(_pixel, new Rectangle(b.X + 10, b.Bottom - 10, b.Width - 20, 3), new Color(135, 140, 137));
                    batch.Draw(_pixel, new Rectangle(b.X + 20, b.Y + 25, 4, 4), new Color(205, 176, 111));
                    batch.Draw(_pixel, new Rectangle(b.Right - 24, b.Y + 25, 4, 4), new Color(205, 176, 111));
                    break;

                case RoomObjectType.Terminal:
                    batch.Draw(_pixel, new Rectangle(b.X + 5, b.Y + 5, b.Width - 10, b.Height - 12), new Color(8, 20, 25));
                    batch.Draw(_pixel, new Rectangle(b.X + 10, b.Y + 10, b.Width - 20, 3),
                        PowerRestored ? new Color(111, 206, 190) : new Color(55, 65, 67));
                    batch.Draw(_pixel, new Rectangle(b.X + 10, b.Y + 17, b.Width - 34, 2), new Color(65, 135, 139));
                    batch.Draw(_pixel, new Rectangle(b.X + 10, b.Y + 22, b.Width - 25, 2), new Color(65, 135, 139, 160));
                    batch.Draw(_pixel, new Rectangle(b.X + b.Width / 2 - 2, b.Bottom - 7, 4, 7), new Color(31, 39, 44));
                    break;

                case RoomObjectType.Radio:
                    batch.Draw(_pixel, new Rectangle(b.X + 5, b.Y + 5, b.Width - 10, b.Height - 10), new Color(22, 29, 34));
                    batch.Draw(_pixel, new Rectangle(b.X + 10, b.Y + 9, b.Width - 30, 12),
                        PowerRestored ? new Color(54, 112, 101) : new Color(35, 42, 44));
                    batch.Draw(_pixel, new Rectangle(b.X + 13, b.Y + 12, b.Width - 36, 2), new Color(147, 205, 171));
                    batch.Draw(_pixel, new Rectangle(b.Right - 17, b.Y + 9, 7, 7), new Color(174, 151, 104));
                    batch.Draw(_pixel, new Rectangle(b.Right - 17, b.Y + 23, 7, 7), new Color(92, 105, 112));
                    batch.Draw(_pixel, new Rectangle(b.X + 11, b.Bottom - 9, b.Width - 22, 2), new Color(90, 101, 105));
                    break;

                case RoomObjectType.Item:
                    batch.Draw(_pixel,
                        new Rectangle(b.X + b.Width / 4, b.Y + b.Height / 4,
                            Math.Max(2, b.Width / 2), Math.Max(2, b.Height / 2)),
                        new Color(35, 43, 44));
                    batch.Draw(_pixel,
                        new Rectangle(b.X + b.Width / 2 - 2, b.Y + 3, 4, Math.Max(2, b.Height - 6)),
                        new Color(220, 194, 133));
                    break;

                case RoomObjectType.Bed:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 4, b.Width - 6, b.Height - 8), new Color(24, 31, 37));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 8, b.Width - 16, 17), new Color(137, 140, 129));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 27, b.Width - 16, b.Height - 38), new Color(54, 77, 84));
                    batch.Draw(_pixel, new Rectangle(b.X + 12, b.Y + 29, 3, b.Height - 43), new Color(105, 129, 130));
                    batch.Draw(_pixel, new Rectangle(b.X + 7, b.Bottom - 5, b.Width - 14, 2), new Color(10, 16, 21));
                    break;
                case RoomObjectType.Nightstand:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 4, b.Width - 6, b.Height - 8), new Color(45, 35, 29));
                    batch.Draw(_pixel, new Rectangle(b.X + 6, b.Y + 10, b.Width - 12, 3), new Color(130, 95, 62));
                    batch.Draw(_pixel, new Rectangle(b.Center.X - 2, b.Y + 20, 4, 3), new Color(184, 151, 91));
                    batch.Draw(_pixel, new Rectangle(b.X + 6, b.Bottom - 13, b.Width - 12, 2), new Color(24, 28, 30));
                    break;
                case RoomObjectType.Locker:
                    batch.Draw(_pixel, new Rectangle(b.X + 4, b.Y + 4, b.Width - 8, b.Height - 8), new Color(34, 45, 52));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 10, b.Width - 16, 2), new Color(113, 127, 128));
                    for (int vent = 0; vent < 4; vent++)
                        batch.Draw(_pixel, new Rectangle(b.X + 11, b.Y + 20 + vent * 4, b.Width - 22, 1), new Color(13, 22, 27));
                    batch.Draw(_pixel, new Rectangle(b.Right - 13, b.Y + 48, 3, 8), new Color(189, 153, 88));
                    break;
                case RoomObjectType.Desk:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 4, b.Width - 6, 8), new Color(127, 94, 61));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 12, 5, b.Height - 15), new Color(39, 34, 30));
                    batch.Draw(_pixel, new Rectangle(b.Right - 13, b.Y + 12, 5, b.Height - 15), new Color(39, 34, 30));
                    batch.Draw(_pixel, new Rectangle(b.X + 28, b.Y - 5, 38, 5), new Color(13, 23, 28));
                    batch.Draw(_pixel, new Rectangle(b.X + 32, b.Y - 4, 30, 2), new Color(75, 125, 124));
                    break;
                case RoomObjectType.Workbench:
                    batch.Draw(_pixel, new Rectangle(b.X + 2, b.Y + 4, b.Width - 4, 8), new Color(93, 104, 103));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 12, 6, b.Height - 14), new Color(30, 37, 40));
                    batch.Draw(_pixel, new Rectangle(b.Right - 14, b.Y + 12, 6, b.Height - 14), new Color(30, 37, 40));
                    batch.Draw(_pixel, new Rectangle(b.X + 20, b.Y + 1, 22, 3), new Color(175, 151, 101));
                    batch.Draw(_pixel, new Rectangle(b.X + 52, b.Y + 1, 14, 3), new Color(61, 121, 118));
                    break;
                case RoomObjectType.ServerRack:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 3, b.Width - 6, b.Height - 6), new Color(12, 19, 25));
                    for (int row = 0; row < 5; row++)
                    {
                        int y = b.Y + 10 + row * Math.Max(12, (b.Height - 24) / 5);
                        batch.Draw(_pixel, new Rectangle(b.X + 8, y, b.Width - 16, 7), new Color(37, 49, 57));
                        batch.Draw(_pixel, new Rectangle(b.X + 12, y + 2, Math.Max(4, b.Width - 28), 2), new Color(77, 110, 116));
                        batch.Draw(_pixel, new Rectangle(b.Right - 13, y + 2, 3, 3), row % 2 == 0 ? new Color(91, 177, 133) : new Color(174, 135, 75));
                    }
                    break;
                case RoomObjectType.Shelf:
                    batch.Draw(_pixel, new Rectangle(b.X + 2, b.Y + 5, b.Width - 4, 5), new Color(106, 83, 59));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Y + 10, 4, Math.Max(3, b.Height - 10)), new Color(46, 39, 32));
                    batch.Draw(_pixel, new Rectangle(b.Right - 12, b.Y + 10, 4, Math.Max(3, b.Height - 10)), new Color(46, 39, 32));
                    batch.Draw(_pixel, new Rectangle(b.X + 14, b.Y - 4, 18, 8), new Color(76, 89, 82));
                    batch.Draw(_pixel, new Rectangle(b.X + 39, b.Y - 3, 20, 7), new Color(89, 68, 49));
                    break;
                case RoomObjectType.Cabinet:
                    batch.Draw(_pixel, new Rectangle(b.X + 3, b.Y + 4, b.Width - 6, b.Height - 8), new Color(40, 48, 51));
                    batch.Draw(_pixel, new Rectangle(b.Center.X - 1, b.Y + 8, 2, b.Height - 16), new Color(15, 24, 28));
                    batch.Draw(_pixel, new Rectangle(b.Center.X - 8, b.Y + 24, 3, 7), new Color(183, 150, 91));
                    batch.Draw(_pixel, new Rectangle(b.Center.X + 5, b.Y + 24, 3, 7), new Color(183, 150, 91));
                    break;
                case RoomObjectType.Pipe:
                    batch.Draw(_pixel, new Rectangle(b.X, b.Y + b.Height / 3, b.Width, Math.Max(4, b.Height / 3)), new Color(76, 88, 93));
                    for (int joint = b.X + 18; joint < b.Right; joint += 42)
                        batch.Draw(_pixel, new Rectangle(joint, b.Y + 1, 5, b.Height - 2), new Color(35, 46, 51));
                    batch.Draw(_pixel, new Rectangle(b.X, b.Y + b.Height / 3, b.Width, 2), new Color(139, 149, 145));
                    break;
                case RoomObjectType.Planter:
                    batch.Draw(_pixel, new Rectangle(b.X + 2, b.Y + 5, b.Width - 4, b.Height - 7), new Color(37, 48, 39));
                    batch.Draw(_pixel, new Rectangle(b.X + 5, b.Y + 7, b.Width - 10, Math.Max(4, b.Height / 3)), new Color(91, 66, 48));
                    for (int plant = 0; plant < 5; plant++)
                    {
                        int px = b.X + 12 + plant * Math.Max(12, (b.Width - 24) / 5);
                        batch.Draw(_pixel, new Rectangle(px, b.Y + 1 + plant % 2 * 3, 3, Math.Max(5, b.Height / 2)), new Color(69, 112, 76));
                        batch.Draw(_pixel, new Rectangle(px - 3, b.Y + 7 + plant % 2 * 2, 4, 2), new Color(105, 139, 83));
                    }
                    batch.Draw(_pixel, new Rectangle(b.X + 4, b.Bottom - 3, b.Width - 8, 2), new Color(20, 29, 25));
                    break;
                case RoomObjectType.GrowLamp:
                    bool lampPowered = obj.IsPoweredByStation(PowerRestored);
                    batch.Draw(_pixel, new Rectangle(b.X, b.Y + b.Height / 2, b.Width, Math.Max(3, b.Height / 3)), new Color(22, 29, 30));
                    batch.Draw(_pixel, new Rectangle(b.X + 5, b.Y + 2, b.Width - 10, 3), new Color(108, 119, 104));
                    batch.Draw(_pixel, new Rectangle(b.X + 8, b.Bottom - 4, b.Width - 16, 2),
                        lampPowered ? new Color(170, 190, 126, 210) : new Color(91, 74, 59, 180));
                    for (int lamp = b.X + 18; lamp < b.Right - 12; lamp += 32)
                        batch.Draw(_pixel, new Rectangle(lamp, b.Bottom - 5, 5, 3),
                            lampPowered ? new Color(198, 214, 151) : new Color(105, 78, 59));
                    break;
                case RoomObjectType.Decoration:
                    batch.Draw(_pixel, new Rectangle(b.X, b.Y, b.Width, 2), new Color(122, 127, 130, 70));
                    batch.Draw(_pixel, new Rectangle(b.X + 5, b.Bottom - 3, Math.Max(1, b.Width - 10), 2), new Color(9, 12, 17, 130));
                    break;
            }
        }

    }
}

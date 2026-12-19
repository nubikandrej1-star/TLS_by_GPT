using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.Graphics.Lighting;
using NumericsVector2 = System.Numerics.Vector2;

namespace TLS.GameObjects
{
    public sealed class StationRoom
    {
        private readonly List<RoomObject> _objects = new();
        private readonly Texture2D _pixel;

        public const int RoomWidth = 640;
        public const int RoomHeight = 360;
        public const int BoundaryThickness = 12;

        public string Name { get; }
        public IReadOnlyList<RoomObject> Objects => _objects;
        public bool PowerRestored { get; private set; }

        public StationRoom(string name, Texture2D pixel)
        {
            Name = name;
            _pixel = pixel;
            Build();
        }

        public void SetPower(bool restored) => PowerRestored = restored;

        /// <summary>Returns polygons for world objects explicitly marked as light blockers.</summary>
        public IReadOnlyList<PolygonBlocker> GetLightBlockers()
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
            return blockers;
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
                // Keep locked doors discoverable so the HUD can explain why they
                // cannot be opened instead of silently reporting no interaction. 
                if (obj.Type == RoomObjectType.Door) return obj;
            }
            return null;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (RoomObject obj in _objects)
            {
                Color color = obj.Color;
                if (obj.Type == RoomObjectType.Door && obj.RequiresPower && !PowerRestored)
                    color = new Color(105, 35, 42);
                else if (obj.Type == RoomObjectType.Generator)
                    color = PowerRestored ? new Color(85, 145, 105) : new Color(105, 91, 72);
                else if (obj.Type == RoomObjectType.Terminal)
                    color = PowerRestored ? new Color(60, 130, 145) : new Color(40, 48, 52);
                else if (obj.Type == RoomObjectType.Radio)
                    color = PowerRestored ? new Color(100, 115, 122) : new Color(55, 58, 62);

                spriteBatch.Draw(_pixel, obj.Bounds, color);
            }

            for (int x = 32; x < 620; x += 64)
                spriteBatch.Draw(_pixel, new Rectangle(x, 18, 22, 3), new Color(105, 120, 130, 110));
            for (int y = 55; y < 340; y += 48)
                spriteBatch.Draw(_pixel, new Rectangle(18, y, 604, 1), new Color(70, 75, 82, 70));
        }

        private void Build()
        {
            _objects.Clear();
            _objects.Add(new RoomObject(RoomObjectType.Floor, new Rectangle(0, 0, RoomWidth, RoomHeight), new Color(22, 25, 32)));
            const int wall = BoundaryThickness;
            _objects.Add(new RoomObject(RoomObjectType.Wall, new Rectangle(0, 0, RoomWidth, wall), new Color(55, 58, 66), true, blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Wall, new Rectangle(0, RoomHeight - wall, RoomWidth, wall), new Color(55, 58, 66), true, blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Wall, new Rectangle(0, 0, wall, RoomHeight), new Color(55, 58, 66), true, blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Wall, new Rectangle(RoomWidth - wall, 0, wall, RoomHeight), new Color(55, 58, 66), true, blocksLight: true));

            if (Name == "Station Entrance") BuildEntrance();
            else if (Name == "Main Corridor") BuildCorridor();
            else if (Name == "Generator Room") BuildGenerator();
            else if (Name == "Control Room") BuildControl();
            else if (Name == "Radio Room") BuildRadio();
        }

        private void BuildEntrance()
        {
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(80, 75, 130, 22), new Color(70, 72, 78)));
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(80, 250, 150, 20), new Color(65, 67, 72)));
            AddDoor(new Rectangle(600, 145, 28, 70), 1, new Vector2(35, 180), false);
        }

        private void BuildCorridor()
        {
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(80, 80, 480, 18), new Color(48, 51, 58)));
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(80, 260, 480, 18), new Color(48, 51, 58)));
            AddDoor(new Rectangle(0, 145, 28, 70), 0, new Vector2(570, 180), false);
            // Spawn inside the room, clear of the bottom wall and doorway collision.
            AddDoor(new Rectangle(300, 12, 70, 28), 2, new Vector2(335, 270), false);
            AddDoor(new Rectangle(470, 332, 70, 28), 3, new Vector2(505, 45), true);
        }

        private void BuildGenerator()
        {
            _objects.Add(new RoomObject(RoomObjectType.Generator, new Rectangle(250, 130, 140, 110), new Color(65, 70, 76), true, false, -1, default, "Press E to restart the generator", blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(100, 80, 100, 30), new Color(50, 53, 58)));
            AddDoor(new Rectangle(300, 332, 70, 28), 1, new Vector2(335, 45), false);
        }

        private void BuildControl()
        {
            _objects.Add(new RoomObject(RoomObjectType.Terminal, new Rectangle(250, 95, 120, 35), new Color(40, 55, 60), true, true, -1, default, "Press E to read the terminal", blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(100, 210, 160, 30), new Color(55, 58, 63), true));
            AddDoor(new Rectangle(470, 145, 28, 70), 4, new Vector2(45, 180), true);
            // Spawn inside the corridor, clear of its bottom wall and doorway collision.
            AddDoor(new Rectangle(470, 0, 70, 28), 1, new Vector2(505, 270), false);
        }

        private void BuildRadio()
        {
            _objects.Add(new RoomObject(RoomObjectType.Radio, new Rectangle(285, 120, 70, 45), new Color(75, 82, 86), true, true, -1, default, "Press E to tune the radio", blocksLight: true));
            _objects.Add(new RoomObject(RoomObjectType.Decoration, new Rectangle(170, 240, 300, 25), new Color(55, 58, 63), true));
            AddDoor(new Rectangle(0, 145, 28, 70), 3, new Vector2(450, 180), true);
        }

        private void AddDoor(Rectangle bounds, int targetRoom, Vector2 targetPosition, bool requiresPower)
        {
            _objects.Add(new RoomObject(RoomObjectType.Door, bounds, new Color(78, 78, 84), true, requiresPower, targetRoom, targetPosition, "Press E to open the door", blocksLight: true));
        }
    }
}
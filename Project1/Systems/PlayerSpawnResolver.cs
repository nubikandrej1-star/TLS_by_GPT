using System;
using Microsoft.Xna.Framework;
using TLS.GameObjects;

namespace TLS.Systems
{
    /// <summary>Finds a collision-free player position inside a room before a door transition.</summary>
    public static class PlayerSpawnResolver
    {
        private const int SearchStep = 4;

        public static bool TryResolve(StationRoom room, Vector2 preferredPosition, out Vector2 resolvedPosition)
        {
            ArgumentNullException.ThrowIfNull(room);
            return TryResolve(
                preferredPosition,
                StationRoom.RoomWidth,
                StationRoom.RoomHeight,
                PlayerTextureFactory.FrameWidth,
                PlayerTextureFactory.FrameHeight,
                room.Intersects,
                out resolvedPosition);
        }

        public static bool TryResolve(
            Vector2 preferredPosition,
            int roomWidth,
            int roomHeight,
            int playerWidth,
            int playerHeight,
            Func<Rectangle, bool> intersects,
            out Vector2 resolvedPosition)
        {
            ArgumentNullException.ThrowIfNull(intersects);
            resolvedPosition = Vector2.Zero;

            if (!float.IsFinite(preferredPosition.X) || !float.IsFinite(preferredPosition.Y) ||
                roomWidth <= 0 || roomHeight <= 0 || playerWidth <= 0 || playerHeight <= 0)
                return false;

            int minX = StationRoom.BoundaryThickness;
            int minY = StationRoom.BoundaryThickness;
            int maxX = roomWidth - StationRoom.BoundaryThickness - playerWidth;
            int maxY = roomHeight - StationRoom.BoundaryThickness - playerHeight;
            if (maxX < minX || maxY < minY)
                return false;

            int preferredX = Math.Clamp((int)MathF.Round(preferredPosition.X), minX, maxX);
            int preferredY = Math.Clamp((int)MathF.Round(preferredPosition.Y), minY, maxY);
            var preferredBounds = new Rectangle(preferredX, preferredY, playerWidth, playerHeight);
            if (!intersects(preferredBounds))
            {
                resolvedPosition = new Vector2(preferredX, preferredY);
                return true;
            }

            long bestDistance = long.MaxValue;
            int bestX = 0;
            int bestY = 0;
            for (int y = minY; y <= maxY; y += SearchStep)
            {
                for (int x = minX; x <= maxX; x += SearchStep)
                {
                    var candidate = new Rectangle(x, y, playerWidth, playerHeight);
                    if (intersects(candidate))
                        continue;

                    long dx = x - preferredPosition.X >= int.MaxValue || x - preferredPosition.X <= int.MinValue
                        ? long.MaxValue / 4
                        : (long)Math.Round(x - preferredPosition.X);
                    long dy = y - preferredPosition.Y >= int.MaxValue || y - preferredPosition.Y <= int.MinValue
                        ? long.MaxValue / 4
                        : (long)Math.Round(y - preferredPosition.Y);
                    long distance = dx * dx + dy * dy;
                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    bestX = x;
                    bestY = y;
                }
            }

            if (bestDistance == long.MaxValue)
                return false;

            resolvedPosition = new Vector2(bestX, bestY);
            return true;
        }
    }
}

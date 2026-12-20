using System.Numerics;

namespace TLS.Graphics.Lighting;

/// <summary>A validated, room-local radial light contributed by powered equipment.</summary>
public readonly record struct RoomLightSource(Vector2 Position, float Radius, float Intensity);

using Microsoft.Xna.Framework;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class PlayerSpawnResolverTests
{
    [Fact]
    public void TryResolve_PreservesPreferredPositionWhenItIsInsideRoomAndClear()
    {
        bool found = PlayerSpawnResolver.TryResolve(
            new Vector2(120, 90), 640, 360, 22, 64, _ => false, out Vector2 resolved);

        Assert.True(found);
        Assert.Equal(new Vector2(120, 90), resolved);
    }

    [Fact]
    public void TryResolve_MovesSpawnAboveBottomWallWhenPreferredPositionWouldOverlapIt()
    {
        var bottomWall = new Rectangle(0, 348, 640, 12);
        bool found = PlayerSpawnResolver.TryResolve(
            new Vector2(320, 320), 640, 360, 22, 64,
            bounds => bounds.Intersects(bottomWall), out Vector2 resolved);

        Assert.True(found);
        Assert.True(resolved.Y + 64 <= bottomWall.Top);
        Assert.False(new Rectangle((int)resolved.X, (int)resolved.Y, 22, 64).Intersects(bottomWall));
    }

    [Fact]
    public void TryResolve_FindsNearestPositionOutsideFurnitureCollision()
    {
        var obstacle = new Rectangle(100, 100, 80, 80);
        bool found = PlayerSpawnResolver.TryResolve(
            new Vector2(120, 110), 640, 360, 22, 64,
            bounds => bounds.Intersects(obstacle), out Vector2 resolved);

        Assert.True(found);
        Assert.False(new Rectangle((int)resolved.X, (int)resolved.Y, 22, 64).Intersects(obstacle));
    }

    [Fact]
    public void TryResolve_ReturnsFalseWhenRoomHasNoFreePlayerSpace()
    {
        bool found = PlayerSpawnResolver.TryResolve(
            new Vector2(320, 180), 640, 360, 22, 64, _ => true, out _);

        Assert.False(found);
    }

    [Fact]
    public void TryResolve_RejectsInvalidDimensionsAndNonFinitePositions()
    {
        Assert.False(PlayerSpawnResolver.TryResolve(
            new Vector2(float.NaN, 20), 640, 360, 22, 64, _ => false, out _));
        Assert.False(PlayerSpawnResolver.TryResolve(
            new Vector2(20, 20), 640, 360, 0, 64, _ => false, out _));
    }
}

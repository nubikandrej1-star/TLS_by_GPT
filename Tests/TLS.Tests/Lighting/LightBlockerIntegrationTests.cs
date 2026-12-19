using System.Linq;
using NumericsVector2 = System.Numerics.Vector2;
using Microsoft.Xna.Framework;
using TLS.GameObjects;
using TLS.Graphics.Lighting;
using Xunit;

namespace TLS.Tests.Lighting;

public sealed class LightBlockerIntegrationTests
{
    [Fact]
    public void ExplicitlyMarkedWorldObject_BlocksLightThroughRoomAdapter()
    {
        var worldObject = new CollisionObject
        {
            BlocksLight = true
        };
        worldObject.ChangeHitbox(new Rectangle(0, 0, 10, 20));

        var blockers = Room.BuildLightBlockers(new[] { worldObject });

        Assert.Single(blockers);
        Assert.True(LightingGeometry.IsOccluded(
            new NumericsVector2(-5, 10),
            new NumericsVector2(15, 10),
            blockers));
    }

    [Fact]
    public void UnmarkedWorldObject_DoesNotBlockLight()
    {
        var worldObject = new CollisionObject
        {
            BlocksLight = false
        };
        worldObject.ChangeHitbox(new Rectangle(0, 0, 10, 20));

        Assert.Empty(Room.BuildLightBlockers(new[] { worldObject }));
    }

    [Fact]
    public void LightBlockingMetadata_DoesNotChangeCollisionType()
    {
        var worldObject = new CollisionObject
        {
            BlocksLight = true,
            HitboxType = HitboxType.StopWalking
        };
        worldObject.ChangeHitbox(new Rectangle(0, 0, 10, 20));

        Assert.Equal(HitboxType.StopWalking, worldObject.HitboxType);
        Assert.Single(Room.BuildLightBlockers(new[] { worldObject }));
    }

    [Fact]
    public void EmptyHitbox_IsNotConvertedIntoLightBlocker()
    {
        var worldObject = new CollisionObject
        {
            BlocksLight = true
        };

        Assert.Empty(Room.BuildLightBlockers(new[] { worldObject }));
    }

    [Fact]
    public void StationRoom_ExplicitWorldMetadataProducesLightBlockers()
    {
        var room = new StationRoom("Station Entrance", null!);

        Assert.True(room.GetLightBlockers().Count >= 4);
    }

    [Theory]
    [InlineData("Station Entrance", 5)]
    [InlineData("Main Corridor", 7)]
    [InlineData("Generator Room", 6)]
    [InlineData("Control Room", 7)]
    [InlineData("Radio Room", 6)]
    public void EveryStationRoom_HasExpectedExplicitLightBlockers(string roomName, int expectedCount)
    {
        var room = new StationRoom(roomName, null!);

        Assert.Equal(expectedCount, room.GetLightBlockers().Count);
        Assert.All(room.Objects.Where(obj =>
            obj.Type == RoomObjectType.Wall || obj.Type == RoomObjectType.Door),
            obj => Assert.True(obj.BlocksLight));
    }

    [Fact]
    public void StationRoom_LightBlockersAreIndependentFromMovementCollision()
    {
        var room = new StationRoom("Station Entrance", null!);
        var walls = room.Objects.Where(obj => obj.Type == RoomObjectType.Wall).ToArray();

        Assert.All(walls, wall =>
        {
            Assert.True(wall.BlocksMovement);
            Assert.True(wall.BlocksLight);
        });

        var floor = Assert.Single(room.Objects, obj => obj.Type == RoomObjectType.Floor);
        Assert.False(floor.BlocksMovement);
        Assert.False(floor.BlocksLight);
    }

    [Fact]
    public void MovementObstacleCanRemainTransparentToLight()
    {
        var room = new StationRoom("Control Room", null!);
        var decoration = Assert.Single(room.Objects, obj => obj.Type == RoomObjectType.Decoration);

        Assert.True(decoration.BlocksMovement);
        Assert.False(decoration.BlocksLight);
    }
}

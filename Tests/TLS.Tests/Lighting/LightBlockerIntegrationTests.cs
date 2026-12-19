using System.IO;
using System.Linq;
using NumericsVector2 = System.Numerics.Vector2;
using Microsoft.Xna.Framework;
using TLS.GameData;
using TLS.GameObjects;
using TLS.Graphics.Lighting;
using Xunit;

namespace TLS.Tests.Lighting;

public sealed class LightBlockerIntegrationTests
{
    private static StationRoom LoadRoom(string name)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "GameData", "Rooms");
        return Assert.Single(RoomDataLoader.LoadRooms(directory, null!),
            room => room.Name == name);
    }

    [Fact]
    public void ExplicitlyMarkedWorldObject_BlocksLightThroughRoomAdapter()
    {
        var worldObject = new CollisionObject { BlocksLight = true };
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
        var worldObject = new CollisionObject { BlocksLight = false };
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
        var worldObject = new CollisionObject { BlocksLight = true };
        Assert.Empty(Room.BuildLightBlockers(new[] { worldObject }));
    }

    [Fact]
    public void StationRoom_ExplicitWorldMetadataProducesLightBlockers()
    {
        StationRoom room = LoadRoom("Station Entrance");
        Assert.Equal(5, room.GetLightBlockers().Count);
    }

    [Theory]
    [InlineData("Station Entrance", 5)]
    [InlineData("Main Corridor", 7)]
    [InlineData("Generator Room", 6)]
    [InlineData("Control Room", 7)]
    [InlineData("Radio Room", 6)]
    public void EveryStationRoom_HasExpectedExplicitLightBlockers(string roomName, int expectedCount)
    {
        StationRoom room = LoadRoom(roomName);

        Assert.Equal(expectedCount, room.GetLightBlockers().Count);
        Assert.All(room.Objects.Where(obj =>
            obj.Type == RoomObjectType.Wall || obj.Type == RoomObjectType.Door),
            obj => Assert.True(obj.BlocksLight));
    }

    [Fact]
    public void StationRoom_LightBlockersAreIndependentFromMovementCollision()
    {
        StationRoom room = LoadRoom("Station Entrance");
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
        StationRoom room = LoadRoom("Control Room");
        var decoration = Assert.Single(room.Objects, obj => obj.Type == RoomObjectType.Decoration);

        Assert.True(decoration.BlocksMovement);
        Assert.False(decoration.BlocksLight);
    }

    [Theory]
    [InlineData("Station Entrance", 8)]
    [InlineData("Main Corridor", 10)]
    [InlineData("Generator Room", 8)]
    [InlineData("Control Room", 9)]
    [InlineData("Radio Room", 8)]
    public void JsonRoomDefinitions_PreserveOriginalObjectCounts(string roomName, int expectedCount)
    {
        StationRoom room = LoadRoom(roomName);
        Assert.Equal(expectedCount, room.Objects.Count);
    }
}

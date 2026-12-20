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
        string data = Path.Combine(AppContext.BaseDirectory, "GameData");
        return Assert.Single(RoomDataLoader.LoadMap(
            Path.Combine(data, "Maps", "Station.json"),
            Path.Combine(data, "Rooms"),
            Path.Combine(data, "Objects"),
            null!),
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
            new NumericsVector2(-5, 10), new NumericsVector2(15, 10), blockers));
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

    [Theory]
    [InlineData("Station Entrance", 5, 11)]
    [InlineData("Main Corridor", 10, 11)]
    [InlineData("Generator Room", 6, 11)]
    [InlineData("Control Room", 7, 12)]
    [InlineData("Radio Room", 6, 11)]
    public void JsonRoomDefinitions_IncludePickupObjectsWithoutChangingBlockerCounts(
        string roomName, int expectedBlockers, int expectedObjects)
    {
        StationRoom room = LoadRoom(roomName);
        Assert.Equal(expectedBlockers, room.GetLightBlockers().Count);
        Assert.Equal(expectedObjects, room.Objects.Count);
    }

    [Fact]
    public void StationRoom_LightBlockersRemainIndependentFromMovementCollision()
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
        var room = new StationRoom(
            new RoomDefinition
            {
                Name = "Metadata Test",
                Objects = new System.Collections.Generic.List<RoomObjectDefinition>
                {
                    new()
                    {
                        Type = "Decoration",
                        X = 40,
                        Y = 40,
                        Width = 24,
                        Height = 24,
                        BlocksMovement = true,
                        BlocksLight = false
                    }
                }
            },
            null!);

        RoomObject decoration = Assert.Single(room.Objects, obj => obj.Type == RoomObjectType.Decoration);
        Assert.True(decoration.BlocksMovement);
        Assert.False(decoration.BlocksLight);
        Assert.Empty(room.GetLightBlockers());
    }

    [Fact]
    public void DoorTargetsAndSpawnCoordinatesRemainCompatible()
    {
        StationRoom corridor = LoadRoom("Main Corridor");
        RoomObject[] doors = corridor.Objects.Where(obj => obj.Type == RoomObjectType.Door).ToArray();
        Assert.Equal(new[] { 0, 2, 3, 5, 6, 7 }, doors.Select(obj => obj.TargetRoom));
        Assert.Equal(6, doors.Length);
        Assert.Equal(new Vector2(570, 180), doors[0].TargetPosition);
        Assert.Equal(new Vector2(335, 270), doors[1].TargetPosition);
        Assert.Equal(new Vector2(505, 45), doors[2].TargetPosition);
    }
}

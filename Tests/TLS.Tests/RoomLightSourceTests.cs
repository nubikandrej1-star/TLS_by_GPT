using System.Collections.Generic;
using System.Numerics;
using TLS.GameData;
using TLS.GameObjects;
using TLS.Graphics.Lighting;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class RoomLightSourceTests
{
    [Theory]
    [InlineData(RoomObjectType.Terminal)]
    [InlineData(RoomObjectType.Radio)]
    public void PowerDependentEquipmentTypesRequireExplicitPowerFlag(RoomObjectType type)
    {
        var equipment = new RoomObject(
            type,
            new Microsoft.Xna.Framework.Rectangle(0, 0, 40, 20),
            Microsoft.Xna.Framework.Color.White,
            requiresPower: true);

        Assert.False(equipment.IsPoweredByStation(false));
        Assert.True(equipment.IsPoweredByStation(true));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void RoomObject_IsPoweredByStation_RespectsBothPowerRequirements(
        bool requiresPower, bool stationPowerRestored, bool expected)
    {
        var roomObject = new RoomObject(
            RoomObjectType.GrowLamp,
            new Microsoft.Xna.Framework.Rectangle(0, 0, 100, 16),
            Microsoft.Xna.Framework.Color.White,
            requiresPower: requiresPower);

        Assert.Equal(expected, roomObject.IsPoweredByStation(stationPowerRestored));
    }

    [Fact]
    public void GrowLampLights_AreInactiveUntilStationPowerIsRestored()
    {
        var room = new StationRoom(new RoomDefinition
        {
            Name = "Growroom",
            Objects = new List<RoomObjectDefinition>
            {
                new()
                {
                    Type = "GrowLamp", X = 80, Y = 60, Width = 200, Height = 16,
                    RequiresPower = true, LightRadius = 124, LightIntensity = 0.42f
                }
            }
        }, null!);

        Assert.Empty(room.GetActiveLightSources());

        room.SetPower(true);
        RoomLightSource source = Assert.Single(room.GetActiveLightSources());
        Assert.Equal(new Vector2(180, 68), source.Position);
        Assert.Equal(124f, source.Radius);
        Assert.Equal(0.42f, source.Intensity, 3);

        room.SetPower(false);
        Assert.Empty(room.GetActiveLightSources());
    }

    [Fact]
    public void PoweredRoom_CanExposeMultipleIndependentGrowLampLights()
    {
        var room = new StationRoom(new RoomDefinition
        {
            Name = "Growroom",
            Objects = new List<RoomObjectDefinition>
            {
                new()
                {
                    Type = "GrowLamp", X = 80, Y = 60, Width = 200, Height = 16,
                    RequiresPower = true, LightRadius = 124, LightIntensity = 0.42f
                },
                new()
                {
                    Type = "GrowLamp", X = 350, Y = 60, Width = 180, Height = 16,
                    RequiresPower = true, LightRadius = 96, LightIntensity = 0.3f
                }
            }
        }, null!);

        room.SetPower(true);
        IReadOnlyList<RoomLightSource> lights = room.GetActiveLightSources();

        Assert.Equal(2, lights.Count);
        Assert.Equal(new Vector2(180, 68), lights[0].Position);
        Assert.Equal(new Vector2(440, 68), lights[1].Position);
    }
}

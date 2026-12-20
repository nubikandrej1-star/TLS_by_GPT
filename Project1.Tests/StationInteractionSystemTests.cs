using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TLS.GameData;
using TLS.GameObjects;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class StationInteractionSystemTests
{
    [Fact]
    public void GeneratorInteraction_RestoresPowerAcrossEveryRoom()
    {
        StationRoom generatorRoom = CreateRoom("Generator", new RoomObjectDefinition
        {
            Type = "Generator", X = 20, Y = 20, Width = 40, Height = 40,
            BlocksMovement = true, BlocksLight = true
        });
        StationRoom corridor = CreateRoom("Corridor");
        var state = new StationProgressionState();
        var radio = new RadioSystem();
        var messages = new List<string>();
        float musicVolume = 0.25f;
        var system = CreateSystem(
            new[] { generatorRoom, corridor }, radio, state, messages,
            volume => musicVolume = volume);

        system.Interact(new Rectangle(25, 25, 10, 10), _ => { });

        Assert.True(state.PowerRestored);
        Assert.True(generatorRoom.PowerRestored);
        Assert.True(corridor.PowerRestored);
        Assert.Equal(0.38f, musicVolume);
        Assert.Contains("generator", messages[^1].ToLowerInvariant());
    }

    [Fact]
    public void TerminalInteraction_UnlocksTheClueFrequencyOnlyAfterPowerIsRestored()
    {
        StationRoom room = CreateRoom("Control", new RoomObjectDefinition
        {
            Type = "Terminal", X = 20, Y = 20, Width = 40, Height = 40,
            BlocksMovement = true, BlocksLight = true, RequiresPower = true
        });
        var state = new StationProgressionState();
        var radio = new RadioSystem();
        var messages = new List<string>();
        var system = CreateSystem(new[] { room }, radio, state, messages);

        system.Interact(new Rectangle(25, 25, 10, 10), _ => { });
        Assert.False(state.TerminalRead);
        Assert.Contains("nothing within reach", messages[^1].ToLowerInvariant());

        state.PowerRestored = true;
        room.SetPower(true);
        system.Interact(new Rectangle(25, 25, 10, 10), _ => { });

        Assert.True(state.TerminalRead);
        Assert.Equal(973, radio.TargetFrequencyTenths);
        Assert.True(radio.CanTune);
    }

    [Fact]
    public void DoorInteraction_ChangesRoomAndTeleportsToConfiguredPosition()
    {
        StationRoom first = CreateRoom("First", new RoomObjectDefinition
        {
            Type = "Door", X = 20, Y = 20, Width = 40, Height = 40,
            BlocksMovement = true, BlocksLight = true,
            TargetRoom = 1, TargetX = 120, TargetY = 90
        });
        StationRoom second = CreateRoom("Second");
        var state = new StationProgressionState();
        var messages = new List<string>();
        var system = CreateSystem(new[] { first, second }, new RadioSystem(), state, messages);
        Vector2? destination = null;

        system.Interact(new Rectangle(25, 25, 10, 10), position => destination = position);

        Assert.Equal(1, state.CurrentRoomIndex);
        Assert.Equal(new Vector2(120, 90), destination);
        Assert.Equal("Second", messages[^1]);
    }

    [Fact]
    public void InvalidDoorTarget_DoesNotChangeRoomOrTeleport()
    {
        StationRoom first = CreateRoom("First", new RoomObjectDefinition
        {
            Type = "Door", X = 20, Y = 20, Width = 40, Height = 40,
            BlocksMovement = true, TargetRoom = 5, TargetX = 120, TargetY = 90
        });
        var state = new StationProgressionState();
        var messages = new List<string>();
        var system = CreateSystem(new[] { first }, new RadioSystem(), state, messages);
        bool teleported = false;

        system.Interact(new Rectangle(25, 25, 10, 10), _ => teleported = true);

        Assert.Equal(0, state.CurrentRoomIndex);
        Assert.False(teleported);
        Assert.Contains("damaged", messages[^1].ToLowerInvariant());
    }

    [Fact]
    public void RadioInteraction_EntersTuningOnlyAfterPowerAndTerminalProgression()
    {
        StationRoom room = CreateRoom("Radio", new RoomObjectDefinition
        {
            Type = "Radio", X = 20, Y = 20, Width = 40, Height = 40,
            BlocksMovement = true, BlocksLight = true, RequiresPower = true
        });
        var state = new StationProgressionState { PowerRestored = true, TerminalRead = true };
        room.SetPower(true);
        var radio = new RadioSystem();
        radio.SetProgression(true, true);
        Assert.True(radio.TrySetTargetFromClue("Emergency beacon carrier: 97.3 MHz."));
        var messages = new List<string>();
        var system = CreateSystem(new[] { room }, radio, state, messages);

        system.Interact(new Rectangle(25, 25, 10, 10), _ => { });

        Assert.True(state.IsRadioTuning);
        Assert.Contains("receiver wakes", messages[^1].ToLowerInvariant());
    }

    [Fact]
    public void InspectableRoomProp_ShowsItsAuthoredEnvironmentalStoryText()
    {
        StationRoom room = CreateRoom("Storage", new RoomObjectDefinition
        {
            Type = "Shelf", X = 20, Y = 20, Width = 80, Height = 30,
            BlocksMovement = true,
            InteractionText = "Inventory card: the north shelf was cleared before the evacuation."
        });
        var messages = new List<string>();
        var system = CreateSystem(new[] { room }, new RadioSystem(),
            new StationProgressionState(), messages);

        system.Interact(new Rectangle(25, 25, 10, 10), _ => { });

        Assert.Single(messages);
        Assert.Equal(
            "Inventory card: the north shelf was cleared before the evacuation.",
            messages[0]);
    }

    [Fact]
    public void OrdinaryRoomPropWithoutInspectionText_IsNotInteractable()
    {
        StationRoom room = CreateRoom("Storage", new RoomObjectDefinition
        {
            Type = "Cabinet", X = 20, Y = 20, Width = 50, Height = 60,
            BlocksMovement = true
        });

        Assert.Null(room.GetInteractable(new Rectangle(25, 25, 10, 10)));
    }

    private static StationRoom CreateRoom(string name, params RoomObjectDefinition[] objects) =>
        new(new RoomDefinition { Name = name, Objects = new List<RoomObjectDefinition>(objects) }, null!);

    private static StationInteractionSystem CreateSystem(
        IReadOnlyList<StationRoom> rooms,
        RadioSystem radio,
        StationProgressionState state,
        List<string> messages,
        System.Action<float>? setMusicVolume = null) =>
        new(
            rooms,
            radio,
            null,
            state,
            (message, _) => messages.Add(message),
            setMusicVolume ?? (_ => { }));
}

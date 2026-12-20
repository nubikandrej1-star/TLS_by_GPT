using System;
using System.IO;
using System.Linq;
using TLS.GameData;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class RoomDataLoaderTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "TheLastSignal.MapData.Tests", Guid.NewGuid().ToString("N"));
    private string Maps => Path.Combine(_root, "Maps");
    private string Rooms => Path.Combine(_root, "Rooms");
    private string Objects => Path.Combine(_root, "Objects");
    private string MapFile => Path.Combine(Maps, "TestMap.json");

    public RoomDataLoaderTests()
    {
        Directory.CreateDirectory(Maps);
        Directory.CreateDirectory(Rooms);
        Directory.CreateDirectory(Objects);
    }

    [Fact]
    public void LoadMap_MissingMapReturnsEmptyAndReportsWarning()
    {
        string? warning = null;
        var rooms = RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, message => warning = message);
        Assert.Empty(rooms);
        Assert.Contains("not found", warning);
    }

    [Fact]
    public void LoadMap_MalformedMapJsonReturnsEmpty()
    {
        File.WriteAllText(MapFile, "{ not json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_MissingReferencedRoomFailsMapWithoutChangingRoomIndices()
    {
        WriteMap("MissingRoom.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_MissingObjectFileFailsMapSafely()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Room A","objectsFile":"MissingObjects.json"}""");
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_MalformedObjectJsonFailsMapSafely()
    {
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"), "{ bad json");
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Room A","objectsFile":"RoomA.json"}""");
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_UnknownObjectTypeFailsMapSafely()
    {
        WriteRoom("RoomA.json", "Room A", "RoomA.json", "Portal", 10, 10, 20, 20);
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_NumericUndefinedObjectTypeIsRejected()
    {
        WriteRoom("RoomA.json", "Room A", "RoomA.json", "999", 10, 10, 20, 20);
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();

        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_OutOfBoundsObjectFailsMapSafely()
    {
        WriteRoom("RoomA.json", "Room A", "RoomA.json", "Wall", 630, 10, 20, 20);
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_PreservesExplicitMapOrderRatherThanFileName()
    {
        WriteRoom("z-last.json", "Second", "Second.json", "Wall", 10, 10, 20, 20);
        WriteRoom("a-first.json", "First", "First.json", "Wall", 10, 10, 20, 20);
        WriteMap("z-last.json", "a-first.json");
        var rooms = RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!);
        Assert.Equal(new[] { "Second", "First" }, rooms.Select(room => room.Name));
    }

    [Fact]
    public void LoadMap_InvalidDoorTargetIsRejected()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Room A","objectsFile":"RoomA.json"}""");
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"),
            """[{"type":"Door","x":10,"y":10,"width":20,"height":20,"targetRoom":3,"targetX":30,"targetY":30}]""");
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();

        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_RejectsDuplicateRoomReferences()
    {
        WriteRoom("RoomA.json", "Room A", "RoomA.json", "Wall", 10, 10, 20, 20);
        WriteMap("RoomA.json", "RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_RejectsPathTraversalReferences()
    {
        WriteMap("../outside.json");
        var warnings = new System.Collections.Generic.List<string>();
        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_PreservesValidEnvironmentalJournalMetadata()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Storage","objectsFile":"RoomA.json"}""");
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"),
            """[{"type":"Shelf","x":10,"y":10,"width":80,"height":30,"interactionText":"Two crates are missing.","journalEntryId":"station.storage.missing-crates","journalTitle":"Missing crates","journalBody":"Two crates were signed out at 02:11."}]""");
        WriteMap("RoomA.json");

        var rooms = RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!);

        var discoveredObject = Assert.Single(Assert.Single(rooms).Objects);
        Assert.Equal("station.storage.missing-crates", discoveredObject.JournalEntryId);
        Assert.Equal("Missing crates", discoveredObject.JournalTitle);
        Assert.Equal("Two crates were signed out at 02:11.", discoveredObject.JournalBody);
    }

    [Fact]
    public void LoadMap_RejectsDuplicateJournalEntryIdsAcrossRooms()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Storage","objectsFile":"RoomA.json"}""");
        File.WriteAllText(Path.Combine(Rooms, "RoomB.json"),
            """{"name":"Computer","objectsFile":"RoomB.json"}""");
        const string objectJson =
            """[{"type":"Shelf","x":10,"y":10,"width":80,"height":30,"interactionText":"A clue.","journalEntryId":"station.duplicate-clue","journalTitle":"Clue","journalBody":"A stable clue body."}]""";
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"), objectJson);
        File.WriteAllText(Path.Combine(Objects, "RoomB.json"), objectJson);
        WriteMap("RoomA.json", "RoomB.json");
        var warnings = new System.Collections.Generic.List<string>();

        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadMap_RejectsIncompleteJournalMetadata()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Storage","objectsFile":"RoomA.json"}""");
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"),
            """[{"type":"Shelf","x":10,"y":10,"width":80,"height":30,"interactionText":"A clue.","journalEntryId":"station.storage.incomplete"}]""");
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();

        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }


    [Fact]
    public void LoadMap_PreservesValidPoweredGrowLampLightMetadata()
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Growroom","objectsFile":"RoomA.json"}""");
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"),
            """[{"type":"GrowLamp","x":80,"y":60,"width":200,"height":16,"requiresPower":true,"lightRadius":124,"lightIntensity":0.42}]""");
        WriteMap("RoomA.json");

        var rooms = RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!);
        var lamp = Assert.Single(Assert.Single(rooms).Objects);

        Assert.Equal(124f, lamp.LightRadius);
        Assert.Equal(0.42f, lamp.LightIntensity, 3);
        Assert.True(lamp.RequiresPower);
    }

    [Theory]
    [InlineData("GrowLamp", false, 124f, 0.42f)]
    [InlineData("Shelf", true, 124f, 0.42f)]
    [InlineData("GrowLamp", true, 300f, 0.42f)]
    [InlineData("GrowLamp", true, 124f, 0.9f)]
    [InlineData("GrowLamp", true, 124f, 0f)]
    public void LoadMap_RejectsInvalidLightSourceMetadata(
        string type, bool requiresPower, float radius, float intensity)
    {
        File.WriteAllText(Path.Combine(Rooms, "RoomA.json"),
            """{"name":"Growroom","objectsFile":"RoomA.json"}""");
        string objectJson = "[{\"type\":\"" + type +
            "\",\"x\":80,\"y\":60,\"width\":200,\"height\":16," +
            "\"requiresPower\":" + requiresPower.ToString().ToLowerInvariant() +
            ",\"lightRadius\":" + radius.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            ",\"lightIntensity\":" + intensity.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}]";
        File.WriteAllText(Path.Combine(Objects, "RoomA.json"), objectJson);
        WriteMap("RoomA.json");
        var warnings = new System.Collections.Generic.List<string>();

        Assert.Empty(RoomDataLoader.LoadMap(MapFile, Rooms, Objects, null!, warnings.Add));
        Assert.Single(warnings);
    }

    private void WriteMap(params string[] roomFiles)
    {
        string roomsJson = string.Join(", ", roomFiles.Select(file => $"\"{file}\""));
        File.WriteAllText(MapFile, $$"""
        {
          "name": "Test Map",
          "rooms": [{{roomsJson}}]
        }
        """);
    }

    private void WriteRoom(
        string roomFile, string roomName, string objectFile,
        string type, int x, int y, int width, int height)
    {
        File.WriteAllText(Path.Combine(Rooms, roomFile),
            $$"""{"name":"{{roomName}}","objectsFile":"{{objectFile}}"}""");
        string objectJson = $$"""
        [
          {
            "type": "{{type}}",
            "x": {{x}},
            "y": {{y}},
            "width": {{width}},
            "height": {{height}},
            "colorR": 40,
            "colorG": 50,
            "colorB": 60
          }
        ]
        """;
        File.WriteAllText(Path.Combine(Objects, objectFile), objectJson);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}

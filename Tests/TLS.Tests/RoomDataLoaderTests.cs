using System;
using System.IO;
using System.Linq;
using TLS.GameData;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class RoomDataLoaderTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "TheLastSignal.RoomData.Tests", Guid.NewGuid().ToString("N"));

    public RoomDataLoaderTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public void LoadRooms_MissingDirectoryReturnsEmptyAndReportsWarning()
    {
        string missing = Path.Combine(_directory, "missing");
        string? warning = null;

        var rooms = RoomDataLoader.LoadRooms(missing, null!, message => warning = message);

        Assert.Empty(rooms);
        Assert.Contains("not found", warning);
    }

    [Fact]
    public void LoadRooms_EmptyDirectoryReturnsEmpty()
    {
        Assert.Empty(RoomDataLoader.LoadRooms(_directory, null!));
    }

    [Fact]
    public void LoadRooms_MalformedJsonIsSkippedWithoutThrowing()
    {
        File.WriteAllText(Path.Combine(_directory, "broken.json"), "{ not json");
        var warnings = new System.Collections.Generic.List<string>();

        var rooms = RoomDataLoader.LoadRooms(_directory, null!, warnings.Add);

        Assert.Empty(rooms);
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadRooms_UnknownObjectTypeIsSkipped()
    {
        WriteRoom("unknown.json", "Unknown Room", 0, "Portal", 10, 10, 20, 20);
        var warnings = new System.Collections.Generic.List<string>();

        var rooms = RoomDataLoader.LoadRooms(_directory, null!, warnings.Add);

        Assert.Empty(rooms);
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadRooms_OutOfBoundsObjectIsSkipped()
    {
        WriteRoom("bounds.json", "Invalid Room", 0, "Wall", 630, 10, 20, 20);
        var warnings = new System.Collections.Generic.List<string>();

        var rooms = RoomDataLoader.LoadRooms(_directory, null!, warnings.Add);

        Assert.Empty(rooms);
        Assert.Single(warnings);
    }

    [Fact]
    public void LoadRooms_SortsByExplicitOrderRatherThanFileName()
    {
        WriteRoom("z-last.json", "Second", 2, "Wall", 10, 10, 20, 20);
        WriteRoom("a-first.json", "First", 1, "Wall", 10, 10, 20, 20);

        var rooms = RoomDataLoader.LoadRooms(_directory, null!);

        Assert.Equal(new[] { "First", "Second" }, rooms.Select(room => room.Name));
    }

    [Fact]
    public void LoadRooms_DuplicateNamesAndOrdersAreSkipped()
    {
        WriteRoom("one.json", "Duplicate", 1, "Wall", 10, 10, 20, 20);
        WriteRoom("two.json", "Duplicate", 2, "Wall", 10, 10, 20, 20);
        WriteRoom("three.json", "Third", 1, "Wall", 10, 10, 20, 20);
        var warnings = new System.Collections.Generic.List<string>();

        var rooms = RoomDataLoader.LoadRooms(_directory, null!, warnings.Add);

        Assert.Single(rooms);
        Assert.Equal("Duplicate", rooms[0].Name);
        Assert.Equal(2, warnings.Count);
    }

    private void WriteRoom(
        string fileName, string name, int order, string type,
        int x, int y, int width, int height)
    {
        string json = $$"""
        {
          "name": "{{name}}",
          "order": {{order}},
          "objects": [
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
        }
        """;
        File.WriteAllText(Path.Combine(_directory, fileName), json);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}

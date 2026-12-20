using System;
using System.IO;
using Microsoft.Xna.Framework;
using The_Last_Signal;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class SaveManagerTests : IDisposable
    {
        private readonly string _directory =
            Path.Combine(Path.GetTempPath(), "TheLastSignal.Tests", Guid.NewGuid().ToString("N"));

        private string SavePath => Path.Combine(_directory, "save.dat");

        public SaveManagerTests()
        {
            Directory.CreateDirectory(_directory);
        }

        [Fact]
        public void TryLoad_AcceptsExistingTlsSaveV1Checkpoint()
        {
            File.WriteAllLines(SavePath, new[]
            {
                "TLS_SAVE_1", "2", "100.5", "80.25",
                "True", "True", "False", "False"
            });

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out string error);

            Assert.True(loaded, error);
            Assert.NotNull(data);
            Assert.Equal(2, data!.RoomIndex);
            Assert.Equal(new Vector2(100.5f, 80.25f), data.PlayerPosition);
            Assert.True(data.PowerRestored);
            Assert.True(data.TerminalRead);
            Assert.False(data.SignalHeard);
            Assert.False(data.GameCompleted);
        }

        [Fact]
        public void TrySave_WritesVersionThreeCheckpointAndRoundTrips()
        {
            SaveData expected = new SaveData(
                2, new Vector2(100.5f, 80.25f), true, true, true, true,
                new string?[] { "food", null, "medkit", "battery", null, "tape", null, "key" },
                "flashlight",
                "radio",
                new[] { "Station-Entrance/flashlight-pickup-01", "Main-Corridor/food-pickup-01" });

            bool saved = SaveManager.TrySave(
                SavePath, expected, 5, 22, 64, out string saveError);

            Assert.True(saved, saveError);
            string[] lines = File.ReadAllLines(SavePath);
            Assert.Equal(21, lines.Length);
            Assert.Equal("TLS_SAVE_3", lines[0]);
            Assert.Equal("2", lines[18]);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? actual, out string loadError);

            Assert.True(loaded, loadError);
            Assert.NotNull(actual);
            Assert.Equal(expected.RoomIndex, actual!.RoomIndex);
            Assert.Equal(expected.PlayerPosition, actual.PlayerPosition);
            Assert.Equal(expected.PowerRestored, actual.PowerRestored);
            Assert.Equal(expected.TerminalRead, actual.TerminalRead);
            Assert.Equal(expected.SignalHeard, actual.SignalHeard);
            Assert.Equal(expected.GameCompleted, actual.GameCompleted);
            Assert.Equal(expected.InventoryItems, actual.InventoryItems);
            Assert.Equal(expected.EquippedFlashlight, actual.EquippedFlashlight);
            Assert.Equal(expected.EquippedRadio, actual.EquippedRadio);
            Assert.Equal(expected.CollectedWorldItemIds, actual.CollectedWorldItemIds);
        }

        [Fact]
        public void TrySave_RejectsUnknownInventoryAndIncompatibleEquipment()
        {
            SaveData invalid = new SaveData(
                0, new Vector2(100, 100), false, false, false, false,
                new string?[] { "unknown_item", null, null, null, null, null, null, null },
                "medkit",
                "radio");

            bool saved = SaveManager.TrySave(SavePath, invalid, 5, 22, 64, out _);

            Assert.False(saved);
            Assert.False(File.Exists(SavePath));
        }

        [Fact]
        public void TryLoad_AcceptsVersionTwoSaveAndDefaultsWorldPickupsToUncollected()
        {
            string[] lines =
            {
                "TLS_SAVE_2", "1", "100", "100", "False", "False", "False", "False",
                "-", "-", "-", "-", "-", "-", "-", "-", "flashlight", "radio"
            };
            File.WriteAllLines(SavePath, lines);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out string error);

            Assert.True(loaded, error);
            Assert.NotNull(data);
            Assert.Empty(data!.CollectedWorldItemIds);
            Assert.Equal("flashlight", data.EquippedFlashlight);
            Assert.Equal("radio", data.EquippedRadio);
        }

        [Fact]
        public void TrySave_RejectsDuplicateWorldPickupIdentities()
        {
            SaveData invalid = new SaveData(
                0, new Vector2(100, 100), false, false, false, false,
                null, "flashlight", "radio",
                new[] { "Station-Entrance/ration-01", "Station-Entrance/ration-01" });

            bool saved = SaveManager.TrySave(SavePath, invalid, 5, 22, 64, out _);

            Assert.False(saved);
            Assert.False(File.Exists(SavePath));
        }

        [Fact]
        public void TryLoad_RejectsMalformedWorldPickupSnapshot()
        {
            string[] lines =
            {
                "TLS_SAVE_3", "1", "100", "100", "False", "False", "False", "False",
                "-", "-", "-", "-", "-", "-", "-", "-", "flashlight", "radio",
                "2", "Station-Entrance/flashlight-pickup-01", "invalid-id"
            };
            File.WriteAllLines(SavePath, lines);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        [Fact]
        public void TryLoad_AcceptsLegacySaveAndDefaultsInventoryToEmpty()
        {
            File.WriteAllLines(SavePath, new[]
            {
                "TLS_SAVE_1", "1", "100", "100", "False", "False", "False", "False"
            });

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out string error);

            Assert.True(loaded, error);
            Assert.NotNull(data);
            Assert.Equal(8, data!.InventoryItems.Count);
            Assert.All(data.InventoryItems, Assert.Null);
            Assert.Equal("flashlight", data.EquippedFlashlight);
            Assert.Equal("radio", data.EquippedRadio);
        }

        [Fact]
        public void TryLoad_RejectsUnknownInventoryItem()
        {
            string[] lines =
            {
                "TLS_SAVE_2", "1", "100", "100", "False", "False", "False", "False",
                "unknown_item", "-", "-", "-", "-", "-", "-", "-", "flashlight", "radio"
            };
            File.WriteAllLines(SavePath, lines);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        [Fact]
        public void TryLoad_RejectsEquipmentInWrongSlot()
        {
            string[] lines =
            {
                "TLS_SAVE_2", "1", "100", "100", "False", "False", "False", "False",
                "-", "-", "-", "-", "-", "-", "-", "-", "medkit", "radio"
            };
            File.WriteAllLines(SavePath, lines);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        [Theory]
        [InlineData("TLS_SAVE_1\n0\n100\n100\nfalse\nfalse\nfalse")]
        [InlineData("TLS_SAVE_1\n0\n100\n100\nfalse\nfalse\nfalse\nfalse\nextra")]
        [InlineData("TLS_SAVE_2\n0\n100\n100\nfalse\nfalse\nfalse\nfalse")]
        [InlineData("TLS_SAVE_1\n0\n100\n100\nfalse\nfalse\nfalse\nmaybe")]
        public void TryLoad_RejectsMalformedOrIncompatibleFiles(string contents)
        {
            File.WriteAllText(SavePath, contents);

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        [Theory]
        [InlineData("5", "100", "100")]
        [InlineData("-1", "100", "100")]
        [InlineData("0", "NaN", "100")]
        [InlineData("0", "100", "Infinity")]
        [InlineData("0", "-Infinity", "100")]
        [InlineData("0", "11.99", "100")]
        [InlineData("0", "607", "100")]
        [InlineData("0", "100", "11.99")]
        [InlineData("0", "100", "285")]
        public void TryLoad_RejectsInvalidRoomAndPlayerCoordinates(
            string room, string x, string y)
        {
            File.WriteAllText(SavePath,
                $"TLS_SAVE_1\n{room}\n{x}\n{y}\nfalse\nfalse\nfalse\nfalse");

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        [Theory]
        [InlineData(false, true, false, false)]
        [InlineData(true, false, true, false)]
        [InlineData(true, true, false, true)]
        public void TrySave_RejectsImpossibleChapterProgression(
            bool power, bool terminal, bool signal, bool completed)
        {
            SaveData invalid = new SaveData(
                0, new Vector2(100, 100), power, terminal, signal, completed);

            bool saved = SaveManager.TrySave(
                SavePath, invalid, 5, 22, 64, out _);

            Assert.False(saved);
            Assert.False(File.Exists(SavePath));
        }

        [Fact]
        public void TrySave_InvalidReplacementDoesNotModifyExistingCheckpoint()
        {
            SaveData valid = new SaveData(
                1, new Vector2(100, 100), false, false, false, false);
            Assert.True(SaveManager.TrySave(SavePath, valid, 5, 22, 64, out _));
            byte[] original = File.ReadAllBytes(SavePath);

            SaveData invalid = new SaveData(
                1, new Vector2(float.NaN, 100), false, false, false, false);
            bool saved = SaveManager.TrySave(SavePath, invalid, 5, 22, 64, out _);

            Assert.False(saved);
            Assert.Equal(original, File.ReadAllBytes(SavePath));
        }

        [Fact]
        public void TryLoad_MissingFileReturnsNoSnapshot()
        {
            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out string error);

            Assert.False(loaded);
            Assert.Null(data);
            Assert.Contains("No save found", error);
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }
    }
}

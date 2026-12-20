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
            Assert.Equal(100f, data.FlashlightBattery);
            Assert.False(data.FlashlightOn);
            Assert.True(data.PowerRestored);
            Assert.True(data.TerminalRead);
            Assert.False(data.SignalHeard);
            Assert.False(data.GameCompleted);
        }

        [Fact]
        public void TrySave_WritesCompatibleEightLineCheckpointAndRoundTrips()
        {
            SaveData expected = new SaveData(
                2, new Vector2(100.5f, 80.25f), true, true, true, true, 42.5f, true);

            bool saved = SaveManager.TrySave(
                SavePath, expected, 5, 22, 64, out string saveError);

            Assert.True(saved, saveError);
            string[] lines = File.ReadAllLines(SavePath);
            Assert.Equal(10, lines.Length);
            Assert.Equal("TLS_SAVE_2", lines[0]);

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
            Assert.Equal(expected.FlashlightBattery, actual.FlashlightBattery);
            Assert.Equal(expected.FlashlightOn, actual.FlashlightOn);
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


        [Fact]
        public void TryLoad_LegacyV1CheckpointDefaultsFlashlightToFullAndOff()
        {
            File.WriteAllLines(SavePath, new[]
            {
                "TLS_SAVE_1", "0", "100", "100",
                "false", "false", "false", "false"
            });

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out string error);

            Assert.True(loaded, error);
            Assert.NotNull(data);
            Assert.Equal(100f, data!.FlashlightBattery);
            Assert.False(data.FlashlightOn);
        }

        [Fact]
        public void TryLoad_RejectsInvalidFlashlightBattery()
        {
            File.WriteAllLines(SavePath, new[]
            {
                "TLS_SAVE_2", "0", "100", "100",
                "false", "false", "false", "false", "101", "true"
            });

            bool loaded = SaveManager.TryLoad(
                SavePath, 5, 22, 64, out SaveData? data, out _);

            Assert.False(loaded);
            Assert.Null(data);
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }
    }
}

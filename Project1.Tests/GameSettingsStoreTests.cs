using System;
using System.IO;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class GameSettingsStoreTests : IDisposable
    {
        private readonly string _directory = Path.Combine(
            Path.GetTempPath(), "TheLastSignal.Settings.Tests", Guid.NewGuid().ToString("N"));
        private string SettingsPath => Path.Combine(_directory, "settings.json");

        public GameSettingsStoreTests() => Directory.CreateDirectory(_directory);

        [Fact]
        public void Load_MissingFileReturnsSafeDefaults()
        {
            GameSettings settings = GameSettingsStore.Load(SettingsPath);
            Assert.Equal(GameLanguage.English, settings.Language);
            Assert.Equal(0.65f, settings.MasterVolume);
            Assert.False(settings.Fullscreen);
        }

        [Fact]
        public void TrySaveAndLoad_PersistsLanguageVolumeAndDisplayMode()
        {
            GameSettings expected = new()
            {
                Language = GameLanguage.Ukrainian,
                MasterVolume = 0.35f,
                Fullscreen = true
            };

            Assert.True(GameSettingsStore.TrySave(SettingsPath, expected));
            GameSettings actual = GameSettingsStore.Load(SettingsPath);

            Assert.Equal(expected.Language, actual.Language);
            Assert.Equal(expected.MasterVolume, actual.MasterVolume);
            Assert.Equal(expected.Fullscreen, actual.Fullscreen);
        }

        [Theory]
        [InlineData("{")]
        [InlineData("null")]
        [InlineData("{\"Language\":\"Klingon\",\"MasterVolume\":0.5}")]
        [InlineData("{\"Language\":\"English\",\"MasterVolume\":1.5}")]
        [InlineData("{\"Language\":\"English\",\"MasterVolume\":-0.1}")]
        public void Load_InvalidOrMalformedSettingsFallsBackToDefaults(string json)
        {
            File.WriteAllText(SettingsPath, json);
            GameSettings settings = GameSettingsStore.Load(SettingsPath);

            Assert.Equal(GameLanguage.English, settings.Language);
            Assert.Equal(0.65f, settings.MasterVolume);
            Assert.False(settings.Fullscreen);
        }

        [Fact]
        public void TrySave_RejectsOutOfRangeVolume()
        {
            GameSettings settings = new() { MasterVolume = float.NaN };
            Assert.False(GameSettingsStore.TrySave(SettingsPath, settings));
            Assert.False(File.Exists(SettingsPath));
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }
    }
}
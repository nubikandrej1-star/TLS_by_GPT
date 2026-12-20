using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TLS.Systems
{
    public enum GameLanguage
    {
        English,
        Ukrainian
    }

    public sealed class GameSettings
    {
        public GameLanguage Language { get; set; } = GameLanguage.English;
        public float MasterVolume { get; set; } = 0.65f;
        public bool Fullscreen { get; set; }
    }

    /// <summary>Loads and atomically persists non-gameplay user preferences.</summary>
    public static class GameSettingsStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static GameSettings Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return new GameSettings();

            try
            {
                if (!File.Exists(path))
                    return new GameSettings();

                GameSettings? settings = JsonSerializer.Deserialize<GameSettings>(
                    File.ReadAllText(path), JsonOptions);
                if (settings == null ||
                    !Enum.IsDefined(settings.Language) ||
                    !float.IsFinite(settings.MasterVolume) ||
                    settings.MasterVolume < 0f ||
                    settings.MasterVolume > 1f)
                    return new GameSettings();

                return settings;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is JsonException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                return new GameSettings();
            }
        }

        public static bool TrySave(string path, GameSettings settings)
        {
            if (string.IsNullOrWhiteSpace(path) || settings == null ||
                !Enum.IsDefined(settings.Language) ||
                !float.IsFinite(settings.MasterVolume) ||
                settings.MasterVolume < 0f ||
                settings.MasterVolume > 1f)
                return false;

            string? temporaryPath = null;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? directory = Path.GetDirectoryName(fullPath);
                if (string.IsNullOrEmpty(directory))
                    return false;

                Directory.CreateDirectory(directory);
                temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
                File.Move(temporaryPath, fullPath, true);
                temporaryPath = null;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                return false;
            }
            finally
            {
                if (temporaryPath != null)
                {
                    try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
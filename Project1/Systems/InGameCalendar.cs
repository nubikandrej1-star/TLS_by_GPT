using System;
using System.Globalization;
using System.IO;

namespace TLS.Systems
{
    /// <summary>
    /// Narrative calendar. One real second advances twelve in-game seconds,
    /// so a full in-game day lasts two hours of active play.
    /// </summary>
    public sealed class InGameCalendar
    {
        public static readonly DateTime DefaultStartDate =
            new DateTime(1998, 10, 4, 2, 17, 0, DateTimeKind.Unspecified);

        public const float GameSecondsPerRealSecond = 12f;
        private const string SaveHeader = "TLS_CALENDAR_1";
        private readonly DateTime _startDate;

        public DateTime CurrentTime { get; private set; }
        public int DayNumber => Math.Max(1, (CurrentTime.Date - _startDate.Date).Days + 1);

        public InGameCalendar(DateTime? startDate = null)
        {
            _startDate = DateTime.SpecifyKind(startDate ?? DefaultStartDate, DateTimeKind.Unspecified);
            CurrentTime = _startDate;
        }

        /// <returns>True when the displayed in-game minute changes.</returns>
        public bool Advance(float elapsedRealSeconds)
        {
            if (!float.IsFinite(elapsedRealSeconds) || elapsedRealSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(elapsedRealSeconds));

            if (elapsedRealSeconds == 0f)
                return false;

            DateTime previous = CurrentTime;
            CurrentTime = CurrentTime.AddSeconds(elapsedRealSeconds * GameSecondsPerRealSecond);
            return previous.Minute != CurrentTime.Minute || previous.Date != CurrentTime.Date;
        }

        public string FormatHudLabel() =>
            CurrentTime.ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant() +
            "  /  DAY " + DayNumber.ToString("00", CultureInfo.InvariantCulture) +
            "  /  " + CurrentTime.ToString("HH:mm", CultureInfo.InvariantCulture);

        public bool TrySave(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            string temporaryPath = string.Empty;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? directory = Path.GetDirectoryName(fullPath);
                if (string.IsNullOrWhiteSpace(directory))
                    return false;

                Directory.CreateDirectory(directory);
                temporaryPath = fullPath + ".tmp";
                File.WriteAllText(temporaryPath,
                    SaveHeader + Environment.NewLine +
                    CurrentTime.Ticks.ToString(CultureInfo.InvariantCulture));
                File.Move(temporaryPath, fullPath, overwrite: true);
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
                if (!string.IsNullOrEmpty(temporaryPath))
                {
                    try
                    {
                        if (File.Exists(temporaryPath))
                            File.Delete(temporaryPath);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        public static InGameCalendar Load(string path, Action<string>? warning = null)
        {
            var calendar = new InGameCalendar();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return calendar;

            try
            {
                string[] lines = File.ReadAllLines(path);
                if (lines.Length != 2 || lines[0] != SaveHeader ||
                    !long.TryParse(lines[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks))
                {
                    warning?.Invoke("The in-game calendar save is invalid. The opening date was restored.");
                    return calendar;
                }

                var savedTime = new DateTime(ticks, DateTimeKind.Unspecified);
                if (savedTime < DefaultStartDate || savedTime > DefaultStartDate.AddYears(100))
                {
                    warning?.Invoke("The in-game calendar date is outside the supported range.");
                    return calendar;
                }

                calendar.CurrentTime = savedTime;
                return calendar;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                warning?.Invoke("The in-game calendar could not be loaded. The opening date was restored.");
                return calendar;
            }
        }
    }
}

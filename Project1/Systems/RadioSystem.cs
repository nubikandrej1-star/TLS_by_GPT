using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace TLS.Systems
{
    public sealed class RadioBroadcast
    {
        public int FrequencyTenths { get; }
        public string Name { get; }
        public string Message { get; }

        public RadioBroadcast(int frequencyTenths, string name, string message)
        {
            FrequencyTenths = frequencyTenths;
            Name = name;
            Message = message;
        }
    }

    /// <summary>
    /// Deterministic shortwave tuning and signal-lock logic for Chapter One.
    /// Frequencies are stored as tenths of a MHz to avoid floating-point drift.
    /// </summary>
    public sealed class RadioSystem
    {
        public const int MinFrequencyTenths = 800;
        public const int MaxFrequencyTenths = 1000;
        public const int FrequencyStepTenths = 1;
        public const int SignalLockToleranceTenths = 1;
        private const int SignalDisplayRangeTenths = 6;

        private static readonly IReadOnlyList<RadioBroadcast> BroadcastDefinitions =
            Array.AsReadOnly(new[]
            {
                new RadioBroadcast(804, "STATIC", "A low wash of electrical interference."),
                new RadioBroadcast(817, "WEATHER LOOP", "A forecast repeats without a date."),
                new RadioBroadcast(842, "DISTRESS CALL", "A distant voice asks if the station is staffed."),
                new RadioBroadcast(908, "CARRIER SILENCE", "The carrier is present, but no voice follows."),
                new RadioBroadcast(973, "UNKNOWN SIGNAL", "A voice repeats: do not come outside.")
            });

        private static readonly Regex FrequencyPattern = new Regex(
            @"(?<![\d.])(\d{2,3}\.\d)\s*MHz\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private bool _powerRestored;
        private bool _terminalRead;
        private int? _targetFrequencyTenths;

        public int CurrentFrequencyTenths { get; private set; } = MinFrequencyTenths;
        public int? TargetFrequencyTenths => _targetFrequencyTenths;
        public bool SignalConfirmed { get; private set; }
        public bool CanTune =>
            _powerRestored && _terminalRead && _targetFrequencyTenths.HasValue && !SignalConfirmed;

        public string CurrentFrequencyText =>
            (CurrentFrequencyTenths / 10).ToString(CultureInfo.InvariantCulture) + "." +
            (CurrentFrequencyTenths % 10).ToString(CultureInfo.InvariantCulture);

        public IReadOnlyList<RadioBroadcast> Broadcasts => BroadcastDefinitions;

        public string CurrentBroadcastName =>
            FindNearestBroadcast(out _)?.Name ?? "STATIC";

        public string CurrentBroadcastMessage =>
            FindNearestBroadcast(out _)?.Message ?? "Only unstructured static answers.";

        public int SignalStrengthPercent
        {
            get
            {
                RadioBroadcast? nearest = FindNearestBroadcast(out int distanceTenths);
                if (nearest == null)
                    return 0;

                return Math.Max(0, 100 - distanceTenths * 15);
            }
        }

        public void SetProgression(bool powerRestored, bool terminalRead)
        {
            _powerRestored = powerRestored;
            _terminalRead = powerRestored && terminalRead;

            if (!CanTune)
                SignalConfirmed = false;
        }

        /// <summary>
        /// Extracts the target carrier from the terminal text. The receiver cannot
        /// be configured until power is restored and the terminal has been read.
        /// </summary>
        public bool TrySetTargetFromClue(string clue)
        {
            _targetFrequencyTenths = null;
            SignalConfirmed = false;

            if (!_powerRestored || !_terminalRead || string.IsNullOrWhiteSpace(clue))
                return false;

            Match match = FrequencyPattern.Match(clue);
            if (!match.Success)
                return false;

            string digits = match.Groups[1].Value.Replace(".", string.Empty);
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture,
                out int targetFrequencyTenths))
                return false;

            if (targetFrequencyTenths < MinFrequencyTenths ||
                targetFrequencyTenths > MaxFrequencyTenths)
                return false;

            _targetFrequencyTenths = targetFrequencyTenths;
            return true;
        }

        /// <summary>
        /// Moves one 0.1 MHz increment. The dial stops at its limits instead of wrapping.
        /// </summary>
        public bool TryTune(int direction)
        {
            if (!CanTune || (direction != -1 && direction != 1))
                return false;

            int nextFrequency = CurrentFrequencyTenths + direction * FrequencyStepTenths;
            if (nextFrequency < MinFrequencyTenths || nextFrequency > MaxFrequencyTenths)
                return false;

            CurrentFrequencyTenths = nextFrequency;
            return true;
        }

        public bool TryConfirmSignal()
        {
            if (!CanTune || !_targetFrequencyTenths.HasValue)
                return false;

            int difference = Math.Abs(CurrentFrequencyTenths - _targetFrequencyTenths.Value);
            if (difference > SignalLockToleranceTenths)
                return false;

            SignalConfirmed = true;
            return true;
        }

        private RadioBroadcast? FindNearestBroadcast(out int distanceTenths)
        {
            RadioBroadcast? nearest = null;
            distanceTenths = int.MaxValue;

            foreach (RadioBroadcast broadcast in BroadcastDefinitions)
            {
                int distance = Math.Abs(CurrentFrequencyTenths - broadcast.FrequencyTenths);
                if (distance < distanceTenths)
                {
                    distanceTenths = distance;
                    nearest = broadcast;
                }
            }

            return distanceTenths <= SignalDisplayRangeTenths ? nearest : null;
        }
    }
}

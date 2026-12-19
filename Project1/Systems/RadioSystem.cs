using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace TLS.Systems
{
    public enum RadioAudioProfile
    {
        Static,
        Music,
        Voice,
        Silence,
        UnknownSignal
    }

    public sealed class RadioBroadcast
    {
        public int FrequencyTenths { get; }
        public string Name { get; }
        public string Message { get; }
        public RadioAudioProfile AudioProfile { get; }
        public bool PlayOnce { get; }

        public RadioBroadcast(
            int frequencyTenths,
            string name,
            string message,
            RadioAudioProfile audioProfile,
            bool playOnce = false)
        {
            FrequencyTenths = frequencyTenths;
            Name = name;
            Message = message;
            AudioProfile = audioProfile;
            PlayOnce = playOnce;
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
                new RadioBroadcast(
                    804, "STATIC", "A low wash of electrical interference.",
                    RadioAudioProfile.Static),
                new RadioBroadcast(
                    817, "MUSIC", "A thin melody plays beneath a layer of static.",
                    RadioAudioProfile.Music),
                new RadioBroadcast(
                    842, "VOICE", "A broken carrier pulses in uneven bursts, almost like a voice.",
                    RadioAudioProfile.Voice, playOnce: true),
                new RadioBroadcast(
                    908, "SILENCE", "The carrier is present, but no voice follows.",
                    RadioAudioProfile.Silence),
                new RadioBroadcast(
                    973, "UNKNOWN SIGNAL", "A voice repeats: do not come outside.",
                    RadioAudioProfile.UnknownSignal)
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
        public RadioBroadcast? CurrentBroadcast => FindNearestBroadcast(out _);

        public string CurrentBroadcastName => CurrentBroadcast?.Name ?? "STATIC";

        public string CurrentBroadcastMessage =>
            CurrentBroadcast?.Message ?? "Only unstructured static answers.";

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

        /// <summary>Measures progress toward the carrier identified by the terminal log.</summary>
        public int TargetAccuracyPercent
        {
            get
            {
                if (!_targetFrequencyTenths.HasValue)
                    return 0;

                int distance = Math.Abs(CurrentFrequencyTenths - _targetFrequencyTenths.Value);
                return distance <= SignalLockToleranceTenths
                    ? 100
                    : Math.Max(0, 100 - distance * 8);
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

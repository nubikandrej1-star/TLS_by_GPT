using System;

namespace TLS.Systems
{
    /// <summary>Owns the station generator's finite fuel reserve and powered state.</summary>
    public sealed class GeneratorPowerSystem
    {
        public const float DefaultFuelSeconds = 900f;
        public float RemainingFuelSeconds { get; private set; }
        public float FuelFraction => RemainingFuelSeconds / DefaultFuelSeconds;
        public bool IsRunning { get; private set; }
        public bool IsPowered => IsRunning && RemainingFuelSeconds > 0f;

        public GeneratorPowerSystem(float initialFuelSeconds = DefaultFuelSeconds)
        {
            if (!float.IsFinite(initialFuelSeconds) || initialFuelSeconds < 0f ||
                initialFuelSeconds > DefaultFuelSeconds)
                throw new ArgumentOutOfRangeException(nameof(initialFuelSeconds));
            RemainingFuelSeconds = initialFuelSeconds;
        }

        public bool TryStart()
        {
            if (RemainingFuelSeconds <= 0f)
            {
                IsRunning = false;
                return false;
            }

            IsRunning = true;
            return true;
        }

        public void Stop() => IsRunning = false;

        public void Update(float elapsedSeconds)
        {
            if (!float.IsFinite(elapsedSeconds) || elapsedSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (!IsRunning || elapsedSeconds == 0f)
                return;

            RemainingFuelSeconds = Math.Max(0f, RemainingFuelSeconds - elapsedSeconds);
            if (RemainingFuelSeconds <= 0f)
                IsRunning = false;
        }

        public void Restore(float fuelSeconds, bool running)
        {
            if (!float.IsFinite(fuelSeconds) || fuelSeconds < 0f ||
                fuelSeconds > DefaultFuelSeconds)
                throw new ArgumentOutOfRangeException(nameof(fuelSeconds));

            RemainingFuelSeconds = fuelSeconds;
            IsRunning = running && fuelSeconds > 0f;
        }
    }
}
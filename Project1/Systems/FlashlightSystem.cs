using System;

namespace TLS.Systems;

/// <summary>
/// Owns flashlight charge, manual switching, and deterministic critical-charge flicker.
/// Rendering remains the responsibility of LightingRenderer.
/// </summary>
public sealed class FlashlightSystem
{
    public const float MaximumBattery = 100f;
    public const float CriticalBatteryThreshold = 5f;
    public const float DrainPerSecond = 0.12f;
    public const float BaseLightRadius = 190f;
    public const float BaseConeHalfAngle = MathF.PI / 3f;

    private float _elapsedSeconds;

    public float Battery { get; private set; }
    public bool IsOn { get; private set; }

    public FlashlightSystem(float initialBattery = MaximumBattery, bool initiallyOn = false)
    {
        if (!float.IsFinite(initialBattery) || initialBattery < 0f || initialBattery > MaximumBattery)
            throw new ArgumentOutOfRangeException(nameof(initialBattery));

        Battery = initialBattery;
        IsOn = initiallyOn && initialBattery > 0f;
    }

    public bool Toggle()
    {
        if (IsOn)
        {
            IsOn = false;
            return true;
        }

        if (Battery <= 0f)
            return false;

        IsOn = true;
        return true;
    }

    public void Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

        _elapsedSeconds += deltaSeconds;
        if (!IsOn || deltaSeconds == 0f)
            return;

        Battery = MathF.Max(0f, Battery - DrainPerSecond * deltaSeconds);
        if (Battery <= 0f)
            IsOn = false;
    }

    /// <summary>
    /// Critical-charge flicker is deterministic for a given elapsed time, making
    /// behavior reproducible in tests while retaining irregular-looking pulses.
    /// </summary>
    public bool IsIlluminating
    {
        get
        {
            if (!IsOn || Battery <= 0f)
                return false;
            if (Battery > CriticalBatteryThreshold)
                return true;

            double signal = Math.Sin(_elapsedSeconds * 17.31) +
                            0.55 * Math.Sin(_elapsedSeconds * 43.73 + 1.7) +
                            0.25 * Math.Sin(_elapsedSeconds * 7.19 + 0.4);
            return signal > -0.12;
        }
    }

    public float LightRadius
    {
        get
        {
            if (!IsIlluminating)
                return 0f;
            float chargeFactor = 0.35f + 0.65f * (Battery / MaximumBattery);
            return BaseLightRadius * chargeFactor;
        }
    }

    public float ConeHalfAngle => BaseConeHalfAngle;

    public void Recharge(float amount)
    {
        if (!float.IsFinite(amount) || amount < 0f)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Battery = MathF.Min(MaximumBattery, Battery + amount);
    }

    public void Restore(float battery, bool isOn)
    {
        if (!float.IsFinite(battery) || battery < 0f || battery > MaximumBattery)
            throw new ArgumentOutOfRangeException(nameof(battery));

        Battery = battery;
        IsOn = isOn && battery > 0f;
        _elapsedSeconds = 0f;
    }
}

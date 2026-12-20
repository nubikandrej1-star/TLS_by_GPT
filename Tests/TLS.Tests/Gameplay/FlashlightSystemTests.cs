using System;
using TLS.Systems;
using Xunit;

namespace TLS.Tests.Gameplay;

public sealed class FlashlightSystemTests
{
    [Fact]
    public void StartsFullyChargedAndOff()
    {
        var flashlight = new FlashlightSystem();

        Assert.Equal(100f, flashlight.Battery);
        Assert.False(flashlight.IsOn);
        Assert.False(flashlight.IsIlluminating);
    }

    [Fact]
    public void ToggleTurnsLightOnAndOff()
    {
        var flashlight = new FlashlightSystem();

        Assert.True(flashlight.Toggle());
        Assert.True(flashlight.IsIlluminating);
        Assert.True(flashlight.Toggle());
        Assert.False(flashlight.IsIlluminating);
    }

    [Fact]
    public void BatteryDrainsOnlyWhileEnabled()
    {
        var flashlight = new FlashlightSystem();
        flashlight.Update(10f);
        Assert.Equal(100f, flashlight.Battery);

        flashlight.Toggle();
        flashlight.Update(10f);

        Assert.InRange(flashlight.Battery, 98.79f, 98.81f);
    }

    [Fact]
    public void EmptyBatteryForcesLightOffAndCannotBeEnabled()
    {
        var flashlight = new FlashlightSystem(0f, true);

        Assert.False(flashlight.IsOn);
        Assert.False(flashlight.Toggle());
        Assert.Equal(0f, flashlight.Battery);
    }

    [Fact]
    public void CriticalChargeUsesFlickerInsteadOfConstantLight()
    {
        var flashlight = new FlashlightSystem(4f, true);
        bool[] samples = new bool[200];

        for (int i = 0; i < samples.Length; i++)
        {
            flashlight.Update(0.05f);
            samples[i] = flashlight.IsIlluminating;
        }

        Assert.Contains(true, samples);
        Assert.Contains(false, samples);
    }

    [Fact]
    public void RadiusDecreasesWithBatteryCharge()
    {
        var full = new FlashlightSystem(100f, true);
        var low = new FlashlightSystem(20f, true);

        Assert.True(full.LightRadius > low.LightRadius);
        Assert.InRange(low.LightRadius, 0f, FlashlightSystem.BaseLightRadius);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void UpdateRejectsInvalidDelta(float delta)
    {
        var flashlight = new FlashlightSystem();
        Assert.Throws<ArgumentOutOfRangeException>(() => flashlight.Update(delta));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(100.1f)]
    [InlineData(float.NaN)]
    public void ConstructorRejectsInvalidBattery(float battery)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FlashlightSystem(battery));
    }
    [Fact]
    public void RechargeRestoresBatteryAndClampsAtMaximum()
    {
        var flashlight = new FlashlightSystem(70f);

        flashlight.Recharge(35f);
        Assert.Equal(100f, flashlight.Battery);

        flashlight.Recharge(10f);
        Assert.Equal(100f, flashlight.Battery);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void RechargeRejectsInvalidAmount(float amount)
    {
        var flashlight = new FlashlightSystem();
        Assert.Throws<ArgumentOutOfRangeException>(() => flashlight.Recharge(amount));
    }

}

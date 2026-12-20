using System;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class GeneratorPowerSystemTests
    {
        [Fact]
        public void GeneratorStartsWithFiniteFuelAndPowersStation()
        {
            GeneratorPowerSystem generator = new GeneratorPowerSystem();

            Assert.False(generator.IsPowered);
            Assert.True(generator.TryStart());
            Assert.True(generator.IsPowered);
            Assert.Equal(1f, generator.FuelFraction);
        }

        [Fact]
        public void GeneratorConsumesFuelOnlyWhileRunning()
        {
            GeneratorPowerSystem generator = new GeneratorPowerSystem(120f);

            generator.Update(30f);
            Assert.Equal(120f, generator.RemainingFuelSeconds);

            Assert.True(generator.TryStart());
            generator.Update(30f);

            Assert.Equal(90f, generator.RemainingFuelSeconds);
        }

        [Fact]
        public void GeneratorStopsAndLosesPowerAtZeroFuel()
        {
            GeneratorPowerSystem generator = new GeneratorPowerSystem(5f);
            Assert.True(generator.TryStart());

            generator.Update(5f);

            Assert.False(generator.IsRunning);
            Assert.False(generator.IsPowered);
            Assert.Equal(0f, generator.RemainingFuelSeconds);
            Assert.False(generator.TryStart());
        }

        [Fact]
        public void GeneratorCanRestartWhileFuelRemains()
        {
            GeneratorPowerSystem generator = new GeneratorPowerSystem(20f);
            Assert.True(generator.TryStart());
            generator.Update(5f);
            generator.Stop();

            Assert.Equal(15f, generator.RemainingFuelSeconds);
            Assert.True(generator.TryStart());
            Assert.True(generator.IsPowered);
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void GeneratorRejectsInvalidElapsedTime(float seconds)
        {
            GeneratorPowerSystem generator = new GeneratorPowerSystem();
            Assert.Throws<ArgumentOutOfRangeException>(() => generator.Update(seconds));
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(900.1f)]
        [InlineData(float.NaN)]
        public void GeneratorRejectsInvalidInitialFuel(float fuel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GeneratorPowerSystem(fuel));
        }
    }
}
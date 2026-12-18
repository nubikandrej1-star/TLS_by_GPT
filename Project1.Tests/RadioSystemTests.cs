using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class RadioSystemTests
    {
        private const string TerminalClue =
            "Emergency beacon carrier: 97.3 MHz. Do not use the exterior relay.";

        private static RadioSystem CreateUnlockedRadio()
        {
            RadioSystem radio = new RadioSystem();
            radio.SetProgression(powerRestored: true, terminalRead: true);
            Assert.True(radio.TrySetTargetFromClue(TerminalClue));
            return radio;
        }

        [Fact]
        public void TrySetTargetFromClue_ExtractsTheTerminalFrequency()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.Equal(973, radio.TargetFrequencyTenths);
            Assert.Equal("80.0", radio.CurrentFrequencyText);
        }

        [Theory]
        [InlineData("")]
        [InlineData("No frequency is recorded.")]
        [InlineData("Emergency beacon carrier: 120.0 MHz.")]
        [InlineData("Emergency beacon carrier: 79.9 MHz.")]
        public void TrySetTargetFromClue_RejectsMissingOrOutOfRangeFrequencies(string clue)
        {
            RadioSystem radio = new RadioSystem();
            radio.SetProgression(powerRestored: true, terminalRead: true);

            Assert.False(radio.TrySetTargetFromClue(clue));
            Assert.Null(radio.TargetFrequencyTenths);
            Assert.False(radio.CanTune);
        }

        [Fact]
        public void TryTune_RequiresPowerTerminalAndAValidTarget()
        {
            RadioSystem radio = new RadioSystem();

            Assert.False(radio.TryTune(1));
            Assert.False(radio.TrySetTargetFromClue(TerminalClue));

            radio.SetProgression(powerRestored: true, terminalRead: false);
            Assert.False(radio.TryTune(1));

            radio.SetProgression(powerRestored: true, terminalRead: true);
            Assert.False(radio.TryTune(1));

            Assert.True(radio.TrySetTargetFromClue(TerminalClue));
            Assert.True(radio.TryTune(1));
            Assert.Equal(801, radio.CurrentFrequencyTenths);
        }

        [Fact]
        public void TryTune_StopsAtMinimumFrequencyWithoutWrapping()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.False(radio.TryTune(-1));
            Assert.Equal(RadioSystem.MinFrequencyTenths, radio.CurrentFrequencyTenths);
        }

        [Fact]
        public void TryTune_StopsAtMaximumFrequencyWithoutWrapping()
        {
            RadioSystem radio = CreateUnlockedRadio();

            for (int i = 0; i < 200; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal(RadioSystem.MaxFrequencyTenths, radio.CurrentFrequencyTenths);
            Assert.False(radio.TryTune(1));
            Assert.Equal(RadioSystem.MaxFrequencyTenths, radio.CurrentFrequencyTenths);
        }

        [Fact]
        public void TryTune_UsesOneTenthMhzIncrements()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.True(radio.TryTune(1));
            Assert.True(radio.TryTune(1));

            Assert.Equal(802, radio.CurrentFrequencyTenths);
            Assert.Equal("80.2", radio.CurrentFrequencyText);
        }

        [Fact]
        public void SignalStrength_IncreasesAsReceiverApproachesBroadcast()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.Equal(40, radio.SignalStrengthPercent);

            for (int i = 0; i < 172; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal("97.2", radio.CurrentFrequencyText);
            Assert.Equal(85, radio.SignalStrengthPercent);
            Assert.Equal("UNKNOWN SIGNAL", radio.CurrentBroadcastName);
        }

        [Fact]
        public void TryConfirmSignal_RequiresFrequencyWithinTolerance()
        {
            RadioSystem radio = CreateUnlockedRadio();

            for (int i = 0; i < 171; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal("97.1", radio.CurrentFrequencyText);
            Assert.False(radio.TryConfirmSignal());

            Assert.True(radio.TryTune(1));
            Assert.Equal("97.2", radio.CurrentFrequencyText);
            Assert.True(radio.TryConfirmSignal());
            Assert.True(radio.SignalConfirmed);
            Assert.False(radio.CanTune);
        }

        [Fact]
        public void TryConfirmSignal_CannotSkipProgressionRequirements()
        {
            RadioSystem radio = new RadioSystem();

            Assert.False(radio.TryConfirmSignal());

            radio.SetProgression(powerRestored: true, terminalRead: false);
            Assert.False(radio.TryConfirmSignal());

            radio.SetProgression(powerRestored: true, terminalRead: true);
            Assert.False(radio.TryConfirmSignal());

            Assert.True(radio.TrySetTargetFromClue(TerminalClue));
            Assert.False(radio.TryConfirmSignal());
        }

        [Fact]
        public void BroadcastDefinitions_ContainSeveralDistinctStations()
        {
            RadioSystem radio = new RadioSystem();

            Assert.Equal(5, radio.Broadcasts.Count);
            Assert.Contains(radio.Broadcasts, broadcast => broadcast.Name == "MUSIC");
            Assert.Contains(radio.Broadcasts, broadcast => broadcast.Name == "VOICE");
            Assert.Contains(radio.Broadcasts, broadcast => broadcast.Name == "SILENCE");
            Assert.Contains(radio.Broadcasts, broadcast => broadcast.Name == "UNKNOWN SIGNAL");
        }
    }
}

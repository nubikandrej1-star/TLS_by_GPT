using System.Linq;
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
            Assert.Equal("90.0", radio.CurrentFrequencyText);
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
            Assert.Equal(901, radio.CurrentFrequencyTenths);
        }

        [Fact]
        public void TryTune_StopsAtMinimumFrequencyWithoutWrapping()
        {
            RadioSystem radio = CreateUnlockedRadio();

            for (int i = 0; i < 100; i++) Assert.True(radio.TryTune(-1));
            Assert.False(radio.TryTune(-1));
            Assert.Equal(RadioSystem.MinFrequencyTenths, radio.CurrentFrequencyTenths);
        }

        [Fact]
        public void TryTune_StopsAtMaximumFrequencyWithoutWrapping()
        {
            RadioSystem radio = CreateUnlockedRadio();

            for (int i = 0; i < 100; i++)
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

            Assert.Equal(902, radio.CurrentFrequencyTenths);
            Assert.Equal("90.2", radio.CurrentFrequencyText);
        }

        [Fact]
        public void SignalStrength_IncreasesAsReceiverApproachesBroadcast()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.Equal(0, radio.SignalStrengthPercent);

            for (int i = 0; i < 72; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal("97.2", radio.CurrentFrequencyText);
            Assert.Equal(85, radio.SignalStrengthPercent);
            Assert.Equal("UNKNOWN SIGNAL", radio.CurrentBroadcastName);
        }

        [Fact]
        public void TargetAccuracy_ReachesLockReadyAtEitherValidFrequencyStep()
        {
            RadioSystem radio = CreateUnlockedRadio();
            for (int i = 0; i < 172; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal("97.2", radio.CurrentFrequencyText);
            Assert.Equal(100, radio.TargetAccuracyPercent);
            Assert.True(radio.TryConfirmSignal());
        }

        [Fact]
        public void TryConfirmSignal_RequiresFrequencyWithinTolerance()
        {
            RadioSystem radio = CreateUnlockedRadio();

            for (int i = 0; i < 71; i++)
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
        public void BroadcastDefinitions_ContainExpectedStationsAndAudioProfiles()
        {
            RadioSystem radio = new RadioSystem();

            Assert.Equal(5, radio.Broadcasts.Count);
            Assert.Collection(
                radio.Broadcasts,
                broadcast =>
                {
                    Assert.Equal(804, broadcast.FrequencyTenths);
                    Assert.Equal("STATIC", broadcast.Name);
                    Assert.Equal(RadioAudioProfile.Static, broadcast.AudioProfile);
                    Assert.False(broadcast.PlayOnce);
                },
                broadcast =>
                {
                    Assert.Equal(817, broadcast.FrequencyTenths);
                    Assert.Equal("MUSIC", broadcast.Name);
                    Assert.Equal(RadioAudioProfile.Music, broadcast.AudioProfile);
                    Assert.False(broadcast.PlayOnce);
                },
                broadcast =>
                {
                    Assert.Equal(842, broadcast.FrequencyTenths);
                    Assert.Equal("VOICE", broadcast.Name);
                    Assert.Equal(RadioAudioProfile.Voice, broadcast.AudioProfile);
                    Assert.True(broadcast.PlayOnce);
                },
                broadcast =>
                {
                    Assert.Equal(908, broadcast.FrequencyTenths);
                    Assert.Equal("SILENCE", broadcast.Name);
                    Assert.Equal(RadioAudioProfile.Silence, broadcast.AudioProfile);
                    Assert.False(broadcast.PlayOnce);
                },
                broadcast =>
                {
                    Assert.Equal(973, broadcast.FrequencyTenths);
                    Assert.Equal("UNKNOWN SIGNAL", broadcast.Name);
                    Assert.Equal(RadioAudioProfile.UnknownSignal, broadcast.AudioProfile);
                    Assert.False(broadcast.PlayOnce);
                });
        }

        [Fact]
        public void CurrentBroadcast_SelectsNearestStationAndLeavesWideGapsStatic()
        {
            RadioSystem radio = CreateUnlockedRadio();

            Assert.Null(radio.CurrentBroadcast);
            for (int i = 0; i < 8; i++) Assert.True(radio.TryTune(1));
            Assert.Equal(908, radio.CurrentBroadcast?.FrequencyTenths);

            for (int i = 0; i < 9; i++)
                Assert.True(radio.TryTune(1));

            Assert.Null(radio.CurrentBroadcast);

            for (int i = 0; i < 33; i++)
                Assert.True(radio.TryTune(1));

            Assert.Equal(850, radio.CurrentFrequencyTenths);
            Assert.Null(radio.CurrentBroadcast);
            Assert.Equal("STATIC", radio.CurrentBroadcastName);
            Assert.Equal(0, radio.SignalStrengthPercent);
        }

        [Fact]
        public void PlaybackTracker_AllowsOneTimeBroadcastOnlyOnce()
        {
            RadioSystem radio = new RadioSystem();
            RadioBroadcast voice = radio.Broadcasts.Single(
                broadcast => broadcast.AudioProfile == RadioAudioProfile.Voice);
            RadioPlaybackTracker tracker = new RadioPlaybackTracker();

            Assert.True(tracker.TryBeginPlayback(voice));
            Assert.True(tracker.HasBeenHeard(voice));
            Assert.False(tracker.TryBeginPlayback(voice));
        }

        [Fact]
        public void PlaybackTracker_AllowsRepeatableBroadcastsToPlayAgain()
        {
            RadioSystem radio = new RadioSystem();
            RadioBroadcast music = radio.Broadcasts.Single(
                broadcast => broadcast.AudioProfile == RadioAudioProfile.Music);
            RadioPlaybackTracker tracker = new RadioPlaybackTracker();

            Assert.True(tracker.TryBeginPlayback(music));
            Assert.True(tracker.TryBeginPlayback(music));
            Assert.False(tracker.HasBeenHeard(music));
        }
    }
}

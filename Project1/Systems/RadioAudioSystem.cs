using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;

namespace TLS.Systems
{
    /// <summary>
    /// Generates lightweight original radio textures in PCM and mixes them with
    /// the existing background song through MonoGame SoundEffect instances.
    /// No external broadcast recordings or content-pipeline assets are required.
    /// </summary>
    public sealed class RadioAudioSystem : IDisposable
    {
        private const int SampleRate = 22050;
        private const int ClipDurationSeconds = 2;
        private const double MusicNoteDuration = 0.25;
        private static readonly double[] MusicNotes =
            { 220.0, 261.63, 293.66, 261.63, 196.0, 246.94, 293.66, 246.94 };

        private readonly Dictionary<RadioAudioProfile, SoundEffect> _effects;
        private readonly SoundEffect _tuningClick;
        private readonly SoundEffect _powerRise;
        private readonly SoundEffect _doorClunk;
        private readonly SoundEffect _signalLock;
        private readonly RadioPlaybackTracker _playbackTracker = new RadioPlaybackTracker();
        private SoundEffectInstance? _activeInstance;
        private int? _selectedFrequencyTenths;
        private bool _hasSelection;
        private bool _disposed;

        public RadioAudioSystem()
        {
            _effects = new Dictionary<RadioAudioProfile, SoundEffect>
            {
                [RadioAudioProfile.Static] = CreateEffect(RadioAudioProfile.Static),
                [RadioAudioProfile.Music] = CreateEffect(RadioAudioProfile.Music),
                [RadioAudioProfile.Voice] = CreateEffect(RadioAudioProfile.Voice),
                [RadioAudioProfile.UnknownSignal] = CreateEffect(RadioAudioProfile.UnknownSignal)
            };
            _tuningClick = CreateCue(1450.0, 920.0, 0.045, 0.11);
            _powerRise = CreateCue(95.0, 520.0, 0.65, 0.20);
            _doorClunk = CreateCue(78.0, 42.0, 0.22, 0.24);
            _signalLock = CreateCue(520.0, 1040.0, 0.38, 0.18);
        }

        public void Select(RadioBroadcast? broadcast) =>
            Select(broadcast, broadcast?.FrequencyTenths ?? int.MinValue);

        /// <summary>
        /// Uses the actual dial position as the selection key. Unlisted frequencies
        /// must remain distinct so old station audio cannot continue after tuning away.
        /// </summary>
        public void Select(RadioBroadcast? broadcast, int frequencyTenths)
        {
            ThrowIfDisposed();

            int? frequency = frequencyTenths;
            if (_hasSelection && _selectedFrequencyTenths == frequency)
                return;

            StopActiveInstance();
            _hasSelection = true;
            _selectedFrequencyTenths = frequency;

            RadioAudioProfile profile = broadcast?.AudioProfile ?? RadioAudioProfile.Static;
            if (profile == RadioAudioProfile.Silence)
                return;

            if (broadcast != null && !_playbackTracker.TryBeginPlayback(broadcast))
                return;

            SoundEffectInstance instance = _effects[profile].CreateInstance();
            instance.IsLooped = true;
            instance.Volume = GetVolume(profile);
            instance.Play();
            _activeInstance = instance;
        }

        public void PlayTuneStep() => PlayCue(_tuningClick, 0.32f);
        public void PlayPowerRestored() => PlayCue(_powerRise, 0.8f);
        public void PlayDoorTransition() => PlayCue(_doorClunk, 0.8f);
        public void PlaySignalLock() => PlayCue(_signalLock, 0.75f);

        private static void PlayCue(SoundEffect effect, float volume) =>
            effect.Play(volume, 0f, 0f);

        private static SoundEffect CreateCue(double startFrequency, double endFrequency, double duration, double amplitude)
        {
            int count = (int)(SampleRate * duration);
            byte[] pcm = new byte[count * sizeof(short)];
            uint noiseState = 0x91E10DA5;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double progress = t / duration;
                double frequency = startFrequency + (endFrequency - startFrequency) * progress;
                double envelope = Math.Pow(1.0 - progress, 1.7);
                double tone = Math.Sin(2.0 * Math.PI * frequency * t);
                double transient = NextNoise(ref noiseState) * (1.0 - progress) * 0.18;
                short value = (short)(Math.Clamp((tone + transient) * amplitude * envelope, -0.95, 0.95) * short.MaxValue);
                pcm[i * 2] = (byte)(value & 0xFF);
                pcm[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }

        public void Pause()
        {
            if (_activeInstance?.State == SoundState.Playing)
                _activeInstance.Pause();
        }

        public void Resume()
        {
            if (_activeInstance?.State == SoundState.Paused)
                _activeInstance.Resume();
        }

        public void Stop()
        {
            StopActiveInstance();
            _hasSelection = false;
            _selectedFrequencyTenths = null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();
            foreach (SoundEffect effect in _effects.Values)
                effect.Dispose();
            _tuningClick.Dispose();
            _powerRise.Dispose();
            _doorClunk.Dispose();
            _signalLock.Dispose();

            _disposed = true;
        }

        private void StopActiveInstance()
        {
            if (_activeInstance == null)
                return;

            _activeInstance.Stop();
            _activeInstance.Dispose();
            _activeInstance = null;
        }

        private static float GetVolume(RadioAudioProfile profile) =>
            profile switch
            {
                RadioAudioProfile.Static => 0.075f,
                RadioAudioProfile.Music => 0.07f,
                RadioAudioProfile.Voice => 0.085f,
                RadioAudioProfile.UnknownSignal => 0.09f,
                _ => 0f
            };

        private static SoundEffect CreateEffect(RadioAudioProfile profile)
        {
            int sampleCount = SampleRate * ClipDurationSeconds;
            byte[] pcm = new byte[sampleCount * sizeof(short)];
            uint noiseState = 0x6D2B79F5;

            for (int i = 0; i < sampleCount; i++)
            {
                double time = (double)i / SampleRate;
                double noise = NextNoise(ref noiseState);
                double sample;

                switch (profile)
                {
                    case RadioAudioProfile.Static:
                        sample = noise * 0.075;
                        break;

                    case RadioAudioProfile.Music:
                    {
                        int noteIndex = (int)(time / MusicNoteDuration) % MusicNotes.Length;
                        double noteTime = time % MusicNoteDuration;
                        double envelope = Math.Min(1.0,
                            Math.Min(noteTime / 0.025, (MusicNoteDuration - noteTime) / 0.025));
                        double frequency = MusicNotes[noteIndex];
                        sample = (Math.Sin(2.0 * Math.PI * frequency * time)
                            + 0.22 * Math.Sin(4.0 * Math.PI * frequency * time))
                            * 0.065 * envelope;
                        break;
                    }

                    case RadioAudioProfile.Voice:
                    {
                        double syllableGate = Math.Sin(2.0 * Math.PI * 1.6 * time) > -0.15 ? 1.0 : 0.12;
                        double carrierFrequency = 175.0 + 14.0 * Math.Sin(2.0 * Math.PI * 3.1 * time);
                        double carrier = Math.Sin(2.0 * Math.PI * carrierFrequency * time);
                        sample = (carrier * 0.55 + noise * 0.45) * syllableGate * 0.045;
                        break;
                    }

                    case RadioAudioProfile.UnknownSignal:
                    {
                        int pulse = ((int)(time * 4.0) % 4) == 0 ? 1 : 0;
                        double carrier = Math.Sin(2.0 * Math.PI * 440.0 * time)
                            + 0.55 * Math.Sin(2.0 * Math.PI * 660.0 * time);
                        sample = carrier * (pulse == 1 ? 0.035 : 0.006) + noise * 0.009;
                        break;
                    }

                    default:
                        sample = 0;
                        break;
                }

                short value = (short)(Math.Clamp(sample, -0.95, 0.95) * short.MaxValue);
                pcm[i * 2] = (byte)(value & 0xFF);
                pcm[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }

            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }

        private static double NextNoise(ref uint state)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return ((state >> 8) / 8388607.5) - 1.0;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RadioAudioSystem));
        }
    }
}

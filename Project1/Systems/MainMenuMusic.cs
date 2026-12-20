using System;
using Microsoft.Xna.Framework.Audio;

namespace TLS.Systems
{
    /// <summary>
    /// Original procedural ambient score for The Last Signal.
    /// A slow D-minor harmonic bed, sparse bell-like signal motif, and restrained radio noise
    /// replace the former licensed song asset without importing third-party music.
    /// </summary>
    public sealed class MainMenuMusic : IDisposable
    {
        private const int SampleRate = 22050;
        private const int DurationSeconds = 40;
        private readonly SoundEffect _composition;
        private SoundEffectInstance? _instance;
        private bool _disposed;
        private float _volume = 0.25f;

        public MainMenuMusic()
        {
            _composition = CreateComposition();
        }

        public void Play()
        {
            ThrowIfDisposed();
            if (_instance?.State == SoundState.Playing)
                return;

            _instance?.Dispose();
            _instance = _composition.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = _volume;
            _instance.Play();
        }

        public void Pause()
        {
            if (!_disposed && _instance?.State == SoundState.Playing)
                _instance.Pause();
        }

        public void Resume()
        {
            ThrowIfDisposed();
            if (_instance?.State == SoundState.Paused)
                _instance.Resume();
            else if (_instance?.State != SoundState.Playing)
                Play();
        }

        /// <summary>Sets the absolute soundtrack mix level in the range 0..1.</summary>
        public void SetVolume(float volume)
        {
            _volume = Math.Clamp(volume, 0f, 1f);
            if (_instance != null)
                _instance.Volume = _volume;
        }

        public void Stop()
        {
            if (_instance == null)
                return;

            _instance.Stop();
            _instance.Dispose();
            _instance = null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();
            _composition.Dispose();
            _disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MainMenuMusic));
        }

        private static SoundEffect CreateComposition()
        {
            const int channels = 2;
            int sampleCount = SampleRate * DurationSeconds;
            byte[] pcm = new byte[sampleCount * channels * sizeof(short)];

            // Original eight-bar progression: Dm(add9), Bbmaj7, Fmaj7/A, Csus2,
            // Dm(add9), Gm6, Bbmaj7, Asus4. It resolves softly back into D minor.
            double[][] chords =
            {
                new[] { 73.416, 110.000, 146.832, 164.814, 220.000 },
                new[] { 58.270, 116.541, 146.832, 174.614, 220.000 },
                new[] { 55.000, 87.307, 130.813, 174.614, 220.000 },
                new[] { 65.406, 98.000, 146.832, 196.000, 293.665 },
                new[] { 73.416, 110.000, 146.832, 164.814, 220.000 },
                new[] { 73.416, 110.000, 130.813, 174.614, 220.000 },
                new[] { 58.270, 116.541, 146.832, 174.614, 220.000 },
                new[] { 55.000, 82.407, 123.471, 164.814, 220.000 }
            };
            double[] motif = { 293.665, 349.228, 440.000, 392.000, 329.628, 261.626, 293.665, 220.000 };
            uint noiseState = 0x51A7C3D1u;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / SampleRate;
                int bar = (int)(t / 5.0) % chords.Length;
                double barPosition = (t % 5.0) / 5.0;
                double chordFade = Math.Clamp(Math.Min(barPosition / 0.12, (1.0 - barPosition) / 0.12), 0.0, 1.0);
                double pad = 0.0;

                for (int n = 0; n < chords[bar].Length; n++)
                {
                    double frequency = chords[bar][n];
                    double detune = Math.Sin(t * 0.17 + n * 1.7) * 0.18;
                    double fundamental = Math.Sin(2.0 * Math.PI * (frequency + detune) * t + n * 0.43);
                    double overtone = Math.Sin(2.0 * Math.PI * frequency * 2.003 * t + n * 0.21);
                    pad += fundamental * (n == 0 ? 0.15 : 0.082) + overtone * 0.012;
                }

                double sub = Math.Sin(2.0 * Math.PI * 36.708 * t) * 0.045;
                double slowPulse = 0.82 + 0.18 * Math.Sin(2.0 * Math.PI * 0.035 * t);
                double notePhase = t % 2.5;
                int noteIndex = ((int)(t / 2.5)) % motif.Length;
                double noteEnvelope = Math.Exp(-notePhase * 1.15) *
                    Math.Clamp(notePhase / 0.06, 0.0, 1.0);
                double bell = Math.Sin(2.0 * Math.PI * motif[noteIndex] * t) *
                    0.065 * noteEnvelope;
                double bellOvertone = Math.Sin(2.0 * Math.PI * motif[noteIndex] * 2.01 * t) *
                    0.012 * noteEnvelope;

                // Deterministic low-level static: no random allocations or runtime audio dependency.
                noiseState = noiseState * 1664525u + 1013904223u;
                double noise = ((noiseState >> 8) / 16777215.0 - 0.5) * 0.012;
                double radioGate = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 0.071 * t + 1.1);
                double radio = noise * radioGate;
                double fadeIn = Math.Clamp(t / 1.8, 0.0, 1.0);
                double fadeOut = Math.Clamp((DurationSeconds - t) / 2.2, 0.0, 1.0);
                double sample = (pad * (0.68 + 0.32 * chordFade) * slowPulse +
                    sub + bell + bellOvertone + radio) * fadeIn * fadeOut * 0.48;

                // Gentle stereo drift gives the pads width while keeping the central motif focused.
                double pan = Math.Sin(2.0 * Math.PI * 0.021 * t) * 0.12;
                WriteSample(pcm, i, 0, sample * (1.0 - pan));
                WriteSample(pcm, i, 1, sample * (1.0 + pan));
            }

            return new SoundEffect(pcm, SampleRate, AudioChannels.Stereo);
        }

        private static void WriteSample(byte[] pcm, int frame, int channel, double sample)
        {
            short value = (short)(Math.Clamp(sample, -0.88, 0.88) * short.MaxValue);
            int offset = (frame * 2 + channel) * sizeof(short);
            pcm[offset] = (byte)(value & 0xFF);
            pcm[offset + 1] = (byte)((value >> 8) & 0xFF);
        }
    }
}
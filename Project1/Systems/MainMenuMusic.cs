using System;
using Microsoft.Xna.Framework.Audio;

namespace TLS.Systems
{
    /// <summary>
    /// Original procedural ambient score composed for The Last Signal.
    /// A slow 6/8 pulse, hollow E-minor harmony, distant metallic motif and restrained
    /// shortwave texture create tension without relying on an external music asset.
    /// </summary>
    public sealed class MainMenuMusic : IDisposable
    {
        private const int SampleRate = 22050;
        private const int DurationSeconds = 48;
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
            const double barSeconds = 4.0;
            int sampleCount = SampleRate * DurationSeconds;
            byte[] pcm = new byte[sampleCount * channels * sizeof(short)];

            // Twelve original bars in E minor. The suspended endings deliberately avoid
            // a fully resolved cadence, leaving the loop with an unsettled, signal-like mood.
            double[][] chords =
            {
                new[] { 41.203, 61.735, 82.407, 98.000, 123.471 },   // Em(add9)
                new[] { 43.654, 65.406, 87.307, 103.826, 130.813 },  // F#dim / Em
                new[] { 36.708, 55.000, 82.407, 110.000, 123.471 },  // D6/A
                new[] { 32.703, 49.000, 73.416, 98.000, 110.000 },   // Cmaj7
                new[] { 41.203, 61.735, 82.407, 98.000, 123.471 },
                new[] { 49.000, 73.416, 98.000, 110.000, 146.832 },  // G6
                new[] { 36.708, 55.000, 82.407, 98.000, 123.471 },
                new[] { 32.703, 49.000, 73.416, 92.499, 110.000 },
                new[] { 41.203, 61.735, 82.407, 98.000, 123.471 },
                new[] { 43.654, 65.406, 87.307, 103.826, 130.813 },
                new[] { 36.708, 55.000, 82.407, 110.000, 123.471 },
                new[] { 41.203, 61.735, 82.407, 92.499, 123.471 }
            };

            // A sparse, original five-note phrase. Rest positions are intentional.
            double[] motif = { 493.883, 440.000, 369.994, 329.628, 293.665, 369.994, 0.0, 246.942, 0.0, 329.628, 293.665, 220.000 };
            double[] motifStarts = { 0.55, 1.72, 2.85, 4.55, 6.05, 7.42, 9.15, 10.45, 12.05, 13.22, 14.55, 15.8 };
            uint noiseState = 0x6D2B79F5u;
            double previousNoise = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / SampleRate;
                int bar = Math.Min((int)(t / barSeconds), chords.Length - 1);
                double barPosition = (t % barSeconds) / barSeconds;
                double edgeFade = Math.Clamp(Math.Min(barPosition / 0.16, (1.0 - barPosition) / 0.16), 0.0, 1.0);

                double pad = 0.0;
                for (int n = 0; n < chords[bar].Length; n++)
                {
                    double frequency = chords[bar][n];
                    double drift = Math.Sin(t * (0.11 + n * 0.013) + n * 1.91) * 0.11;
                    double phase = 2.0 * Math.PI * (frequency + drift) * t;
                    double fundamental = Math.Sin(phase + n * 0.37);
                    double upperPartial = Math.Sin(phase * 2.002 + n * 0.61);
                    double breath = 0.78 + 0.22 * Math.Sin(2.0 * Math.PI * 0.047 * t + n * 0.4);
                    pad += (fundamental * (n == 0 ? 0.13 : 0.064) +
                        upperPartial * 0.009) * breath;
                }

                // Soft low pulse in a dotted-quarter feel, with no percussion transient.
                double pulsePhase = (t % 2.0) / 2.0;
                double pulseEnvelope = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * pulsePhase);
                double sub = Math.Sin(2.0 * Math.PI * 41.203 * t) * (0.035 + pulseEnvelope * 0.018);
                double lowDrone = Math.Sin(2.0 * Math.PI * 30.868 * t + Math.Sin(t * 0.09) * 0.3) * 0.028;

                double motifSignal = 0.0;
                for (int phrase = 0; phrase < 3; phrase++)
                for (int n = 0; n < motif.Length; n++)
                {
                    if (motif[n] <= 0.0) continue;
                    double start = phrase * 16.0 + motifStarts[n];
                    double local = t - start;
                    if (local < 0.0 || local > 2.1) continue;
                    double attack = Math.Clamp(local / 0.035, 0.0, 1.0);
                    double decay = Math.Exp(-local * 1.65);
                    double shimmer = Math.Sin(2.0 * Math.PI * motif[n] * 2.76 * t) * 0.16;
                    double fundamental = Math.Sin(2.0 * Math.PI * motif[n] * t);
                    motifSignal += (fundamental * 0.052 + shimmer * 0.013) * attack * decay;
                }

                // Narrow-band shortwave hiss, smoothed to avoid harsh digital white noise.
                noiseState = noiseState * 1664525u + 1013904223u;
                double white = ((noiseState >> 8) / 16777215.0 - 0.5) * 0.018;
                previousNoise += (white - previousNoise) * 0.075;
                double radioPulse = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 0.083 * t + 0.8);
                double radio = previousNoise * radioPulse;

                // A distant, quiet harmonic overtone slowly moves across the stereo field.
                double ghost = Math.Sin(2.0 * Math.PI * 164.814 * t + Math.Sin(t * 0.21) * 0.7) *
                    (0.009 + 0.004 * Math.Sin(t * 0.31));
                double fadeIn = Math.Clamp(t / 2.4, 0.0, 1.0);
                double fadeOut = Math.Clamp((DurationSeconds - t) / 2.8, 0.0, 1.0);
                double sample = (pad * (0.76 + edgeFade * 0.24) + sub + lowDrone +
                    motifSignal + radio + ghost) * fadeIn * fadeOut * 0.46;

                double pan = Math.Sin(2.0 * Math.PI * 0.017 * t) * 0.17;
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
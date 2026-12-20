using System;
using Microsoft.Xna.Framework.Audio;

namespace TLS.Systems
{
    /// <summary>
    /// Original 32-second dark ambient menu composition synthesized as PCM.
    /// The repeating phrase uses a D-minor/add9 harmonic palette and a restrained four-note signal motif.
    /// </summary>
    public sealed class MainMenuMusic : IDisposable
    {
        private const int SampleRate = 22050;
        private const int DurationSeconds = 32;
        private readonly SoundEffect _composition;
        private SoundEffectInstance? _instance;
        private bool _disposed;
        private float _volume = 0.34f;

        public MainMenuMusic()
        {
            _composition = CreateComposition();
        }

        public void Play()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MainMenuMusic));
            if (_instance?.State == SoundState.Playing)
                return;

            _instance?.Dispose();
            _instance = _composition.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = _volume;
            _instance.Play();
        }

        public void SetVolume(float volume)
        {
            _volume = 0.34f * Math.Clamp(volume, 0f, 1f);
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

        private static SoundEffect CreateComposition()
        {
            int count = SampleRate * DurationSeconds;
            byte[] pcm = new byte[count * 2];

            // Eight four-second bars: Dm(add9), Bbmaj7, Fsus2, Cadd9, then repeat.
            double[][] chords =
            {
                new[] { 73.416, 110.000, 146.832, 164.814, 220.000 },
                new[] { 58.270, 116.541, 146.832, 174.614, 220.000 },
                new[] { 87.307, 130.813, 174.614, 196.000, 261.626 },
                new[] { 65.406, 130.813, 146.832, 196.000, 220.000 }
            };
            double[] motif = { 293.665, 349.228, 329.628, 261.626, 293.665, 220.000, 246.942, 261.626 };

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double barTime = t % 16.0;
                int chordIndex = ((int)(t / 4.0)) % 4;
                double chordBlend = Math.Min(1.0, Math.Min((t % 4.0) / 0.42, (4.0 - (t % 4.0)) / 0.42));
                chordBlend = 0.72 + 0.28 * Math.Clamp(chordBlend, 0.0, 1.0);

                double pad = 0.0;
                double[] chord = chords[chordIndex];
                for (int n = 0; n < chord.Length; n++)
                {
                    double partial = Math.Sin(2.0 * Math.PI * chord[n] * t + n * 0.31);
                    pad += partial * (n == 0 ? 0.23 : 0.105);
                }

                double bassFrequency = chords[chordIndex][0] * 0.5;
                double bassPulse = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * (t % 2.0) / 2.0);
                bassPulse = Math.Pow(bassPulse, 2.2);
                double bass = Math.Sin(2.0 * Math.PI * bassFrequency * t) * 0.20 * bassPulse;

                int noteIndex = ((int)(barTime / 2.0)) % motif.Length;
                double noteTime = t % 2.0;
                double noteEnvelope = Math.Pow(Math.Max(0.0, Math.Sin(Math.PI * noteTime / 2.0)), 1.7);
                double lead = Math.Sin(2.0 * Math.PI * motif[noteIndex] * t) * 0.075 * noteEnvelope;

                double shimmer = Math.Sin(2.0 * Math.PI * 0.11 * t) *
                    Math.Sin(2.0 * Math.PI * 523.251 * t) * 0.018;
                double sub = Math.Sin(2.0 * Math.PI * 36.708 * t) * 0.035;
                double fade = Math.Min(1.0, Math.Min(t / 0.22, (DurationSeconds - t) / 0.22));
                double sample = (pad * chordBlend + bass + lead + shimmer + sub) * 0.42 * Math.Clamp(fade, 0.0, 1.0);

                short value = (short)(Math.Clamp(sample, -0.88, 0.88) * short.MaxValue);
                pcm[i * 2] = (byte)(value & 0xFF);
                pcm[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }

            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }
    }
}
using System;
using Microsoft.Xna.Framework.Audio;
namespace TLS.Systems
{
    /// <summary>Original 60-second title theme: distant radio tones over a slow, uneasy low pulse.</summary>
    public sealed class MainMenuMusic : IDisposable
    {
        private const int SampleRate = 22050;
        private const int DurationSeconds = 60;
        private readonly SoundEffect _composition;
        private SoundEffectInstance? _instance;
        private bool _disposed;
        private float _volume = 0.25f;
        public MainMenuMusic() => _composition = CreateComposition();
        public void Play()
        {
            ThrowIfDisposed();
            if (_instance?.State == SoundState.Playing) return;
            _instance?.Dispose();
            _instance = _composition.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = _volume;
            _instance.Play();
        }
        public void Pause() { if (!_disposed && _instance?.State == SoundState.Playing) _instance.Pause(); }
        public void Resume()
        {
            ThrowIfDisposed();
            if (_instance?.State == SoundState.Paused) _instance.Resume();
            else if (_instance?.State != SoundState.Playing) Play();
        }
        public void SetVolume(float volume)
        {
            _volume = Math.Clamp(volume * 2.2f, 0f, 1f);
            if (_instance != null) _instance.Volume = _volume;
        }
        public void Stop()
        {
            if (_instance == null) return;
            _instance.Stop(); _instance.Dispose(); _instance = null;
        }
        public void Dispose()
        {
            if (_disposed) return;
            Stop(); _composition.Dispose(); _disposed = true;
        }
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(MainMenuMusic));
        }
        private static SoundEffect CreateComposition()
        {
            const int channels = 2;
            int frames = SampleRate * DurationSeconds;
            byte[] pcm = new byte[frames * channels * sizeof(short)];
            double[][] harmony =
            {
                new[] {36.708,55.000,73.416,87.307,110.000},
                new[] {38.891,58.270,77.782,92.499,116.541},
                new[] {32.703,49.000,65.406,82.407,98.000},
                new[] {34.648,51.913,69.296,82.407,103.826},
                new[] {36.708,55.000,73.416,87.307,110.000}
            };
            double[] notes = {587.330,523.251,440.000,392.000,349.228,293.665};
            double[] starts = {3.2,8.1,14.6,24.2,33.0,46.4};
            uint noise = 0x91E10DA5u;
            double filteredNoise = 0.0;
            for (int i = 0; i < frames; i++)
            {
                double t = (double)i / SampleRate;
                int section = Math.Min(4, (int)(t / 12.0));
                double blend = (t % 12.0) / 12.0;
                double pad = 0.0;
                for (int n = 0; n < harmony[section].Length; n++)
                {
                    double f = harmony[section][n];
                    double wobble = Math.Sin(t * (0.07 + n * 0.009) + n) * 0.12;
                    double tone = Math.Sin(2.0 * Math.PI * (f + wobble) * t + n * 0.43);
                    double overtone = Math.Sin(2.0 * Math.PI * f * 2.003 * t) * 0.12;
                    double swell = 0.62 + 0.38 * Math.Sin(Math.PI * blend);
                    pad += (tone * (n == 0 ? 0.075 : 0.036) + overtone * 0.012) * swell;
                }
                double gate = Math.Pow(Math.Max(0.0, Math.Sin(Math.PI * (t % 3.0) / 3.0)), 2.0);
                double pulse = Math.Sin(2.0 * Math.PI * 36.708 * t) * (0.012 + gate * 0.027);
                double sub = Math.Sin(2.0 * Math.PI * 27.5 * t + Math.Sin(t * 0.13) * 0.4) * 0.022;
                double motif = 0.0;
                for (int phrase = 0; phrase < 2; phrase++)
                for (int n = 0; n < notes.Length; n++)
                {
                    double local = t - starts[n] - phrase * 30.0;
                    if (local < 0 || local > 2.8) continue;
                    double env = Math.Min(1.0, local / 0.08) * Math.Exp(-local * 1.05);
                    motif += (Math.Sin(2.0 * Math.PI * notes[n] * t) * 0.043 +
                        Math.Sin(2.0 * Math.PI * notes[n] * 2.01 * t) * 0.009) * env;
                }
                noise = unchecked(noise * 1664525u + 1013904223u);
                double white = ((noise >> 8) / 16777215.0 - 0.5) * 0.022;
                filteredNoise += (white - filteredNoise) * 0.045;
                double radio = filteredNoise * (0.35 + 0.65 * Math.Sin(t * 0.19) * Math.Sin(t * 0.19));
                double distant = Math.Sin(2.0 * Math.PI * 146.832 * t + Math.Sin(t * 0.17)) * 0.009;
                double sample = (pad + pulse + sub + motif + radio + distant) *
                    Math.Clamp(t / 3.5, 0.0, 1.0) * Math.Clamp((DurationSeconds - t) / 4.0, 0.0, 1.0) * 0.52;
                double pan = Math.Sin(t * 0.052) * 0.13;
                WriteSample(pcm, i, 0, sample * (1.0 - pan));
                WriteSample(pcm, i, 1, sample * (1.0 + pan));
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Stereo);
        }
        private static void WriteSample(byte[] pcm, int frame, int channel, double sample)
        {
            short value = (short)(Math.Clamp(sample, -0.86, 0.86) * short.MaxValue);
            int offset = (frame * 2 + channel) * sizeof(short);
            pcm[offset] = (byte)(value & 0xFF);
            pcm[offset + 1] = (byte)((value >> 8) & 0xFF);
        }
    }
}
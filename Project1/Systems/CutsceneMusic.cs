using System;
using Microsoft.Xna.Framework.Audio;
namespace TLS.Systems
{
    /// <summary>Original one-shot 26-second score for the prologue cutscene.</summary>
    public sealed class CutsceneMusic : IDisposable
    {
        private const int SampleRate = 22050;
        private readonly SoundEffect _score;
        private SoundEffectInstance? _instance;
        private bool _disposed;
        public CutsceneMusic() => _score = CreateScore();
        public void Play()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _instance?.Stop(); _instance?.Dispose();
            _instance = _score.CreateInstance();
            _instance.IsLooped = false;
            _instance.Volume = 0.32f;
            _instance.Play();
        }
        public void Stop()
        {
            if (_instance == null) return;
            _instance.Stop(); _instance.Dispose(); _instance = null;
        }
        public void Dispose()
        {
            if (_disposed) return;
            Stop(); _score.Dispose(); _disposed = true;
        }
        private static SoundEffect CreateScore()
        {
            const int seconds = 26;
            int frames = SampleRate * seconds;
            byte[] pcm = new byte[frames * sizeof(short)];
            double[] bass = {36.708,41.203,32.703,43.654,36.708};
            double[] high = {293.665,311.127,369.994,415.305,493.883};
            uint noise = 0xC0FFEE11u;
            double lowNoise = 0.0;
            for (int i = 0; i < frames; i++)
            {
                double t = (double)i / SampleRate;
                int part = Math.Min(4, (int)(t / 5.2));
                double progress = t / seconds;
                double bed = Math.Sin(2.0 * Math.PI * bass[part] * t) * 0.055 +
                    Math.Sin(2.0 * Math.PI * bass[part] * 1.503 * t) * 0.018;
                double swell = Math.Pow(Math.Max(0.0, Math.Sin(Math.PI * progress)), 1.2);
                double strings = 0.0;
                for (int n = 0; n < high.Length; n++)
                {
                    double local = t - (2.0 + n * 3.9);
                    if (local < 0 || local > 7.0) continue;
                    double env = Math.Min(1.0, local / 1.1) * Math.Min(1.0, (7.0 - local) / 1.8);
                    double vibrato = Math.Sin(t * 0.31 + n) * 0.7;
                    strings += Math.Sin(2.0 * Math.PI * (high[n] + vibrato) * t) * env * 0.026;
                }
                noise = unchecked(noise * 1103515245u + 12345u);
                double white = ((noise >> 8) / 16777215.0 - 0.5) * 0.025;
                lowNoise += (white - lowNoise) * 0.025;
                double radio = lowNoise * (0.3 + 0.7 * Math.Sin(t * 0.7) * Math.Sin(t * 0.7));
                double impact = t > 11.0 ? Math.Sin(2.0 * Math.PI * (58.0 - t * 0.7) * t) *
                    Math.Exp(-(t - 11.0) * 1.8) * 0.08 : 0.0;
                double finalSignal = Math.Sin(2.0 * Math.PI * 493.883 * t) *
                    Math.Clamp((t - 20.0) / 2.0, 0.0, 1.0) * 0.035;
                double sample = (bed + strings * swell + radio + impact + finalSignal) *
                    Math.Clamp(t / 1.8, 0.0, 1.0) * Math.Clamp((seconds - t) / 1.4, 0.0, 1.0) * 0.58;
                short value = (short)(Math.Clamp(sample, -0.85, 0.85) * short.MaxValue);
                pcm[i * 2] = (byte)(value & 0xFF);
                pcm[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }
    }
}
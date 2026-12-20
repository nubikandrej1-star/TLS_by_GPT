using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;

namespace TLS.Systems
{
    /// <summary>Short, generated cinematic sound effects. This system intentionally contains no music.</summary>
    public sealed class CinematicAudioSystem : IDisposable
    {
        private const int SampleRate = 22050;
        private readonly SoundEffect[] _cues;
        private readonly List<SoundEffectInstance> _active = new();
        private bool _disposed;

        public CinematicAudioSystem()
        {
            _cues = new[]
            {
                CreateNoiseSweep(0.9, 0.12, 0.24, 0.55),
                CreateImpact(0.52, 58.0, 0.20),
                CreateNoiseSweep(1.25, 0.08, 0.17, 0.38),
                CreateSignalPulse(1.4, 0.16)
            };
        }

        public void Play(int cue)
        {
            if (_disposed || cue < 0 || cue >= _cues.Length)
                return;

            var instance = _cues[cue].CreateInstance();
            instance.Volume = cue == 0 ? 0.42f : 0.55f;
            instance.Play();
            _active.Add(instance);
        }

        public void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].State == SoundState.Stopped)
                {
                    _active[i].Dispose();
                    _active.RemoveAt(i);
                }
            }
        }

        public void StopAll()
        {
            foreach (SoundEffectInstance instance in _active)
            {
                instance.Stop();
                instance.Dispose();
            }
            _active.Clear();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            StopAll();
            foreach (SoundEffect cue in _cues)
                cue.Dispose();
            _disposed = true;
        }

        private static SoundEffect CreateNoiseSweep(double duration, double startFrequency, double endFrequency, double level)
        {
            int count = (int)(SampleRate * duration);
            byte[] pcm = new byte[count * 2];
            uint state = 0xA341316Cu;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double p = t / duration;
                state = unchecked(state * 1664525u + 1013904223u);
                double noise = ((state >> 8) / 8388607.5) - 1.0;
                double frequency = startFrequency + (endFrequency - startFrequency) * p;
                double tone = Math.Sin(2.0 * Math.PI * frequency * t);
                double envelope = Math.Pow(Math.Sin(Math.PI * p), 0.65);
                WriteSample(pcm, i, (noise * 0.72 + tone * 0.28) * level * envelope);
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }

        private static SoundEffect CreateImpact(double duration, double frequency, double level)
        {
            int count = (int)(SampleRate * duration);
            byte[] pcm = new byte[count * 2];
            uint state = 0xC8013EA4u;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double envelope = Math.Exp(-t * 8.5);
                state = unchecked(state * 1103515245u + 12345u);
                double noise = ((state >> 8) / 8388607.5) - 1.0;
                double tone = Math.Sin(2.0 * Math.PI * (frequency - 22.0 * t) * t);
                WriteSample(pcm, i, (tone * 0.75 + noise * 0.25) * level * envelope);
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }

        private static SoundEffect CreateSignalPulse(double duration, double level)
        {
            int count = (int)(SampleRate * duration);
            byte[] pcm = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double envelope = Math.Min(1.0, t / 0.04) * Math.Min(1.0, (duration - t) / 0.08);
                double gate = Math.Sin(2.0 * Math.PI * 2.2 * t) > 0.15 ? 1.0 : 0.12;
                double sample = (Math.Sin(2.0 * Math.PI * 440.0 * t) +
                    0.35 * Math.Sin(2.0 * Math.PI * 659.25 * t)) * gate * level * envelope;
                WriteSample(pcm, i, sample);
            }
            return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
        }

        private static void WriteSample(byte[] pcm, int index, double sample)
        {
            short value = (short)(Math.Clamp(sample, -0.92, 0.92) * short.MaxValue);
            pcm[index * 2] = (byte)(value & 0xFF);
            pcm[index * 2 + 1] = (byte)((value >> 8) & 0xFF);
        }
    }
}
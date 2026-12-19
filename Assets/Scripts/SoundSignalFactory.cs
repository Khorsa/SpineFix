using System;
using UnityEngine;

namespace SpineApp
{
    public static class SoundSignalFactory
    {
        private const int SampleRate = 44100;

        public static AudioClip CreateTick()
        {
            float[] samples = BuildTone(0.085f, 980f, 0.45f, 0.004f, 0.03f);
            return BuildClip("SpineTick", samples);
        }

        public static AudioClip CreateFinalSignal()
        {
            float[] first = BuildTone(0.26f, 660f, 0.8f, 0.008f, 0.05f);
            float[] second = BuildTone(0.4f, 880f, 0.8f, 0.008f, 0.12f);
            int gap = Mathf.RoundToInt(0.045f * SampleRate);
            float[] samples = new float[first.Length + gap + second.Length];

            Array.Copy(first, 0, samples, 0, first.Length);
            Array.Copy(second, 0, samples, first.Length + gap, second.Length);
            return BuildClip("SpineFinalSignal", samples);
        }

        private static float[] BuildTone(float duration, float frequency, float amplitude, float attack, float release)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Clamp01(t / attack) * Mathf.Clamp01((duration - t) / release);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * amplitude * envelope;
            }

            return samples;
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

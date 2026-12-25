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

        public static AudioClip CreateTimerTick()
        {
            const float duration = 0.055f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            var random = new System.Random(20261225);
            float previousWhite = 0f;
            float filteredNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                float highPassed = white - previousWhite;
                previousWhite = white;
                filteredNoise += (highPassed - filteredNoise) * 0.35f;

                float transient = Mathf.Clamp01(t / 0.0005f) * Mathf.Exp(-t / 0.006f);
                float click = filteredNoise * transient * 0.9f;
                float ping = Mathf.Sin(2f * Mathf.PI * 3100f * t) * Mathf.Exp(-t / 0.0045f) * 0.18f;
                float body = Mathf.Sin(2f * Mathf.PI * 420f * t) * Mathf.Exp(-t / 0.015f) * 0.15f;

                samples[i] = Mathf.Clamp(click + ping + body, -1f, 1f);
            }

            return BuildClip("SpineTimerTick", samples);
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

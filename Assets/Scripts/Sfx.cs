using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The game's few sounds, made in code: a chime for a discovery, a soft bell for a wish, drums for a war and a
/// rumble for a disaster.
/// </summary>
public static class Sfx
{
    public enum Kind { Discovery, Chime, Wish, War, Rumble }

    /// <summary>Overall loudness, 0 to 1.</summary>
    public static float Volume = 0.5f;

    private const int Rate = 44100;
    private static AudioSource _source;
    private static readonly Dictionary<Kind, AudioClip> Clips = new Dictionary<Kind, AudioClip>();

    public static void Play(Kind kind)
    {
        if (_source == null)
        {
            GameObject go = new GameObject("Sounds");
            Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }
        if (!Clips.TryGetValue(kind, out AudioClip clip) || clip == null)
            Clips[kind] = clip = Make(kind);
        _source.PlayOneShot(clip, Volume);
    }

    private static AudioClip Make(Kind kind)
    {
        switch (kind)
        {
            case Kind.Discovery: return Notes("discovery", new[] { 660f, 880f, 1320f }, 0.16f, 1.1f);
            case Kind.Chime: return Notes("chime", new[] { 880f, 1320f }, 0.12f, 0.9f);
            case Kind.Wish: return Notes("wish", new[] { 587f, 523f }, 0.22f, 0.9f);
            case Kind.War: return Drums();
            default: return Rumble();
        }
    }

    /// <summary>Bell-like notes one after another, each fading out.</summary>
    private static AudioClip Notes(string name, float[] frequencies, float gap, float ring)
    {
        int length = Mathf.CeilToInt((gap * (frequencies.Length - 1) + ring) * Rate);
        float[] samples = new float[length];
        for (int n = 0; n < frequencies.Length; n++)
        {
            int start = Mathf.RoundToInt(n * gap * Rate);
            for (int i = start; i < length; i++)
            {
                float t = (i - start) / (float)Rate;
                float envelope = Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t * 200f);
                float tone = Mathf.Sin(2f * Mathf.PI * frequencies[n] * t) +
                             0.3f * Mathf.Sin(2f * Mathf.PI * frequencies[n] * 2.01f * t);
                samples[i] += 0.25f * envelope * tone;
            }
        }
        return Clip(name, samples);
    }

    /// <summary>Three low drum beats.</summary>
    private static AudioClip Drums()
    {
        float[] beats = { 0f, 0.28f, 0.56f, 0.7f };
        int length = Mathf.CeilToInt(1.3f * Rate);
        float[] samples = new float[length];
        System.Random random = new System.Random(7);
        foreach (float beat in beats)
        {
            int start = Mathf.RoundToInt(beat * Rate);
            for (int i = start; i < length; i++)
            {
                float t = (i - start) / (float)Rate;
                float pitch = 70f + 60f * Mathf.Exp(-t * 30f);
                float body = Mathf.Sin(2f * Mathf.PI * pitch * t) * Mathf.Exp(-t * 9f);
                float skin = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.3f;
                samples[i] += 0.5f * (body + skin);
            }
        }
        return Clip("war", samples);
    }

    /// <summary>A low rumble that swells and fades.</summary>
    private static AudioClip Rumble()
    {
        int length = Mathf.CeilToInt(1.6f * Rate);
        float[] samples = new float[length];
        System.Random random = new System.Random(3);
        float smooth = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)Rate;
            smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2f - 1f, 0.02f);
            float envelope = Mathf.Sin(Mathf.PI * t / 1.6f);
            samples[i] = (smooth * 2.5f + 0.3f * Mathf.Sin(2f * Mathf.PI * 45f * t)) * envelope * 0.5f;
        }
        return Clip("rumble", samples);
    }

    private static AudioClip Clip(string name, float[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
            samples[i] = Mathf.Clamp(samples[i], -1f, 1f);
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}

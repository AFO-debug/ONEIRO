using System.Collections.Generic;
using UnityEngine;

// Sonidos generados por código, para no depender de archivos de audio.
public static class Sounds
{
    private const int SampleRate = 44100;

    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static AudioSource source;

    //                                           nombre      dura   de     a     ruido  se apaga
    public static AudioClip Slash => Tone("Tajo", 0.13f, 0f, 0f, 0.35f, 28f);
    public static AudioClip Snip => Tone("Tijeretazo", 0.12f, 2600f, 1500f, 0.15f, 40f);
    public static AudioClip Whoosh => Tone("Martillo al aire", 0.3f, 130f, 60f, 0.3f, 10f);
    public static AudioClip HitLight => Tone("Golpe", 0.16f, 300f, 110f, 0.4f, 26f);
    public static AudioClip HitHeavy => Tone("Golpe pesado", 0.35f, 150f, 45f, 0.5f, 13f);
    public static AudioClip Slam => Tone("Campanazo", 0.9f, 196f, 190f, 0.25f, 5f);
    public static AudioClip Shot => Tone("Disparo", 0.16f, 720f, 240f, 0.12f, 22f);
    public static AudioClip BigShot => Tone("Disparo fuerte", 0.5f, 420f, 60f, 0.35f, 8f);
    public static AudioClip Dodge => Tone("Esquivar", 0.25f, 260f, 620f, 0.2f, 12f);
    public static AudioClip Hurt => Tone("Daño", 0.4f, 120f, 55f, 0.35f, 9f);
    public static AudioClip Swap => Tone("Cambio de arma", 0.12f, 620f, 940f, 0.05f, 24f);
    public static AudioClip Prompt => Tone("Aviso", 0.2f, 880f, 880f, 0f, 14f);
    public static AudioClip Success => Tone("Acierto", 0.35f, 660f, 1320f, 0f, 9f);
    public static AudioClip Fail => Tone("Fallo", 0.45f, 220f, 90f, 0.1f, 7f);
    public static AudioClip Stunned => Tone("Aturdida", 0.5f, 520f, 780f, 0f, 6f);

    public static void Play(AudioClip clip, float volume = 0.6f)
    {
        if (source == null)
        {
            source = new GameObject("Sonidos").AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        source.PlayOneShot(clip, volume);
    }

    private static AudioClip Tone(string name, float length, float from, float to, float noise, float decay)
    {
        if (clips.TryGetValue(name, out AudioClip cached) && cached != null) return cached;

        int samples = Mathf.RoundToInt(SampleRate * length);
        float[] data = new float[samples];
        System.Random random = new System.Random(7);
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float progress = (float)i / samples;
            phase += Mathf.Lerp(from, to, progress) / SampleRate;
            float value = Mathf.Sin(phase * Mathf.PI * 2f) * (from > 0f ? 0.7f : 0f) + ((float)random.NextDouble() * 2f - 1f) * noise;
            float attack = Mathf.Clamp01(t / 0.004f);              // Sin chasquido al empezar
            float release = Mathf.Clamp01((1f - progress) / 0.1f); // Ni al terminar
            data[i] = value * attack * release * Mathf.Exp(-t * decay);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clips[name] = clip;
    }
}

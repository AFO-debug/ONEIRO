using UnityEngine;

// Sonidos de la acción, generados por código (igual que AmbientDrone),
// así no hace falta ningún archivo de audio.
public static class ActionSounds
{
    private const int SampleRate = 44100;

    private static AudioSource source;
    private static AudioClip heart, swing, strip, block, blink, hurt;

    public static AudioClip Heart => heart != null ? heart : heart = Tone("Latido", 0.22f, 62f, 40f, 0f, 16f);
    public static AudioClip Swing => swing != null ? swing : swing = Tone("Espina", 0.14f, 0f, 0f, 0.35f, 26f);
    public static AudioClip Strip => strip != null ? strip : strip = Tone("Arrancar", 0.2f, 330f, 170f, 0.3f, 20f);
    public static AudioClip Block => block != null ? block : block = Tone("Bloqueo", 0.25f, 880f, 820f, 0.08f, 18f);
    public static AudioClip Blink => blink != null ? blink : blink = Tone("Parpadeo", 0.3f, 260f, 640f, 0.18f, 10f);
    public static AudioClip Hurt => hurt != null ? hurt : hurt = Tone("Daño", 0.4f, 120f, 55f, 0.35f, 9f);

    public static void Play(AudioClip clip, float volume = 0.6f)
    {
        if (source == null)
        {
            source = new GameObject("Sonidos de acción").AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        source.PlayOneShot(clip, volume);
    }

    // Un tono que va de una frecuencia a otra, con algo de ruido, y se apaga
    private static AudioClip Tone(string name, float length, float from, float to, float noise, float decay)
    {
        int samples = Mathf.RoundToInt(SampleRate * length);
        float[] data = new float[samples];
        System.Random random = new System.Random(7);
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float progress = (float)i / samples;
            phase += Mathf.Lerp(from, to, progress) / SampleRate;
            float value = Mathf.Sin(phase * Mathf.PI * 2f) * (from > 0f ? 0.8f : 0f) + ((float)random.NextDouble() * 2f - 1f) * noise;
            float attack = Mathf.Clamp01(t / 0.004f);  // Sin chasquido al empezar
            float release = Mathf.Clamp01((1f - progress) / 0.1f); // Ni al terminar
            data[i] = value * attack * release * Mathf.Exp(-t * decay);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

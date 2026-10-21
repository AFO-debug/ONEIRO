using UnityEngine;

// Música ambiente que se distorsiona y se apaga a medida que el jugador avanza
// de "From" a "To", hasta el silencio total. El sonido se genera por código
// (un acorde grave que late despacio), así no hace falta ningún archivo de audio.
[RequireComponent(typeof(AudioSource))]
public class AmbientDrone : MonoBehaviour
{
    [SerializeField] private Vector3 from;
    [SerializeField] private Vector3 to = new Vector3(0f, 0f, 100f);
    [SerializeField] private float maxVolume = 0.3f;
    [SerializeField, Range(0f, 1f)] private float silenceAt = 0.85f; // A qué parte del recorrido ya no suena nada

    private AudioSource source;
    private AudioDistortionFilter distortion;
    private Transform player;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.clip = CreateDroneClip();
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = maxVolume;
        source.Play();

        distortion = gameObject.AddComponent<AudioDistortionFilter>();
        distortion.distortionLevel = 0f;
    }

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        // Cuánto avanzó el jugador en el recorrido (0 al principio, 1 al final)
        Vector3 path = to - from;
        float progress = Mathf.Clamp01(Vector3.Dot(player.position - from, path) / path.sqrMagnitude);
        float fade = Mathf.Clamp01(progress / silenceAt);

        source.volume = maxVolume * (1f - fade) * (1f - fade);
        source.pitch = Mathf.Lerp(1f, 0.82f, fade);          // Se va estirando, como una cinta lenta
        distortion.distortionLevel = Mathf.Lerp(0f, 0.85f, fade);
    }

    // Acorde menor grave con un temblor lento; dura un número exacto de ciclos para repetirse sin cortes
    private static AudioClip CreateDroneClip()
    {
        const int sampleRate = 44100;
        const float length = 4f;
        int samples = Mathf.RoundToInt(sampleRate * length);
        float[] data = new float[samples];
        // La, Do, Mi, La. Redondeadas a múltiplos de 0.25 Hz para que en 4 s den ciclos completos
        float[] frequencies = { 110f, 130.75f, 164.75f, 220f };
        float[] volumes = { 0.35f, 0.25f, 0.2f, 0.12f };

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float value = 0f;
            for (int n = 0; n < frequencies.Length; n++)
            {
                value += Mathf.Sin(2f * Mathf.PI * frequencies[n] * t) * volumes[n];
            }
            float tremolo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t); // 2 latidos en 4 s
            data[i] = value * tremolo * 0.6f;
        }

        AudioClip clip = AudioClip.Create("Zumbido del sueño", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

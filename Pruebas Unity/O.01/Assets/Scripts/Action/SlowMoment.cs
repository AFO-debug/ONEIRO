using UnityEngine;

// Un instante a cámara lenta, como premio por esquivar en el momento justo.
// Respeta las pausas: si otra pantalla congela el juego, espera a que termine.
public class SlowMoment : MonoBehaviour
{
    private const float Scale = 0.35f;

    private static SlowMoment instance;
    private float remaining;

    public static void Begin(float seconds)
    {
        if (Time.timeScale <= 0f) return;
        if (instance == null) instance = new GameObject("Cámara lenta").AddComponent<SlowMoment>();
        instance.remaining = Mathf.Max(instance.remaining, seconds);
        Time.timeScale = Scale;
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return; // En pausa

        remaining -= Time.unscaledDeltaTime;
        if (remaining > 0f) return;

        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}

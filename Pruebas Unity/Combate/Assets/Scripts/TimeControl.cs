using UnityEngine;

// Manda sobre la velocidad del juego: el instante más lento de los golpes fuertes y la cámara lenta del remate.
public class TimeControl : MonoBehaviour
{
    private const float Thaw = 0.1f; // Después de cada golpe, el tiempo vuelve de a poco

    private static float frozenUntil;
    private static float frozenScale = 1f;
    private static float slowScale = 1f;

    // Nunca se detiene del todo: un golpe tras otro, eso se siente como si el juego se trabara
    public static void Freeze(float seconds, float scale)
    {
        frozenUntil = Mathf.Max(frozenUntil, Time.unscaledTime + seconds);
        frozenScale = scale;
    }

    public static void Slow(float scale) => slowScale = scale;
    public static void Normal() => slowScale = 1f;

    void OnEnable()
    {
        frozenUntil = -1f;
        slowScale = 1f;
    }

    void Update()
    {
        float back = Mathf.InverseLerp(frozenUntil, frozenUntil + Thaw, Time.unscaledTime);
        Time.timeScale = Mathf.Lerp(Mathf.Min(frozenScale, slowScale), slowScale, back);
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }
}

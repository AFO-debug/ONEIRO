using UnityEngine;

// Manda sobre la velocidad del juego: el instante congelado de cada golpe y la cámara lenta del remate.
public class TimeControl : MonoBehaviour
{
    private const float FrozenScale = 0.03f;
    private const float Thaw = 0.08f; // Después del instante congelado, el tiempo vuelve de a poco

    private static float frozenUntil;
    private static float slowScale = 1f;

    public static void Freeze(float seconds) => frozenUntil = Mathf.Max(frozenUntil, Time.unscaledTime + seconds);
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
        Time.timeScale = Mathf.Lerp(FrozenScale, slowScale, back);
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }
}

using UnityEngine;

// Manda sobre la velocidad del juego: el instante congelado de cada golpe y la cámara lenta del remate.
public class TimeControl : MonoBehaviour
{
    private const float FrozenScale = 0.03f;

    private static float frozenUntil;
    private static float slowScale = 1f;

    public static void Freeze(float seconds) => frozenUntil = Mathf.Max(frozenUntil, Time.unscaledTime + seconds);
    public static void Slow(float scale) => slowScale = scale;
    public static void Normal() => slowScale = 1f;

    void OnEnable()
    {
        frozenUntil = 0f;
        slowScale = 1f;
    }

    void Update()
    {
        Time.timeScale = Time.unscaledTime < frozenUntil ? FrozenScale : slowScale;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }
}

using System;
using UnityEngine;

// El pulso del corazón: un latido constante que se oye y se ve.
// Golpear o esquivar justo en el pulso hace más efecto; fuera del pulso también
// funciona. Los enemigos también lo siguen: embisten en un latido, así que
// escuchar el corazón sirve para saber cuándo esquivar.
// Va en el Player.
public class PulseClock : MonoBehaviour
{
    [SerializeField] private float period = 0.8f;       // Segundos entre latidos
    [SerializeField] private float window = 0.13f;      // Margen antes y después del latido que cuenta como "en el pulso"
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

    private float time;

    // Se dispara en cada latido
    public event Action Beat;

    // 0 = justo en el latido, 0.5 = a medio camino, casi 1 = a punto de latir
    public float Phase => time / period;
    public bool OnBeat => IsOnBeat(time, period, window);
    public float Window01 => window / period;

    public static bool IsOnBeat(float time, float period, float window)
    {
        float t = Mathf.Repeat(time, period);
        return Mathf.Min(t, period - t) <= window;
    }

    // Usa el tiempo del juego: en pausa se detiene y a cámara lenta late más despacio
    void Update()
    {
        time += Time.deltaTime;
        if (time < period) return;

        time = Mathf.Repeat(time, period);
        ActionSounds.Play(ActionSounds.Heart, volume);
        Beat?.Invoke();
    }
}

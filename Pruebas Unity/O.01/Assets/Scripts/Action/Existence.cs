using System;
using UnityEngine;

// En ONEIRO no hay salud: hay existencia. Con poca casi no se te ve; con mucha
// pegas más fuerte, pero los enemigos te descubren desde más lejos.
// Si llega a cero, nunca llegaste a existir y empieza la siguiente iteración.
// Va en el Player.
public class Existence : MonoBehaviour
{
    private const int FirstLetter = 'q' - 'a'; // El protagonista empieza siendo exp 1.3.q

    [SerializeField] private float max = 100f;
    [SerializeField] private float start = 40f;
    [SerializeField] private float strongFrom = 70f;        // Desde aquí cada golpe arranca una espina más
    [SerializeField] private float invulnerableTime = 0.8f; // Tras un golpe

    private ActionMovement movement;
    private float invulnerableUntil;
    private static int lost;

    public float Value { get; private set; }
    public float Normalized => Value / max;
    public float StrongFrom01 => strongFrom / max;
    public bool IsStrong => Value >= strongFrom;

    public event Action<Vector3> Hurt; // Desde dónde vino el golpe
    public event Action Faded;

    // "1.3.q", "1.3.r"... y si pasa de la z, "1.4.a"
    public static string IterationName
    {
        get
        {
            int index = FirstLetter + lost;
            return $"1.{3 + index / 26}.{(char)('a' + index % 26)}";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => lost = 0;

    void Awake()
    {
        Value = start;
        movement = GetComponent<ActionMovement>();
    }

    public void Gain(float amount) => Value = Mathf.Min(max, Value + amount);

    // Devuelve si el golpe llegó. Parpadear a tiempo lo esquiva y frena el tiempo un instante.
    public bool TakeHit(float amount, Vector3 from)
    {
        if (movement != null && movement.IsBlinking)
        {
            SlowMoment.Begin(0.7f);
            return false;
        }
        if (Time.time < invulnerableUntil) return false;

        invulnerableUntil = Time.time + invulnerableTime;
        Value = Mathf.Max(0f, Value - amount);
        ActionSounds.Play(ActionSounds.Hurt, 0.8f);
        Hurt?.Invoke(from);
        if (Value <= 0f)
        {
            lost++;
            Faded?.Invoke();
        }
        return true;
    }

    // Empieza la siguiente iteración
    public void Restart()
    {
        Value = start;
        invulnerableUntil = Time.time + 2f;
    }
}

using System.Collections.Generic;
using UnityEngine;

// Lo que sobrevive a la muerte: el experimento sigue. Cada muerte es una nueva
// iteración (exp 1.3.q → 1.3.r → ...), y si mueres en un encuentro, esa versión
// fallida queda fusionada con tu cuerpo anterior (hasta MaxFusion veces).
// Por ahora dura mientras el juego esté abierto; más adelante irá en la partida guardada.
public static class ExperimentState
{
    public const int MaxFusion = 4;
    private const int FirstLetter = 'q' - 'a'; // El protagonista empieza siendo exp 1.3.q

    private static readonly Dictionary<string, int> fusions = new Dictionary<string, int>();

    public static int Deaths { get; private set; }

    // "1.3.q", "1.3.r", ... y si pasa de la z, "1.4.a"
    public static string IterationName
    {
        get
        {
            int index = FirstLetter + Deaths;
            return $"1.{3 + index / 26}.{(char)('a' + index % 26)}";
        }
    }

    public static void RegisterDeath()
    {
        Deaths++;
    }

    public static int GetFusion(string encounterId)
    {
        return fusions.TryGetValue(encounterId, out int level) ? level : 0;
    }

    // Moriste en este encuentro: tu cuerpo se queda con esa versión fallida
    public static int RegisterFusion(string encounterId)
    {
        int level = Mathf.Min(MaxFusion, GetFusion(encounterId) + 1);
        fusions[encounterId] = level;
        return level;
    }

    // Al empezar a jugar desde el editor, el experimento empieza de cero
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        fusions.Clear();
        Deaths = 0;
    }
}

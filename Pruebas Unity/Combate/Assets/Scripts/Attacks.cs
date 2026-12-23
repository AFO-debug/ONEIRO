using System.Collections.Generic;

public enum Weapon { Scissors, Hammer, WateringCan }

// Qué le hace el golpe al enemigo
public enum HitKind { Light, Heavy, Launch, Slam }

public class Hit
{
    public float Time;       // Segundos desde que empieza el movimiento
    public float Damage;
    public float Reach;      // Metros. En los de tipo Slam, radio del impacto
    public float HalfAngle;  // Grados a cada lado. 180 = todo alrededor
    public HitKind Kind;
}

public class Attack
{
    public string Clip;      // Nombre del movimiento en Sujeto.fbx
    public string Title;     // Lo que se lee en pantalla
    public Weapon Weapon;
    public Hit[] Hits;
    public float Chain;      // Desde cuándo puede salir el siguiente golpe
    public float End;        // Desde cuándo se puede volver a caminar
    public float Lunge;      // Cuánto avanza
    public float LungeFrom, LungeTo;
    public string Light;     // Qué sigue con clic izquierdo (null = aquí termina el combo)
    public string Heavy;     // Qué sigue con clic derecho
}

// Todos los golpes y cómo se encadenan. Para cambiar daño, alcance o combos, este es el lugar.
// Los tiempos van en cuadros de animación (30 por segundo), iguales a los de Arte/Combate/scripts/clips.py.
//
// Cada golpe empieza con la pose y el impulso que trae el anterior en su cuadro "encadena" (el desde= de clips.py):
//   izq izq izq izq   tajo, revés, tijeretazo, remolino
//   der der der       mazazo, vuelta, campanazo
//   izq der           el martillo sube desde donde quedó la tijera y lanza al enemigo por el aire
//   izq izq der       molino de martillo, dos vueltas
//   izq izq izq der   salto y caída con el martillo
//   der izq           tres estocadas
//   der der izq       zarpazo largo
public static class Attacks
{
    public const string FirstLight = "Tijera1";
    public const string FirstHeavy = "Martillo1";

    private const float Fps = 30f;

    public static readonly Dictionary<string, Attack> All = new Dictionary<string, Attack>();

    static Attacks()
    {
        //  movimiento   nombre          arma             encadena fin  avance desde hasta  izquierdo    derecho
        Add("Tijera1", "Tajo", Weapon.Scissors, 12, 21, 0.9f, 4, 9, "Tijera2", "Elevar",
            H(8, 10, 2.4f, 80));
        Add("Tijera2", "Revés", Weapon.Scissors, 11, 20, 0.9f, 3, 8, "Tijera3", "Molino",
            H(7, 10, 2.4f, 80));
        Add("Tijera3", "Tijeretazo", Weapon.Scissors, 15, 24, 1.1f, 6, 11, "Tijera4", "Caida",
            H(10, 7, 2.6f, 40), H(12, 15, 2.6f, 40));
        Add("Tijera4", "Remolino", Weapon.Scissors, 20, 28, 0.8f, 4, 12, null, null,
            H(8, 12, 2.6f, 180), H(13, 18, 2.7f, 180, HitKind.Heavy));
        Add("Estocadas", "Estocadas", Weapon.Scissors, 19, 25, 1.4f, 5, 16, "Tijera4", "Caida",
            H(8, 8, 2.8f, 35), H(12, 8, 2.8f, 35), H(16, 12, 2.8f, 35));
        Add("Zarpazo", "Zarpazo", Weapon.Scissors, 14, 25, 3.6f, 5, 10, "Tijera2", "Elevar",
            H(9, 22, 2.7f, 95));

        Add("Martillo1", "Mazazo", Weapon.Hammer, 18, 29, 1.0f, 7, 14, "Estocadas", "Martillo2",
            H(13, 22, 3.0f, 85, HitKind.Heavy));
        Add("Martillo2", "Vuelta", Weapon.Hammer, 20, 30, 1.0f, 5, 15, "Zarpazo", "Martillo3",
            H(10, 14, 3.0f, 180), H(15, 18, 3.0f, 100, HitKind.Heavy));
        Add("Martillo3", "Campanazo", Weapon.Hammer, 28, 36, 0.9f, 9, 16, null, null,
            H(17, 38, 3.0f, 180, HitKind.Slam));
        Add("Elevar", "Campana al cielo", Weapon.Hammer, 17, 27, 0.9f, 5, 11, "Tijera3", "Martillo3",
            H(11, 18, 2.9f, 75, HitKind.Launch));
        Add("Molino", "Molino", Weapon.Hammer, 29, 38, 2.0f, 7, 24, "Estocadas", "Elevar",
            H(10, 11, 3.1f, 180), H(14, 11, 3.1f, 180), H(19, 11, 3.1f, 180), H(24, 16, 3.2f, 180, HitKind.Heavy));
        Add("Caida", "La iglesia se cae", Weapon.Hammer, 32, 42, 2.4f, 8, 20, null, null,
            H(21, 48, 3.8f, 180, HitKind.Slam));
    }

    private static Hit H(float frame, float damage, float reach, float halfAngle, HitKind kind = HitKind.Light)
    {
        return new Hit { Time = frame / Fps, Damage = damage, Reach = reach, HalfAngle = halfAngle, Kind = kind };
    }

    private static void Add(string clip, string title, Weapon weapon, float chain, float end, float lunge, float from, float to,
        string light, string heavy, params Hit[] hits)
    {
        All.Add(clip, new Attack
        {
            Clip = clip, Title = title, Weapon = weapon, Hits = hits,
            Chain = chain / Fps, End = end / Fps,
            Lunge = lunge, LungeFrom = from / Fps, LungeTo = to / Fps,
            Light = light, Heavy = heavy
        });
    }
}

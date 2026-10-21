using UnityEngine;

// Base de los minijuegos de encuentro. Cada emoción tiene el suyo.
// El encuentro (EncounterView) se ocupa de lo común: textos, barras, el fondo,
// ganar y perder. El minijuego solo decide cuánto se calma la versión fallida
// (Progress) y cuánto te inunda su emoción (Flood), y dibuja su propia arena.
public abstract class EncounterGame
{
    public const float ArenaWidth = 760f;
    public const float ArenaHeight = 330f;

    protected EncounterView Host { get; private set; }
    protected int Fusion { get; private set; }

    // 0 = normal, 1 = máximo castigo (4 versiones tuyas fusionadas)
    protected float Difficulty => Fusion / (float)ExperimentState.MaxFusion;

    public float Progress { get; protected set; } // 0..1: cuánto se calmó
    public float Flood { get; private set; }      // 0..1: cuánto te inundó su emoción
    public float FocusEnergy { get; private set; }
    public float FocusMax { get; private set; }
    public bool Focusing { get; private set; }

    public abstract string Hint { get; }

    public void Setup(EncounterView host, int fusion)
    {
        Host = host;
        Fusion = fusion;
        Progress = 0f;
        Flood = 0f;
        FocusMax = Mathf.Lerp(3f, 1.5f, Difficulty);
        FocusEnergy = FocusMax;
        Begin();
    }

    public void Tick(float dt)
    {
        // Enfocar (F): cada minijuego le da su propio efecto
        Focusing = Input.GetKey(KeyCode.F) && FocusEnergy > 0f;
        FocusEnergy = Focusing ? FocusEnergy - dt : Mathf.Min(FocusMax, FocusEnergy + dt * 0.5f);
        Step(dt);
    }

    public virtual void End() { }

    protected abstract void Begin();
    protected abstract void Step(float dt);

    // Dibuja la arena en coordenadas locales (0..ArenaWidth, 0..ArenaHeight)
    public abstract void Draw(float time);

    // Los errores pesan más con cada fusión; los aciertos, un poco menos
    protected void AddFlood(float amount)
    {
        Flood = Mathf.Clamp01(Flood + amount * Mathf.Lerp(1f, 1.6f, Difficulty));
    }

    protected void AddProgress(float amount)
    {
        Progress = Mathf.Clamp01(Progress + amount * Mathf.Lerp(1f, 0.8f, Difficulty));
    }
}

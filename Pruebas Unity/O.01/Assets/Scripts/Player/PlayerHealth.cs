using UnityEngine;

// Barra de vida del jugador, destello al recibir daño y muerte.
// Junto a la barra late un corazón que va más rápido cuanto menos vida queda.
// Va en el Player (GameBootstrap lo añade solo).
[RequireComponent(typeof(Health))]
public class PlayerHealth : MonoBehaviour
{
    private static readonly Color HealthColor = new Color(0.86f, 0.55f, 0.62f);   // Rosa pálido
    private static readonly Color LowHealthColor = new Color(0.75f, 0.18f, 0.25f); // Rojo oscuro
    private const float GhostDelay = 0.5f;

    private Health health;
    private float ghostHealth;   // Parte blanca que baja con retraso tras un golpe
    private float ghostWaitUntil;
    private float flash;         // Destello rojo en los bordes al recibir daño
    private float heartPhase;

    void Awake()
    {
        health = GetComponent<Health>();
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        ghostHealth = health.Current;
    }

    void OnDestroy()
    {
        health.Damaged -= OnDamaged;
        health.Died -= OnDied;
    }

    private void OnDamaged(float amount, Vector3 source)
    {
        flash = 1f;
        ghostWaitUntil = Time.unscaledTime + GhostDelay;
    }

    private void OnDied()
    {
        DeathScreen.Trigger();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        flash = Mathf.MoveTowards(flash, 0f, dt * 2f);

        if (Time.unscaledTime >= ghostWaitUntil)
        {
            ghostHealth = Mathf.MoveTowards(ghostHealth, health.Current, health.Max * 0.6f * dt);
        }
        if (ghostHealth < health.Current) ghostHealth = health.Current;

        // De 1 latido por segundo con vida llena a 2.5 con poca vida
        heartPhase += dt * Mathf.Lerp(2.5f, 1f, health.Normalized);
    }

    void OnGUI()
    {
        if (Modal.IsOpen) return;

        if (flash > 0f)
        {
            HudTextures.DrawFullScreen(HudTextures.Vignette, new Color(LowHealthColor.r, LowHealthColor.g, LowHealthColor.b, 0.9f * flash));
        }

        GameHUD.BeginScaledGUI();

        // Corazón: un cuadrado rosa que late (dos pulsos seguidos, como un latido real)
        float beat = HeartbeatPulse(heartPhase % 1f);
        float heartSize = 14f + beat * 6f;
        Vector2 heartCenter = new Vector2(52f, 46f);
        Color fill = Color.Lerp(LowHealthColor, HealthColor, health.Normalized);
        HudTextures.DrawRect(new Rect(heartCenter.x - heartSize / 2f, heartCenter.y - heartSize / 2f, heartSize, heartSize),
            new Color(fill.r, fill.g, fill.b, 0.6f + beat * 0.4f));

        // Barra
        Rect back = new Rect(76f, 42f, 240f, 8f);
        HudTextures.DrawRect(new Rect(back.x - 2f, back.y - 2f, back.width + 4f, back.height + 4f), new Color(0f, 0f, 0f, 0.6f));
        HudTextures.DrawRect(new Rect(back.x, back.y, back.width * (ghostHealth / health.Max), back.height), new Color(1f, 1f, 1f, 0.7f));
        HudTextures.DrawRect(new Rect(back.x, back.y, back.width * health.Normalized, back.height), fill);
    }

    private static float HeartbeatPulse(float t)
    {
        float first = Mathf.Exp(-Mathf.Pow((t - 0.1f) / 0.05f, 2f));
        float second = Mathf.Exp(-Mathf.Pow((t - 0.3f) / 0.06f, 2f)) * 0.6f;
        return first + second;
    }
}

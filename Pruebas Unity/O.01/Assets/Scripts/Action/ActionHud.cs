using UnityEngine;

// Pantalla de la acción: existencia, el pulso (dos marcas que se juntan en cada
// latido), el aviso de rematar o acompañar y los controles (H los oculta).
// Va en el Player.
[RequireComponent(typeof(Existence), typeof(PulseClock), typeof(ThornCombo))]
public class ActionHud : MonoBehaviour
{
    private const float FlashTime = 0.35f;
    private static readonly Color Rose = new Color(0.95f, 0.55f, 0.68f);

    [SerializeField] private KeyCode helpKey = KeyCode.H;

    private Existence existence;
    private PulseClock pulse;
    private ThornCombo combo;
    private bool showHelp = true;
    private float hurtFlash;
    private GUIStyle labelStyle, promptStyle;

    void Awake()
    {
        existence = GetComponent<Existence>();
        pulse = GetComponent<PulseClock>();
        combo = GetComponent<ThornCombo>();
        existence.Hurt += OnHurt;
    }

    void OnDestroy()
    {
        if (existence != null) existence.Hurt -= OnHurt;
    }

    private void OnHurt(Vector3 from) => hurtFlash = 1f;

    void Update()
    {
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.unscaledDeltaTime * 2f);
        if (Input.GetKeyDown(helpKey)) showHelp = !showHelp;
    }

    void OnGUI()
    {
        if (Modal.IsOpen || Time.timeScale <= 0f) return;
        EnsureStyles();

        if (hurtFlash > 0f) HudTextures.DrawFullScreen(HudTextures.Vignette, new Color(0.7f, 0.1f, 0.2f, 0.8f * hurtFlash));

        Vector2 screen = GameHUD.BeginScaledGUI();
        DrawExistence(screen);
        DrawPulse(screen);
        DrawExposedPrompt(screen);
        if (showHelp)
        {
            GameHUD.ShadowLabel(new Rect(30f, 24f, 420f, 170f),
                "WASD  correr\nEspacio  saltar\nShift  Parpadeo\nClic  golpear (en el pulso pega más)\nF  enfocar: frena a los enemigos\nH  ocultar esta ayuda", labelStyle);
        }
    }

    // Encima de la barra de concentración. La marca indica desde dónde pegas más fuerte.
    private void DrawExistence(Vector2 screen)
    {
        Rect back = new Rect(40f, screen.y - 78f, 220f, 12f);
        GameHUD.ShadowLabel(new Rect(back.x, back.y - 24f, 220f, 22f), "existencia", labelStyle);
        HudTextures.DrawRect(back, new Color(0f, 0f, 0f, 0.6f));
        HudTextures.DrawRect(new Rect(back.x, back.y, back.width * existence.Normalized, back.height),
            existence.IsStrong ? Rose : GameHUD.BoneWhite);
        HudTextures.DrawRect(new Rect(back.x + back.width * existence.StrongFrom01, back.y - 3f, 2f, back.height + 6f), Rose);
    }

    private void DrawPulse(Vector2 screen)
    {
        const float halfWidth = 110f;
        float x = screen.x / 2f, y = screen.y - 26f;

        // Zona que cuenta como "en el pulso"
        float zone = halfWidth * pulse.Window01;
        HudTextures.DrawRect(new Rect(x - zone, y - 7f, zone * 2f, 14f), new Color(Rose.r, Rose.g, Rose.b, pulse.OnBeat ? 0.75f : 0.25f));

        // Las marcas llegan al centro justo en el latido
        float offset = halfWidth * (1f - pulse.Phase);
        HudTextures.DrawRect(new Rect(x - offset - 1.5f, y - 9f, 3f, 18f), GameHUD.BoneWhite);
        HudTextures.DrawRect(new Rect(x + offset - 1.5f, y - 9f, 3f, 18f), GameHUD.BoneWhite);

        // Destello al golpear: rosa si fue en el pulso
        float flash = 1f - (Time.unscaledTime - combo.LastAttackTime) / FlashTime;
        if (flash > 0f)
        {
            Color c = combo.LastAttackOnBeat ? Rose : GameHUD.PaleBlue;
            HudTextures.DrawRect(new Rect(x - halfWidth, y + 11f, halfWidth * 2f, 3f), new Color(c.r, c.g, c.b, flash));
        }
    }

    private void DrawExposedPrompt(Vector2 screen)
    {
        ThornGuardian guardian = ThornGuardian.NearestExposed(transform.position, 2.6f);
        if (guardian == null) return;

        GameHUD.ShadowLabel(new Rect(0f, screen.y - 185f, screen.x, 30f), "[Clic] Rematar        [Mantener E] Acompañar", promptStyle);
        if (guardian.Accompanied01 <= 0f) return;
        Rect back = new Rect(screen.x / 2f - 90f, screen.y - 150f, 180f, 6f);
        HudTextures.DrawRect(back, new Color(0f, 0f, 0f, 0.6f));
        HudTextures.DrawRect(new Rect(back.x, back.y, back.width * guardian.Accompanied01, back.height), Rose);
    }

    private void EnsureStyles()
    {
        if (labelStyle != null) return;
        labelStyle = new GUIStyle { fontSize = 16 };
        labelStyle.normal.textColor = GameHUD.BoneWhite;
        promptStyle = new GUIStyle { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        promptStyle.normal.textColor = GameHUD.PaleBlue;
    }
}

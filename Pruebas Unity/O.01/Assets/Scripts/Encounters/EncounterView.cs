using UnityEngine;

// Encuentro con una versión fallida de ti. Cada emoción se juega con su propio
// minijuego (Games/), y esta pantalla se ocupa de lo común: lo que dice, lo que
// susurran tus versiones anteriores, la barra de calma, la inundación de su
// emoción, ganar (descansa y te deja un latido) y perder (te conviertes en ella).
// Lo abre EncounterCreature y se crea solo.
public class EncounterView : MonoBehaviour
{
    private const float ArenaTop = 165f;
    private const float IntroTime = 2.4f;
    private const float WonTime = 2.5f;
    private const float LostTime = 2.2f;
    private const float TypeSpeed = 40f; // Letras por segundo

    public enum EyeState { Hidden, Sockets, Glowing }

    private static readonly Color HeartGlow = new Color(0.86f, 0.55f, 0.62f);

    private enum State { Intro, Playing, Won, Lost }

    private static EncounterView instance;

    private EncounterCreature creature;
    private EncounterGame game;
    private State state;
    private float stateTime;
    private float previousTimeScale;
    private int fusion;
    private int lineIndex;
    private string line = "";
    private float lineStart;
    private float shake;

    private AudioSource effects;
    private AudioSource heartLoop;

    private GUIStyle lineStyle, nameStyle, hintStyle, bigStyle, labelStyle, echoStyle;

    public static bool IsOpen => instance != null && instance.creature != null;

    // Para los minijuegos
    public Vector2 MouseInArena { get; private set; }
    public AudioClip ThumpClip { get; private set; }
    public AudioClip ScareClip { get; private set; }
    public AudioClip WindClip { get; private set; }
    public Color RoseColor => creature.RoseColor;
    public int Fusion => fusion; // Cuántas versiones tuyas se fusionaron con ella

    public static void Open(EncounterCreature creature)
    {
        if (instance == null) instance = new GameObject("EncounterView").AddComponent<EncounterView>();
        instance.Show(creature);
    }

    void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        heartLoop = gameObject.AddComponent<AudioSource>();
        heartLoop.playOnAwake = false;
        heartLoop.loop = true;

        ThumpClip = CreateThumpClip(0.45f);
        ScareClip = CreateScareClip();
        WindClip = CreateWindClip();
        heartLoop.clip = CreateThumpClip(1f); // Un latido por segundo, en bucle
    }

    // ---------- Abrir / cerrar ----------

    private void Show(EncounterCreature newCreature)
    {
        creature = newCreature;
        fusion = creature.FusionLevel;
        game = CreateGame(creature.EmotionType);
        game.Setup(this, fusion);
        lineIndex = 0;
        shake = 0f;
        SetLine(creature.IntroText);
        SetState(State.Intro);

        enabled = true;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private static EncounterGame CreateGame(EncounterCreature.Emotion emotion)
    {
        switch (emotion)
        {
            case EncounterCreature.Emotion.Sadness: return new SadnessGame();
            case EncounterCreature.Emotion.Anger: return new AngerGame();
            case EncounterCreature.Emotion.Attachment: return new AttachmentGame();
            default: return new FearGame();
        }
    }

    private void Close()
    {
        game.End();
        StopHeartLoop();
        enabled = false;
        creature = null;
        Time.timeScale = previousTimeScale;
        Modal.Pop();
    }

    private void SetState(State newState)
    {
        state = newState;
        stateTime = 0f;
    }

    private void SetLine(string text)
    {
        line = text ?? "";
        lineStart = Time.unscaledTime;
    }

    // ---------- Herramientas para los minijuegos ----------

    public void Play(AudioClip clip, float volume = 0.8f)
    {
        effects.PlayOneShot(clip, volume);
    }

    public void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    // Latido continuo que suena más fuerte y hacia un lado según dónde está ella
    public void SetHeartLoop(float volume, float pan)
    {
        if (!heartLoop.isPlaying) heartLoop.Play();
        heartLoop.volume = volume;
        heartLoop.panStereo = pan;
    }

    public void StopHeartLoop()
    {
        heartLoop.Stop();
    }

    // ---------- Bucle ----------

    private static Rect ArenaRect
    {
        get
        {
            float scale = Screen.height / GameHUD.ReferenceHeight;
            float width = Screen.width / scale;
            return new Rect((width - EncounterGame.ArenaWidth) / 2f, ArenaTop, EncounterGame.ArenaWidth, EncounterGame.ArenaHeight);
        }
    }

    void Update()
    {
        if (creature == null) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
        stateTime += dt;
        shake = Mathf.Max(0f, shake - dt);

        // El ratón en coordenadas de la arena (para arrastrar, apuntar...)
        float scale = Screen.height / GameHUD.ReferenceHeight;
        Vector2 mouse = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
        MouseInArena = mouse - ArenaRect.position;

        switch (state)
        {
            case State.Intro:
                if (stateTime >= IntroTime) SetState(State.Playing);
                break;

            case State.Playing:
                game.Tick(dt);
                UpdateLines();
                if (game.Progress >= 1f)
                {
                    game.End();
                    StopHeartLoop();
                    SetLine(creature.ResolvedLine);
                    SetState(State.Won);
                }
                else if (game.Flood >= 1f)
                {
                    game.End();
                    StopHeartLoop();
                    SetLine(creature.LostLine);
                    SetState(State.Lost);
                }
                break;

            case State.Won:
                if (stateTime > WonTime && Input.GetButtonDown("Interact"))
                {
                    EncounterCreature resolved = creature;
                    Close();
                    resolved.Resolve();
                }
                break;

            case State.Lost:
                if (stateTime >= LostTime)
                {
                    EncounterCreature absorber = creature;
                    Close();
                    absorber.AbsorbPlayer(); // Tu cuerpo se queda con ella
                    DeathScreen.Trigger();
                }
                break;
        }
    }

    // Lo que dice cambia a medida que se calma
    private void UpdateLines()
    {
        string[] lines = creature.Lines;
        if (lines.Length == 0) return;

        int expected = Mathf.Min(lines.Length - 1, Mathf.FloorToInt(game.Progress * lines.Length));
        if (expected >= lineIndex)
        {
            SetLine(lines[expected]);
            lineIndex = expected + 1;
        }
    }

    // ---------- Dibujo ----------

    void OnGUI()
    {
        if (creature == null) return;

        EnsureStyles();
        GUI.depth = -40;
        Vector2 screen = GameHUD.BeginScaledGUI();
        float time = Time.unscaledTime;

        float fadeIn = state == State.Intro ? Mathf.Clamp01(stateTime / 0.5f) : 1f;
        HudTextures.DrawRect(new Rect(0f, 0f, screen.x, screen.y), new Color(0.04f, 0.04f, 0.07f, 0.97f * fadeIn));

        // Lo que dice, letra por letra
        int visible = Mathf.Clamp(Mathf.FloorToInt((time - lineStart) * TypeSpeed), 0, line.Length);
        GameHUD.ShadowLabel(new Rect(screen.x * 0.15f, 45f, screen.x * 0.7f, 60f), line.Substring(0, visible), lineStyle);

        // Tus versiones anteriores susurran con tu voz
        if (fusion > 0 && state == State.Playing && creature.FusedEchoes.Length > 0)
        {
            string echo = creature.FusedEchoes[(lineIndex + fusion) % creature.FusedEchoes.Length];
            float whisper = 0.45f + 0.25f * Mathf.Sin(time * 2f);
            GameHUD.ShadowLabel(new Rect(screen.x * 0.15f, 105f, screen.x * 0.7f, 30f), $"— tu voz: {echo}", echoStyle, whisper);
        }

        // La arena del minijuego, que tiembla con los golpes
        Rect arena = ArenaRect;
        if (shake > 0f) arena.position += new Vector2(Random.Range(-5f, 5f), Random.Range(-5f, 5f)) * Mathf.Clamp01(shake / 0.3f);
        HudTextures.DrawRect(new Rect(arena.x - 2f, arena.y - 2f, arena.width + 4f, arena.height + 4f), new Color(0.6f, 0.6f, 0.68f, 0.5f));
        GUI.BeginGroup(arena);
        game.Draw(time);
        GUI.EndGroup();

        string title = fusion > 0 ? $"{creature.CreatureName} + {fusion} de tus muertes" : creature.CreatureName;
        GUI.Label(new Rect(arena.x, arena.yMax + 6f, arena.width, 22f), title, nameStyle);

        DrawMeters(arena);
        DrawFlood(time);
        DrawTexts(screen);
    }

    private void DrawMeters(Rect arena)
    {
        Rect calmBar = new Rect(arena.x, arena.yMax + 50f, 240f, 6f);
        GUI.Label(new Rect(calmBar.x, calmBar.y - 20f, 240f, 20f), "calma", labelStyle);
        HudTextures.DrawRect(calmBar, new Color(0f, 0f, 0f, 0.6f));
        HudTextures.DrawRect(new Rect(calmBar.x, calmBar.y, calmBar.width * game.Progress, calmBar.height), HeartGlow);

        Rect focusBar = new Rect(arena.xMax - 240f, arena.yMax + 50f, 240f, 6f);
        GUI.Label(new Rect(focusBar.x, focusBar.y - 20f, 240f, 20f), "concentración", labelStyle);
        HudTextures.DrawRect(focusBar, new Color(0f, 0f, 0f, 0.6f));
        HudTextures.DrawRect(new Rect(focusBar.x, focusBar.y, focusBar.width * game.FocusEnergy / game.FocusMax, focusBar.height), GameHUD.PaleBlue);
    }

    // Su emoción te inunda: los bordes se llenan de su color
    private void DrawFlood(float time)
    {
        float amount = state == State.Lost ? 1f : game.Flood;
        if (amount <= 0f) return;

        Color color = creature.FloodColor;
        GUI.matrix = Matrix4x4.identity;
        HudTextures.DrawFullScreen(HudTextures.Vignette, new Color(color.r, color.g, color.b, Mathf.Clamp01(amount * 1.2f)));
        if (amount > 0.6f)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(time * 3f);
            HudTextures.DrawRect(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(color.r, color.g, color.b, (amount - 0.6f) * 1.5f * (0.7f + 0.3f * wave)));
        }
        GameHUD.BeginScaledGUI();
    }

    private void DrawTexts(Vector2 screen)
    {
        switch (state)
        {
            case State.Intro:
            case State.Playing:
                GameHUD.ShadowLabel(new Rect(0f, screen.y - 34f, screen.x, 24f), $"{game.Hint}        F  enfocar", hintStyle);
                break;

            case State.Won:
                if (stateTime > WonTime) GameHUD.ShadowLabel(new Rect(0f, screen.y - 34f, screen.x, 24f), "E  continuar", hintStyle);
                break;

            case State.Lost:
                GameHUD.ShadowLabel(new Rect(0f, screen.y / 2f - 20f, screen.x, 40f), creature.LostLine, bigStyle,
                    Mathf.Clamp01(stateTime / 0.8f));
                break;
        }
    }

    // ---------- Dibujo compartido ----------

    // Una figura en pixel art, la misma que se ve en el mundo 3D (PixelSpriteFactory).
    // "feet" es el punto entre los pies; "scale" 1 mide unos 190 px de alto.
    // Opcional: pose de la emoción, cuerpos fusionados y cuadro de animación.
    public static void DrawFigure(Vector2 feet, float scale, bool facingRight, EyeState eyes, float chestGlow,
        int roses, Color roseColor, float alpha = 1f, int fused = 0, bool kneeling = false, bool armsForward = false,
        bool thorns = false, int frame = -1)
    {
        PixelFigure figure = new PixelFigure
        {
            RoseColor = roseColor,
            Roses = Mathf.Clamp(roses, 0, 16),
            HeartGlow = chestGlow > 0f ? Mathf.Clamp01(chestGlow * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f))) : 0f,
            GlowingEyes = eyes == EyeState.Glowing,
            HideEyes = eyes == EyeState.Hidden,
            Kneeling = kneeling,
            ArmsForward = armsForward,
            Thorns = thorns,
            Fused = Mathf.Clamp(fused, 0, ExperimentState.MaxFusion),
        };

        // Quieta respira; si se pasa un cuadro, camina
        int shownFrame = frame >= 0 ? frame % 4 : 4 + Mathf.FloorToInt(Time.unscaledTime / 0.8f) % 2;
        PixelSpriteFactory.Facing facing = facingRight ? PixelSpriteFactory.Facing.Right : PixelSpriteFactory.Facing.Left;
        Texture2D texture = PixelSpriteFactory.GetTexture(figure, facing, shownFrame);

        float pixel = 3.75f * scale;
        float size = PixelSpriteFactory.Size * pixel;
        Rect rect = new Rect(feet.x - size / 2f, feet.y + PixelSpriteFactory.FeetY * pixel - size, size, size);

        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(rect, texture);
        GUI.color = previous;
    }

    // Número pseudoaleatorio fijo entre 0 y 1 para cada índice
    public static float Hash(int i)
    {
        float v = Mathf.Sin(i * 127.1f + 311.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    // Línea gruesa entre dos puntos (IMGUI no tiene líneas: se dibuja un rectángulo girado)
    public static void DrawLine(Vector2 a, Vector2 b, float width, Color color)
    {
        Matrix4x4 previous = GUI.matrix;
        Vector2 d = b - a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        HudTextures.DrawRect(new Rect(a.x, a.y - width / 2f, d.magnitude, width), color);
        GUI.matrix = previous;
    }

    private void EnsureStyles()
    {
        if (lineStyle != null) return;

        lineStyle = new GUIStyle { fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        lineStyle.normal.textColor = GameHUD.BoneWhite;
        nameStyle = new GUIStyle { fontSize = 15, fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperCenter };
        nameStyle.normal.textColor = new Color(0.55f, 0.57f, 0.65f);
        hintStyle = new GUIStyle { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = GameHUD.PaleBlue;
        bigStyle = new GUIStyle { fontSize = 28, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        bigStyle.normal.textColor = GameHUD.BoneWhite;
        labelStyle = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Italic };
        labelStyle.normal.textColor = new Color(0.55f, 0.57f, 0.65f);
        echoStyle = new GUIStyle { fontSize = 18, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
        echoStyle.normal.textColor = HeartGlow;
    }

    // ---------- Sonidos generados por código ----------

    // "Lub-dub": dos golpes graves; "length" fija cada cuánto se repite en bucle
    private static AudioClip CreateThumpClip(float length)
    {
        const int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * length);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float lub = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 18f);
            float t2 = t - 0.16f;
            float dub = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 65f * t2) * Mathf.Exp(-t2 * 22f) * 0.7f : 0f;
            data[i] = (lub + dub) * 0.9f;
        }
        AudioClip clip = AudioClip.Create("Latido", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Sobresalto: un golpe de ruido áspero
    private static AudioClip CreateScareClip()
    {
        const int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * 0.35f);
        float[] data = new float[samples];
        System.Random random = new System.Random(9);
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            float screech = Mathf.Sin(2f * Mathf.PI * 880f * t + Mathf.Sin(2f * Mathf.PI * 37f * t) * 4f);
            data[i] = (noise * 0.6f + screech * 0.3f) * Mathf.Exp(-t * 9f);
        }
        AudioClip clip = AudioClip.Create("Sobresalto", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Ráfaga de viento: ruido suave que sube y baja
    private static AudioClip CreateWindClip()
    {
        const int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * 0.7f);
        float[] data = new float[samples];
        System.Random random = new System.Random(4);
        float smooth = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            smooth = Mathf.Lerp(smooth, noise, 0.08f); // Filtro simple: menos agudo
            data[i] = smooth * Mathf.Sin(Mathf.PI * t) * 1.6f;
        }
        AudioClip clip = AudioClip.Create("Viento", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

using UnityEngine;

// Pantalla del puzzle "Las cinco estaciones". La abre SeasonsAltar y se crea sola.
// Muestra cinco macetas en 3D sobre cinco pedestales (I a V) junto a una ventana.
// A/D: elegir hueco · E: tomar / dejar (intercambia) · Enter: ofrecer · Esc: salir
public class SeasonsPuzzleView : MonoBehaviour
{
    private const int StageLayer = 29; // Capa libre, solo la ve la cámara de este puzzle
    private const float SlotSpacing = 0.8f;
    private const float PlinthHeight = 0.4f;
    private static readonly Vector3 StagePosition = new Vector3(0f, -3000f, 0f);
    private static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };

    // Lo que se lee de cada planta: la única pista de qué etapa representa
    private static readonly string[] Descriptions =
    {
        "Una flor que da la espalda a la ventana. Su capullo sigue cerrado.",
        "Un rosal cubierto de espinas enormes. Sus pétalos están chamuscados.",
        "Una flor encerrada en una jaula. Ofrece un pétalo entre los barrotes.",
        "Una flor doblada hasta tocar la tierra. Ya no puede sostenerse.",
        "Una flor pequeña, abierta, mirando hacia la ventana.",
    };

    private static readonly Color WiltColor = new Color(0.32f, 0.28f, 0.24f);

    private enum State { Arranging, Wilting, Blooming, Bloomed }

    private static SeasonsPuzzleView instance;

    private Transform stage;
    private Camera stageCamera;
    private readonly Transform[] pots = new Transform[5];   // Indexadas por etapa
    private readonly Transform[] plants = new Transform[5];
    private Renderer[][] plantRenderers = new Renderer[5][];
    private Color[][] originalColors = new Color[5][];
    private MaterialPropertyBlock block;
    private Transform roseBud;
    private Transform rosePetals;
    private Vector3 budScale;
    private Light roseLight;

    private SeasonsAltar altar;
    private PlayerInteractor player;
    private bool isOpen;
    private int openedFrame;
    private float previousTimeScale;
    private int cursor;
    private int heldSlot = -1;
    private State state;
    private float stateTime;
    private string feedback;
    private float feedbackUntil;

    private GUIStyle inscriptionStyle, numeralStyle, selectedNumeralStyle, descriptionStyle, feedbackStyle, hintStyle;

    public static bool IsOpen => instance != null && instance.isOpen;

    public static void Open(SeasonsAltar altar, PlayerInteractor player)
    {
        if (instance == null) instance = new GameObject("SeasonsPuzzleView").AddComponent<SeasonsPuzzleView>();
        instance.Show(altar, player);
    }

    void Awake()
    {
        block = new MaterialPropertyBlock();
        BuildStage();
    }

    // ---------- Abrir / cerrar ----------

    private void Show(SeasonsAltar newAltar, PlayerInteractor newPlayer)
    {
        if (isOpen) return;

        altar = newAltar;
        player = newPlayer;
        cursor = 0;
        heldSlot = -1;
        SetState(altar.Solved ? State.Bloomed : State.Arranging);
        SetWilt(0f);
        SetBloom(altar.Solved ? 1f : 0f);
        PlacePotsInstantly();

        stage.gameObject.SetActive(true);
        isOpen = true;
        openedFrame = Time.frameCount;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close()
    {
        isOpen = false;
        heldSlot = -1;
        stage.gameObject.SetActive(false);
        Time.timeScale = previousTimeScale;
        Modal.Pop();
    }

    void OnDisable()
    {
        if (isOpen) Close();
    }

    // ---------- Lógica ----------

    void Update()
    {
        if (!isOpen) return;

        float dt = Time.unscaledDeltaTime;
        stateTime += dt;
        UpdateState();
        AnimatePots(dt);

        if (Time.frameCount != openedFrame) HandleInput();
    }

    private void HandleInput()
    {
        if (state == State.Wilting || state == State.Blooming) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (state == State.Bloomed)
        {
            if (Input.GetButtonDown("Interact") && altar.TryTakeRose(player)) Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) cursor = Mathf.Max(0, cursor - 1);
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) cursor = Mathf.Min(4, cursor + 1);

        if (Input.GetButtonDown("Interact"))
        {
            if (heldSlot < 0)
            {
                heldSlot = cursor;
            }
            else
            {
                int[] order = altar.Order;
                (order[heldSlot], order[cursor]) = (order[cursor], order[heldSlot]);
                heldSlot = -1;
            }
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Offer();
        }
    }

    private void Offer()
    {
        heldSlot = -1;

        bool correct = true;
        for (int i = 0; i < 5; i++)
        {
            if (altar.Order[i] != i) correct = false;
        }

        if (correct)
        {
            altar.MarkSolved();
            SetState(State.Blooming);
            ShowFeedback("Algo se abre detrás de las macetas.", 2.5f);
        }
        else
        {
            SetState(State.Wilting);
            ShowFeedback("Las flores se marchitan. Ese no era el orden.", 2.5f);
        }
    }

    private void UpdateState()
    {
        switch (state)
        {
            case State.Wilting:
                // Se marchitan, se quedan así un momento y se recuperan
                float wilt = stateTime < 1f ? stateTime : stateTime < 2.2f ? 1f : 1f - (stateTime - 2.2f) / 1.2f;
                SetWilt(Mathf.Clamp01(wilt));
                if (stateTime >= 3.4f)
                {
                    SetWilt(0f);
                    SetState(State.Arranging);
                    ShowFeedback("Se levantan otra vez, despacio.", 2f);
                }
                break;

            case State.Blooming:
                SetBloom(Mathf.Clamp01(stateTime / 2.5f));
                if (stateTime >= 2.5f)
                {
                    SetState(State.Bloomed);
                    ShowFeedback("La rosa azul se abrió.", 3f);
                }
                break;
        }
    }

    private void SetState(State newState)
    {
        state = newState;
        stateTime = 0f;
    }

    private void ShowFeedback(string text, float duration)
    {
        feedback = text;
        feedbackUntil = Time.unscaledTime + duration;
    }

    // ---------- Escenario 3D ----------

    private Vector3 PlinthTop(int slot) => new Vector3((slot - 2) * SlotSpacing, PlinthHeight, 0f);

    private void BuildStage()
    {
        stage = new GameObject("SeasonsStage").transform;
        stage.SetParent(transform, false);
        stage.position = StagePosition;

        stageCamera = new GameObject("SeasonsCamera").AddComponent<Camera>();
        stageCamera.transform.SetParent(stage, false);
        stageCamera.transform.localPosition = new Vector3(0f, 1.2f, -3.3f);
        stageCamera.transform.LookAt(stage.TransformPoint(new Vector3(0f, 0.45f, 0.3f)));
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        stageCamera.cullingMask = 1 << StageLayer;
        stageCamera.fieldOfView = 40f;
        stageCamera.depth = 95f;

        Light fill = new GameObject("Fill").AddComponent<Light>();
        fill.transform.SetParent(stage, false);
        fill.transform.localRotation = Quaternion.Euler(40f, -30f, 0f);
        fill.type = LightType.Directional;
        fill.intensity = 0.5f;
        fill.cullingMask = 1 << StageLayer;

        // Suelo
        PlantBuilder.Part(PrimitiveType.Cube, stage, new Vector3(0f, -0.05f, 0.6f), new Vector3(6f, 0.1f, 3f),
            Vector3.zero, new Color(0.16f, 0.16f, 0.19f));

        BuildWindow();

        for (int slot = 0; slot < 5; slot++)
        {
            Vector3 top = PlinthTop(slot);
            PlantBuilder.Part(PrimitiveType.Cube, stage, new Vector3(top.x, PlinthHeight / 2f, 0f),
                new Vector3(0.45f, PlinthHeight, 0.45f), Vector3.zero, PlantBuilder.Stone);
        }

        for (int s = 0; s < 5; s++)
        {
            pots[s] = new GameObject($"Maceta {s}").transform;
            pots[s].SetParent(stage, false);
            // +Z de la planta apunta a la ventana (a la derecha)
            pots[s].localRotation = Quaternion.Euler(0f, 90f, 0f);
            plants[s] = PlantBuilder.BuildPot(pots[s]);
            PlantBuilder.BuildPlant(s, plants[s]);

            plantRenderers[s] = plants[s].GetComponentsInChildren<Renderer>();
            originalColors[s] = new Color[plantRenderers[s].Length];
            for (int i = 0; i < plantRenderers[s].Length; i++) originalColors[s][i] = plantRenderers[s][i].sharedMaterial.color;
        }

        BuildRose();
        SetLayerRecursively(stage, StageLayer);
        stage.gameObject.SetActive(false);
    }

    private void BuildWindow()
    {
        Transform window = new GameObject("Ventana").transform;
        window.SetParent(stage, false);
        window.localPosition = new Vector3(2.35f, 1.0f, 0.5f);

        Color glass = new Color(0.75f, 0.85f, 1f);
        Transform pane = PlantBuilder.Part(PrimitiveType.Cube, window, Vector3.zero, new Vector3(0.04f, 1.3f, 1.1f), Vector3.zero, glass);
        Material glow = new Material(PlantBuilder.GetMaterial(glass));
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", glass * 0.9f);
        pane.GetComponent<Renderer>().sharedMaterial = glow;

        Color frame = new Color(0.15f, 0.15f, 0.18f);
        PlantBuilder.Part(PrimitiveType.Cube, window, new Vector3(-0.03f, 0f, 0f), new Vector3(0.06f, 1.3f, 0.05f), Vector3.zero, frame);
        PlantBuilder.Part(PrimitiveType.Cube, window, new Vector3(-0.03f, 0f, 0f), new Vector3(0.06f, 0.05f, 1.1f), Vector3.zero, frame);

        Light light = new GameObject("Luz de la ventana").AddComponent<Light>();
        light.transform.SetParent(window, false);
        light.transform.localPosition = new Vector3(-0.6f, 0.2f, 0f);
        light.type = LightType.Point;
        light.color = glass;
        light.intensity = 2.5f;
        light.range = 6f;
        light.cullingMask = 1 << StageLayer;
    }

    private void BuildRose()
    {
        PlantBuilder.Part(PrimitiveType.Cylinder, stage, new Vector3(0f, 0.25f, 1.1f), new Vector3(0.5f, 0.25f, 0.5f),
            Vector3.zero, PlantBuilder.Soil);

        Transform rose = new GameObject("Rosa azul").transform;
        rose.SetParent(stage, false);
        rose.localPosition = new Vector3(0f, 0.5f, 1.1f); // Más alta que las macetas para que no la tapen
        rose.localScale = Vector3.one * 1.4f;
        PlantBuilder.BuildRose(rose, out roseBud, out rosePetals);
        budScale = roseBud.localScale;

        roseLight = new GameObject("Luz de la rosa").AddComponent<Light>();
        roseLight.transform.SetParent(stage, false);
        roseLight.transform.localPosition = new Vector3(0f, 1.8f, 0.8f);
        roseLight.type = LightType.Point;
        roseLight.color = new Color(0.45f, 0.6f, 1f);
        roseLight.range = 3f;
        roseLight.cullingMask = 1 << StageLayer;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayerRecursively(child, layer);
    }

    private void PlacePotsInstantly()
    {
        for (int slot = 0; slot < 5; slot++) pots[altar.Order[slot]].localPosition = PlinthTop(slot);
    }

    private void AnimatePots(float dt)
    {
        float smoothing = 1f - Mathf.Exp(-dt * 12f);
        for (int slot = 0; slot < 5; slot++)
        {
            Transform pot = pots[altar.Order[slot]];
            Vector3 target = PlinthTop(slot);
            if (slot == heldSlot)
            {
                // La maceta tomada flota sobre el hueco elegido
                target = PlinthTop(cursor) + Vector3.up * (0.4f + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f);
            }
            pot.localPosition = Vector3.Lerp(pot.localPosition, target, smoothing);
        }
    }

    // 0 = sanas, 1 = marchitas: se inclinan y pierden el color
    private void SetWilt(float amount)
    {
        for (int s = 0; s < 5; s++)
        {
            plants[s].localRotation = Quaternion.Euler(35f * amount, 0f, 0f);
            for (int i = 0; i < plantRenderers[s].Length; i++)
            {
                block.SetColor("_Color", Color.Lerp(originalColors[s][i], WiltColor, amount * 0.85f));
                plantRenderers[s][i].SetPropertyBlock(block);
            }
        }
    }

    private void SetBloom(float amount)
    {
        float eased = Mathf.SmoothStep(0f, 1f, amount);
        rosePetals.localScale = Vector3.one * eased;
        roseBud.localScale = Vector3.Lerp(budScale, budScale * 0.7f, eased);
        roseLight.intensity = eased * 2.5f;
    }

    // ---------- Textos ----------

    void OnGUI()
    {
        if (!isOpen) return;

        EnsureStyles();
        float scale = Screen.height / GameHUD.ReferenceHeight;
        Vector2 screen = GameHUD.BeginScaledGUI();

        GameHUD.ShadowLabel(new Rect(screen.x * 0.15f, 25f, screen.x * 0.7f, 60f), altar.Inscription, inscriptionStyle);

        // Números romanos bajo cada pedestal
        for (int slot = 0; slot < 5; slot++)
        {
            Vector3 world = stage.TransformPoint(new Vector3((slot - 2) * SlotSpacing, 0f, -0.3f));
            Vector3 point = stageCamera.WorldToScreenPoint(world);
            Vector2 gui = new Vector2(point.x / scale, (Screen.height - point.y) / scale);
            bool selected = slot == cursor && state == State.Arranging;

            GameHUD.ShadowLabel(new Rect(gui.x - 40f, gui.y, 80f, 30f), Numerals[slot], selected ? selectedNumeralStyle : numeralStyle);
            if (selected) HudTextures.DrawRect(new Rect(gui.x - 16f, gui.y + 32f, 32f, 3f), GameHUD.PaleBlue);
        }

        // Descripción de la planta elegida, o de la rosa
        string description = state == State.Bloomed
            ? "La rosa azul. Florece solo para quien acepta lo que perdió."
            : Descriptions[altar.Order[heldSlot >= 0 ? heldSlot : cursor]];
        if (state == State.Arranging || state == State.Bloomed)
        {
            GameHUD.ShadowLabel(new Rect(screen.x * 0.15f, screen.y - 125f, screen.x * 0.7f, 50f), description, descriptionStyle);
        }

        if (!string.IsNullOrEmpty(feedback) && Time.unscaledTime < feedbackUntil)
        {
            GameHUD.ShadowLabel(new Rect(0f, 95f, screen.x, 36f), feedback, feedbackStyle);
        }

        GameHUD.ShadowLabel(new Rect(0f, screen.y - 50f, screen.x, 30f), HintText(), hintStyle);
    }

    private string HintText()
    {
        switch (state)
        {
            case State.Bloomed:
                return "E  tomar la rosa        Esc  salir";
            case State.Arranging:
                return heldSlot >= 0
                    ? "A/D  mover        E  dejar aquí        Esc  salir"
                    : "A/D  elegir        E  tomar        Enter  ofrecer        Esc  salir";
            default:
                return "";
        }
    }

    private void EnsureStyles()
    {
        if (inscriptionStyle != null) return;

        inscriptionStyle = new GUIStyle { fontSize = 19, fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperCenter, wordWrap = true };
        inscriptionStyle.normal.textColor = new Color(0.75f, 0.76f, 0.80f);

        numeralStyle = new GUIStyle { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        numeralStyle.normal.textColor = new Color(0.55f, 0.57f, 0.62f);
        selectedNumeralStyle = new GUIStyle(numeralStyle);
        selectedNumeralStyle.normal.textColor = GameHUD.PaleBlue;

        descriptionStyle = new GUIStyle { fontSize = 21, alignment = TextAnchor.UpperCenter, wordWrap = true };
        descriptionStyle.normal.textColor = GameHUD.BoneWhite;

        feedbackStyle = new GUIStyle { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        feedbackStyle.normal.textColor = new Color(0.86f, 0.55f, 0.62f);

        hintStyle = new GUIStyle { fontSize = 17, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = GameHUD.PaleBlue;
    }
}

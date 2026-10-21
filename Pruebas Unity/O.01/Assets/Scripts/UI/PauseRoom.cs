using UnityEngine;

// Menú de pausa: pausar es despertar en la habitación del protagonista.
// Esc congela el sueño y te lleva a un cuarto pequeño (por ahora solo con una cama)
// donde puedes caminar con su propia cámara fija. Para volver: acostarse en la
// cama (E) o Esc otra vez, y la pantalla dice "soñar".
// Se crea solo (GameBootstrap). El cuarto está escondido bajo el mapa.
public class PauseRoom : MonoBehaviour
{
    private const int RoomLayer = 28; // Capa libre, solo la ve la cámara del cuarto
    private static readonly Vector3 StagePosition = new Vector3(0f, -4000f, 0f);
    private const float RoomHalfSize = 3f;
    private const float WallHeight = 3f;
    private const float FadeInTime = 0.8f;
    private const float FadeOutTime = 0.5f;
    private const float DreamWordTime = 0.5f;
    private const float BedReach = 1.8f;

    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float turnSpeed = 180f;

    private enum State { Closed, Waking, Inside, Sleeping }

    private Transform stage;
    private Camera roomCamera;
    private CharacterController avatar;
    private Transform bed;
    private State state = State.Closed;
    private float stateTime;
    private float previousTimeScale;
    private float exitFade; // Negro que se desvanece ya de vuelta en el sueño

    private GUIStyle wordStyle, titleStyle, promptStyle, hintStyle;

    public static bool IsOpen { get; private set; }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
        exitFade = Mathf.MoveTowards(exitFade, 0f, dt / FadeOutTime);

        if (state == State.Closed)
        {
            bool canPause = Time.timeScale > 0f && !Modal.BlocksInput && Time.frameCount != InventoryUI.ClosedFrame;
            if (canPause && Input.GetKeyDown(pauseKey)) Open();
            return;
        }

        stateTime += dt;

        switch (state)
        {
            case State.Waking:
                if (stateTime >= FadeInTime) SetState(State.Inside);
                break;

            case State.Inside:
                MoveAvatar(dt);
                if (Input.GetKeyDown(pauseKey) || (NearBed && Input.GetButtonDown("Interact"))) SetState(State.Sleeping);
                break;

            case State.Sleeping:
                if (stateTime >= FadeOutTime + DreamWordTime) Close();
                break;
        }
    }

    private void SetState(State newState)
    {
        state = newState;
        stateTime = 0f;
    }

    // ---------- Abrir / cerrar ----------

    private void Open()
    {
        if (stage == null) BuildStage();

        stage.gameObject.SetActive(true);
        avatar.enabled = false; // Para poder colocarlo a mano
        avatar.transform.localPosition = new Vector3(0f, 1.05f, -1f);
        avatar.transform.localRotation = Quaternion.identity;
        avatar.enabled = true;
        Physics.SyncTransforms(); // Con el juego en pausa la física no se actualiza sola

        IsOpen = true;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetState(State.Waking);
    }

    private void Close()
    {
        IsOpen = false;
        stage.gameObject.SetActive(false);
        Time.timeScale = previousTimeScale;
        Modal.Pop();
        exitFade = 1f;
        SetState(State.Closed);
    }

    void OnDisable()
    {
        if (IsOpen) Close();
    }

    // Controles tanque, igual que en el sueño, pero con tiempo real
    private void MoveAvatar(float dt)
    {
        avatar.transform.Rotate(0f, Input.GetAxisRaw("Horizontal") * turnSpeed * dt, 0f);
        Vector3 move = avatar.transform.forward * Input.GetAxisRaw("Vertical") * walkSpeed;
        move.y = -2f;
        avatar.Move(move * dt);
    }

    private bool NearBed
    {
        get
        {
            Vector3 offset = avatar.transform.position - bed.position;
            offset.y = 0f;
            return offset.magnitude < BedReach;
        }
    }

    // ---------- La habitación ----------

    private void BuildStage()
    {
        stage = new GameObject("Habitación del protagonista").transform;
        stage.SetParent(transform, false);
        stage.position = StagePosition;

        Color wallColor = new Color(0.30f, 0.31f, 0.38f);
        PlantBuilder.Part(PrimitiveType.Cube, stage, new Vector3(0f, -0.1f, 0f),
            new Vector3(RoomHalfSize * 2f, 0.2f, RoomHalfSize * 2f), Vector3.zero, new Color(0.24f, 0.2f, 0.19f), keepCollider: true);
        Wall(new Vector3(0f, WallHeight / 2f, RoomHalfSize), new Vector3(RoomHalfSize * 2f, WallHeight, 0.2f), wallColor);
        Wall(new Vector3(0f, WallHeight / 2f, -RoomHalfSize), new Vector3(RoomHalfSize * 2f, WallHeight, 0.2f), wallColor);
        Wall(new Vector3(RoomHalfSize, WallHeight / 2f, 0f), new Vector3(0.2f, WallHeight, RoomHalfSize * 2f), wallColor);
        Wall(new Vector3(-RoomHalfSize, WallHeight / 2f, 0f), new Vector3(0.2f, WallHeight, RoomHalfSize * 2f), wallColor);

        // La cama, contra la pared del fondo
        bed = new GameObject("Cama").transform;
        bed.SetParent(stage, false);
        bed.localPosition = new Vector3(1f, 0f, 1.8f);
        PlantBuilder.Part(PrimitiveType.Cube, bed, new Vector3(0f, 0.22f, 0f), new Vector3(1.3f, 0.44f, 2.1f),
            Vector3.zero, new Color(0.35f, 0.27f, 0.22f), keepCollider: true);
        PlantBuilder.Part(PrimitiveType.Cube, bed, new Vector3(0f, 0.5f, -0.15f), new Vector3(1.2f, 0.14f, 1.7f),
            Vector3.zero, new Color(0.55f, 0.65f, 0.82f)); // Manta
        PlantBuilder.Part(PrimitiveType.Cube, bed, new Vector3(0f, 0.55f, 0.82f), new Vector3(0.9f, 0.14f, 0.35f),
            Vector3.zero, GameHUD.BoneWhite); // Almohada

        // Ventana con luz de luna
        Color moon = new Color(0.7f, 0.8f, 1f);
        Transform window = PlantBuilder.Part(PrimitiveType.Cube, stage, new Vector3(RoomHalfSize - 0.12f, 1.6f, 0.2f),
            new Vector3(0.04f, 1f, 1.2f), Vector3.zero, moon);
        Material glow = new Material(PlantBuilder.GetMaterial(moon));
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", moon * 0.8f);
        window.GetComponent<Renderer>().sharedMaterial = glow;

        AddLight(new Vector3(2.2f, 1.7f, 0.2f), moon, 1.5f, 5f);                     // Luna
        AddLight(new Vector3(-1.5f, 2.5f, 1.2f), new Color(0.9f, 0.8f, 0.7f), 0.5f, 6f); // Lámpara tenue

        // El protagonista: figura negra con un corazón tenue
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Protagonista";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(stage, false);
        body.GetComponent<Renderer>().sharedMaterial = PlantBuilder.GetMaterial(new Color(0.1f, 0.1f, 0.12f));
        PlantBuilder.Part(PrimitiveType.Cube, body.transform, new Vector3(0f, 0.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.25f),
            Vector3.zero, new Color(0.25f, 0.25f, 0.3f));
        PlantBuilder.Part(PrimitiveType.Sphere, body.transform, new Vector3(0f, 0.3f, 0.47f), Vector3.one * 0.14f,
            Vector3.zero, new Color(0.86f, 0.55f, 0.62f));
        avatar = body.AddComponent<CharacterController>();

        // Cámara fija en la esquina, mirando hacia la cama
        roomCamera = new GameObject("Cámara del cuarto").AddComponent<Camera>();
        roomCamera.transform.SetParent(stage, false);
        roomCamera.transform.localPosition = new Vector3(-2.6f, 2.6f, -2.6f);
        roomCamera.transform.LookAt(stage.TransformPoint(new Vector3(0.6f, 0.4f, 0.8f)));
        roomCamera.clearFlags = CameraClearFlags.SolidColor;
        roomCamera.backgroundColor = Color.black;
        roomCamera.cullingMask = 1 << RoomLayer;
        roomCamera.fieldOfView = 60f;
        roomCamera.depth = 98f;

        // También aquí eres pixel art, mirando a la cámara del cuarto
        PixelBillboard billboard = avatar.gameObject.AddComponent<PixelBillboard>();
        billboard.ViewCamera = roomCamera;

        SetLayerRecursively(stage, RoomLayer);
        stage.gameObject.SetActive(false);
    }

    private void Wall(Vector3 position, Vector3 size, Color color)
    {
        PlantBuilder.Part(PrimitiveType.Cube, stage, position, size, Vector3.zero, color, keepCollider: true);
    }

    private void AddLight(Vector3 position, Color color, float intensity, float range)
    {
        Light light = new GameObject("Luz").AddComponent<Light>();
        light.transform.SetParent(stage, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.cullingMask = 1 << RoomLayer;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayerRecursively(child, layer);
    }

    // ---------- Textos y fundidos ----------

    void OnGUI()
    {
        if (state == State.Closed)
        {
            // Fundido de vuelta al sueño
            if (exitFade > 0f) HudTextures.DrawRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, exitFade));
            return;
        }

        EnsureStyles();
        GUI.depth = -50;
        Vector2 screen = GameHUD.BeginScaledGUI();

        if (state == State.Inside)
        {
            GUI.Label(new Rect(40f, 30f, 400f, 30f), "Tu habitación", titleStyle);
            if (NearBed)
            {
                GameHUD.ShadowLabel(new Rect(0f, screen.y - 140f, screen.x, 30f), "[E] Dormir: volver al sueño", promptStyle);
            }
            GameHUD.ShadowLabel(new Rect(0f, screen.y - 55f, screen.x, 30f), "Esc  volver al sueño", hintStyle);
        }

        // Al entrar: negro que se aclara con la palabra "despertar".
        // Al salir: se oscurece y aparece "soñar".
        float black = 0f;
        string word = null;
        float wordAlpha = 0f;
        if (state == State.Waking)
        {
            float t = stateTime / FadeInTime;
            black = 1f - Mathf.SmoothStep(0f, 1f, t);
            word = "despertar";
            wordAlpha = 1f - t;
        }
        else if (state == State.Sleeping)
        {
            black = Mathf.Clamp01(stateTime / FadeOutTime);
            word = "soñar";
            wordAlpha = Mathf.Clamp01((stateTime - FadeOutTime * 0.5f) / (FadeOutTime * 0.5f));
        }

        if (black > 0f)
        {
            GUI.matrix = Matrix4x4.identity;
            HudTextures.DrawRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, black));
            screen = GameHUD.BeginScaledGUI();
        }
        if (word != null && wordAlpha > 0f)
        {
            GameHUD.ShadowLabel(new Rect(0f, 0f, screen.x, screen.y), word, wordStyle, wordAlpha);
        }
    }

    private void EnsureStyles()
    {
        if (wordStyle != null) return;

        wordStyle = new GUIStyle { fontSize = 32, alignment = TextAnchor.MiddleCenter };
        wordStyle.normal.textColor = GameHUD.BoneWhite;
        titleStyle = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Italic };
        titleStyle.normal.textColor = new Color(0.75f, 0.76f, 0.80f);
        promptStyle = new GUIStyle { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        promptStyle.normal.textColor = GameHUD.PaleBlue;
        hintStyle = new GUIStyle { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = new Color(0.55f, 0.58f, 0.65f);
    }
}

using System.Collections.Generic;
using UnityEngine;

// Inventario como nube de pensamiento: los objetos flotan girando en un anillo
// dentro de una nube 3D, sobre la escena en pausa. Se crea solo (GameBootstrap).
// U: abrir/cerrar · A/D o flechas: girar el anillo · E: mirar el objeto · Esc: cerrar
public class InventoryUI : MonoBehaviour
{
    private const int CloudLayer = 30; // Capa libre, solo la ve la cámara del inventario
    private static readonly Vector3 StagePosition = new Vector3(0f, -2000f, 0f);
    private static readonly Vector3 RingCenter = new Vector3(0f, 0.45f, -0.6f);

    [SerializeField] private KeyCode toggleKey = KeyCode.U;
    [SerializeField] private bool pauseGame = true;
    [SerializeField] private float itemSize = 0.55f;
    [SerializeField] private float ringRadiusX = 1.9f;
    [SerializeField] private float ringRadiusZ = 0.9f;
    [SerializeField] private float spinSpeed = 40f;

    private Inventory inventory;
    private int selected;
    private bool isOpen;
    private float previousTimeScale;

    private Transform stage;
    private Camera cloudCamera;
    private Transform cloud;
    private Transform ring;
    private readonly List<Transform> slots = new List<Transform>();
    private readonly List<Transform> puffs = new List<Transform>();
    private readonly List<Vector3> puffBasePositions = new List<Vector3>();
    private float ringAngle;  // Ángulo actual del anillo (se acerca suave al objetivo)
    private float openAmount; // 0..1, para que la nube aparezca creciendo

    private GUIStyle nameStyle, textStyle, hintStyle;

    public bool IsOpen => isOpen;

    // Frame en que se cerró, para que el mismo Esc no abra también la pausa
    public static int ClosedFrame { get; private set; } = -1;

    private int ItemCount => inventory != null ? inventory.Items.Count : 0;
    private float AngleStep => ItemCount > 0 ? 360f / ItemCount : 0f;

    void Awake()
    {
        BuildStage();
    }

    void Update()
    {
        // Mientras hay otra pantalla abierta (inspección, puzzle) sus teclas no afectan al inventario
        if (!Modal.BlocksInput)
        {
            HandleInput();
        }

        if (isOpen) Animate();
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (isOpen) Close();
            else Open();
            return;
        }

        if (!isOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        int count = ItemCount;
        if (count == 0) return;

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) selected = (selected + 1) % count;
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) selected = (selected - 1 + count) % count;

        if (Input.GetButtonDown("Interact"))
        {
            ItemData item = inventory.Items[selected];
            InspectView.Open(item.worldModel, item, false);
        }
    }

    void OnDisable()
    {
        if (isOpen) Close();
    }

    public void Open()
    {
        GameObject player = GameObject.FindWithTag("Player");
        inventory = player != null ? player.GetComponent<Inventory>() : null;
        if (inventory != null) inventory.Changed += RebuildItems;

        isOpen = true;
        openAmount = 0f;
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, ItemCount - 1));
        ringAngle = -selected * AngleStep;

        RebuildItems();
        stage.gameObject.SetActive(true);
        cloudCamera.enabled = true;

        if (pauseGame)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    public void Close()
    {
        isOpen = false;
        ClosedFrame = Time.frameCount;
        if (inventory != null) inventory.Changed -= RebuildItems;

        cloudCamera.enabled = false;
        stage.gameObject.SetActive(false);

        if (pauseGame) Time.timeScale = previousTimeScale;
    }

    // ---------- Escenario 3D ----------

    private void BuildStage()
    {
        stage = new GameObject("ThoughtCloudStage").transform;
        stage.SetParent(transform, false);
        stage.position = StagePosition;

        cloudCamera = new GameObject("ThoughtCloudCamera").AddComponent<Camera>();
        cloudCamera.transform.SetParent(stage, false);
        cloudCamera.transform.localPosition = new Vector3(0f, 0f, -6f);
        cloudCamera.clearFlags = CameraClearFlags.Depth; // Se ve el juego pausado detrás
        cloudCamera.cullingMask = 1 << CloudLayer;
        cloudCamera.fieldOfView = 40f;
        cloudCamera.depth = 90f;
        cloudCamera.enabled = false;

        Light keyLight = new GameObject("ThoughtCloudLight").AddComponent<Light>();
        keyLight.transform.SetParent(stage, false);
        keyLight.transform.localRotation = Quaternion.Euler(25f, -20f, 0f);
        keyLight.type = LightType.Directional;
        keyLight.color = GameHUD.BoneWhite;
        keyLight.cullingMask = 1 << CloudLayer;

        Sprite puffSprite = CreatePuffSprite();
        Sprite pixelSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);

        // Oscurece el juego que queda detrás
        SpriteRenderer dim = CreateSprite("Dim", pixelSprite, stage, new Vector3(0f, 0f, 4f), 40f);
        dim.color = new Color(0.02f, 0.03f, 0.06f, 0.65f);

        cloud = new GameObject("Cloud").transform;
        cloud.SetParent(stage, false);
        cloud.localPosition = new Vector3(0f, 0.5f, 1f);
        BuildCloud(puffSprite);

        ring = new GameObject("Ring").transform;
        ring.SetParent(stage, false);
        ring.localPosition = RingCenter;

        stage.gameObject.SetActive(false);
    }

    // Forma de nube: muchos círculos difusos superpuestos, y burbujas
    // pequeñas bajando hacia abajo a la izquierda, como en los cómics
    private void BuildCloud(Sprite puffSprite)
    {
        Random.State previousState = Random.state;
        Random.InitState(7); // Siempre la misma forma de nube

        for (int i = 0; i < 26; i++)
        {
            float angle = i / 26f * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 2.4f, Mathf.Sin(angle) * 1.0f, Random.Range(0f, 0.3f));
            AddPuff(puffSprite, pos, Random.Range(1.2f, 1.8f), 0.35f);
        }
        for (int i = 0; i < 10; i++)
        {
            Vector3 pos = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(-0.5f, 0.5f), 0.4f);
            AddPuff(puffSprite, pos, Random.Range(1.5f, 2.2f), 0.22f);
        }

        AddPuff(puffSprite, new Vector3(-2.3f, -1.55f, 0f), 0.6f, 0.45f);
        AddPuff(puffSprite, new Vector3(-2.85f, -1.95f, 0f), 0.4f, 0.45f);
        AddPuff(puffSprite, new Vector3(-3.25f, -2.2f, 0f), 0.25f, 0.45f);

        Random.state = previousState;
    }

    private void AddPuff(Sprite sprite, Vector3 position, float size, float alpha)
    {
        SpriteRenderer puff = CreateSprite("Puff", sprite, cloud, position, size);
        Color tint = Color.Lerp(GameHUD.BoneWhite, GameHUD.PaleBlue, Random.Range(0.4f, 0.8f));
        puff.color = new Color(tint.r, tint.g, tint.b, alpha);
        puffs.Add(puff.transform);
        puffBasePositions.Add(position);
    }

    private SpriteRenderer CreateSprite(string objectName, Sprite sprite, Transform parent, Vector3 localPosition, float size)
    {
        GameObject go = new GameObject(objectName) { layer = CloudLayer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = Vector3.one * size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        return sr;
    }

    private static Sprite CreatePuffSprite()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
        Vector2 center = new Vector2(size / 2f, size / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                float alpha = 1f - Mathf.SmoothStep(0.35f, 1f, distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private void RebuildItems()
    {
        foreach (Transform slot in slots) Destroy(slot.gameObject);
        slots.Clear();

        for (int i = 0; i < ItemCount; i++)
        {
            Transform slot = new GameObject("Slot").transform;
            slot.SetParent(ring, false);
            ModelCopier.Copy(inventory.Items[i].worldModel, slot, CloudLayer, itemSize);
            slots.Add(slot);
        }

        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, ItemCount - 1));
    }

    // ---------- Animación ----------

    private void Animate()
    {
        float dt = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;

        // La nube aparece creciendo y respira despacio
        openAmount = Mathf.MoveTowards(openAmount, 1f, dt * 3f);
        float grow = Mathf.SmoothStep(0.6f, 1f, openAmount);
        cloud.localScale = Vector3.one * (grow + Mathf.Sin(time * 0.8f) * 0.015f);
        ring.localScale = Vector3.one * grow;

        for (int i = 0; i < puffs.Count; i++)
        {
            Vector3 drift = new Vector3(Mathf.Sin(time * 0.5f + i), Mathf.Cos(time * 0.7f + i * 1.3f), 0f) * 0.05f;
            puffs[i].localPosition = puffBasePositions[i] + drift;
        }

        // El anillo gira hasta dejar el objeto elegido al frente, por el camino más corto
        float target = -selected * AngleStep;
        ringAngle = Mathf.LerpAngle(ringAngle, target, 1f - Mathf.Exp(-dt * 8f));

        for (int i = 0; i < slots.Count; i++)
        {
            float angle = (ringAngle + i * AngleStep) * Mathf.Deg2Rad;
            float front = (Mathf.Cos(angle) + 1f) / 2f; // 1 al frente, 0 al fondo
            float bob = Mathf.Sin(time * 1.5f + i * 1.7f) * 0.06f;

            slots[i].localPosition = new Vector3(Mathf.Sin(angle) * ringRadiusX, bob, -Mathf.Cos(angle) * ringRadiusZ);
            slots[i].localScale = Vector3.one * Mathf.Lerp(0.55f, i == selected ? 1.25f : 0.9f, front);
            slots[i].Rotate(Vector3.up, (i == selected ? spinSpeed * 1.5f : spinSpeed) * dt, Space.Self);
        }
    }

    // ---------- Textos ----------

    void OnGUI()
    {
        if (!isOpen || Modal.IsOpen) return;

        EnsureStyles();
        Vector2 screen = GameHUD.BeginScaledGUI();
        float alpha = openAmount;

        if (ItemCount == 0)
        {
            GameHUD.ShadowLabel(new Rect(0f, screen.y * 0.43f, screen.x, 40f), "Tu mente está vacía.", textStyle, alpha);
        }
        else
        {
            ItemData item = inventory.Items[selected];
            GameHUD.ShadowLabel(new Rect(0f, screen.y - 150f, screen.x, 36f), item.displayName, nameStyle, alpha);
            GameHUD.ShadowLabel(new Rect(screen.x * 0.2f, screen.y - 112f, screen.x * 0.6f, 50f), item.description, textStyle, alpha);
        }

        string hint = ItemCount > 0
            ? "A/D  girar        E  mirar        U  cerrar"
            : "U  cerrar";
        GameHUD.ShadowLabel(new Rect(0f, screen.y - 45f, screen.x, 30f), hint, hintStyle, alpha);
    }

    private void EnsureStyles()
    {
        if (nameStyle != null) return;

        nameStyle = new GUIStyle { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        nameStyle.normal.textColor = GameHUD.BoneWhite;

        textStyle = new GUIStyle { fontSize = 19, alignment = TextAnchor.UpperCenter, wordWrap = true };
        textStyle.normal.textColor = new Color(0.78f, 0.80f, 0.85f);

        hintStyle = new GUIStyle { fontSize = 17, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = GameHUD.PaleBlue;
    }
}

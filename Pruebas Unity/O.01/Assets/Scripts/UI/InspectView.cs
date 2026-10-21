using System;
using UnityEngine;

// Pantalla para ver un objeto en 3D girando, como en los survival horror clásicos.
// Copia la parte visible del objeto a un "escenario" escondido bajo el mapa y
// lo muestra con una cámara propia. Se crea sola la primera vez que se usa.
// A/D o flechas: girar · W/S: inclinar · E: guardar · Esc: dejar
public class InspectView : MonoBehaviour
{
    private const int InspectLayer = 31; // Capa libre, solo la ve la cámara de inspección
    private const float ModelSize = 1.2f;
    private static readonly Vector3 StagePosition = new Vector3(0f, -1000f, 0f);

    [SerializeField] private float autoRotateSpeed = 25f;
    [SerializeField] private float manualRotateSpeed = 120f;

    private static InspectView instance;

    private Camera inspectCamera;
    private Transform pivot;
    private GameObject model;
    private ItemData item;
    private Action<bool> onClose;
    private bool canTake;
    private bool isOpen;
    private int openedFrame;
    private float previousTimeScale;
    private GUIStyle nameStyle, descriptionStyle, hintStyle;

    public static bool IsOpen => instance != null && instance.isOpen;


    // canTake: true al recoger del mundo (E guarda), false al mirar desde el inventario.
    // onClose recibe true si el jugador decidió guardarlo.
    public static void Open(GameObject source, ItemData item, bool canTake, Action<bool> onClose = null)
    {
        if (instance == null) instance = new GameObject("InspectView").AddComponent<InspectView>();
        instance.Show(source, item, canTake, onClose);
    }

    void Awake()
    {
        transform.position = StagePosition;

        pivot = new GameObject("Pivot").transform;
        pivot.SetParent(transform, false);

        inspectCamera = new GameObject("InspectCamera").AddComponent<Camera>();
        inspectCamera.transform.SetParent(transform, false);
        inspectCamera.transform.localPosition = new Vector3(0f, -0.15f, -3f);
        inspectCamera.clearFlags = CameraClearFlags.SolidColor;
        inspectCamera.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        inspectCamera.cullingMask = 1 << InspectLayer;
        inspectCamera.fieldOfView = 30f;
        inspectCamera.depth = 100f;
        inspectCamera.enabled = false;

        Light keyLight = new GameObject("InspectLight").AddComponent<Light>();
        keyLight.transform.SetParent(transform, false);
        keyLight.transform.localRotation = Quaternion.Euler(30f, -30f, 0f);
        keyLight.type = LightType.Directional;
        keyLight.color = GameHUD.BoneWhite;
        keyLight.cullingMask = 1 << InspectLayer;
    }

    private void Show(GameObject source, ItemData shownItem, bool allowTake, Action<bool> callback)
    {
        if (isOpen) Close(false);

        item = shownItem;
        canTake = allowTake;
        onClose = callback;

        pivot.localRotation = Quaternion.identity;
        model = ModelCopier.Copy(source, pivot, InspectLayer, ModelSize);

        inspectCamera.enabled = true;
        isOpen = true;
        openedFrame = Time.frameCount;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close(bool taken)
    {
        isOpen = false;
        inspectCamera.enabled = false;
        if (model != null) Destroy(model);
        Time.timeScale = previousTimeScale;
        Modal.Pop();

        Action<bool> callback = onClose;
        onClose = null;
        callback?.Invoke(taken);
    }

    void Update()
    {
        if (!isOpen) return;

        float yaw = -Input.GetAxisRaw("Horizontal");
        float pitch = Input.GetAxisRaw("Vertical");
        float dt = Time.unscaledDeltaTime;

        if (yaw == 0f && pitch == 0f)
        {
            pivot.Rotate(Vector3.up, autoRotateSpeed * dt, Space.World);
        }
        else
        {
            pivot.Rotate(Vector3.up, yaw * manualRotateSpeed * dt, Space.World);
            pivot.Rotate(Vector3.right, pitch * manualRotateSpeed * dt, Space.World);
        }

        // Ignora la misma pulsación que abrió esta pantalla
        if (Time.frameCount == openedFrame) return;

        if (canTake && (Input.GetButtonDown("Interact") || Input.GetKeyDown(KeyCode.Return)))
        {
            Close(true);
        }
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)
                 || (!canTake && Input.GetButtonDown("Interact")))
        {
            Close(false);
        }
    }

    void OnDisable()
    {
        if (isOpen) Close(false);
    }

    void OnGUI()
    {
        if (!isOpen) return;

        EnsureStyles();
        Vector2 screen = GameHUD.BeginScaledGUI();

        if (item != null)
        {
            GameHUD.ShadowLabel(new Rect(0f, 40f, screen.x, 40f), item.displayName, nameStyle);
            GameHUD.ShadowLabel(new Rect(screen.x * 0.2f, screen.y - 170f, screen.x * 0.6f, 80f), item.description, descriptionStyle);
        }

        string hint = canTake
            ? "[E] Guardar        [Esc] Dejar        A/D  girar"
            : "[E] Volver        A/D  girar";
        GameHUD.ShadowLabel(new Rect(0f, screen.y - 70f, screen.x, 30f), hint, hintStyle);
    }

    private void EnsureStyles()
    {
        if (nameStyle != null) return;

        nameStyle = new GUIStyle { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        nameStyle.normal.textColor = GameHUD.BoneWhite;

        descriptionStyle = new GUIStyle { fontSize = 20, alignment = TextAnchor.UpperCenter, wordWrap = true };
        descriptionStyle.normal.textColor = new Color(0.75f, 0.76f, 0.80f);

        hintStyle = new GUIStyle { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = GameHUD.PaleBlue;
    }
}

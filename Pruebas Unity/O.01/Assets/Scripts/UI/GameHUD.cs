using UnityEngine;

// Textos en pantalla: el aviso de interacción ("[E] Recoger") y mensajes cortos
// ("Obtuviste: Rosa roja"). Se crea solo la primera vez que se usa.
public class GameHUD : MonoBehaviour
{
    // Todo el HUD se dibuja en una pantalla virtual de 720 px de alto y se escala
    public const float ReferenceHeight = 720f;

    public static readonly Color BoneWhite = new Color(0.92f, 0.90f, 0.86f);
    public static readonly Color PaleBlue = new Color(0.62f, 0.72f, 0.85f);

    [SerializeField] private float messageDuration = 3f;
    [SerializeField] private float fadeTime = 0.5f;

    private static GameHUD instance;

    private string message;
    private float messageEndTime;
    private string prompt;
    private GUIStyle messageStyle;
    private GUIStyle promptStyle;

    private static GameHUD Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("GameHUD").AddComponent<GameHUD>();
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    public static void ShowMessage(string text)
    {
        Instance.message = text;
        // Los textos largos se quedan más tiempo para que dé tiempo a leerlos
        float duration = Mathf.Max(Instance.messageDuration, 1.5f + text.Length * 0.05f);
        Instance.messageEndTime = Time.unscaledTime + duration;
    }

    public static void SetPrompt(string text)
    {
        if (instance == null && text == null) return;
        Instance.prompt = text;
    }

    // Escala la GUI y devuelve el tamaño de la pantalla virtual
    public static Vector2 BeginScaledGUI()
    {
        float scale = Screen.height / ReferenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        return new Vector2(Screen.width / scale, ReferenceHeight);
    }

    public static void ShadowLabel(Rect rect, string text, GUIStyle style, float alpha = 1f)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f * alpha);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        GUI.color = new Color(previous.r, previous.g, previous.b, alpha);
        GUI.Label(rect, text, style);
        GUI.color = previous;
    }

    void OnGUI()
    {
        EnsureStyles();
        Vector2 screen = BeginScaledGUI();

        if (!string.IsNullOrEmpty(prompt))
        {
            ShadowLabel(new Rect(0f, screen.y - 140f, screen.x, 30f), prompt, promptStyle);
        }

        float remaining = messageEndTime - Time.unscaledTime;
        if (!string.IsNullOrEmpty(message) && remaining > 0f)
        {
            float alpha = Mathf.Clamp01(remaining / fadeTime);
            ShadowLabel(new Rect(40f, screen.y - 90f, screen.x - 80f, 60f), message, messageStyle, alpha);
        }
    }

    private void EnsureStyles()
    {
        if (messageStyle != null) return;

        messageStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
        };
        messageStyle.normal.textColor = BoneWhite;

        promptStyle = new GUIStyle(messageStyle) { fontSize = 20 };
        promptStyle.normal.textColor = PaleBlue;
    }
}

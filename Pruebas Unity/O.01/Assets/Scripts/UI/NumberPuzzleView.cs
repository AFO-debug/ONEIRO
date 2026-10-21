using System;
using UnityEngine;

// Pantalla de puzzle numérico: muestra una pregunta ("3 + 4 = ?") y el jugador
// escribe la respuesta. Se crea sola la primera vez que se usa.
// Números: escribir · Retroceso: borrar · Enter: probar · Esc: salir
public class NumberPuzzleView : MonoBehaviour
{
    private const int MaxDigits = 4;
    private const float ErrorTime = 1.5f;

    private static NumberPuzzleView instance;

    private string title;
    private string question;
    private int answer;
    private Action onSolved;
    private string typed = "";
    private bool isOpen;
    private float previousTimeScale;
    private float errorUntil;
    private GUIStyle titleStyle, questionStyle, hintStyle, errorStyle;
    private Texture2D backdropTexture, panelTexture;

    public static bool IsOpen => instance != null && instance.isOpen;

    public static void Open(string title, string question, int answer, Action onSolved)
    {
        if (instance == null) instance = new GameObject("NumberPuzzleView").AddComponent<NumberPuzzleView>();
        instance.Show(title, question, answer, onSolved);
    }

    private void Show(string newTitle, string newQuestion, int newAnswer, Action callback)
    {
        if (isOpen) return;

        title = newTitle;
        question = newQuestion;
        answer = newAnswer;
        onSolved = callback;
        typed = "";
        errorUntil = 0f;

        isOpen = true;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close(bool solved)
    {
        isOpen = false;
        Modal.Pop();
        Time.timeScale = previousTimeScale;

        Action callback = onSolved;
        onSolved = null;
        if (solved) callback?.Invoke();
    }

    void Update()
    {
        if (!isOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close(false);
            return;
        }

        foreach (char c in Input.inputString)
        {
            if (char.IsDigit(c) && typed.Length < MaxDigits)
            {
                typed += c;
            }
            else if (c == '\b' && typed.Length > 0)
            {
                typed = typed.Substring(0, typed.Length - 1);
            }
            else if (c == '\n' || c == '\r')
            {
                Submit();
                return;
            }
        }
    }

    private void Submit()
    {
        if (typed.Length == 0) return;

        if (int.Parse(typed) == answer)
        {
            Close(true);
        }
        else
        {
            typed = "";
            errorUntil = Time.unscaledTime + ErrorTime;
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

        GUI.DrawTexture(new Rect(0f, 0f, screen.x, screen.y), backdropTexture);
        Rect panel = new Rect((screen.x - 560f) / 2f, (screen.y - 300f) / 2f, 560f, 300f);
        GUI.DrawTexture(panel, panelTexture);

        GUI.Label(new Rect(panel.x, panel.y + 30f, panel.width, 30f), title, titleStyle);

        // Cursor parpadeante después de lo escrito
        bool cursorOn = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
        string shown = $"{question} {typed}{(cursorOn ? "_" : " ")}";
        GUI.Label(new Rect(panel.x, panel.y + 90f, panel.width, 70f), shown, questionStyle);

        if (Time.unscaledTime < errorUntil)
        {
            GUI.Label(new Rect(panel.x, panel.y + 170f, panel.width, 30f), "Incorrecto.", errorStyle);
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 50f, panel.width, 30f),
            "Escribe el número        Enter  probar        Esc  salir", hintStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;

        backdropTexture = MakeTexture(new Color(0.02f, 0.03f, 0.05f, 0.75f));
        panelTexture = MakeTexture(new Color(0.08f, 0.09f, 0.12f, 0.95f));

        titleStyle = MakeStyle(22, new Color(0.75f, 0.76f, 0.80f));
        questionStyle = MakeStyle(48, GameHUD.BoneWhite);
        questionStyle.fontStyle = FontStyle.Bold;
        hintStyle = MakeStyle(16, GameHUD.PaleBlue);
        errorStyle = MakeStyle(20, new Color(0.85f, 0.45f, 0.50f));
    }

    private static GUIStyle MakeStyle(int size, Color color)
    {
        GUIStyle style = new GUIStyle { fontSize = size, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        style.normal.textColor = color;
        return style;
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}

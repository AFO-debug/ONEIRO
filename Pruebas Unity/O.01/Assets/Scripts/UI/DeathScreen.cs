using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Muerte: "morir es nunca llegar a existir". Fundido a negro, un mensaje,
// la palabra "soñar" y el sueño vuelve a empezar (se recarga la escena).
public class DeathScreen : MonoBehaviour
{
    private const float FadeTime = 1.5f;
    private const float MessageTime = 2.5f;
    private const float DreamTime = 1.5f;

    private static DeathScreen instance;

    private float blackAlpha;
    private string text;
    private float textAlpha;
    private GUIStyle textStyle;
    private Texture2D blackTexture;

    public static void Trigger()
    {
        if (instance != null) return;
        ExperimentState.RegisterDeath(); // El experimento sigue con la siguiente iteración
        instance = new GameObject("DeathScreen").AddComponent<DeathScreen>();
    }

    void Start()
    {
        Modal.Push();
        Time.timeScale = 0f;
        StartCoroutine(Sequence());
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private IEnumerator Sequence()
    {
        yield return Fade(a => blackAlpha = a, 0f, 1f, FadeTime);

        text = "Nunca llegaste a existir.";
        yield return Fade(a => textAlpha = a, 0f, 1f, 0.8f);
        yield return new WaitForSecondsRealtime(MessageTime);
        yield return Fade(a => textAlpha = a, 1f, 0f, 0.8f);

        // La siguiente iteración del experimento
        text = $"exp {ExperimentState.IterationName}";
        yield return Fade(a => textAlpha = a, 0f, 1f, 0.6f);
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Fade(a => textAlpha = a, 1f, 0f, 0.6f);

        text = "soñar";
        yield return Fade(a => textAlpha = a, 0f, 1f, 0.8f);
        yield return new WaitForSecondsRealtime(DreamTime);

        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // En el editor funciona aunque la escena no esté en Build Settings
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    private static IEnumerator Fade(System.Action<float> apply, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            apply(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        apply(to);
    }

    void OnGUI()
    {
        if (textStyle == null)
        {
            blackTexture = new Texture2D(1, 1);
            blackTexture.SetPixel(0, 0, Color.black);
            blackTexture.Apply();
            textStyle = new GUIStyle { fontSize = 32, alignment = TextAnchor.MiddleCenter };
            textStyle.normal.textColor = GameHUD.BoneWhite;
        }

        // Se dibuja encima de todo lo demás
        GUI.depth = -100;
        GUI.color = new Color(1f, 1f, 1f, blackAlpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), blackTexture);
        GUI.color = Color.white;

        if (!string.IsNullOrEmpty(text) && textAlpha > 0f)
        {
            Vector2 screen = GameHUD.BeginScaledGUI();
            GUI.color = new Color(1f, 1f, 1f, textAlpha);
            GUI.Label(new Rect(0f, 0f, screen.x, screen.y), text, textStyle);
            GUI.color = Color.white;
        }
    }
}

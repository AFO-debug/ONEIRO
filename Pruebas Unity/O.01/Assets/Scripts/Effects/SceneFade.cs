using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fundido al cambiar de escena: la pantalla se llena de niebla lavanda,
// se carga la otra escena y la niebla se disipa. Sobrevive al cambio de escena
// y se destruye sola al terminar.
public class SceneFade : MonoBehaviour
{
    private const float FadeOutTime = 0.9f;
    private const float FadeInTime = 1.4f;

    private Color color;
    private float alpha;

    public static void LoadScene(int buildIndex, Color color)
    {
        SceneFade fade = new GameObject("Fundido").AddComponent<SceneFade>();
        fade.color = color;
        DontDestroyOnLoad(fade.gameObject);
        fade.StartCoroutine(fade.Run(buildIndex));
    }

    private IEnumerator Run(int buildIndex)
    {
        Time.timeScale = 0f; // Nadie se mueve mientras cruzas
        for (float t = 0f; t < FadeOutTime; t += Time.unscaledDeltaTime)
        {
            alpha = t / FadeOutTime;
            yield return null;
        }
        alpha = 1f;

        yield return SceneManager.LoadSceneAsync(buildIndex); // GameBootstrap vuelve a poner el tiempo en marcha
        yield return null;

        for (float t = 0f; t < FadeInTime; t += Time.unscaledDeltaTime)
        {
            alpha = 1f - t / FadeInTime;
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnGUI()
    {
        GUI.depth = -1000;
        GUI.color = new Color(color.r, color.g, color.b, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}

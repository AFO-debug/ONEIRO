using UnityEngine;
using UnityEngine.SceneManagement;

// Cruzar el marco te lleva a otro lugar (otra escena), con un fundido.
// Del otro lado apareces en el objeto llamado "arrivalPoint" (si existe).
// Necesita un Collider marcado como Trigger del tamaño del hueco del marco.
public class PortalFrame : MonoBehaviour
{
    [SerializeField] private string scenePath = "Assets/Scenes/CaminoAlLaberinto.unity";
    [SerializeField] private string arrivalPoint;
    [SerializeField] private Color fadeColor = new Color(0.8f, 0.79f, 0.87f);
    [SerializeField, TextArea] private string missingMessage =
        "El marco no lleva a ningún lado todavía. (Genera el camino con Oneiro > Construir camino al laberinto.)";

    // Dónde aparecer en la próxima escena; lo usa GameBootstrap
    public static string PendingArrival { get; set; }

    private bool used;

    void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player") || Time.timeScale == 0f) return;

        int index = SceneUtility.GetBuildIndexByScenePath(scenePath);
        if (index < 0)
        {
            GameHUD.ShowMessage(missingMessage);
            return;
        }

        used = true;
        PendingArrival = arrivalPoint;
        SceneFade.LoadScene(index, fadeColor);
    }
}

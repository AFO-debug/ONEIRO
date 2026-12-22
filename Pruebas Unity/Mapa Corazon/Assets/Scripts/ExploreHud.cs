using UnityEngine;

// Controles al empezar y, arriba a la izquierda, qué parte del mapa está cargada. F1 muestra u oculta todo.
public class ExploreHud : MonoBehaviour
{
    [SerializeField] private ZoneStreamer streamer;
    [SerializeField] private Explorer explorer;

    private const string Controls =
        "Clic: mirar con el ratón     Esc: soltar el ratón\n" +
        "WASD: moverse     Shift: rápido     Espacio: saltar\n" +
        "F: volar (Espacio sube, Ctrl baja, atraviesa paredes)\n" +
        "1, 2, 3: ir a la plaza, al camino o a la iglesia\n" +
        "F1: mostrar u ocultar este texto";

    private bool show = true;
    private float frameTime = 1f / 60f;
    private GUIStyle style;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) show = !show;
        frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, 0.05f);
    }

    void OnGUI()
    {
        float scale = Mathf.Max(1f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        Rect screen = new Rect(0f, 0f, Screen.width / scale, Screen.height / scale);
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = false };

        if (streamer.Fade > 0f)
        {
            GUI.color = new Color(0.08f, 0.07f, 0.1f, streamer.Fade);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
        }

        GUI.color = Color.white;
        if (!streamer.GroundReady) Text(new Rect(16f, screen.height - 40f, 300f, 24f), "Cargando...");
        if (!show) return;

        Text(new Rect(16f, 12f, 600f, 100f),
            $"{streamer.MapName}: {streamer.PlaceName}{(explorer.Flying ? " (volando)" : "")}\n" +
            $"Zonas cargadas completas: {streamer.LoadedCount} de {streamer.ZoneCount}\n" +
            $"Zonas tapadas que no se dibujan: {streamer.HiddenCount}\n" +
            $"{Mathf.RoundToInt(1f / frameTime)} cuadros por segundo");
        Text(new Rect(16f, screen.height - 150f, 600f, 110f), Controls);
    }

    private void Text(Rect rect, string text)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
        GUI.color = Color.white;
        GUI.Label(rect, text, style);
    }
}

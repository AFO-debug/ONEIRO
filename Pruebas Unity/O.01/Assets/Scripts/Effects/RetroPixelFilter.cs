using UnityEngine;

// Filtro pixelado estilo PS1 / Signalis para la cámara principal.
// Renderiza la imagen a baja resolución, la reduce a pocos colores con tramado
// y la agranda sin suavizar, para que los píxeles se vean nítidos.
// La interfaz (textos, barras) se dibuja después y queda nítida.
// Se ve también en el editor sin darle a Play. Tecla P: prender / apagar para comparar.
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class RetroPixelFilter : MonoBehaviour
{
    private const string ShaderName = "Hidden/Oneiro/RetroPixel";

    [Tooltip("Líneas de alto. 240 es como la PS1; más bajo = píxeles más grandes")]
    [SerializeField, Range(120, 720)] private int verticalResolution = 240;
    [Tooltip("Tonos por canal de color. Menos = más retro, con bandas visibles")]
    [SerializeField, Range(4, 64)] private int colorLevels = 20;
    [Tooltip("Cuánto se nota el patrón de puntitos")]
    [SerializeField, Range(0f, 1f)] private float ditherStrength = 0.6f;
    [SerializeField] private KeyCode toggleKey = KeyCode.P;

    private Material material;
    private bool active = true;

    void OnEnable()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning($"No se encontró el shader {ShaderName}; el filtro pixelado queda desactivado");
            return;
        }
        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    void OnDisable()
    {
        if (material == null) return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
        material = null;
    }

    void Update()
    {
        if (!Application.isPlaying || !Input.GetKeyDown(toggleKey)) return;

        active = !active;
        GameHUD.ShowMessage(active ? "Filtro pixelado: sí" : "Filtro pixelado: no");
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!active || material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        int height = verticalResolution;
        int width = Mathf.Max(1, Mathf.RoundToInt(height * (float)source.width / source.height));

        // 1. Achicar la imagen
        RenderTexture small = RenderTexture.GetTemporary(width, height, 0, source.format);
        Graphics.Blit(source, small);

        // 2. Pocos colores con tramado, a esa resolución
        RenderTexture retro = RenderTexture.GetTemporary(width, height, 0, source.format);
        retro.filterMode = FilterMode.Point;
        material.SetFloat("_Levels", colorLevels);
        material.SetFloat("_Dither", ditherStrength);
        Graphics.Blit(small, retro, material);

        // 3. Agrandar sin suavizar: píxeles nítidos
        Graphics.Blit(retro, destination);

        RenderTexture.ReleaseTemporary(small);
        RenderTexture.ReleaseTemporary(retro);
    }
}

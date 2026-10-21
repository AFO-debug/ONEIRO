using UnityEngine;

// Efecto de pantalla: el mundo se distorsiona un instante (onda, colores separados,
// temblor). Se añade solo a la cámara principal la primera vez que se usa.
// Uso: DreamDistortion.Pulse(posición en el mundo, fuerza);
[RequireComponent(typeof(Camera))]
public class DreamDistortion : MonoBehaviour
{
    private const string ShaderName = "Hidden/Oneiro/DreamDistortion";
    private const float Duration = 0.7f;

    private Camera cam;
    private Material material;
    private Vector2 center;
    private float strength;
    private float startTime;

    public static void Pulse(Vector3 worldPosition, float strength = 1f)
    {
        Camera main = Camera.main;
        if (main == null) return;

        DreamDistortion effect = main.GetComponent<DreamDistortion>();
        if (effect == null) effect = main.gameObject.AddComponent<DreamDistortion>();
        effect.Begin(worldPosition, strength);
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        Shader shader = Shader.Find(ShaderName);
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning($"No se encontró el shader {ShaderName}; la distorsión queda desactivada");
            return;
        }
        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void Begin(Vector3 worldPosition, float pulseStrength)
    {
        Vector3 viewport = cam.WorldToViewportPoint(worldPosition);
        center = viewport.z > 0f ? new Vector2(viewport.x, viewport.y) : new Vector2(0.5f, 0.5f);
        strength = pulseStrength;
        startTime = Time.unscaledTime;
        enabled = true; // Solo procesa la imagen mientras dura el efecto
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        float t = (Time.unscaledTime - startTime) / Duration;
        if (material == null || t >= 1f)
        {
            Graphics.Blit(source, destination);
            enabled = false;
            return;
        }

        float fade = (1f - t) * (1f - t);
        material.SetVector("_Center", center);
        material.SetFloat("_Intensity", strength * fade);
        material.SetFloat("_Radius", t * 1.3f);
        material.SetFloat("_Aspect", (float)source.width / source.height);
        material.SetFloat("_EffectTime", Time.unscaledTime);
        Graphics.Blit(source, destination, material);
    }
}

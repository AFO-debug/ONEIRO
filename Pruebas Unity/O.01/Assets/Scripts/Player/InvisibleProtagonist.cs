using System.Collections.Generic;
using UnityEngine;

// El protagonista todavía no existe, así que casi no se ve:
// - su cuerpo solo dobla el aire (shader Oneiro/InvisibleBody) con un contorno tenue,
// - lo único claro es su corazón, que late con su propia lucecita,
// - dos puntitos tenues donde irían los ojos dicen hacia dónde mira,
// - su sombra sí existe, y deja huellas que se desvanecen.
// Se nota más al moverse, al enfocar (F) y con cada latido que lleva en el
// inventario. Con el Corazón, su cuerpo aparece por completo.
// En las escenas de acción se nota según su existencia y late con el pulso (Existence, PulseClock).
// Va en el Player (GameBootstrap lo añade solo).
public class InvisibleProtagonist : MonoBehaviour
{
    private const string BodyShader = "Oneiro/InvisibleBody";
    private const string GlowShader = "Oneiro/GlowTint";
    private const int MaxFootprints = 40;

    [Header("Visibilidad (0 = no se ve, 1 = bien visible)")]
    [SerializeField] private float baseVisibility = 0.12f;
    [SerializeField] private float perBeat = 0.12f;        // Cada latido prestado
    [SerializeField] private float movingBoost = 0.3f;     // Caminar te delata
    [SerializeField] private float focusBoost = 0.45f;     // Enfocar te hace existir un instante
    [SerializeField] private float maxWithoutHeart = 0.85f;

    [Header("Huellas")]
    [SerializeField] private float stride = 0.55f;
    [SerializeField] private float footprintLife = 3.5f;
    [SerializeField] private Color footprintColor = new Color(0.25f, 0.22f, 0.3f, 0.45f);

    [Header("Nombres de los objetos que cuentan")]
    [SerializeField] private string beatPrefix = "Latido";
    [SerializeField] private string heartName = "Corazón";

    private class Footprint
    {
        public Transform Transform;
        public Renderer Renderer;
        public float Age;
    }

    private Renderer body;
    private Material bodyMaterial;
    private Transform heart;
    private Light heartLight;
    private Renderer[] eyes;
    private MaterialPropertyBlock block;
    private Inventory inventory;
    private FocusController focus;
    private Existence existence;
    private PulseClock pulseClock;

    private Vector3 center;
    private float halfHeight = 1f;
    private float visibility;
    private float moveAmount;
    private float reveal;
    private int beats;
    private bool hasHeart;
    private Vector3 lastPosition;
    private float strideDistance;
    private bool leftFoot;

    private Transform footprintRoot;
    private Material footprintMaterial;
    private readonly List<Footprint> footprints = new List<Footprint>();

    void Awake()
    {
        block = new MaterialPropertyBlock();
        MeasureBody();

        // Lo que se veía del modelo (la "nariz", un corazón de prueba) deja de dibujarse
        body = GetComponent<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r != body) r.forceRenderingOff = true;
        }

        SetUpBody();
        CreateHeart();
        CreateEyes();
        CreateFootprintRoot();

        existence = GetComponent<Existence>();
        pulseClock = GetComponent<PulseClock>();
        inventory = GetComponent<Inventory>();
        if (inventory != null) inventory.Changed += CountItems;
        CountItems();
        lastPosition = transform.position;
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.Changed -= CountItems;
        if (footprintRoot != null) Destroy(footprintRoot.gameObject);
    }

    private void MeasureBody()
    {
        float scaleY = Mathf.Abs(transform.lossyScale.y);
        CharacterController controller = GetComponent<CharacterController>();
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (controller != null)
        {
            center = controller.center;
            halfHeight = controller.height * 0.5f * scaleY;
        }
        else if (capsule != null)
        {
            center = capsule.center;
            halfHeight = capsule.height * 0.5f * scaleY;
        }
    }

    // ---------- Partes ----------

    private void SetUpBody()
    {
        if (body == null) return;

        Shader shader = Shader.Find(BodyShader);
        if (shader == null)
        {
            Debug.LogWarning($"No se encontró el shader {BodyShader}; el protagonista se ve normal");
            return;
        }
        bodyMaterial = new Material(shader);
        body.sharedMaterial = bodyMaterial;
        body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // La sombra la proyecta una copia invisible del cuerpo
        MeshFilter filter = GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        GameObject shadow = new GameObject("Sombra") { layer = gameObject.layer };
        shadow.transform.SetParent(transform, false);
        shadow.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
        MeshRenderer shadowRenderer = shadow.AddComponent<MeshRenderer>();
        shadowRenderer.sharedMaterial = new Material(Shader.Find("Standard"));
        shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    private void CreateHeart()
    {
        heart = Glow("Corazón", PrimitiveType.Sphere, center + new Vector3(0f, 0.3f, 0.32f), Vector3.one * 0.1f,
            new Color(0.95f, 0.5f, 0.62f, 1f)).transform;

        heartLight = new GameObject("Luz del corazón") { layer = gameObject.layer }.AddComponent<Light>();
        heartLight.transform.SetParent(heart, false);
        heartLight.type = LightType.Point;
        heartLight.color = new Color(1f, 0.55f, 0.68f);
        heartLight.range = 2.5f;
        heartLight.shadows = LightShadows.None;
    }

    private void CreateEyes()
    {
        eyes = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            eyes[i] = Glow("Ojo", PrimitiveType.Sphere, center + new Vector3(side * 0.1f, 0.62f, 0.4f), Vector3.one * 0.045f,
                new Color(0.95f, 0.95f, 1f, 0.3f));
        }
    }

    private Renderer Glow(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = gameObject.layer;
        DestroyImmediate(go.GetComponent<Collider>()); // En el acto: si no, chocaría con su propio corazón
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;

        Renderer r = go.GetComponent<Renderer>();
        Shader shader = Shader.Find(GlowShader);
        if (shader != null) r.sharedMaterial = new Material(shader) { color = color };
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    private void CreateFootprintRoot()
    {
        footprintRoot = new GameObject($"Huellas de {name}") { layer = gameObject.layer }.transform;
        Shader shader = Shader.Find(GlowShader);
        if (shader == null) return;
        footprintMaterial = new Material(shader) { mainTexture = CreateFootprintTexture(), color = Color.white };
    }

    // Una huella ovalada, un poco más ancha adelante
    private static Texture2D CreateFootprintTexture()
    {
        const int w = 16, h = 24;
        Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float ny = (y - h / 2f) / (h / 2f);
                float width = Mathf.Lerp(0.55f, 0.9f, (ny + 1f) / 2f);
                float nx = (x - w / 2f + 0.5f) / (w / 2f) / width;
                bool inside = nx * nx + ny * ny * 0.9f <= 0.9f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, inside ? 1f : 0f));
            }
        }
        texture.Apply();
        return texture;
    }

    private void CountItems()
    {
        beats = 0;
        hasHeart = false;
        if (inventory == null) return;

        foreach (ItemData item in inventory.Items)
        {
            if (item == null) continue;
            if (item.displayName.StartsWith(beatPrefix)) beats++;
            if (item.displayName == heartName) hasHeart = true;
        }
    }

    // ---------- Cada cuadro ----------

    void Update()
    {
        // Tiempo real: también funciona en la habitación de pausa, con el juego congelado
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;

        Vector3 up = transform.up;
        Vector3 moved = Vector3.ProjectOnPlane(transform.position - lastPosition, up);
        lastPosition = transform.position;
        float speed = moved.magnitude / dt;
        moveAmount = Mathf.MoveTowards(moveAmount, speed > 0.3f ? 1f : 0f, dt * 3f);

        if (focus == null) focus = GetComponent<FocusController>();
        bool focusing = focus != null && focus.IsFocusing;

        float target = baseVisibility + perBeat * beats + movingBoost * moveAmount + (focusing ? focusBoost : 0f);
        target = hasHeart ? 1f : Mathf.Min(maxWithoutHeart, target);
        float shown = hasHeart ? 1f : 0f;
        if (existence != null && !hasHeart)
        {
            // Cuánto existes es cuánto se te ve
            target = Mathf.Min(1f, Mathf.Lerp(0.2f, 1f, existence.Normalized) + (focusing ? focusBoost : 0f));
            shown = existence.Normalized * 0.9f;
        }
        visibility = Mathf.MoveTowards(visibility, target, dt * 1.5f);
        reveal = Mathf.MoveTowards(reveal, shown, dt * 0.5f); // El cuerpo aparece despacio

        if (bodyMaterial != null)
        {
            bodyMaterial.SetFloat("_Visibility", visibility);
            bodyMaterial.SetFloat("_Reveal", reveal);
        }

        UpdateHeart();
        UpdateEyes();
        UpdateFootprints(moved, speed, up, dt);
    }

    // Lub-dub: dos pulsos seguidos, más rápido cuantos más latidos lleva
    private void UpdateHeart()
    {
        float period = Mathf.Lerp(1.1f, 0.8f, beats / 4f);
        float t = pulseClock != null ? pulseClock.Phase : Mathf.Repeat(Time.unscaledTime, period) / period;
        float first = Mathf.Exp(-Mathf.Pow(t / 0.06f, 2f));
        float second = Mathf.Exp(-Mathf.Pow((t - 0.25f) / 0.07f, 2f)) * 0.6f;
        float pulse = first + second;

        float size = 0.08f + 0.015f * Mathf.Min(beats, 4) + (hasHeart ? 0.03f : 0f);
        heart.localScale = Vector3.one * size * (1f + 0.35f * pulse);
        heartLight.intensity = (0.4f + 1.2f * pulse) * Mathf.Lerp(0.6f, 1.2f, visibility);
    }

    private void UpdateEyes()
    {
        float alpha = Mathf.Lerp(0.15f, 0.75f, visibility) * (1f - reveal * 0.5f);
        block.SetColor("_Color", new Color(0.95f, 0.95f, 1f, alpha));
        foreach (Renderer eye in eyes) eye.SetPropertyBlock(block);
    }

    private void UpdateFootprints(Vector3 moved, float speed, Vector3 up, float dt)
    {
        for (int i = footprints.Count - 1; i >= 0; i--)
        {
            Footprint f = footprints[i];
            f.Age += dt;
            float alpha = footprintColor.a * Mathf.Clamp01(1f - f.Age / footprintLife);
            block.SetColor("_Color", new Color(footprintColor.r, footprintColor.g, footprintColor.b, alpha));
            f.Renderer.SetPropertyBlock(block);
            f.Renderer.enabled = alpha > 0.01f;
        }

        if (footprintMaterial == null || speed < 0.3f) return;
        strideDistance += moved.magnitude;
        if (strideDistance < stride) return;
        strideDistance = 0f;
        leftFoot = !leftFoot;

        Vector3 feet = transform.TransformPoint(center) - up * halfHeight;
        Vector3 side = transform.right * (leftFoot ? -0.13f : 0.13f);
        if (!Physics.Raycast(feet + side + up * 0.3f, -up, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return;

        Footprint print = NextFootprint();
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
        print.Transform.position = hit.point + hit.normal * 0.01f;
        print.Transform.rotation = Quaternion.LookRotation(-hit.normal, forward);
        print.Age = 0f;
    }

    private Footprint NextFootprint()
    {
        if (footprints.Count < MaxFootprints)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Huella";
            quad.layer = gameObject.layer;
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(footprintRoot, false);
            quad.transform.localScale = new Vector3(0.16f, 0.26f, 1f);
            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = footprintMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Footprint created = new Footprint { Transform = quad.transform, Renderer = r };
            footprints.Add(created);
            return created;
        }

        // Reusa la más vieja
        Footprint oldest = footprints[0];
        foreach (Footprint f in footprints)
        {
            if (f.Age > oldest.Age) oldest = f;
        }
        return oldest;
    }
}

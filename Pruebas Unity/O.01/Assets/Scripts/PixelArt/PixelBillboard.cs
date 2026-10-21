using UnityEngine;

// Muestra un personaje como pixel art dentro del mundo 3D (estilo HD-2D):
// un dibujo plano que siempre mira a la cámara y elige su dirección (frente,
// espalda, izquierda o derecha) según hacia dónde mira el personaje respecto
// a la cámara fija de turno. Anima al caminar y respira estando quieto.
// Oculta el modelo 3D del objeto (la cápsula) pero deja sus colliders.
// Funciona también con la gravedad de Escher (GravityWalker).
public class PixelBillboard : MonoBehaviour
{
    private const string ShaderName = "Oneiro/PixelSprite";
    private const float WalkFrameTime = 0.13f;
    private const float BreathFrameTime = 0.8f;

    [SerializeField] private PixelFigure figure = PixelFigure.Protagonist;
    [Tooltip("Cámara hacia la que mira el dibujo. Vacío = la cámara principal")]
    [SerializeField] private Camera viewCamera;

    private static Material sharedMaterial;

    private SpriteRenderer spriteRenderer;
    private Transform spriteTransform;
    private GravityWalker gravity;
    private Vector3 centerOffset;
    private float halfHeight = 1f;
    private Vector3 lastPosition;
    private float walkTime;
    private bool resting;

    public PixelFigure Figure
    {
        get => figure;
        set => figure = value;
    }

    public Camera ViewCamera
    {
        set => viewCamera = value;
    }

    void Awake()
    {
        // El modelo 3D deja de dibujarse (sigue existiendo para chocar y para la lógica)
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;

        GameObject spriteObject = new GameObject("Sprite pixel art") { layer = gameObject.layer };
        spriteTransform = spriteObject.transform;
        spriteTransform.SetParent(transform, false);
        spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sharedMaterial = GetMaterial();
        spriteRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        gravity = GetComponent<GravityWalker>();
        MeasureBody();
        lastPosition = transform.position;
    }

    // Dónde están los pies: según el CharacterController o el collider de cápsula
    private void MeasureBody()
    {
        float scaleY = Mathf.Abs(transform.lossyScale.y);
        CharacterController controller = GetComponent<CharacterController>();
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (controller != null)
        {
            centerOffset = controller.center;
            halfHeight = controller.height * 0.5f * scaleY;
        }
        else if (capsule != null)
        {
            centerOffset = capsule.center;
            halfHeight = capsule.height * 0.5f * scaleY;
        }
    }

    // Material compartido, con un brillo según la luz ambiente de la escena
    private static Material GetMaterial()
    {
        if (sharedMaterial == null)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogWarning($"No se encontró el shader {ShaderName}; los sprites usan el material por defecto");
                shader = Shader.Find("Sprites/Default");
            }
            sharedMaterial = new Material(shader) { name = "Pixel art" };
        }

        Color ambient = RenderSettings.ambientLight;
        float luminance = ambient.r * 0.3f + ambient.g * 0.59f + ambient.b * 0.11f;
        sharedMaterial.SetFloat("_Brightness", Mathf.Clamp(luminance * 1.4f + 0.45f, 0.55f, 1.1f));
        return sharedMaterial;
    }

    // Acostada a descansar: dibujo tumbado, apoyado en el suelo
    public void SetResting(bool value)
    {
        resting = value;
        figure.Resting = value;
    }

    void LateUpdate()
    {
        Camera cam = viewCamera != null ? viewCamera : Camera.main;
        if (cam == null) return;

        Vector3 up = resting || gravity == null ? Vector3.up : gravity.Up;
        Vector3 feet = resting
            ? transform.position - Vector3.up * 0.5f
            : transform.TransformPoint(centerOffset) - up * halfHeight;
        spriteTransform.position = feet;

        // Mirar a la cámara girando solo alrededor de "arriba", para no inclinarse
        Vector3 toCamera = Vector3.ProjectOnPlane(cam.transform.position - feet, up);
        if (toCamera.sqrMagnitude < 0.0001f) toCamera = Vector3.ProjectOnPlane(-cam.transform.forward, up);
        if (toCamera.sqrMagnitude < 0.0001f) return;
        spriteTransform.rotation = Quaternion.LookRotation(-toCamera.normalized, up);

        PixelSpriteFactory.Facing facing = resting ? PixelSpriteFactory.Facing.Front : FacingFor(toCamera, up);
        int frame = AnimationFrame(up);
        spriteRenderer.sprite = PixelSpriteFactory.GetSprite(figure, facing, frame);
    }

    // Según hacia dónde mira el personaje respecto a la cámara
    private PixelSpriteFactory.Facing FacingFor(Vector3 toCamera, Vector3 up)
    {
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, up);
        if (forward.sqrMagnitude < 0.0001f) return PixelSpriteFactory.Facing.Front;

        float angle = Vector3.SignedAngle(forward, toCamera, up);
        if (Mathf.Abs(angle) <= 45f) return PixelSpriteFactory.Facing.Front;
        if (Mathf.Abs(angle) >= 135f) return PixelSpriteFactory.Facing.Back;
        return angle > 0f ? PixelSpriteFactory.Facing.Right : PixelSpriteFactory.Facing.Left;
    }

    // Camina si se movió desde el último cuadro; si no, respira
    private int AnimationFrame(Vector3 up)
    {
        Vector3 moved = Vector3.ProjectOnPlane(transform.position - lastPosition, up);
        lastPosition = transform.position;
        // Tiempo real: así también anima en la habitación de pausa, con el juego congelado
        float dt = Time.unscaledDeltaTime;
        float speed = dt > 0f ? moved.magnitude / dt : 0f;

        if (!resting && speed > 0.3f)
        {
            walkTime += dt;
            return Mathf.FloorToInt(walkTime / WalkFrameTime) % 4;
        }

        walkTime = 0f;
        return 4 + Mathf.FloorToInt(Time.unscaledTime / BreathFrameTime) % 2;
    }
}

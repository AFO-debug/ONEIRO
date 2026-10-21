using UnityEngine;

// Hace que una superficie (la del marco dorado) se vea como una ventana a otro lugar.
// Una cámara escondida en "destination" copia el movimiento de la cámara principal
// respecto al marco, y lo que ve se pinta sobre la superficie (shader Oneiro/PortalSurface).
// "portalAnchor" y "destination" deben tener la misma escala (1) y estar orientados
// igual: su eje Z apunta "hacia dentro" del marco.
[RequireComponent(typeof(Renderer))]
public class PortalView : MonoBehaviour
{
    [SerializeField] private Transform portalAnchor;
    [SerializeField] private Transform destination;
    [SerializeField] private Color skyColor = new Color(0.62f, 0.76f, 0.95f);
    [SerializeField] private bool fogOnTheOtherSide;

    private static bool rendering; // Para que un portal no se dibuje dentro de sí mismo

    private Camera portalCamera;
    private RenderTexture texture;
    private Material material;

    void Awake()
    {
        material = GetComponent<Renderer>().material;

        portalCamera = new GameObject("Cámara del portal").AddComponent<Camera>();
        portalCamera.enabled = false; // Se dibuja a mano, solo cuando el marco se ve
        portalCamera.clearFlags = CameraClearFlags.SolidColor;
        portalCamera.backgroundColor = skyColor;
    }

    void OnDestroy()
    {
        if (texture != null) texture.Release();
        if (portalCamera != null) Destroy(portalCamera.gameObject);
    }

    // Unity llama a esto cuando una cámara está por dibujar el marco
    void OnWillRenderObject()
    {
        Camera viewer = Camera.current;
        if (rendering || viewer == null || viewer != Camera.main || portalAnchor == null || destination == null) return;
        if (portalAnchor.InverseTransformPoint(viewer.transform.position).z > 0f) return; // Desde atrás no se ve el otro lado

        rendering = true;
        EnsureTexture(viewer);

        // La cámara del otro lado, en la misma posición relativa al marco que la principal
        Matrix4x4 relative = destination.localToWorldMatrix * portalAnchor.worldToLocalMatrix * viewer.transform.localToWorldMatrix;
        portalCamera.transform.SetPositionAndRotation(relative.GetColumn(3), relative.rotation);
        portalCamera.fieldOfView = viewer.fieldOfView;
        portalCamera.nearClipPlane = viewer.nearClipPlane;
        portalCamera.farClipPlane = viewer.farClipPlane;

        // Del otro lado el aire es limpio: sin la niebla de la plaza
        bool fog = RenderSettings.fog;
        RenderSettings.fog = fogOnTheOtherSide && fog;
        portalCamera.Render();
        RenderSettings.fog = fog;

        rendering = false;
    }

    private void EnsureTexture(Camera viewer)
    {
        int width = Mathf.Max(1, viewer.pixelWidth);
        int height = Mathf.Max(1, viewer.pixelHeight);
        if (texture != null && texture.width == width && texture.height == height) return;

        if (texture != null) texture.Release();
        texture = new RenderTexture(width, height, 24) { name = "Vista del portal" };
        portalCamera.targetTexture = texture;
        material.SetTexture("_PortalTex", texture);
    }
}

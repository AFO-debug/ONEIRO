using UnityEngine;
using Cinemachine;

// Mirar en primera persona: mantener clic derecho mete la cámara en la cabeza
// del personaje para observar de cerca. El ratón mueve la mirada, el personaje
// no camina mientras mira y al soltar vuelven las cámaras fijas.
// Va en el Player (GameBootstrap lo añade solo).
public class PlayerLook : MonoBehaviour
{
    private const int LookPriority = 100; // Por encima de las cámaras de las salas

    [SerializeField] private int lookMouseButton = 1; // 1 = clic derecho
    [SerializeField] private float mouseSensitivity = 2.5f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float fieldOfView = 70f;

    private PlayerMovement movement;
    private Health health;
    private Renderer[] bodyRenderers;
    private Transform eye;
    private CinemachineVirtualCamera lookCamera;
    private float pitch;

    public bool IsLooking { get; private set; }

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<Health>();
        bodyRenderers = new Renderer[0];

        // Altura de los ojos: un poco por debajo de la parte de arriba de la cápsula
        CharacterController controller = GetComponent<CharacterController>();
        Vector3 eyePosition = controller != null
            ? controller.center + Vector3.up * (controller.height * 0.35f) + Vector3.forward * 0.15f
            : new Vector3(0f, 0.7f, 0.15f);

        GameObject eyeObject = new GameObject("Camara primera persona");
        eye = eyeObject.transform;
        eye.SetParent(transform, false);
        eye.localPosition = eyePosition;

        lookCamera = eyeObject.AddComponent<CinemachineVirtualCamera>();
        lookCamera.Priority = LookPriority;
        lookCamera.m_Lens.FieldOfView = fieldOfView;
        lookCamera.m_Lens.NearClipPlane = 0.05f;
        // Desactivada cuando no se mira, para que nunca compita con las cámaras fijas
        lookCamera.enabled = false;
    }

    void Update()
    {
        if (health == null) health = GetComponent<Health>();

        bool canLook = Time.timeScale > 0f && !Modal.IsOpen && (health == null || !health.IsDead);
        bool wantsLook = canLook && Input.GetMouseButton(lookMouseButton);

        if (wantsLook && !IsLooking) StartLooking();
        else if (!wantsLook && IsLooking) StopLooking();

        if (IsLooking) Look();
    }

    private void StartLooking()
    {
        IsLooking = true;
        pitch = 0f;
        eye.localRotation = Quaternion.identity;
        lookCamera.enabled = true;

        if (movement != null) movement.enabled = false;
        SetBodyVisible(false); // Para no ver el interior de la cápsula
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void StopLooking()
    {
        IsLooking = false;
        lookCamera.enabled = false;

        if (movement != null) movement.enabled = true;
        SetBodyVisible(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnDisable()
    {
        if (IsLooking) StopLooking();
    }

    // El ratón en horizontal gira todo el cuerpo; en vertical, solo la mirada
    private void Look()
    {
        transform.Rotate(0f, Input.GetAxis("Mouse X") * mouseSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -maxPitch, maxPitch);
        eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // Oculta lo que se ve del cuerpo (el dibujo de pixel art o el modelo) y al
    // volver muestra solo eso mismo. Se busca en el momento, por si el dibujo
    // se creó después que este componente.
    private void SetBodyVisible(bool visible)
    {
        if (!visible)
        {
            bodyRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => r.enabled);
        }

        foreach (Renderer r in bodyRenderers)
        {
            if (r != null) r.enabled = visible;
        }
    }

    void OnGUI()
    {
        if (!IsLooking || Modal.IsOpen) return;

        // Un punto discreto en el centro, para saber hacia dónde miras
        Vector2 screen = GameHUD.BeginScaledGUI();
        HudTextures.DrawRect(new Rect(screen.x / 2f - 2f, screen.y / 2f - 2f, 4f, 4f),
            new Color(GameHUD.PaleBlue.r, GameHUD.PaleBlue.g, GameHUD.PaleBlue.b, 0.7f));
    }
}

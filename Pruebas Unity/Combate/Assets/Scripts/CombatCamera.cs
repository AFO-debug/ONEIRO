using UnityEngine;

// Cámara en tercera persona. Sigue al jugador, se acerca al hombro al apuntar
// y se pone de costado durante el remate.
[DefaultExecutionOrder(100)]
public class CombatCamera : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private float sensitivity = 2.2f;
    [SerializeField] private float followDistance = 4.5f;
    [SerializeField] private float aimDistance = 2.5f;
    [SerializeField] private float shoulder = 0.75f;

    private Camera view;
    private float yaw, pitch = 14f;
    private float aim;       // 0 = normal, 1 = al hombro
    private float cinematic; // 0 = normal, 1 = remate
    private float shake;
    private Vector3 pivot, pivotVelocity;
    private Vector3 cinematicPosition;
    private Quaternion cinematicRotation = Quaternion.identity;

    public float Yaw => yaw;
    public float Pitch => pitch;
    public Ray AimRay => new Ray(transform.position, transform.forward);
    public Camera View => view;

    // El juego solo escucha el ratón y el teclado cuando el cursor está atrapado
    public static bool Playing => Cursor.lockState == CursorLockMode.Locked;

    void Awake() => view = GetComponent<Camera>();

    void Start()
    {
        yaw = player.transform.eulerAngles.y;
        pivot = player.transform.position + Vector3.up * 1.45f;
        Capture(true);
    }

    void OnDisable() => Capture(false);

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Capture(false);
        else if (!Playing && Input.GetMouseButtonUp(0)) Capture(true); // Al soltar: ese clic no ataca
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        aim = Mathf.MoveTowards(aim, player.IsAiming ? 1f : 0f, dt * 6f);
        cinematic = Mathf.MoveTowards(cinematic, player.Finisher.IsActive ? 1f : 0f, dt * 3.5f);

        if (Playing && !player.Finisher.IsActive)
        {
            float slow = Mathf.Lerp(1f, 0.7f, aim);
            yaw += Input.GetAxis("Mouse X") * sensitivity * slow;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity * slow, -25f, 60f);
        }

        Vector3 head = player.transform.position + Vector3.up * 1.45f;
        pivot = Vector3.SmoothDamp(pivot, head, ref pivotVelocity, Mathf.Lerp(0.09f, 0.03f, aim), Mathf.Infinity, Mathf.Max(dt, 0.0001f));

        float a = Mathf.SmoothStep(0f, 1f, aim);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 position = pivot + rotation * new Vector3(shoulder * a, 0.15f * a, -Mathf.Lerp(followDistance, aimDistance, a));

        if (player.Finisher.IsActive) player.Finisher.CameraPose(out cinematicPosition, out cinematicRotation);
        float c = Mathf.SmoothStep(0f, 1f, cinematic);
        position = Vector3.Lerp(position, cinematicPosition, c);
        rotation = Quaternion.Slerp(rotation, cinematicRotation, c);

        shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
        if (shake > 0f)
        {
            float t = Time.unscaledTime * 34f;
            position += rotation * new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * shake;
        }

        position = Arena.Clamp(position, Arena.Radius + 1.5f); // No se mete en las ruinas del borde
        position.y = Mathf.Max(position.y, 0.35f);
        transform.SetPositionAndRotation(position, rotation);
        view.fieldOfView = Mathf.Lerp(Mathf.Lerp(62f, 52f, a), 44f, c);
    }

    private static void Capture(bool on)
    {
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }
}

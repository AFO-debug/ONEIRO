using UnityEngine;

// Cámara que sigue al jugador: el ratón la gira y se acerca si hay algo en medio.
// Para las escenas de acción; en las de terror siguen mandando las cámaras fijas.
// Va en la Main Camera. Lo que esté en la capa "Ignore Raycast" (jugador, enemigos
// y bordes invisibles) no la empuja.
public class FollowCamera : MonoBehaviour
{
    private const int IgnoredLayers = 1 << 2;

    [SerializeField] private Transform target;
    [SerializeField] private float distance = 6f;
    [SerializeField] private float height = 0.9f;      // Por encima del centro del jugador
    [SerializeField] private float sensitivity = 2.5f;
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private float followTime = 0.08f;
    [SerializeField] private float radius = 0.25f;

    private float yaw;
    private float pitch = 18f;
    private float currentDistance;
    private Vector3 pivot;
    private Vector3 pivotVelocity;

    void Start()
    {
        currentDistance = distance;
        if (target == null) return;
        yaw = target.eulerAngles.y;
        pivot = target.position + Vector3.up * height;
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool playing = Time.timeScale > 0f && !Modal.IsOpen;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;
        if (!playing) return;

        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, minPitch, maxPitch);

        // Sigue en tiempo real, para que la cámara lenta no la deje atrás
        pivot = Vector3.SmoothDamp(pivot, target.position + Vector3.up * height, ref pivotVelocity, followTime,
            Mathf.Infinity, Time.unscaledDeltaTime);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;
        float free = Physics.SphereCast(pivot, radius, back, out RaycastHit hit, distance, ~IgnoredLayers, QueryTriggerInteraction.Ignore)
            ? hit.distance
            : distance;
        // Se acerca de golpe para no atravesar nada y se aleja despacio
        currentDistance = free < currentDistance ? free : Mathf.MoveTowards(currentDistance, free, 6f * Time.unscaledDeltaTime);
        transform.SetPositionAndRotation(pivot + back * currentDistance, rotation);
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}

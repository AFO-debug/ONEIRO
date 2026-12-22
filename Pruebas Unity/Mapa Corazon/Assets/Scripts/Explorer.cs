using UnityEngine;

// Recorrer el mapa en primera persona, caminando o volando.
// Velocidad, salto y caída son los de ActionMovement.cs, para que las distancias se sientan como en el juego.
[RequireComponent(typeof(CharacterController))]
public class Explorer : MonoBehaviour
{
    public const int SkyLayer = 8; // Capa "Cielo": se ve siempre, sin límite de distancia

    [SerializeField] private Camera view;
    [SerializeField] private ZoneStreamer streamer;
    [SerializeField] private float speed = 6f;
    [SerializeField] private float runSpeed = 11f;
    [SerializeField] private float flySpeed = 12f;
    [SerializeField] private float jumpHeight = 1.9f;
    [SerializeField] private float gravity = 22f;
    [SerializeField] private float fallMultiplier = 1.5f;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float lowestPoint = -35f; // Más abajo te devuelve al último suelo firme

    private CharacterController controller;
    private float pitch;
    private float vertical;
    private Vector3 safePosition;
    private float nextSafe;

    public bool Flying { get; private set; }
    public Vector3 EyePosition => view.transform.position;
    public Vector3 Center => transform.position + controller.center;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        UpdateCursor();
        if (Cursor.lockState == CursorLockMode.Locked) Look();
        if (!streamer.GroundReady && !Flying) return; // Todavía no hay suelo que pisar

        if (Input.GetKeyDown(KeyCode.F)) SetFlying(!Flying);
        if (Flying) Fly();
        else Walk();
    }

    private void UpdateCursor()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        else if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
    }

    private void Look()
    {
        transform.Rotate(0f, Input.GetAxis("Mouse X") * mouseSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -88f, 88f);
        view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private static Vector3 MoveInput()
    {
        return Vector3.ClampMagnitude(new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical")), 1f);
    }

    private void Walk()
    {
        bool grounded = controller.isGrounded;
        if (grounded && vertical < 0f) vertical = -2f; // Lo mantiene pegado al suelo en las rampas
        if (grounded && Input.GetKeyDown(KeyCode.Space)) vertical = Mathf.Sqrt(2f * gravity * jumpHeight);
        vertical -= gravity * (vertical < 0f ? fallMultiplier : 1f) * Time.deltaTime;

        Vector3 velocity = transform.rotation * MoveInput() * (Input.GetKey(KeyCode.LeftShift) ? runSpeed : speed);
        velocity.y = vertical;
        CollisionFlags hit = controller.Move(velocity * Time.deltaTime);
        if ((hit & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;

        if (grounded && Time.time >= nextSafe)
        {
            nextSafe = Time.time + 1f;
            safePosition = transform.position;
        }
        if (transform.position.y < lowestPoint) MoveTo(safePosition);
    }

    // Volando se atraviesan las paredes
    private void Fly()
    {
        Vector3 move = view.transform.rotation * MoveInput();
        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E)) move += Vector3.up;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Q)) move += Vector3.down;
        transform.position += move * (flySpeed * (Input.GetKey(KeyCode.LeftShift) ? 2.5f : 1f) * Time.deltaTime);
    }

    private void SetFlying(bool value)
    {
        Flying = value;
        controller.enabled = !value;
        vertical = 0f;
    }

    private void MoveTo(Vector3 position)
    {
        controller.enabled = false; // Si no, el CharacterController deshace el cambio de lugar
        transform.position = position;
        controller.enabled = !Flying;
        vertical = 0f;
    }

    // "ground" es el punto del suelo donde quedan los pies
    public void Place(Vector3 ground, Quaternion rotation)
    {
        SetFlying(false);
        MoveTo(ground + Vector3.up * 0.1f);
        transform.rotation = rotation;
        safePosition = transform.position;
        pitch = 0f;
        view.transform.localRotation = Quaternion.identity;
    }

    // Lo que la niebla ya tapó no se dibuja, salvo el cielo
    public void SetView(Color background, float farthest)
    {
        view.backgroundColor = background;
        float[] distances = new float[32];
        for (int i = 0; i < distances.Length; i++) distances[i] = i == SkyLayer ? 0f : farthest;
        view.layerCullDistances = distances;
        view.layerCullSpherical = true;
    }
}

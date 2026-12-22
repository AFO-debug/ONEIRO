using UnityEngine;

// Movimiento de acción: correr hacia donde mira la cámara, saltar y Parpadeo.
//   WASD  correr        Espacio  saltar (mantener = más alto)
//   Shift Parpadeo: te deshaces en pétalos y apareces más adelante. Mientras dura
//         no te pueden golpear. En el aire se puede usar una vez por salto.
// Reemplaza a PlayerMovement (controles tanque) en las escenas de acción. Va en el Player.
[RequireComponent(typeof(CharacterController))]
public class ActionMovement : MonoBehaviour
{
    [Header("Correr")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private float acceleration = 45f;
    [SerializeField] private float airAcceleration = 22f;
    [SerializeField] private float turnSpeed = 900f;

    [Header("Saltar")]
    [SerializeField] private float jumpHeight = 1.9f;
    [SerializeField] private float gravity = 22f;
    [SerializeField] private float fallMultiplier = 1.5f;       // Cae más rápido de lo que sube: se siente con peso
    [SerializeField] private float shortJumpMultiplier = 2.2f;  // Al soltar Espacio antes de tiempo
    [SerializeField] private float coyoteTime = 0.12f;          // Aún puedes saltar justo después de un borde
    [SerializeField] private float jumpBuffer = 0.12f;          // El salto pulsado justo antes de caer también cuenta

    [Header("Parpadeo")]
    [SerializeField] private KeyCode blinkKey = KeyCode.LeftShift;
    [SerializeField] private float blinkDistance = 4.5f;
    [SerializeField] private float blinkTime = 0.18f;
    [SerializeField] private float blinkCooldown = 0.45f;

    [Header("Caídas")]
    [SerializeField] private float fallLimit = -8f; // Más abajo de esto vuelves al último lugar firme

    private static readonly Color PetalColor = new Color(0.86f, 0.5f, 0.62f);

    private CharacterController controller;
    private Renderer body;
    private PulseClock pulse;
    private Vector3 planar;
    private float vertical;
    private float lastGrounded = -10f;
    private float lastJumpPress = -10f;
    private float blinkRemaining;
    private float nextBlink;
    private bool airBlinkUsed;
    private Vector3 blinkDirection;
    private Vector3 impulse;
    private float impulseUntil;
    private float heldUntil;
    private float groundedTime;
    private Vector3 safePosition;

    public bool IsBlinking => blinkRemaining > 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        body = GetComponent<Renderer>();
        pulse = GetComponent<PulseClock>();
        safePosition = transform.position;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || Modal.IsOpen) return;
        float dt = Time.deltaTime;

        Vector3 wish = WishDirection();
        bool held = Time.time < heldUntil;

        if (Input.GetButtonDown("Jump")) lastJumpPress = Time.time;
        if (!IsBlinking && Input.GetKeyDown(blinkKey)) TryBlink(wish); // También interrumpe un golpe
        if (held) wish = Vector3.zero;

        if (IsBlinking) UpdateBlink(dt);
        else UpdateRun(wish, held, dt);

        if (transform.position.y < fallLimit) Teleport(safePosition, transform.rotation);
    }

    // WASD según hacia dónde mira la cámara
    private static Vector3 WishDirection()
    {
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        input = Vector3.ClampMagnitude(input, 1f);
        Camera view = Camera.main;
        return view != null ? Quaternion.Euler(0f, view.transform.eulerAngles.y, 0f) * input : input;
    }

    private void UpdateRun(Vector3 wish, bool held, float dt)
    {
        bool grounded = controller.isGrounded;
        if (grounded)
        {
            lastGrounded = Time.time;
            airBlinkUsed = false;
            if (vertical < 0f) vertical = -2f; // Pegado al suelo en escalones y rampas

            groundedTime += dt;
            if (groundedTime > 0.3f) safePosition = transform.position;
        }
        else
        {
            groundedTime = 0f;
        }

        planar = Vector3.MoveTowards(planar, wish * speed, (grounded ? acceleration : airAcceleration) * dt);

        if (!held && Time.time - lastJumpPress <= jumpBuffer && Time.time - lastGrounded <= coyoteTime)
        {
            vertical = Mathf.Sqrt(2f * gravity * jumpHeight);
            lastJumpPress = lastGrounded = -10f;
        }

        float pull = gravity;
        if (vertical < 0f) pull *= fallMultiplier;
        else if (!Input.GetButton("Jump")) pull *= shortJumpMultiplier;
        vertical -= pull * dt;

        bool pushed = Time.time < impulseUntil;
        Vector3 velocity = pushed ? impulse : planar;
        velocity.y = vertical;
        CollisionFlags flags = controller.Move(velocity * dt);
        if ((flags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;

        if (!pushed && wish.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish), turnSpeed * dt);
        }
    }

    // ---------- Parpadeo ----------

    private void TryBlink(Vector3 wish)
    {
        if (Time.time < nextBlink) return;
        bool inAir = Time.time - lastGrounded > coyoteTime;
        if (inAir && airBlinkUsed) return;
        if (inAir) airBlinkUsed = true;

        blinkDirection = wish.sqrMagnitude > 0.01f ? wish.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(blinkDirection);
        blinkRemaining = blinkTime;
        nextBlink = Time.time + blinkTime + blinkCooldown;
        impulseUntil = 0f;

        IgnoreGuardians(true);
        if (body != null) body.enabled = false;
        PetalBurst.Spawn(transform.position, PetalColor, 14);
        ActionSounds.Play(ActionSounds.Blink, 0.5f);
        if (pulse != null && pulse.OnBeat) SlowMoment.Begin(0.35f); // En el pulso, el tiempo se frena un instante
    }

    private void UpdateBlink(float dt)
    {
        float step = Mathf.Min(dt, blinkRemaining);
        controller.Move(blinkDirection * (blinkDistance / blinkTime) * step);
        blinkRemaining -= dt;
        if (IsBlinking) return;

        blinkRemaining = 0f;
        vertical = 0f;
        planar = blinkDirection * speed;
        IgnoreGuardians(false);
        if (body != null) body.enabled = true;
        PetalBurst.Spawn(transform.position, PetalColor, 8, 2f);
    }

    // Parpadear atraviesa a los enemigos, pero no las paredes
    private void IgnoreGuardians(bool ignore)
    {
        foreach (ThornGuardian guardian in ThornGuardian.All) Physics.IgnoreCollision(controller, guardian.Body, ignore);
    }

    // ---------- Para el combate ----------

    // Empujón corto: el paso adelante al golpear o el retroceso al recibir daño
    public void Push(Vector3 velocity, float seconds)
    {
        impulse = velocity;
        impulseUntil = Time.time + seconds;
        planar = Vector3.zero;
    }

    // No se mueve durante este tiempo (acompañar, golpear)
    public void Hold(float seconds) => heldUntil = Mathf.Max(heldUntil, Time.time + seconds);

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        // El CharacterController pisa la posición si está activo mientras se mueve a mano
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        planar = Vector3.zero;
        vertical = 0f;
        impulseUntil = 0f;
        groundedTime = 0f;
    }
}

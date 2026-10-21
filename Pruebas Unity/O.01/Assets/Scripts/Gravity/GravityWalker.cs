using UnityEngine;

// Movimiento con gravedad propia, para caminar por paredes y techos (estilo
// "Relatividad" de Escher). Controles tanque, igual que PlayerMovement, pero
// "arriba" es la dirección que diga la gravedad actual del jugador.
// - Si caminas hacia una superficie con GravitySurface, te subes a ella.
// - Las GravityPad cambian la gravedad al pisarlas.
// - Si caes demasiado tiempo, vuelves al último punto seguro.
// Usa Rigidbody (en vez de CharacterController) porque el cuerpo tiene que poder girar.
[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class GravityWalker : MonoBehaviour
{
    [SerializeField] private float speed = 4f;
    [SerializeField] private float turnSpeed = 160f;
    [SerializeField] private float acceleration = 30f;
    [SerializeField] private float gravity = 25f;
    [SerializeField] private float alignSpeed = 8f;        // Qué tan rápido se endereza el cuerpo a la nueva gravedad
    [SerializeField] private float fallRespawnTime = 3f;   // Segundos cayendo antes de volver al punto seguro

    private Rigidbody body;
    private CapsuleCollider capsule;
    private Vector3 currentUp = Vector3.up;
    private bool grounded;
    private float airTime;
    private float stepCooldown;

    private Vector3 safePosition;
    private Quaternion safeRotation;
    private Vector3 safeUp;

    public Vector3 Up => currentUp;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        body.useGravity = false;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;

        currentUp = transform.up;
        SetCheckpoint();
    }

    public void SetGravity(Vector3 newUp)
    {
        currentUp = newUp.normalized;
        body.velocity = Vector3.zero;
        grounded = false;
    }

    public void SetCheckpoint()
    {
        safePosition = transform.position;
        safeRotation = transform.rotation;
        safeUp = currentUp;
    }

    public void Respawn()
    {
        body.position = safePosition;
        body.rotation = safeRotation;
        body.velocity = Vector3.zero;
        currentUp = safeUp;
        airTime = 0f;
        GameHUD.ShowMessage("El sueño te devuelve.");
    }

    private Vector3 Center => transform.TransformPoint(capsule.center);
    private float HalfHeight => capsule.height * 0.5f;

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float turnInput = Input.GetAxisRaw("Horizontal");
        float moveInput = Input.GetAxisRaw("Vertical");

        CheckGround();
        FollowCurvedSurface();

        // Girar alrededor de la gravedad actual y enderezar el cuerpo hacia ella
        Quaternion rotation = Quaternion.AngleAxis(turnInput * turnSpeed * dt, currentUp) * body.rotation;
        Vector3 bodyUp = rotation * Vector3.up;
        Quaternion align = Vector3.Dot(bodyUp, currentUp) < -0.99f
            ? Quaternion.AngleAxis(180f, rotation * Vector3.forward) // Vuelta completa: girar sobre el eje de la mirada
            : Quaternion.FromToRotation(bodyUp, currentUp);
        rotation = Quaternion.Slerp(rotation, align * rotation, 1f - Mathf.Exp(-alignSpeed * dt));
        body.MoveRotation(rotation);

        // Velocidad separada en "a lo largo del suelo" y "hacia arriba/abajo"
        Vector3 forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, currentUp).normalized;
        Vector3 velocity = body.velocity;
        float vertical = Vector3.Dot(velocity, currentUp);
        Vector3 planar = velocity - currentUp * vertical;

        planar = Vector3.MoveTowards(planar, forward * moveInput * speed, acceleration * dt);
        vertical = grounded && vertical <= 0f ? -1f : Mathf.Max(vertical - gravity * dt, -20f);
        body.velocity = planar + currentUp * vertical;

        if (moveInput > 0.1f) TryStepOntoSurface(forward);

        airTime = grounded ? 0f : airTime + dt;
        if (airTime > fallRespawnTime) Respawn();
    }

    private void CheckGround()
    {
        float radius = capsule.radius * 0.9f;
        grounded = Physics.SphereCast(Center, radius, -currentUp, out RaycastHit hit,
                       HalfHeight - radius + 0.12f, ~0, QueryTriggerInteraction.Ignore)
                   && !hit.collider.transform.IsChildOf(transform);
    }

    // Sobre superficies curvas con gravedad propia, "arriba" sigue a la curva
    private void FollowCurvedSurface()
    {
        if (!grounded) return;
        if (!Physics.Raycast(Center, -currentUp, out RaycastHit hit, HalfHeight + 0.3f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (hit.collider.GetComponent<GravitySurface>() == null) return;

        float angle = Vector3.Angle(hit.normal, currentUp);
        if (angle > 0.5f && angle < 50f) currentUp = hit.normal;
    }

    // Caminar contra una pared con gravedad propia: te subes a ella
    private void TryStepOntoSurface(Vector3 forward)
    {
        stepCooldown -= Time.fixedDeltaTime;
        if (!grounded || stepCooldown > 0f) return;
        if (!Physics.Raycast(Center, forward, out RaycastHit hit, capsule.radius + 0.35f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (hit.collider.GetComponent<GravitySurface>() == null) return;
        if (Vector3.Angle(hit.normal, currentUp) < 45f) return;

        currentUp = hit.normal;
        stepCooldown = 0.4f;
        body.velocity = Vector3.zero;
        // Se coloca a la distancia justa de la nueva superficie para girar sin atravesarla
        body.position = hit.point + hit.normal * (HalfHeight + 0.05f) - (transform.rotation * capsule.center);
    }
}

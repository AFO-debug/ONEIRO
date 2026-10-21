using UnityEngine;
using UnityEngine.Serialization;

// Enemigo lento que persigue al jugador y le hace daño al alcanzarlo.
// No se le puede herir: solo se lo detiene enfocando (F) o se lo evita.
// Ponlo en un objeto con forma (por ejemplo una Capsule); usa un CharacterController
// para chocar con las paredes en lugar de atravesarlas.
[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 1.5f;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField, FormerlySerializedAs("catchDistance")] private float attackRange = 1.3f;
    [SerializeField] private float attackDamage = 25f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float detectionRange = 0f;      // 0 = te persigue desde cualquier distancia
    [SerializeField] private bool onlyVisibleWhileFocusing;  // Idea de diseño: solo lo ves al enfocar
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private Renderer[] renderers;
    private Transform player;
    private Health playerHealth;
    private FocusController focus;
    private float verticalVelocity;
    private float nextAttackTime;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // En pixel art: una versión fallida tuya, oscura y cubierta de rosas
        if (GetComponent<PixelBillboard>() == null)
        {
            PixelBillboard billboard = gameObject.AddComponent<PixelBillboard>();
            billboard.Figure = new PixelFigure { RoseColor = new Color(0.12f, 0.04f, 0.1f), Roses = 8 };
        }
        renderers = GetComponentsInChildren<Renderer>();

        // El CharacterController ya es su collider; el que traía la Capsule estorbaría
        foreach (Collider col in GetComponents<Collider>())
        {
            if (col != controller) col.enabled = false;
        }
    }

    void Update()
    {
        if (player == null && !FindPlayer()) return;

        bool frozen = focus != null && focus.IsFocusing;
        SetVisible(!onlyVisibleWhileFocusing || frozen);

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (!frozen && distance <= attackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (playerHealth != null) playerHealth.TakeDamage(attackDamage, transform.position);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = Vector3.zero;
        bool chasing = !frozen
                       && (detectionRange <= 0f || distance <= detectionRange)
                       && distance > attackRange * 0.8f; // Se queda pegado a ti, no encima
        if (chasing)
        {
            Quaternion target = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            velocity = transform.forward * speed;
        }
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    private bool FindPlayer()
    {
        GameObject found = GameObject.FindWithTag("Player");
        if (found == null) return false;

        player = found.transform;
        focus = found.GetComponent<FocusController>();
        playerHealth = found.GetComponent<Health>();
        return true;
    }

    private void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers)
        {
            if (r.enabled != visible) r.enabled = visible;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        if (detectionRange > 0f)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
        }
    }
}

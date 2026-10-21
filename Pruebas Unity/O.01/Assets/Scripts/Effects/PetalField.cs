using UnityEngine;

// Pétalos sueltos en el suelo que se apartan cuando el jugador pasa cerca:
// aunque no se te vea, el mundo reacciona a tu presencia.
// Cada hijo de este objeto es un pétalo.
public class PetalField : MonoBehaviour
{
    [SerializeField] private float radius = 1.1f;
    [SerializeField] private float push = 6f;
    [SerializeField] private float damping = 4f;

    private Transform[] petals;
    private Vector3[] velocities;
    private Transform player;

    void Awake()
    {
        petals = new Transform[transform.childCount];
        for (int i = 0; i < petals.Length; i++) petals[i] = transform.GetChild(i);
        velocities = new Vector3[petals.Length];
    }

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        float dt = Time.deltaTime;
        Vector3 center = player.position;
        for (int i = 0; i < petals.Length; i++)
        {
            Vector3 away = petals[i].position - center;
            away.y = 0f;
            float distance = away.magnitude;
            if (distance < radius && distance > 0.001f)
            {
                velocities[i] += away / distance * (1f - distance / radius) * push * dt;
            }

            velocities[i] = Vector3.MoveTowards(velocities[i], Vector3.zero, damping * dt);
            if (velocities[i].sqrMagnitude < 0.0001f) continue;

            petals[i].position += velocities[i] * dt;
            petals[i].Rotate(0f, velocities[i].magnitude * 200f * dt, 0f, Space.World);
        }
    }
}

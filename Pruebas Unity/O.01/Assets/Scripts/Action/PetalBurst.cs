using UnityEngine;

// Un puñado de pétalos que salen volando y caen: al parpadear, al arrancar
// espinas y al terminar una pelea. Se destruye solo.
public class PetalBurst : MonoBehaviour
{
    private const float Life = 0.9f;

    private Transform[] petals;
    private Vector3[] velocities;
    private float age;
    private Color color;
    private int count;
    private float speed;

    public static void Spawn(Vector3 position, Color color, int count, float speed = 3.5f)
    {
        PetalBurst burst = new GameObject("Pétalos").AddComponent<PetalBurst>();
        burst.transform.position = position;
        burst.color = color;
        burst.count = count;
        burst.speed = speed;
    }

    // Las piezas se crean aquí y no en Spawn, que a veces se llama desde un choque:
    // ahí Unity no deja quitarles el collider en el acto
    void Start()
    {
        petals = new Transform[count];
        velocities = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            petals[i] = PlantBuilder.Part(PrimitiveType.Cube, transform, Random.insideUnitSphere * 0.4f,
                new Vector3(0.14f, 0.015f, 0.1f), Random.insideUnitSphere * 180f, color);
            velocities[i] = Random.insideUnitSphere * speed + Vector3.up * speed * 0.5f;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Life)
        {
            Destroy(gameObject);
            return;
        }

        for (int i = 0; i < petals.Length; i++)
        {
            velocities[i] += Vector3.down * 6f * Time.deltaTime;
            velocities[i] *= 1f - 1.5f * Time.deltaTime; // El aire las frena
            petals[i].position += velocities[i] * Time.deltaTime;
            petals[i].Rotate(velocities[i] * 200f * Time.deltaTime, Space.World);
        }
        transform.localScale = Vector3.one * Mathf.Clamp01((Life - age) / 0.3f);
    }
}

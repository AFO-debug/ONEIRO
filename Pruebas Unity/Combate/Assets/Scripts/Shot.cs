using UnityEngine;

// Una gota de la regadera. La fuerte es más grande, atraviesa enemigos y los lanza por el aire.
public class Shot : MonoBehaviour
{
    private const float Speed = 30f;
    private const float Life = 1.6f;

    private Vector3 direction;
    private bool big;
    private float age;
    private Player owner;
    private readonly System.Collections.Generic.HashSet<Enemy> touched = new System.Collections.Generic.HashSet<Enemy>();

    private static readonly Color Water = new Color(0.55f, 0.8f, 1f);

    public static void Spawn(Vector3 position, Vector3 direction, bool big, Material material, Player owner)
    {
        GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        drop.name = "Gota";
        Destroy(drop.GetComponent<Collider>());
        drop.transform.position = position;
        drop.transform.localScale = Vector3.one * (big ? 0.6f : 0.2f);
        drop.GetComponent<Renderer>().sharedMaterial = material;

        TrailRenderer trail = drop.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = big ? 0.22f : 0.12f;
        trail.startWidth = big ? 0.5f : 0.16f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 1f, 1f, 0.8f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);

        Shot shot = drop.AddComponent<Shot>();
        shot.direction = direction;
        shot.big = big;
        shot.owner = owner;
    }

    // El punto al que apunta la mira: el primer enemigo en el camino, el suelo o la distancia máxima
    public static Vector3 FirstTarget(Ray ray, float from, float to)
    {
        if (ray.direction.y < -0.001f) to = Mathf.Min(to, -ray.origin.y / ray.direction.y);
        for (float d = from; d < to; d += 0.25f)
        {
            Vector3 point = ray.GetPoint(d);
            foreach (Enemy enemy in Enemy.All)
            {
                if (enemy.Contains(point, 0.1f)) return point;
            }
        }
        return ray.GetPoint(Mathf.Max(from, to));
    }

    void Update()
    {
        age += Time.deltaTime;
        float distance = Speed * Time.deltaTime;
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.3f));
        for (int i = 0; i < steps; i++)
        {
            transform.position += direction * distance / steps;
            if (Touch()) return;
        }
        if (transform.position.y < 0f || age > Life) Burst();
    }

    private bool Touch()
    {
        foreach (Enemy enemy in Enemy.Snapshot())
        {
            if (touched.Contains(enemy) || !enemy.Contains(transform.position, big ? 0.55f : 0.2f)) continue;
            touched.Add(enemy);
            if (!enemy.TakeHit(big ? 30f : 7f, big ? HitKind.Launch : HitKind.Light, transform.position - direction, Water)) continue;

            owner.CountHits(1);
            Sounds.Play(big ? Sounds.HitHeavy : Sounds.HitLight, big ? 0.6f : 0.3f);
            if (big)
            {
                TimeControl.Freeze(0.03f, 0.5f);
                continue;
            }
            Burst();
            return true;
        }
        return false;
    }

    private void Burst()
    {
        Effects.Petals(transform.position, Water, big ? 26 : 6, big ? 5f : 2.5f);
        Destroy(gameObject);
    }
}

using UnityEngine;

// Lógica de sueño: este objeto se hace más pequeño cuanto más te acercas.
// Pensado para la iglesia de madera: gigante a lo lejos, y cuando llegas
// su puerta es de tu tamaño. Encoge desde su pivote, así que conviene que el
// pivote esté en la base del frente (donde está la puerta).
public class ShrinkOnApproach : MonoBehaviour
{
    [SerializeField] private Vector3 from;                  // Donde empieza a encoger
    [SerializeField] private Vector3 to;                    // Donde alcanza el tamaño mínimo
    [SerializeField, Range(0.05f, 1f)] private float minScale = 0.3f;

    private Vector3 originalScale;
    private Transform player;

    void Awake()
    {
        originalScale = transform.localScale;
    }

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        Vector3 path = to - from;
        float progress = Mathf.Clamp01(Vector3.Dot(player.position - from, path) / path.sqrMagnitude);
        float scale = Mathf.Lerp(1f, minScale, Mathf.SmoothStep(0f, 1f, progress));
        transform.localScale = originalScale * scale;
    }
}

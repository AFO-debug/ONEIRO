using UnityEngine;

// El ojo gigante del cielo (un ofanim): su iris sigue al jugador y parpadea
// cada tanto. El ojo mira hacia el lado opuesto a su eje Z (hacia la plaza).
public class SkyEye : MonoBehaviour
{
    [SerializeField] private Transform iris;
    [SerializeField] private Vector2 maxOffset = new Vector2(3.5f, 1.8f); // Cuánto puede moverse el iris
    [SerializeField] private Vector2 blinkEvery = new Vector2(5f, 11f);    // Segundos entre parpadeos
    [SerializeField] private float blinkTime = 0.25f;

    private Transform player;
    private Vector3 irisRest;
    private Vector3 restScale;
    private float nextBlink;
    private float blinking;

    void Awake()
    {
        if (iris != null) irisRest = iris.localPosition;
        restScale = transform.localScale;
        nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
    }

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
        }

        if (player != null && iris != null)
        {
            // Hacia dónde está el jugador, visto desde el ojo
            Vector3 local = transform.InverseTransformDirection((player.position - transform.position).normalized);
            Vector3 target = irisRest + new Vector3(Mathf.Clamp(local.x * 4f, -1f, 1f) * maxOffset.x,
                Mathf.Clamp(local.y * 4f, -1f, 1f) * maxOffset.y, 0f);
            iris.localPosition = Vector3.Lerp(iris.localPosition, target, 1f - Mathf.Exp(-Time.deltaTime * 2f));
        }

        // Parpadeo: el ojo se aplasta un instante
        if (Time.time >= nextBlink)
        {
            blinking = blinkTime;
            nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
        }
        blinking = Mathf.Max(0f, blinking - Time.deltaTime);
        float closed = blinking > 0f ? Mathf.Sin(blinking / blinkTime * Mathf.PI) : 0f;
        transform.localScale = new Vector3(restScale.x, restScale.y * (1f - 0.95f * closed), restScale.z);
    }
}

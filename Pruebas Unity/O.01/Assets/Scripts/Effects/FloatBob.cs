using UnityEngine;

// Flota: sube y baja despacio y gira un poco. Para las ruinas y estandartes del cielo,
// o los latidos que esperan ser recogidos.
public class FloatBob : MonoBehaviour
{
    [SerializeField] private float amplitude = 0.5f;
    [SerializeField] private float speed = 0.4f;
    [SerializeField] private float spin = 3f; // Grados por segundo

    private Vector3 start;
    private float phase;

    void Awake()
    {
        start = transform.localPosition;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed + phase) * amplitude;
        transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
    }
}

using UnityEngine;

// Placa que cambia la gravedad del jugador al pisarla (por ejemplo, para
// "caer hacia arriba" hasta el techo). Necesita un Collider marcado como Trigger.
public class GravityPad : MonoBehaviour
{
    [SerializeField] private Vector3 newUp = Vector3.down; // Dirección de "arriba" después de pisarla (en el mundo)
    [SerializeField] private float distortion = 0.5f;      // Pequeña onda en la pantalla al cambiar

    void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        GravityWalker walker = other.GetComponentInParent<GravityWalker>();
        if (walker == null || Vector3.Angle(walker.Up, newUp) < 1f) return;

        walker.SetGravity(newUp);
        if (distortion > 0f) DreamDistortion.Pulse(walker.transform.position, distortion);
    }
}

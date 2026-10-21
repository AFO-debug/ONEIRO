using UnityEngine;

// Punto seguro: al pasar por aquí, si el jugador cae al vacío vuelve a este lugar
// con la gravedad que tenía. Necesita un Collider marcado como Trigger.
public class GravityCheckpoint : MonoBehaviour
{
    void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        GravityWalker walker = other.GetComponentInParent<GravityWalker>();
        if (walker != null) walker.SetCheckpoint();
    }
}

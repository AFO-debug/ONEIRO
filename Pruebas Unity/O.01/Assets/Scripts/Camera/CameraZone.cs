using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

// Zona de cámara fija: mientras el jugador está dentro de este trigger, se usa su cámara.
// Recuerda todas las zonas en las que está el jugador, así que en las puertas,
// donde dos zonas se solapan, siempre manda la última en la que entró
// y al salir de ella vuelve a la anterior, sin quedarse nunca sin cámara.
[RequireComponent(typeof(Collider))]
public class CameraZone : MonoBehaviour
{
    private const int ActivePriority = 10;

    [SerializeField] private CinemachineVirtualCamera zoneCamera;

    private static readonly List<CameraZone> occupied = new List<CameraZone>();

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        occupied.Remove(this);
        occupied.Add(this);
        Refresh();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Si es la única zona, se mantiene su cámara para no quedarse sin ninguna
        if (occupied.Count > 1) occupied.Remove(this);
        Refresh();
    }

    void OnDestroy()
    {
        occupied.Remove(this);
    }

    private static void Refresh()
    {
        occupied.RemoveAll(zone => zone == null);
        CameraZone active = occupied.Count > 0 ? occupied[occupied.Count - 1] : null;

        foreach (CameraZone zone in FindObjectsOfType<CameraZone>())
        {
            if (zone.zoneCamera != null) zone.zoneCamera.Priority = zone == active ? ActivePriority : 0;
        }
    }
}

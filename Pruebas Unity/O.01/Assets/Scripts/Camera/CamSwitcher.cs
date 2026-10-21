using UnityEngine;
using Cinemachine;

// Zona trigger que activa una cámara fija mientras el jugador está dentro.
// Para el estilo de cámaras fijas, pon el Default Blend del CinemachineBrain en "Cut".
public class CamSwitcher : MonoBehaviour
{
    public CinemachineVirtualCamera activeCam;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            activeCam.Priority = 1;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            activeCam.Priority = 0;
        }
    }
}

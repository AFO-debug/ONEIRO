using UnityEngine;
using UnityEngine.SceneManagement;

// Se ejecuta solo al cargar cada escena: le pone al Player (tag "Player")
// lo que necesita para interactuar y crea el inventario si no existe.
// Así no hay que configurar nada a mano en cada escena.
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => SetupScene();
        SetupScene();
    }

    private static void SetupScene()
    {
        // Por si la escena se recargó con algo en pausa (por ejemplo al morir)
        Modal.Reset();
        Time.timeScale = 1f;

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("No hay ningún objeto con el tag \"Player\" en la escena");
        }
        else
        {
            if (player.GetComponent<PlayerInteractor>() == null) player.AddComponent<PlayerInteractor>(); // Añade también Inventory
            if (player.GetComponent<FocusController>() == null) player.AddComponent<FocusController>();
            // Mirar en primera persona es para las cámaras fijas; en acción la cámara ya sigue al jugador
            if (player.GetComponent<PlayerLook>() == null && player.GetComponent<ActionMovement>() == null) player.AddComponent<PlayerLook>();
            if (player.GetComponent<InvisibleProtagonist>() == null) player.AddComponent<InvisibleProtagonist>(); // Casi no existe: casi no se ve
            PlaceAtArrival(player);
        }

        if (Object.FindObjectOfType<InventoryUI>() == null)
        {
            new GameObject("InventoryUI").AddComponent<InventoryUI>();
        }

        if (Object.FindObjectOfType<PauseRoom>() == null)
        {
            new GameObject("PauseRoom").AddComponent<PauseRoom>();
        }
    }

    // Si llegaste cruzando un marco, apareces frente al marco de este lado
    private static void PlaceAtArrival(GameObject player)
    {
        string arrival = PortalFrame.PendingArrival;
        PortalFrame.PendingArrival = null;
        if (string.IsNullOrEmpty(arrival)) return;

        GameObject point = GameObject.Find(arrival);
        if (point == null) return;

        // El CharacterController pisa la posición si está activo mientras se mueve a mano
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(point.transform.position + Vector3.up * 1.05f, point.transform.rotation);
        if (controller != null) controller.enabled = true;
    }
}

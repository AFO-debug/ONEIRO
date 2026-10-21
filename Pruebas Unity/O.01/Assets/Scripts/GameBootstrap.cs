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
            if (player.GetComponent<PlayerHealth>() == null) player.AddComponent<PlayerHealth>(); // Añade también Health
            if (player.GetComponent<PlayerLook>() == null) player.AddComponent<PlayerLook>();
            if (player.GetComponent<PixelBillboard>() == null) player.AddComponent<PixelBillboard>(); // El protagonista en pixel art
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
}

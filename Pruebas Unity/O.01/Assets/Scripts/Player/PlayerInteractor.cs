using System.Collections.Generic;
using UnityEngine;

// Va en el Player (GameBootstrap lo añade solo). Lleva la cuenta de los objetos
// interactuables cercanos, muestra el aviso del más cercano y lee el botón de
// interactuar en Update (leerlo en OnTriggerStay hacía que se perdieran pulsaciones).
[RequireComponent(typeof(Inventory))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private string interactButton = "Interact";
    [SerializeField] private string interactKeyLabel = "E";

    private readonly List<InteractableObject> nearby = new List<InteractableObject>();
    private InteractableObject current;

    public Inventory Inventory { get; private set; }

    void Awake()
    {
        Inventory = GetComponent<Inventory>();
    }

    public void Register(InteractableObject interactable)
    {
        if (!nearby.Contains(interactable))
        {
            nearby.Add(interactable);
        }
    }

    public void Unregister(InteractableObject interactable)
    {
        nearby.Remove(interactable);
    }

    void Update()
    {
        nearby.RemoveAll(i => i == null || !i.isActiveAndEnabled || !i.CanInteract);

        InteractableObject closest = FindClosest();
        if (closest != current)
        {
            if (current != null) current.SetPromptVisible(false);
            current = closest;
            if (current != null) current.SetPromptVisible(true);
        }

        // Con el juego en pausa (inventario, inspección o puzzle abiertos) no se interactúa,
        // ni en el frame en que se cerró una pantalla (la misma tecla la volvería a abrir)
        bool paused = Time.timeScale == 0f || Modal.BlocksInput;
        GameHUD.SetPrompt(current != null && !paused ? $"[{interactKeyLabel}] {current.PromptLabel}" : null);
        if (paused) return;

        if (current != null && Input.GetButtonDown(interactButton))
        {
            current.Interact(this);
        }
    }

    void OnDisable()
    {
        GameHUD.SetPrompt(null);
    }

    private InteractableObject FindClosest()
    {
        InteractableObject best = null;
        float bestDistance = float.MaxValue;

        foreach (InteractableObject interactable in nearby)
        {
            float distance = (interactable.transform.position - transform.position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = interactable;
            }
        }
        return best;
    }
}

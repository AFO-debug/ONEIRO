using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Algo que necesita objetos para activarse: una puerta con llave,
// o la estatua donde se colocan la rosa roja y la azul.
// Cada vez que interactúas coloca los objetos requeridos que tengas;
// cuando están todos, ejecuta onCompleted (abrir puerta, cambiar ambiente...).
public class ItemReceiver : InteractableObject
{
    [SerializeField] private List<ItemData> requiredItems = new List<ItemData>();
    [SerializeField] private bool consumeItems = true;
    [SerializeField, TextArea] private string lockedMessage = "Falta algo aquí.";
    [SerializeField, TextArea] private string completedMessage;
    [SerializeField] private UnityEvent onCompleted;

    private readonly HashSet<ItemData> placed = new HashSet<ItemData>();
    private bool completed;

    public override bool CanInteract => !completed;

    protected override void Reset()
    {
        base.Reset();
        promptLabel = "Usar";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        Inventory inventory = interactor.Inventory;

        foreach (ItemData item in requiredItems)
        {
            if (placed.Contains(item) || inventory == null || !inventory.Has(item)) continue;

            placed.Add(item);
            if (consumeItems) inventory.Remove(item);
            GameHUD.ShowMessage($"Colocaste: {item.displayName}");
        }

        if (placed.Count < requiredItems.Count)
        {
            if (placed.Count == 0) GameHUD.ShowMessage(lockedMessage);
            return;
        }

        completed = true;
        SetPromptVisible(false);
        if (!string.IsNullOrEmpty(completedMessage)) GameHUD.ShowMessage(completedMessage);
        onCompleted.Invoke();
    }
}

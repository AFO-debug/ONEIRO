using UnityEngine;

// Objeto que se puede recoger y va al inventario (rosas, llaves, notas...).
// Al interactuar se muestra en 3D y el jugador decide si guardarlo.
// Si no le asignas un ItemData, usa el nombre del GameObject como nombre del objeto.
public class PickupItem : InteractableObject
{
    [SerializeField] private ItemData item;
    [SerializeField] private bool inspectBeforePickup = true;

    public ItemData Item
    {
        get
        {
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                item.name = name;
                item.displayName = name;
            }
            return item;
        }
        set => item = value;
    }

    protected override void Reset()
    {
        base.Reset();
        promptLabel = "Recoger";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (interactor.Inventory.IsFull)
        {
            GameHUD.ShowMessage("No puedes cargar nada más.");
            return;
        }

        if (inspectBeforePickup)
        {
            InspectView.Open(gameObject, Item, true, taken =>
            {
                if (taken) Take(interactor);
            });
        }
        else
        {
            Take(interactor);
        }
    }

    private void Take(PlayerInteractor interactor)
    {
        interactor.Inventory.Add(Item);
        Item.worldModel = gameObject; // Para poder volver a mirarlo desde el inventario
        GameHUD.ShowMessage($"Guardaste: {Item.displayName}");
        gameObject.SetActive(false);
    }
}

using UnityEngine;
using UnityEngine.Events;

// Una tele vieja o máquina arcade: al interactuar se juega el minijuego de plataformas.
// Al completarlo da un objeto (por defecto, un "Recuerdo") y ejecuta On Completed
// (por ejemplo, abrir una puerta). Ponlo en cualquier objeto de la escena.
public class PlatformerCabinet : InteractableObject
{
    [SerializeField] private float interactDistance = 1.5f;
    [SerializeField] private ItemData reward; // Si lo dejas vacío, da un "Recuerdo"
    [SerializeField] private string rewardName = "Recuerdo";
    [SerializeField, TextArea] private string rewardDescription =
        "Una foto vieja, desenfocada. Alguien sonríe junto a una tele encendida. No recuerdas haberla vivido, pero duele igual.";
    [SerializeField] private UnityEvent onCompleted;

    private bool completed;
    private bool rewardPending; // Ganó pero tenía el inventario lleno
    private GameObject rewardModel;

    public override bool CanInteract => !completed || rewardPending;
    public override string PromptLabel => rewardPending ? $"Tomar {GetReward().displayName}" : base.PromptLabel;

    protected override void Reset()
    {
        // El objeto sigue siendo sólido; la zona de interacción se crea sola
        promptLabel = "Jugar";
    }

    void Awake()
    {
        foreach (Collider col in GetComponents<Collider>())
        {
            if (col.isTrigger) return; // Ya tiene zona de interacción
        }

        Vector3 scale = transform.lossyScale;
        float largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z), 0.01f);
        SphereCollider zone = gameObject.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = interactDistance / largest;
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (rewardPending)
        {
            GiveReward(interactor);
            return;
        }
        PlatformerView.Open(this, interactor);
    }

    public void Complete(PlayerInteractor interactor)
    {
        completed = true;
        rewardPending = true;
        GiveReward(interactor);
        onCompleted.Invoke();
    }

    private void GiveReward(PlayerInteractor interactor)
    {
        ItemData item = GetReward();
        if (!interactor.Inventory.Add(item))
        {
            GameHUD.ShowMessage("No puedes cargar nada más. La tele lo guardará para ti.");
            return;
        }

        rewardPending = false;
        SetPromptVisible(false);
        GameHUD.ShowMessage($"Obtuviste: {item.displayName}");
    }

    private ItemData GetReward()
    {
        if (reward == null)
        {
            reward = ScriptableObject.CreateInstance<ItemData>();
            reward.name = rewardName;
            reward.displayName = rewardName;
            reward.description = rewardDescription;
        }

        // Modelo escondido para poder verlo en 3D desde el inventario
        if (reward.worldModel == null)
        {
            if (rewardModel == null) rewardModel = BuildPhotoModel();
            reward.worldModel = rewardModel;
        }
        return reward;
    }

    // Una foto tipo polaroid: marco blanco, imagen oscura y una silueta borrosa
    private GameObject BuildPhotoModel()
    {
        GameObject model = new GameObject($"{rewardName} (modelo)");
        model.transform.SetParent(transform, false);

        Transform root = model.transform;
        PlantBuilder.Part(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.36f, 0.43f, 0.01f),
            Vector3.zero, new Color(0.9f, 0.88f, 0.82f));
        PlantBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, 0.035f, -0.006f), new Vector3(0.3f, 0.3f, 0.005f),
            Vector3.zero, new Color(0.18f, 0.22f, 0.3f));
        PlantBuilder.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.08f, -0.01f), new Vector3(0.07f, 0.08f, 0.005f),
            Vector3.zero, new Color(0.55f, 0.6f, 0.7f));
        PlantBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.03f, -0.01f), new Vector3(0.12f, 0.1f, 0.005f),
            Vector3.zero, new Color(0.55f, 0.6f, 0.7f));
        PlantBuilder.Part(PrimitiveType.Cube, root, new Vector3(0.09f, 0.1f, -0.01f), new Vector3(0.06f, 0.05f, 0.005f),
            Vector3.zero, new Color(0.75f, 0.85f, 1f)); // La tele encendida al fondo

        model.SetActive(false);
        return model;
    }
}

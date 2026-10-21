using UnityEngine;

// Altar del puzzle "Las cinco estaciones". Ponlo en cualquier objeto (un cubo,
// una mesa, un modelo de Blockbench): al interactuar se abre la pantalla del puzzle.
// Hay que ordenar cinco macetas, cada una una etapa del duelo, en los huecos I a V.
// Al resolverlo, la rosa azul florece y va al inventario.
public class SeasonsAltar : InteractableObject
{
    [SerializeField] private ItemData roseItem; // Opcional: asígnalo para usar la rosa en otra puerta o estatua
    [SerializeField] private float interactDistance = 1.5f;
    [SerializeField, TextArea] private string inscription =
        "Dicen que el duelo tiene cinco estaciones. Yo las pasé todas, en orden, frente a su tumba.";

    // Qué etapa hay en cada hueco. Empieza desordenado; se guarda al salir del puzzle.
    private readonly int[] order = { 3, 0, 4, 1, 2 };
    private GameObject roseModel;

    public int[] Order => order;
    public string Inscription => inscription;
    public bool Solved { get; private set; }
    public bool RoseTaken { get; private set; }

    public override bool CanInteract => !RoseTaken;

    protected override void Reset()
    {
        // El altar sigue siendo sólido; la zona de interacción se crea sola
        promptLabel = "Examinar altar";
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
        SeasonsPuzzleView.Open(this, interactor);
    }

    public void MarkSolved()
    {
        Solved = true;
    }

    public bool TryTakeRose(PlayerInteractor interactor)
    {
        ItemData rose = GetRoseItem();
        if (!interactor.Inventory.Add(rose))
        {
            GameHUD.ShowMessage("No puedes cargar nada más.");
            return false;
        }

        RoseTaken = true;
        GameHUD.ShowMessage($"Guardaste: {rose.displayName}");
        return true;
    }

    private ItemData GetRoseItem()
    {
        if (roseItem == null)
        {
            roseItem = ScriptableObject.CreateInstance<ItemData>();
            roseItem.name = "Rosa azul";
            roseItem.displayName = "Rosa azul";
            roseItem.description = "Florece solo para quien acepta lo que perdió.";
        }

        // Modelo escondido de la rosa abierta, para poder verla en 3D desde el inventario
        if (roseModel == null)
        {
            roseModel = new GameObject("Rosa azul (modelo)");
            roseModel.transform.SetParent(transform, false);
            PlantBuilder.BuildRose(roseModel.transform, out _, out Transform petals);
            petals.localScale = Vector3.one;
            roseModel.SetActive(false);
        }
        roseItem.worldModel = roseModel;
        return roseItem;
    }
}

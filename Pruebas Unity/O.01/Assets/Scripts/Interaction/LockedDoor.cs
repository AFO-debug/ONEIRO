using System.Collections;
using UnityEngine;

// Puerta cerrada. Según cómo se configure necesita un objeto (llave), resolver
// una suma, las dos cosas, o solo se abre desde un lado (atajo atrancado).
// Ponla en un Cube escalado como puerta (por ejemplo 2 x 3 x 0.2). Su collider
// sigue siendo sólido; la zona de interacción se crea sola alrededor.
// El objeto requerido se asigna arrastrando el cubo recogible de la escena
// a "Required Pickup", o un ItemData a "Required Item".
public class LockedDoor : InteractableObject
{
    [Header("Objeto necesario")]
    [SerializeField] private bool requiresItem = true;
    [SerializeField] private PickupItem requiredPickup;
    [SerializeField] private ItemData requiredItem;
    [SerializeField] private bool consumeItem = true;
    [SerializeField, TextArea] private string lockedMessage = "Está cerrada. Hay un hueco con forma de cubo.";

    [Header("Atajo de un solo lado")]
    [SerializeField] private bool openOnlyFromFront; // Solo desde el lado al que apunta su eje Z (flecha azul)
    [SerializeField, TextArea] private string blockedMessage = "Está atrancada desde el otro lado.";

    [Header("Puzzle")]
    [SerializeField] private bool hasPuzzle = true;
    [SerializeField] private bool randomNumbers = true;
    [SerializeField] private int numberA = 3;
    [SerializeField] private int numberB = 4;
    [SerializeField] private string puzzleTitle = "La cerradura tiene un teclado numérico.";

    [Header("Apertura")]
    [SerializeField] private float interactDistance = 1.5f;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openSpeed = 90f;
    [SerializeField] private bool hingeOnRight;

    private bool isOpen;

    public override bool CanInteract => !isOpen;

    private ItemData RequiredItem => requiredPickup != null ? requiredPickup.Item : requiredItem;

    protected override void Reset()
    {
        // A diferencia de los objetos, la puerta debe seguir siendo sólida
        promptLabel = "Abrir";
        examineMessage = "";
    }

    void Awake()
    {
        if (randomNumbers)
        {
            numberA = Random.Range(2, 10);
            numberB = Random.Range(2, 10);
        }
        CreateInteractZone();
    }

    // Añade un trigger un poco más grande que la puerta para detectar al jugador
    private void CreateInteractZone()
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        Bounds bounds = filter != null && filter.sharedMesh != null
            ? filter.sharedMesh.bounds
            : new Bounds(Vector3.zero, Vector3.one);

        Vector3 scale = transform.lossyScale;
        Vector3 margin = new Vector3(
            2f * interactDistance / Mathf.Max(Mathf.Abs(scale.x), 0.01f),
            0f,
            2f * interactDistance / Mathf.Max(Mathf.Abs(scale.z), 0.01f));

        BoxCollider zone = gameObject.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = bounds.center;
        zone.size = bounds.size + margin;
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (openOnlyFromFront)
        {
            Vector3 toPlayer = interactor.transform.position - transform.position;
            if (Vector3.Dot(toPlayer, transform.forward) < 0f)
            {
                GameHUD.ShowMessage(blockedMessage);
                return;
            }
        }

        ItemData item = null;
        if (requiresItem)
        {
            item = RequiredItem;
            if (item == null)
            {
                // Sin objeto asignado la puerta queda cerrada, para no abrirse por error
                Debug.LogWarning($"{name}: arrastra el objeto necesario a \"Required Pickup\" o \"Required Item\"", this);
                GameHUD.ShowMessage(lockedMessage);
                return;
            }
            if (!interactor.Inventory.Has(item))
            {
                GameHUD.ShowMessage(lockedMessage);
                return;
            }
        }

        if (hasPuzzle)
        {
            NumberPuzzleView.Open(puzzleTitle, $"{numberA} + {numberB} =", numberA + numberB, () => Unlock(interactor, item));
        }
        else
        {
            Unlock(interactor, item);
        }
    }

    private void Unlock(PlayerInteractor interactor, ItemData item)
    {
        if (item != null)
        {
            if (consumeItem) interactor.Inventory.Remove(item);
            GameHUD.ShowMessage($"Usaste: {item.displayName}. La puerta se abrió.");
        }
        else
        {
            GameHUD.ShowMessage(openOnlyFromFront ? "Quitaste la tranca. La puerta se abrió." : "La puerta se abrió.");
        }
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        isOpen = true;
        SetPromptVisible(false);

        // Bisagra en un borde de la puerta, a la altura de su centro
        MeshFilter filter = GetComponent<MeshFilter>();
        Bounds bounds = filter != null && filter.sharedMesh != null
            ? filter.sharedMesh.bounds
            : new Bounds(Vector3.zero, Vector3.one);
        Vector3 hinge = transform.TransformPoint(new Vector3(
            hingeOnRight ? bounds.max.x : bounds.min.x, bounds.center.y, bounds.center.z));
        float direction = hingeOnRight ? -1f : 1f;

        float rotated = 0f;
        while (rotated < openAngle)
        {
            float step = Mathf.Min(openSpeed * Time.deltaTime, openAngle - rotated);
            transform.RotateAround(hinge, Vector3.up, step * direction);
            rotated += step;
            yield return null;
        }
    }
}

using UnityEngine;

// Clase base para todo lo interactuable (objetos, puertas, palancas, estatuas...).
// Necesita un Collider marcado como Trigger que defina la zona de interacción.
// Sola sirve para "examinar": muestra examineMessage al interactuar.
public class InteractableObject : MonoBehaviour
{
    [SerializeField] protected GameObject interactableImage; // Opcional: imagen extra de aviso en pantalla
    [SerializeField] protected string promptLabel = "Examinar";
    [SerializeField, TextArea] protected string examineMessage;

    protected PlayerInteractor player; // El jugador dentro de la zona, si hay uno

    public virtual bool CanInteract => true;
    public virtual string PromptLabel => promptLabel;

    // Para configurar objetos creados por código (en el editor se usa el Inspector)
    public void Configure(string prompt, string examine = null)
    {
        promptLabel = prompt;
        if (examine != null) examineMessage = examine;
    }

    protected virtual void Reset()
    {
        // Al añadir el componente, marca el collider como trigger automáticamente
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        PlayerInteractor interactor = other.GetComponentInParent<PlayerInteractor>();
        if (interactor == null) return;

        player = interactor;
        player.Register(this);
    }

    protected virtual void OnTriggerExit(Collider other)
    {
        PlayerInteractor interactor = other.GetComponentInParent<PlayerInteractor>();
        if (interactor == null || interactor != player) return;

        player.Unregister(this);
        player = null;
    }

    protected virtual void OnDisable()
    {
        SetPromptVisible(false);
        if (player != null) player.Unregister(this);
        player = null;
    }

    public virtual void SetPromptVisible(bool visible)
    {
        if (interactableImage != null) interactableImage.SetActive(visible);
    }

    public virtual void Interact(PlayerInteractor interactor)
    {
        GameHUD.ShowMessage(string.IsNullOrEmpty(examineMessage) ? "No hay nada especial." : examineMessage);
    }
}

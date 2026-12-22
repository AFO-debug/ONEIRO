using UnityEngine;

// La meta del recorrido de saltos: un brillo que te da existencia al tocarlo
// y vuelve a aparecer un rato después, para poder practicar.
[RequireComponent(typeof(Collider))]
public class DreamStar : MonoBehaviour
{
    [SerializeField] private float existenceGain = 30f;
    [SerializeField] private float returnTime = 15f;
    [SerializeField] private GameObject visual;

    private float hiddenUntil;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Update()
    {
        if (visual != null && !visual.activeSelf && Time.time >= hiddenUntil) visual.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < hiddenUntil || !other.CompareTag("Player")) return;
        Existence existence = other.GetComponent<Existence>();
        if (existence == null) return;

        existence.Gain(existenceGain);
        hiddenUntil = Time.time + returnTime;
        if (visual != null) visual.SetActive(false);
        PetalBurst.Spawn(transform.position, new Color(0.95f, 0.6f, 0.72f), 20);
        ActionSounds.Play(ActionSounds.Blink, 0.6f);
        GameHUD.ShowMessage("Llegaste. Ahora existes un poco más.");
    }
}

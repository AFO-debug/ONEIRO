using UnityEngine;

// "El pasillo de las puertas": no importa por dónde entres, importa cuánto
// te atreves a quedarte. Si el jugador permanece dentro de esta zona el tiempo
// necesario, las luces se apagan del todo y se abre el paso (se desactiva Blocker).
// Si sale antes, todo vuelve a empezar.
[RequireComponent(typeof(Collider))]
public class WaitToOpen : MonoBehaviour
{
    [SerializeField] private float requiredSeconds = 20f;
    [SerializeField] private GameObject blocker;  // Lo que se quita al completar (una pared, una puerta)
    [SerializeField] private Light[] lights;      // Se van apagando mientras esperas
    [SerializeField, TextArea] private string completedMessage = "Algo se abrió en la oscuridad.";

    private float[] originalIntensities;
    private float waited;
    private bool playerInside;
    private bool completed;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
        originalIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) originalIntensities[i] = lights[i].intensity;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        if (!completed) waited = 0f;
    }

    void Update()
    {
        if (completed) return;

        if (playerInside) waited += Time.deltaTime;
        float progress = Mathf.Clamp01(waited / requiredSeconds);

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) lights[i].intensity = originalIntensities[i] * (1f - progress * 0.9f);
        }

        if (progress >= 1f)
        {
            completed = true;
            if (blocker != null) blocker.SetActive(false);
            GameHUD.ShowMessage(completedMessage);
        }
    }
}

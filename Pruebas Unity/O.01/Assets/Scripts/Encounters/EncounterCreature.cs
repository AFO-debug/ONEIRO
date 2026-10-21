using UnityEngine;

// Una versión fallida del protagonista: un experimento anterior que se rompió
// por una emoción. Al acercarte empieza el encuentro (EncounterView), que se
// juega con el minijuego de esa emoción. No se la vence: se la acompaña hasta
// que se calma. Si lo logras, descansa y te deja un latido de esa emoción.
// Necesita un Collider marcado como Trigger que marque desde dónde empieza.
// Todos los textos se editan aquí, así cada versión tiene su propia voz.
public class EncounterCreature : MonoBehaviour
{
    public enum Emotion { Fear, Sadness, Anger, Attachment }

    [SerializeField] private Emotion emotion = Emotion.Fear;
    [SerializeField] private string creatureName = "Versión 1.3.f";
    [SerializeField, TextArea] private string introText = "Una versión de ti, cubierta de rosas negras. Tiembla.";

    [Tooltip("Lo que dice a medida que se calma (en orden)")]
    [SerializeField] private string[] lines =
    {
        "¿Tú también lo oyes?",
        "Algo viene. Siempre viene.",
        "Si no te mueves, no te ve.",
        "...ya casi no se oye.",
    };

    [SerializeField, TextArea] private string resolvedLine = "Te quedaste quieto conmigo. Gracias.";
    [SerializeField, TextArea] private string lostLine = "El miedo te llena. Ahora eres una de ellas.";

    [Header("Fusión: si mueres aquí, tu cuerpo se queda con ella")]
    [Tooltip("Partes que aparecen con cada fusión (1 a 4): tus cuerpos anteriores")]
    [SerializeField] private GameObject[] fusionStages;
    [Tooltip("Cómo se presenta según cuántas veces se fusionó contigo (1 a 4)")]
    [SerializeField, TextArea] private string[] fusedIntros =
    {
        "Ahora tiene dos rostros. Uno es el tuyo.",
        "Tres cuerpos tiemblan en uno. Reconoces tus manos entre las rosas.",
        "Ya casi no se distingue dónde termina ella y empiezas tú.",
        "Todas tus muertes anteriores te miran desde las rosas.",
    };
    [Tooltip("Lo que susurran tus versiones anteriores dentro del encuentro")]
    [SerializeField] private string[] fusedEchoes =
    {
        "Ya estuviste aquí.",
        "Esta vez no te apures.",
        "Yo también creí que era real.",
        "Quédate. Quédate con nosotras.",
    };

    [Header("Recompensa")]
    [SerializeField] private string rewardName = "Latido del miedo";
    [SerializeField, TextArea] private string rewardDescription =
        "Late rápido y a destiempo. Es lo primero que sientes, aunque no sea tuyo.";

    [Header("Al resolverse")]
    [SerializeField] private GameObject blocker;             // Lo que cierra el paso (se desactiva)
    [SerializeField] private GameObject[] removeOnResolve;   // Por ejemplo, las rosas negras que la cubren
    [SerializeField] private Transform restingBody;          // El cuerpo, que se acuesta a descansar

    private GameObject rewardModel;

    public string CreatureName => creatureName;
    public Emotion EmotionType => emotion;

    // El color de las rosas que la cubren
    public Color RoseColor
    {
        get
        {
            switch (emotion)
            {
                case Emotion.Sadness: return new Color(0.2f, 0.3f, 0.65f);
                case Emotion.Anger: return new Color(0.55f, 0.08f, 0.12f);
                case Emotion.Attachment: return new Color(0.75f, 0.4f, 0.55f);
                default: return new Color(0.12f, 0.04f, 0.1f);
            }
        }
    }

    // El color con el que su emoción te inunda si fallas
    public Color FloodColor
    {
        get
        {
            switch (emotion)
            {
                case Emotion.Sadness: return new Color(0.04f, 0.07f, 0.2f);
                case Emotion.Anger: return new Color(0.25f, 0.02f, 0.04f);
                case Emotion.Attachment: return new Color(0.18f, 0.06f, 0.13f);
                default: return new Color(0.1f, 0.03f, 0.12f);
            }
        }
    }
    public string IntroText => FusionLevel > 0 && fusedIntros.Length > 0
        ? fusedIntros[Mathf.Min(FusionLevel, fusedIntros.Length) - 1]
        : introText;
    public string[] FusedEchoes => fusedEchoes;
    public string[] Lines => lines;
    public string ResolvedLine => resolvedLine;
    public string LostLine => lostLine;
    public bool Resolved { get; private set; }

    // Cuántas versiones tuyas ya se fusionaron con ella (0 a 4)
    public int FusionLevel => ExperimentState.GetFusion(Id);
    private string Id => $"{gameObject.scene.name}/{name}";

    void Awake()
    {
        int level = FusionLevel;
        for (int i = 0; i < fusionStages.Length; i++)
        {
            if (fusionStages[i] != null) fusionStages[i].SetActive(i < level);
        }
        SetUpPixelArt(level);
    }

    // En pixel art: su pose, sus rosas y tus cuerpos fusionados van en el dibujo,
    // así que las piezas 3D equivalentes dejan de dibujarse
    private void SetUpPixelArt(int fusion)
    {
        if (restingBody == null) return;

        PixelBillboard billboard = restingBody.GetComponent<PixelBillboard>();
        if (billboard == null) billboard = restingBody.gameObject.AddComponent<PixelBillboard>();
        billboard.Figure = new PixelFigure
        {
            RoseColor = RoseColor,
            Roses = 10,
            Kneeling = emotion == Emotion.Sadness,
            Flame = emotion == Emotion.Sadness,
            Thorns = emotion == Emotion.Anger,
            ArmsForward = emotion == Emotion.Attachment,
            Fused = fusion,
        };

        foreach (GameObject go in removeOnResolve)
        {
            if (go == null) continue;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }
    }

    // Perdiste: tu cuerpo se queda con ella para la próxima vez
    public void AbsorbPlayer()
    {
        ExperimentState.RegisterFusion(Id);
    }

    void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Resolved || Modal.IsOpen || Time.timeScale == 0f) return;
        if (!other.CompareTag("Player")) return;

        EncounterView.Open(this);
    }

    public void Resolve()
    {
        Resolved = true;
        if (blocker != null) blocker.SetActive(false);
        foreach (GameObject go in removeOnResolve)
        {
            if (go != null) go.SetActive(false);
        }

        // Se acuesta en el suelo, en paz
        if (restingBody != null)
        {
            restingBody.rotation = Quaternion.Euler(90f, restingBody.eulerAngles.y, 0f);
            restingBody.position = new Vector3(restingBody.position.x, 0.5f, restingBody.position.z);

            PixelBillboard billboard = restingBody.GetComponent<PixelBillboard>();
            if (billboard != null) billboard.SetResting(true);
        }

        GiveReward();
    }

    private void GiveReward()
    {
        GameObject player = GameObject.FindWithTag("Player");
        Inventory inventory = player != null ? player.GetComponent<Inventory>() : null;

        ItemData beat = ScriptableObject.CreateInstance<ItemData>();
        beat.name = rewardName;
        beat.displayName = rewardName;
        beat.description = rewardDescription;

        // Un pequeño corazón oscuro, para verlo en 3D desde el inventario
        if (rewardModel == null)
        {
            rewardModel = new GameObject($"{rewardName} (modelo)");
            rewardModel.transform.SetParent(transform, false);
            PlantBuilder.Part(PrimitiveType.Sphere, rewardModel.transform, new Vector3(-0.05f, 0.05f, 0f), new Vector3(0.12f, 0.12f, 0.1f),
                Vector3.zero, new Color(0.45f, 0.12f, 0.22f));
            PlantBuilder.Part(PrimitiveType.Sphere, rewardModel.transform, new Vector3(0.05f, 0.05f, 0f), new Vector3(0.12f, 0.12f, 0.1f),
                Vector3.zero, new Color(0.45f, 0.12f, 0.22f));
            PlantBuilder.Part(PrimitiveType.Cube, rewardModel.transform, new Vector3(0f, -0.03f, 0f), new Vector3(0.12f, 0.12f, 0.1f),
                new Vector3(0f, 0f, 45f), new Color(0.45f, 0.12f, 0.22f));
            rewardModel.SetActive(false);
        }
        beat.worldModel = rewardModel;

        if (inventory != null && inventory.Add(beat))
        {
            GameHUD.ShowMessage($"Obtuviste: {rewardName}");
        }
        else
        {
            GameHUD.ShowMessage("Sientes algo latir, pero no tienes dónde guardarlo.");
        }
    }
}

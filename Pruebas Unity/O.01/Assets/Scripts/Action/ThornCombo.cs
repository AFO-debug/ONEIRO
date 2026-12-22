using UnityEngine;

// La Espina: un tallo que sale del guante. Clic izquierdo encadena tres golpes.
// Cada golpe arranca espinas; en el pulso arranca más y atraviesa el escudo.
// Tres golpes seguidos en el pulso aturden. Va en el Player.
[RequireComponent(typeof(ActionMovement), typeof(PulseClock), typeof(Existence))]
public class ThornCombo : MonoBehaviour
{
    private static readonly float[] Duration = { 0.36f, 0.36f, 0.55f };
    private static readonly float[] HitTime = { 0.11f, 0.11f, 0.2f };
    private static readonly int[] Thorns = { 1, 1, 2 };

    private static readonly Color OffBeatColor = new Color(0.55f, 0.62f, 0.78f, 0.9f);
    private static readonly Color OnBeatColor = new Color(1f, 0.55f, 0.68f, 1f);

    [SerializeField] private float reach = 2.6f;
    [SerializeField] private float halfAngle = 75f;
    [SerializeField] private float aimRange = 4.5f;         // Gira solo hacia un enemigo a esta distancia
    [SerializeField] private float comboWindow = 0.9f;      // Tiempo para seguir la cadena
    [SerializeField] private float clickBuffer = 0.22f;
    [SerializeField] private int beatBonus = 2;             // Espinas de más por golpear en el pulso
    [SerializeField] private float beatExistence = 3f;      // Existencia que ganas por cada golpe en el pulso

    private ActionMovement movement;
    private PulseClock pulse;
    private Existence existence;

    private int step = -1;           // -1 = sin atacar
    private int nextStep;
    private int beatsInRow;
    private float stepTime;
    private float lastEnd = -10f;
    private float clickTime = -10f;
    private bool clickOnBeat;
    private bool hitOnBeat;
    private bool hitDone;

    private Transform thornPivot;
    private Renderer thorn;
    private MaterialPropertyBlock block;

    // Para la pantalla: cuándo fue el último golpe y si iba en el pulso
    public float LastAttackTime { get; private set; } = -10f;
    public bool LastAttackOnBeat { get; private set; }

    void Awake()
    {
        movement = GetComponent<ActionMovement>();
        pulse = GetComponent<PulseClock>();
        existence = GetComponent<Existence>();
        existence.Hurt += OnHurt;
    }

    void OnDestroy()
    {
        if (existence != null) existence.Hurt -= OnHurt;
    }

    // En Start y no en Awake: InvisibleProtagonist deja de dibujar todo lo que el
    // jugador ya tenía encima cuando se agrega
    void Start()
    {
        block = new MaterialPropertyBlock();
        thornPivot = new GameObject("Espina").transform;
        thornPivot.SetParent(transform, false);
        thornPivot.localPosition = new Vector3(0f, 0.15f, 0f);

        Transform stem = PlantBuilder.Part(PrimitiveType.Cube, thornPivot, new Vector3(0f, 0f, 1.45f),
            new Vector3(0.09f, 0.09f, 2f), Vector3.zero, OffBeatColor);
        thorn = stem.GetComponent<Renderer>();
        Shader glow = Shader.Find("Oneiro/GlowTint");
        if (glow != null) thorn.sharedMaterial = new Material(glow);
        thorn.enabled = false;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || Modal.IsOpen) return;

        if (Input.GetMouseButtonDown(0))
        {
            clickTime = Time.time;
            clickOnBeat = pulse.OnBeat; // Cuenta cuándo pulsaste, no cuándo sale el golpe
        }

        if (movement.IsBlinking) EndStep(); // El Parpadeo cancela el golpe
        if (step >= 0) UpdateStep();
        if (step < 0 && !movement.IsBlinking && Time.time - clickTime <= clickBuffer) StartStep();
    }

    private void StartStep()
    {
        if (Time.time - lastEnd > comboWindow)
        {
            nextStep = 0;
            beatsInRow = 0;
        }
        step = nextStep;
        stepTime = 0f;
        hitDone = false;
        hitOnBeat = clickOnBeat;
        beatsInRow = hitOnBeat ? beatsInRow + 1 : 0;
        clickTime = -10f;

        LastAttackTime = Time.unscaledTime;
        LastAttackOnBeat = hitOnBeat;

        // Se orienta solo hacia el enemigo más cercano y da un paso hacia él
        Vector3 forward = transform.forward;
        float lunge = 0.6f;
        ThornGuardian target = ThornGuardian.Nearest(transform.position, aimRange);
        if (target != null)
        {
            Vector3 to = Flat(target.transform.position - transform.position);
            if (to.sqrMagnitude > 0.01f) forward = to.normalized;
            lunge = Mathf.Clamp(to.magnitude - 1.6f, 0f, 1.8f);
        }
        transform.rotation = Quaternion.LookRotation(forward);
        movement.Push(forward * (lunge / 0.12f), 0.12f);
        movement.Hold(Duration[step] * 0.8f);

        block.SetColor("_Color", hitOnBeat ? OnBeatColor : OffBeatColor);
        thorn.SetPropertyBlock(block);
        thorn.enabled = true;
        ActionSounds.Play(ActionSounds.Swing, 0.6f);
    }

    private void UpdateStep()
    {
        stepTime += Time.deltaTime;
        AnimateThorn(Mathf.Clamp01(stepTime / Duration[step]));

        if (!hitDone && stepTime >= HitTime[step])
        {
            hitDone = true;
            Strike();
        }
        if (step >= 0 && stepTime >= Duration[step]) EndStep();
    }

    private void EndStep()
    {
        if (step < 0) return;
        nextStep = (step + 1) % Duration.Length;
        if (nextStep == 0) beatsInRow = 0;
        step = -1;
        lastEnd = Time.time;
        thorn.enabled = false;
    }

    private void Strike()
    {
        int amount = Thorns[step] + (hitOnBeat ? beatBonus : 0) + (existence.IsStrong ? 1 : 0);
        bool stuns = step == Duration.Length - 1 && beatsInRow >= Duration.Length;

        // Copia: rematar a uno lo saca de la lista mientras se recorre
        foreach (ThornGuardian guardian in ThornGuardian.All.ToArray())
        {
            Vector3 to = guardian.transform.position - transform.position;
            if (Mathf.Abs(to.y) > 2f || Flat(to).magnitude > reach || Vector3.Angle(transform.forward, Flat(to)) > halfAngle) continue;

            bool landed = guardian.TakeHit(amount, hitOnBeat, stuns, transform.position);
            if (landed)
            {
                if (hitOnBeat) existence.Gain(beatExistence);
            }
            else
            {
                movement.Push(-Flat(to).normalized * 7f, 0.14f); // El escudo te devuelve
            }
        }
    }

    private void OnHurt(Vector3 from)
    {
        EndStep();
        beatsInRow = 0;
        Vector3 away = Flat(transform.position - from);
        movement.Push((away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * 9f, 0.18f);
    }

    // Dos barridos cruzados y una estocada larga
    private void AnimateThorn(float t)
    {
        float swing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.8f));
        float length = 1f;
        Quaternion rotation;
        switch (step)
        {
            case 0: rotation = Quaternion.Euler(Mathf.Lerp(-25f, 15f, swing), Mathf.Lerp(-85f, 75f, swing), 0f); break;
            case 1: rotation = Quaternion.Euler(Mathf.Lerp(20f, -15f, swing), Mathf.Lerp(85f, -75f, swing), 0f); break;
            default:
                rotation = Quaternion.identity;
                length = Mathf.Lerp(0.3f, 1.25f, Mathf.Clamp01((t - 0.2f) * 6f));
                break;
        }
        thornPivot.localRotation = rotation;
        thornPivot.localScale = new Vector3(1f, 1f, length);
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}

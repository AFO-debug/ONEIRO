using UnityEngine;

// Mecánica de enfocar: mantener F para concentrarse en el sueño.
// Mientras enfocas, los enemigos se detienen. La concentración se gasta y se
// recarga sola; si se agota, hay que soltar F antes de poder volver a enfocar.
// Va en el Player (GameBootstrap lo añade solo).
public class FocusController : MonoBehaviour
{
    [SerializeField] private KeyCode focusKey = KeyCode.F;
    [SerializeField] private bool limitedFocus = true;
    [SerializeField] private float maxFocusTime = 5f;    // Segundos seguidos que se puede enfocar
    [SerializeField] private float rechargeRate = 1f;    // Segundos de concentración recuperados por segundo
    [SerializeField] private float rechargeDelay = 1f;   // Espera tras soltar F antes de recargar

    private float energy;
    private float rechargeTimer;
    private bool exhausted;
    private float effect; // 0..1, para que el efecto visual entre y salga suave

    public bool IsFocusing { get; private set; }
    public float Energy01 => maxFocusTime > 0f ? energy / maxFocusTime : 1f;

    void Awake()
    {
        energy = maxFocusTime;
    }

    void Update()
    {
        bool held = Input.GetKey(focusKey);
        if (exhausted && !held) exhausted = false;

        bool canFocus = !Modal.IsOpen && Time.timeScale > 0f && !exhausted && (!limitedFocus || energy > 0f);
        IsFocusing = held && canFocus;

        if (limitedFocus) UpdateEnergy();

        effect = Mathf.MoveTowards(effect, IsFocusing ? 1f : 0f, Time.unscaledDeltaTime * 4f);
    }

    private void UpdateEnergy()
    {
        if (IsFocusing)
        {
            energy -= Time.deltaTime;
            rechargeTimer = rechargeDelay;
            if (energy <= 0f)
            {
                energy = 0f;
                exhausted = true;
                IsFocusing = false;
            }
        }
        else
        {
            rechargeTimer -= Time.deltaTime;
            if (rechargeTimer <= 0f) energy = Mathf.Min(maxFocusTime, energy + rechargeRate * Time.deltaTime);
        }
    }

    void OnGUI()
    {
        if (Modal.IsOpen) return;

        // Viñeta fría alrededor de la pantalla mientras enfocas
        if (effect > 0f)
        {
            HudTextures.DrawFullScreen(HudTextures.Vignette, new Color(0.55f, 0.65f, 0.85f, 0.85f * effect));
        }

        // Barra de concentración, solo cuando no está llena
        if (limitedFocus && energy < maxFocusTime)
        {
            Vector2 screen = GameHUD.BeginScaledGUI();
            Rect back = new Rect(40f, screen.y - 50f, 220f, 8f);
            HudTextures.DrawRect(back, new Color(0f, 0f, 0f, 0.6f));
            Color fill = exhausted ? new Color(0.85f, 0.45f, 0.5f) : GameHUD.PaleBlue;
            HudTextures.DrawRect(new Rect(back.x, back.y, back.width * Energy01, back.height), fill);
        }
    }
}

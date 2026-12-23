using UnityEngine;

// Las tres armas viven en la mano derecha del esqueleto. Aquí se muestra una sola:
// la que entra crece de golpe entre pétalos y la que sale desaparece.
public class WeaponRack : MonoBehaviour
{
    private const float GrowTime = 0.09f;

    // En el orden de Weapon: tijeras, martillo, regadera
    [SerializeField] private Transform[] bones;
    [SerializeField] private Transform[] tips;
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private WeaponTrail trail;

    private static readonly Color[] Colors =
    {
        new Color(0.72f, 0.56f, 0.86f), new Color(0.86f, 0.2f, 0.32f), new Color(0.45f, 0.62f, 0.95f)
    };

    private float shownAt = -1f;

    public Weapon Current { get; private set; } = Weapon.Scissors;
    public Vector3 Muzzle => tips[(int)Weapon.WateringCan].position;
    public Vector3 Tip => tips[(int)Current].position;
    public Color CurrentColor => Colors[(int)Current];

    void Start() => Refresh();

    public void Show(Weapon weapon)
    {
        if (weapon == Current) return;
        Effects.Petals(Tip, CurrentColor, 8, 2f);
        Current = weapon;
        shownAt = Time.time;
        SetTrail(false);
        Refresh();
        Effects.Petals(bones[(int)weapon].position, CurrentColor, 12, 3f);
        Sounds.Play(Sounds.Swap, 0.35f);
    }

    public void SetTrail(bool on)
    {
        if (on) trail.Begin(bones[(int)Current], tips[(int)Current], CurrentColor);
        else trail.End();
    }

    private void Refresh()
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = i == (int)Current;
    }

    // Después de la animación, que también escribe en estos huesos
    void LateUpdate()
    {
        float t = shownAt < 0f ? 1f : Mathf.Clamp01((Time.time - shownAt) / GrowTime);
        bones[(int)Current].localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, t);
    }
}

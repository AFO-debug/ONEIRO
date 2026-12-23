using System.Collections;
using UnityEngine;

public enum PromptKey { LeftClick, RightClick, F }

// El remate: tres teclas a tiempo, una por arma. Las dos primeras (tijeras y martillo) salen en
// orden al azar; la última siempre es F, el disparo. Si se falla una, el enemigo se suelta.
public class Finisher : MonoBehaviour
{
    private const float Range = 3.4f;
    private const float Gap = 1.6f; // Distancia entre los dos: la de las animaciones

    [SerializeField] private Player player;
    [SerializeField] private float firstWindow = 1.15f; // Segundos para apretar la primera tecla
    [SerializeField] private float fasterEach = 0.15f;  // Cada tecla da un poco menos de tiempo
    [SerializeField] private float slowMotion = 0.35f;
    [SerializeField] private float healing = 25f;

    private Enemy enemy;
    private float side = 1f;
    private float started;

    public bool IsActive { get; private set; }

    // Para la pantalla
    public bool PromptVisible { get; private set; }
    public PromptKey Prompt { get; private set; }
    public float PromptLeft { get; private set; } // 1 = recién aparece, 0 = se acabó el tiempo
    public int Step { get; private set; }
    public float ResultTime { get; private set; } = -10f;
    public bool ResultGood { get; private set; }

    public Enemy Candidate => IsActive || !player.CanFinish ? null : Enemy.NearestStunned(player.transform.position, Range);

    public bool TryBegin()
    {
        Enemy target = Candidate;
        if (target == null) return false;
        enemy = target;
        StartCoroutine(Run());
        return true;
    }

    private IEnumerator Run()
    {
        IsActive = true;
        Step = 0;
        started = Time.unscaledTime;
        side = Random.value < 0.5f ? -1f : 1f;
        player.BeginFinisher();
        enemy.Capture();
        player.Rack.Show(Weapon.Scissors);
        player.PlayClip("RemateEspera", 0.18f, true);
        yield return StepIn();

        bool scissorsFirst = Random.value < 0.5f;
        PromptKey[] order =
        {
            scissorsFirst ? PromptKey.LeftClick : PromptKey.RightClick,
            scissorsFirst ? PromptKey.RightClick : PromptKey.LeftClick,
            PromptKey.F
        };

        for (Step = 0; Step < order.Length; Step++)
        {
            yield return Ask(order[Step], firstWindow - fasterEach * Step);
            if (!ResultGood)
            {
                Finish(false);
                yield break;
            }
            yield return Perform(order[Step]);
        }
        Finish(true);
    }

    // Se acomodan frente a frente
    private IEnumerator StepIn()
    {
        Vector3 toEnemy = Arena.Direction(player.transform.position, enemy.transform.position, player.transform.forward);
        Vector3 from = player.transform.position, to = Arena.Clamp(enemy.transform.position - toEnemy * Gap);
        Quaternion playerTurn = player.transform.rotation, enemyTurn = enemy.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            player.transform.SetPositionAndRotation(Vector3.Lerp(from, to, s), Quaternion.Slerp(playerTurn, Quaternion.LookRotation(toEnemy), s));
            enemy.transform.rotation = Quaternion.Slerp(enemyTurn, Quaternion.LookRotation(-toEnemy), s);
            yield return null;
        }
        player.transform.SetPositionAndRotation(to, Quaternion.LookRotation(toEnemy));
        enemy.transform.rotation = Quaternion.LookRotation(-toEnemy);
    }

    private IEnumerator Ask(PromptKey key, float window)
    {
        Prompt = key;
        PromptLeft = 1f;
        PromptVisible = true;
        TimeControl.Slow(slowMotion);
        Sounds.Play(Sounds.Prompt, 0.5f);

        bool answered = false, good = false;
        yield return null; // El clic del golpe anterior no cuenta
        for (float left = window; left > 0f && !answered; left -= Time.unscaledDeltaTime)
        {
            PromptLeft = left / window;
            if (CombatCamera.Playing)
            {
                bool light = Input.GetMouseButtonDown(0), heavy = Input.GetMouseButtonDown(1), shoot = Input.GetKeyDown(KeyCode.F);
                if (light || heavy || shoot)
                {
                    answered = true;
                    good = key == PromptKey.LeftClick ? light : key == PromptKey.RightClick ? heavy : shoot;
                }
            }
            else left += Time.unscaledDeltaTime; // Con el ratón suelto (Esc) el tiempo no corre
            yield return null;
        }

        PromptVisible = false;
        TimeControl.Normal();
        ResultGood = good;
        ResultTime = Time.unscaledTime;
        Sounds.Play(good ? Sounds.Success : Sounds.Fail, 0.5f);
    }

    private IEnumerator Perform(PromptKey key)
    {
        switch (key)
        {
            case PromptKey.LeftClick:
                Begin("RemateTijera", Weapon.Scissors);
                yield return Impacts(new[] { 7, 12, 22 }, false);
                Sounds.Play(Sounds.Snip, 0.8f);
                yield return Until(31);
                break;
            case PromptKey.RightClick:
                Begin("RemateMartillo", Weapon.Hammer);
                yield return Impacts(new[] { 13 }, true);
                yield return Until(32);
                break;
            default:
                Begin("RemateDisparo", Weapon.WateringCan);
                yield return Until(26);
                Blast();
                yield return Until(35);
                enemy.Shatter();
                TimeControl.Normal();
                yield return Until(52);
                break;
        }
        if (key != PromptKey.F)
        {
            player.Rack.SetTrail(false);
            player.PlayClip("RemateEspera", 0.22f, true);
            enemy.PlayClip("Aturdida", 0.22f, true);
            if (player.Rack.Current != Weapon.Scissors) player.Rack.Show(Weapon.Scissors);
        }
    }

    private float performed;

    private void Begin(string clip, Weapon weapon)
    {
        performed = 0f;
        player.Rack.Show(weapon);
        if (weapon != Weapon.WateringCan) player.Rack.SetTrail(true);
        player.PlayClip(clip, 0.1f, true);
        enemy.PlayClip(clip, 0.1f, true); // El mismo nombre en los dos: están hechas en pareja
        Sounds.Play(weapon == Weapon.Hammer ? Sounds.Whoosh : Sounds.Slash, 0.5f);
    }

    private IEnumerator Until(int frame)
    {
        while (performed < frame / 30f)
        {
            yield return null;
            performed += Time.deltaTime;
        }
    }

    private IEnumerator Impacts(int[] frames, bool heavy)
    {
        foreach (int frame in frames)
        {
            yield return Until(frame);
            bool strong = heavy || frame == frames[frames.Length - 1];
            enemy.Flash(new Color(1f, 0.85f, 0.95f, 0.8f));
            Effects.Petals(enemy.transform.position + Vector3.up * 1.3f, player.Rack.CurrentColor, strong ? 30 : 14, strong ? 6f : 4f);
            Sounds.Play(strong ? Sounds.HitHeavy : Sounds.HitLight, 0.7f);
            TimeControl.Freeze(strong ? 0.08f : 0.03f, strong ? 0.2f : 0.5f);
            player.View.Shake(strong ? 0.35f : 0.15f);
            player.CountHits(1);
        }
    }

    private void Blast()
    {
        Vector3 center = enemy.transform.position;
        Effects.Petals(player.Rack.Muzzle, new Color(0.55f, 0.8f, 1f), 60, 8f);
        Effects.Ring(center, new Color(0.65f, 0.85f, 1f), 6f, 0.55f);
        Sounds.Play(Sounds.BigShot, 0.9f);
        TimeControl.Freeze(0.08f, 0.2f);
        TimeControl.Slow(0.45f);
        player.View.Shake(0.7f);
        player.CountHits(1);

        // La onda tira a los que estén cerca
        foreach (Enemy other in Enemy.Snapshot())
        {
            if (other != enemy && Arena.Flat(other.transform.position - center).magnitude < 6f)
            {
                other.TakeHit(25f, HitKind.Slam, center, new Color(0.55f, 0.8f, 1f));
            }
        }
    }

    private void Finish(bool success)
    {
        PromptVisible = false;
        TimeControl.Normal();
        Vector3 place = enemy != null ? enemy.transform.position : player.transform.position + player.transform.forward;
        if (success) player.Heal(healing);
        else enemy.Release();
        IsActive = false;
        player.EndFinisher(success, place);
        enemy = null;
    }

    // De costado, un poco abajo, acercándose despacio
    public void CameraPose(out Vector3 position, out Quaternion rotation)
    {
        Transform p = player.transform;
        Vector3 middle = p.position + p.forward * (Gap * 0.5f) + Vector3.up * 1.15f;
        float close = Mathf.Lerp(4.6f, 3.6f, Mathf.Clamp01((Time.unscaledTime - started) / 4f));
        Vector3 offset = (p.right * side * 0.92f - p.forward * 0.4f).normalized * close + Vector3.up * 0.25f;
        position = middle + offset;
        rotation = Quaternion.LookRotation(middle - position);
    }
}

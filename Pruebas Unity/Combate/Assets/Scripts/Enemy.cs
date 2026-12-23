using System.Collections.Generic;
using UnityEngine;

// Una estatua que bajó del pedestal. Camina hacia el jugador, espera su turno y golpea con los dos brazos.
// Con poca vida queda aturdida un momento: ahí se puede rematar con E.
public class Enemy : MonoBehaviour
{
    private enum State { Rise, Walk, Attack, Hit, Air, Down, Stunned, Captive, Dead }

    private const float AttackHitTime = 25f / 30f;
    private const float CommitTime = 0.4f;  // Desde aquí un golpe liviano ya no interrumpe su ataque
    private const float AttackLength = 50f / 30f;
    private const float DownLength = 54f / 30f;
    private const float RiseLength = 0.8f;
    private const float Gravity = 17f;
    private const float Body = 0.55f; // Radio
    private const float Height = 2.1f;
    private const int MaxAttackers = 2; // Cuántas pueden atacar a la vez

    public static readonly List<Enemy> All = new List<Enemy>();
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    [SerializeField] private Animator animator;
    [SerializeField] private Renderer body;
    [SerializeField] private float maxHealth = 90f;
    [SerializeField] private float speed = 2.1f;
    [SerializeField] private float damage = 12f;
    [SerializeField] private float stunAt = 0.35f;    // Fracción de vida con la que queda aturdida
    [SerializeField] private float stunTime = 5f;

    private Player player;
    private State state;
    private float stateTime, stateLength;
    private float health;
    private float nextAttack;
    private bool attackDone;
    private bool wasStunned, stunOnLanding;
    private bool otherSide;
    private float verticalSpeed;
    private Vector3 push;
    private Vector3 walk;   // Lo que camina ahora, suavizado
    private Vector3 facing; // Hacia dónde queda mirando al recibir un golpe
    private float orbit;
    private string playing;
    private Color flash;
    private float flashTime = -10f;
    private MaterialPropertyBlock block;

    public bool IsStunned => state == State.Stunned;
    public bool IsAlive => state != State.Dead;
    public float HealthFraction => health / maxHealth;
    public float LastHurt { get; private set; } = -10f;
    public Animator Animator => animator;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Appear(Player target)
    {
        player = target;
        health = maxHealth;
        block = new MaterialPropertyBlock();
        nextAttack = Time.time + Random.Range(1f, 2.4f);
        orbit = Random.value < 0.5f ? -1f : 1f;
        speed *= Random.Range(0.85f, 1.2f);
        FacePlayer(1000f);
        Enter(State.Rise, RiseLength);
        PlayClip("Quieto", 0f);
        transform.localScale = Vector3.one * 0.01f;
        Effects.Petals(transform.position + Vector3.up * 0.5f, new Color(0.5f, 0.4f, 0.7f), 20, 4f);
    }

    // ---------- Buscar enemigos ----------

    // Copia: un golpe puede sacar a uno de la lista mientras se recorre
    public static Enemy[] Snapshot() => All.ToArray();

    // El más cercano, prefiriendo a los que están hacia donde se mira
    public static Enemy Best(Vector3 from, Vector3 direction, float range)
    {
        Enemy best = null;
        float bestScore = float.MaxValue;
        foreach (Enemy enemy in All)
        {
            if (!enemy.IsAlive || enemy.state == State.Rise) continue;
            Vector3 to = Arena.Flat(enemy.transform.position - from);
            if (to.magnitude > range) continue;
            float score = to.magnitude + Vector3.Angle(direction, to) * 0.03f;
            if (score < bestScore)
            {
                bestScore = score;
                best = enemy;
            }
        }
        return best;
    }

    public static Enemy NearestStunned(Vector3 from, float range)
    {
        Enemy best = null;
        foreach (Enemy enemy in All)
        {
            if (!enemy.IsStunned) continue;
            float distance = Arena.Flat(enemy.transform.position - from).magnitude;
            if (distance > range) continue;
            range = distance;
            best = enemy;
        }
        return best;
    }

    public bool Contains(Vector3 point, float margin)
    {
        if (!IsAlive || state == State.Rise) return false;
        Vector3 to = point - transform.position;
        float top = state == State.Down ? 0.7f : Height;
        return to.y > -margin && to.y < top + margin && Arena.Flat(to).magnitude < Body + margin;
    }

    // ---------- Vida diaria ----------

    void Update()
    {
        if (player == null) return;
        stateTime += Time.deltaTime;
        push = Vector3.Lerp(push, Vector3.zero, 1f - Mathf.Exp(-6f * Time.deltaTime));

        switch (state)
        {
            case State.Rise:
                transform.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, stateTime / RiseLength);
                if (stateTime >= stateLength) Enter(State.Walk);
                break;
            case State.Walk: UpdateWalk(); break;
            case State.Attack: UpdateAttack(); break;
            case State.Hit:
                TurnTo(facing, 22f);
                if (stateTime >= stateLength) Enter(State.Walk);
                break;
            case State.Air:
                TurnTo(facing, 22f);
                UpdateAir();
                break;
            case State.Down:
                if (stateTime < stateLength) break;
                if (stunOnLanding) Stun();
                else Enter(State.Walk);
                break;
            case State.Stunned:
                if (stateTime < stateLength) break;
                health = Mathf.Max(health, maxHealth * 0.5f); // Se recupera un poco si nadie la remata
                Enter(State.Walk);
                break;
            case State.Dead:
                if (stateTime >= stateLength) Crumble();
                return;
        }

        if (state != State.Captive)
        {
            transform.position = Arena.Clamp(transform.position + push * Time.deltaTime);
            KeepApart();
        }
        Paint();
    }

    private void UpdateWalk()
    {
        FacePlayer(7f);
        Vector3 to = Arena.Flat(player.transform.position - transform.position);
        float distance = to.magnitude;
        bool calm = player.Finisher.IsActive || player.IsDead; // Nadie interrumpe un remate
        bool turn = !calm && Time.time >= nextAttack && Attackers() < MaxAttackers;

        if (turn && distance < 2f)
        {
            Enter(State.Attack, AttackLength);
            attackDone = false;
            PlayClip("Atacar", 0.12f, true);
            return;
        }

        // Si no es su turno, rodea al jugador a cierta distancia
        float wanted = calm ? 5f : turn ? 1.7f : 3.2f;
        Vector3 forward = distance > 0.01f ? to / distance : transform.forward;
        Vector3 move = Vector3.zero;
        if (distance > wanted + 0.2f) move = forward;
        else if (distance < wanted - 0.7f && !turn) move = -forward * 0.6f;
        else if (!turn && !calm) move = Vector3.Cross(Vector3.up, forward) * orbit * 0.45f;

        walk = Vector3.Lerp(walk, move, 1f - Mathf.Exp(-7f * Time.deltaTime)); // Arranca y frena de a poco
        transform.position += walk * speed * Time.deltaTime;
        PlayClip(move.sqrMagnitude > 0.01f ? "Andar" : "Quieto", 0.28f);
    }

    private static int Attackers()
    {
        int count = 0;
        foreach (Enemy enemy in All) if (enemy.state == State.Attack) count++;
        return count;
    }

    private void UpdateAttack()
    {
        float warning = Mathf.InverseLerp(0.2f, AttackHitTime, stateTime);
        if (!attackDone)
        {
            if (stateTime < 0.65f) FacePlayer(5f);
            Flash(new Color(1f, 0.15f, 0.25f, 0.12f + warning * 0.45f)); // Se enciende antes de golpear: es el momento de esquivar
            if (stateTime > 0.62f && stateTime < AttackHitTime) transform.position += transform.forward * 2.2f * Time.deltaTime;
        }
        if (!attackDone && stateTime >= AttackHitTime)
        {
            attackDone = true;
            Vector3 to = Arena.Flat(player.transform.position - transform.position);
            Effects.Petals(transform.position + transform.forward * 1.2f, new Color(0.5f, 0.4f, 0.7f), 8, 3f);
            if (!player.Finisher.IsActive && to.magnitude < 2.2f && Vector3.Angle(transform.forward, to) < 60f)
            {
                player.TakeDamage(damage, transform.position);
            }
        }
        if (stateTime >= stateLength)
        {
            nextAttack = Time.time + Random.Range(0.9f, 2.2f);
            Enter(State.Walk);
        }
    }

    private void UpdateAir()
    {
        verticalSpeed -= Gravity * Time.deltaTime;
        Vector3 position = transform.position + Vector3.up * verticalSpeed * Time.deltaTime;
        if (position.y <= 0f && verticalSpeed < 0f)
        {
            position.y = 0f;
            transform.position = position;
            Effects.Petals(position, new Color(0.5f, 0.4f, 0.7f), 14, 3f);
            if (health <= 0f) Enter(State.Dead, 0.55f); // Cae y ahí se deshace
            else Enter(State.Down, DownLength);
            PlayClip("Tirado", 0.07f, true);
            return;
        }
        transform.position = position;
    }

    private void KeepApart()
    {
        foreach (Enemy other in All)
        {
            if (other == this || !other.IsAlive) continue;
            Vector3 away = Arena.Flat(transform.position - other.transform.position);
            float overlap = Body * 2.2f - away.magnitude;
            if (overlap > 0f && away.sqrMagnitude > 0.0001f) transform.position += away.normalized * overlap * Mathf.Min(1f, 6f * Time.deltaTime);
        }
        if (transform.position.y > 0.8f || state == State.Down) return;
        Vector3 fromPlayer = Arena.Flat(transform.position - player.transform.position);
        float inside = 1.05f - fromPlayer.magnitude;
        if (inside > 0f) transform.position += (fromPlayer.sqrMagnitude > 0.0001f ? fromPlayer.normalized : transform.forward) * inside;
    }

    // ---------- Recibir golpes ----------

    public bool TakeHit(float amount, HitKind kind, Vector3 from, Color color)
    {
        if (!IsAlive || state == State.Captive || state == State.Rise) return false;
        if (state == State.Stunned && stateTime < 0.45f) return false; // Que el mismo combo no le robe el remate al jugador

        health -= amount;
        LastHurt = Time.time;
        Flash(new Color(1f, 0.85f, 0.95f, 0.8f));
        Vector3 away = Arena.Direction(from, transform.position, -transform.forward);
        Effects.Petals(transform.position + Vector3.up * 1.2f, color, kind == HitKind.Light ? 7 : 16, kind == HitKind.Light ? 3f : 5f);

        bool stun = !wasStunned && health <= maxHealth * stunAt;
        if (stun)
        {
            wasStunned = true;
            health = Mathf.Max(health, maxHealth * 0.12f); // La primera vez no muere: queda lista para el remate
        }

        if (kind == HitKind.Launch || kind == HitKind.Slam || state == State.Air)
        {
            stunOnLanding |= stun;
            Launch(kind, away);
            return true;
        }
        if (health <= 0f)
        {
            push = away * 5f;
            Die();
            return true;
        }
        if (stun)
        {
            push = away * 3f;
            Stun();
            return true;
        }
        if (state == State.Down) return true; // En el suelo recibe el daño, pero sigue levantándose
        // Encendida en rojo, la tijera ya no la frena: hay que esquivar o usar el martillo
        if (state == State.Attack && kind == HitKind.Light && !attackDone && stateTime > CommitTime) return true;
        push = away * (kind == HitKind.Heavy ? 8f : 3f);

        otherSide = !otherSide;
        Enter(State.Hit, kind == HitKind.Heavy ? 0.75f : 0.5f);
        nextAttack = Mathf.Max(nextAttack, Time.time + 0.6f);
        facing = -away;
        PlayClip(otherSide ? "GolpeA" : "GolpeB", 0.06f, true);
        return true;
    }

    private void Launch(HitKind kind, Vector3 away)
    {
        bool flying = state == State.Air;
        facing = -away;
        if (kind == HitKind.Launch) { verticalSpeed = 8.2f; push = away * 2f; }
        else if (kind == HitKind.Slam && flying) { verticalSpeed = -14f; push = away * 2f; } // De vuelta al suelo
        else if (kind == HitKind.Slam) { verticalSpeed = 5f; push = away * 9f; }
        else { verticalSpeed = Mathf.Max(verticalSpeed, 3.6f); push = away * 1.5f; } // En el aire, cada golpe la sostiene
        if (!flying)
        {
            Enter(State.Air);
            PlayClip("Aire", 0.1f, true);
        }
    }

    private void Stun()
    {
        stunOnLanding = false;
        Enter(State.Stunned, stunTime);
        PlayClip("Aturdida", 0.22f, true);
        Sounds.Play(Sounds.Stunned, 0.35f);
    }

    private void Die()
    {
        Enter(State.Dead, 34f / 30f);
        PlayClip("Morir", 0.1f, true);
    }

    private void Crumble()
    {
        Effects.Petals(transform.position + Vector3.up * 0.4f, new Color(0.76f, 0.18f, 0.3f), 30, 4f);
        Destroy(gameObject);
    }

    // ---------- Remate ----------

    public void Capture()
    {
        push = Vector3.zero;
        transform.position = Arena.Flat(transform.position);
        Enter(State.Captive);
        PlayClip("Aturdida", 0.1f);
    }

    public void Release()
    {
        health = maxHealth * 0.4f;
        nextAttack = Time.time + 1.5f;
        Enter(State.Walk);
    }

    public void Shatter()
    {
        Vector3 center = transform.position + Vector3.up * 1.3f;
        Effects.Petals(center, new Color(0.9f, 0.25f, 0.4f), 70, 8f);
        Effects.Petals(center, new Color(0.5f, 0.4f, 0.72f), 50, 7f);
        health = 0f;
        state = State.Dead;
        Destroy(gameObject);
    }

    // ---------- Apariencia ----------

    public void Flash(Color color)
    {
        flash = color;
        flashTime = Time.unscaledTime;
    }

    private void Paint()
    {
        Color now = flash;
        now.a *= Mathf.Clamp01(1f - (Time.unscaledTime - flashTime) / 0.16f);
        if (state == State.Stunned) now = new Color(1f, 0.6f, 0.75f, 0.12f + 0.12f * Mathf.Sin(Time.time * 9f));
        block.SetColor(FlashId, now);
        body.SetPropertyBlock(block);
    }

    private void FacePlayer(float turnSpeed)
    {
        Vector3 direction = Arena.Direction(transform.position, player.transform.position, transform.forward);
        TurnTo(direction, turnSpeed);
    }

    private void TurnTo(Vector3 direction, float turnSpeed)
    {
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
    }

    private void Enter(State next, float length = 0f)
    {
        if (state == State.Rise && next != State.Rise) transform.localScale = Vector3.one;
        state = next;
        walk = Vector3.zero;
        stateTime = 0f;
        stateLength = length;
    }

    public void PlayClip(string clip, float fade, bool restart = false)
    {
        if (playing == clip && !restart) return;
        playing = clip;
        animator.CrossFadeInFixedTime(clip, fade, 0, 0f);
    }
}

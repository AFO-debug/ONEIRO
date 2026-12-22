using System;
using System.Collections.Generic;
using UnityEngine;

// La espinada: la ira que salió mal. Una versión fallida de ti, cubierta de espinas.
// - De frente su escudo rechaza los golpes, salvo los que van en el pulso.
// - Se encoge, se le enciende el rostro y embiste en el siguiente latido.
// - Si choca contra una pared queda aturdida y sin defensa.
// - Sin espinas cae de rodillas y decides: rematarla (clic) o acompañarla (mantener E).
// La crea ActionArena; todo su cuerpo se arma por código.
[RequireComponent(typeof(CharacterController))]
public class ThornGuardian : MonoBehaviour
{
    private enum State { Idle, Chase, Windup, Charge, Recover, Stunned, Exposed }

    private const float ChaseSpeed = 2.8f;
    private const float ChargeSpeed = 13f;
    private const float ChargeTime = 0.75f;
    private const float ChargeFrom = 6.5f;
    private const float MinWindup = 0.55f;
    private const float RecoverTime = 0.9f;
    private const float WallStunTime = 2.2f;
    private const float ComboStunTime = 1.4f;
    private const float ExposedTime = 8f;
    private const float ExposedGrace = 1f;
    private const float AccompanyTime = 2.5f;
    private const float Damage = 20f;
    private const float FocusSlow = 0.4f; // Enfocar la frena

    private static readonly Color BodyColor = new Color(0.13f, 0.08f, 0.12f);
    private static readonly Color ThornColor = new Color(0.3f, 0.05f, 0.1f);
    private static readonly Color CalmFace = new Color(0.75f, 0.6f, 0.7f, 0.6f);
    private static readonly Color AngryFace = new Color(1f, 0.15f, 0.2f, 1f);

    // Todas las que siguen en pie o de rodillas
    public static readonly List<ThornGuardian> All = new List<ThornGuardian>();

    private readonly List<Transform> thorns = new List<Transform>();
    private Transform figure;
    private Transform thornRoot;
    private Renderer face;
    private MaterialPropertyBlock block;

    private Transform player;
    private Existence existence;
    private ActionMovement movement;
    private FocusController focus;
    private PulseClock pulse;

    private State state = State.Idle;
    private float stateTime;
    private float stunTime;
    private float cooldown = 1f;
    private float vertical;
    private float speedFactor = 1f;
    private bool chargeLanded;
    private bool beatHeard;
    private Vector3 chargeDirection;

    public CharacterController Body { get; private set; }
    public bool IsExposed => state == State.Exposed;
    public float Accompanied01 { get; private set; }

    // true = la acompañaste, false = la remataste
    public event Action<ThornGuardian, bool> Resolved;

    public static ThornGuardian Create(Vector3 position, int thornCount, float speedFactor)
    {
        GameObject go = new GameObject("La espinada") { layer = 2 }; // Ignore Raycast: no empuja la cámara
        go.transform.position = position;
        CharacterController body = go.AddComponent<CharacterController>();
        body.height = 2.2f;
        body.radius = 0.55f;
        body.stepOffset = 0.4f;
        ThornGuardian guardian = go.AddComponent<ThornGuardian>();
        guardian.speedFactor = speedFactor;
        guardian.BuildBody(thornCount);
        return guardian;
    }

    public static ThornGuardian Nearest(Vector3 position, float range)
    {
        ThornGuardian best = null;
        float bestDistance = range;
        foreach (ThornGuardian guardian in All)
        {
            float distance = Vector3.Distance(position, guardian.transform.position);
            if (distance > bestDistance) continue;
            best = guardian;
            bestDistance = distance;
        }
        return best;
    }

    void Awake()
    {
        Body = GetComponent<CharacterController>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable() => All.Add(this);

    void OnDisable() => All.Remove(this);

    void Start()
    {
        GameObject found = GameObject.FindWithTag("Player");
        if (found == null)
        {
            enabled = false;
            return;
        }
        player = found.transform;
        existence = found.GetComponent<Existence>();
        movement = found.GetComponent<ActionMovement>();
        focus = found.GetComponent<FocusController>();
        pulse = found.GetComponent<PulseClock>();
        pulse.Beat += OnBeat;
    }

    void OnDestroy()
    {
        if (pulse != null) pulse.Beat -= OnBeat;
    }

    private void OnBeat() => beatHeard = true;

    // ---------- Cuerpo ----------

    private void BuildBody(int thornCount)
    {
        figure = new GameObject("Figura").transform;
        figure.SetParent(transform, false);
        PlantBuilder.Part(PrimitiveType.Capsule, figure, Vector3.zero, new Vector3(0.95f, 1.05f, 0.95f), Vector3.zero, BodyColor);
        face = PlantBuilder.Part(PrimitiveType.Cube, figure, new Vector3(0f, 0.62f, 0.42f), new Vector3(0.42f, 0.1f, 0.14f),
            Vector3.zero, CalmFace).GetComponent<Renderer>();
        Shader glow = Shader.Find("Oneiro/GlowTint");
        if (glow != null) face.sharedMaterial = new Material(glow);

        // Espinas en abanico: las primeras forman el escudo, las demás le cubren la espalda
        thornRoot = new GameObject("Espinas").transform;
        thornRoot.SetParent(figure, false);
        for (int i = 0; i < thornCount; i++) AddThorn(i, thornCount);
        SetFace(0f);
    }

    private void AddThorn(int index, int total)
    {
        bool front = index < Mathf.CeilToInt(total * 0.65f);
        float yaw = front ? UnityEngine.Random.Range(-65f, 65f) : UnityEngine.Random.Range(110f, 250f);
        float height = UnityEngine.Random.Range(-0.6f, 0.75f);
        Quaternion outward = Quaternion.Euler(UnityEngine.Random.Range(-25f, 15f), yaw, UnityEngine.Random.Range(0f, 90f));
        Transform thorn = PlantBuilder.Part(PrimitiveType.Cube, thornRoot, Vector3.up * height + outward * Vector3.forward * 0.75f,
            new Vector3(0.13f, 0.13f, UnityEngine.Random.Range(0.6f, 0.95f)), Vector3.zero, ThornColor);
        thorn.localRotation = outward;
        thorns.Add(thorn);
    }

    private void SetFace(float anger)
    {
        block.SetColor("_Color", Color.Lerp(CalmFace, AngryFace, anger));
        face.SetPropertyBlock(block);
        face.transform.localScale = new Vector3(0.42f, Mathf.Lerp(0.1f, 0.24f, anger), 0.14f);
    }

    // ---------- Cada cuadro ----------

    void Update()
    {
        if (Time.timeScale <= 0f) return;

        bool focused = focus != null && focus.IsFocusing && state != State.Exposed;
        float dt = Time.deltaTime * (focused ? FocusSlow : 1f);
        stateTime += dt;
        cooldown -= dt;

        Vector3 toPlayer = Flat(player.position - transform.position);
        float distance = toPlayer.magnitude;
        Vector3 move = Vector3.zero;

        switch (state)
        {
            case State.Idle:
                // Cuanto más existes, desde más lejos te descubre
                if (distance < Mathf.Lerp(6f, 15f, existence.Normalized)) SetState(State.Chase);
                break;

            case State.Chase:
                Face(toPlayer, 240f, dt);
                if (distance > 1.8f) move = transform.forward * ChaseSpeed * speedFactor;
                if (cooldown <= 0f && distance < ChargeFrom) SetState(State.Windup);
                break;

            case State.Windup:
                Face(toPlayer, 360f, dt);
                SetFace(Mathf.Clamp01(stateTime / MinWindup));
                figure.localPosition = Vector3.back * 0.35f * Mathf.Clamp01(stateTime / MinWindup);
                if (stateTime < MinWindup) beatHeard = false;
                else if (beatHeard) StartCharge(); // Siempre sale en un latido
                break;

            case State.Charge:
                move = chargeDirection * ChargeSpeed * speedFactor;
                TryLandCharge(distance);
                if (stateTime >= ChargeTime) SetState(State.Recover);
                break;

            case State.Recover:
                if (stateTime >= RecoverTime) BackToChase();
                break;

            case State.Stunned:
                figure.localRotation = Quaternion.Euler(12f, 0f, Mathf.Sin(stateTime * 9f) * 8f);
                if (stateTime >= stunTime) BackToChase();
                break;

            case State.Exposed:
                UpdateExposed(distance, dt);
                break;
        }

        if (this == null || !isActiveAndEnabled) return; // Se resolvió en este cuadro
        vertical = Body.isGrounded ? -2f : vertical - 25f * dt;
        move.y = vertical;
        Body.Move(move * dt);
    }

    private void SetState(State next)
    {
        state = next;
        stateTime = 0f;
        figure.localPosition = Vector3.zero;
        figure.localRotation = Quaternion.identity;
        if (next != State.Windup) SetFace(next == State.Charge ? 1f : 0f);
    }

    private void BackToChase()
    {
        cooldown = UnityEngine.Random.Range(0.6f, 1.4f);
        SetState(State.Chase);
    }

    private void Face(Vector3 direction, float speed, float dt)
    {
        if (direction.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), speed * dt);
    }

    // ---------- Embestida ----------

    private void StartCharge()
    {
        chargeDirection = transform.forward;
        chargeLanded = false;
        SetState(State.Charge);
    }

    private void TryLandCharge(float distance)
    {
        if (chargeLanded || distance > 1.5f || Mathf.Abs(player.position.y - transform.position.y) > 1.6f) return;
        chargeLanded = true; // Una embestida golpea o se esquiva una sola vez
        if (existence.TakeHit(Damage, transform.position)) SetState(State.Recover);
    }

    // Chocar contra una pared la aturde. El jugador y el suelo no cuentan.
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (state != State.Charge || hit.normal.y > 0.3f || hit.collider is CharacterController) return;
        if (Vector3.Dot(hit.normal, chargeDirection) > -0.4f) return; // Solo rozó
        PetalBurst.Spawn(hit.point, ThornColor, 10);
        ActionSounds.Play(ActionSounds.Block, 0.7f);
        Stun(WallStunTime);
    }

    private void Stun(float seconds)
    {
        stunTime = seconds;
        SetState(State.Stunned);
    }

    // ---------- Recibir golpes ----------

    // Devuelve false si el escudo lo rechazó
    public bool TakeHit(int amount, bool onBeat, bool stuns, Vector3 from)
    {
        if (state == State.Exposed)
        {
            // Un margen para que el combo que la derribó no decida por ti
            if (stateTime >= ExposedGrace) Resolve(false);
            return true;
        }

        bool guarding = state != State.Recover && state != State.Stunned;
        bool fromFront = Vector3.Angle(transform.forward, Flat(from - transform.position)) < 70f;
        if (guarding && fromFront && !onBeat)
        {
            ActionSounds.Play(ActionSounds.Block, 0.5f);
            return false;
        }

        for (int i = 0; i < amount && thorns.Count > 0; i++)
        {
            Transform thorn = thorns[0]; // Primero cae el escudo
            thorns.RemoveAt(0);
            PetalBurst.Spawn(thorn.position, ThornColor, 3);
            Destroy(thorn.gameObject);
        }
        ActionSounds.Play(ActionSounds.Strip, onBeat ? 0.9f : 0.6f);

        if (thorns.Count == 0) SetState(State.Exposed);
        else if (stuns) Stun(ComboStunTime);
        else if (state == State.Idle) SetState(State.Chase);
        return true;
    }

    // ---------- De rodillas: rematar o acompañar ----------

    private void UpdateExposed(float distance, float dt)
    {
        figure.localPosition = Vector3.down * 0.45f;
        figure.localRotation = Quaternion.Euler(25f, 0f, 0f);

        // Solo se acompaña a una a la vez: la más cercana
        bool accompanying = distance < 2.6f && Input.GetButton("Interact") && !Modal.IsOpen
                            && !movement.IsBlinking && NearestExposed(player.position, 2.6f) == this;
        if (accompanying)
        {
            movement.Hold(0.1f); // Quieto y vulnerable mientras dura
            Accompanied01 += dt / AccompanyTime;
            stateTime -= dt;     // No se levanta mientras estás con ella
            if (Accompanied01 >= 1f) Resolve(true);
            return;
        }

        Accompanied01 = Mathf.MoveTowards(Accompanied01, 0f, dt);
        if (stateTime < ExposedTime) return;

        // Tardaste demasiado: le vuelven a crecer algunas espinas
        for (int i = 0; i < 4; i++) AddThorn(i, 4);
        Accompanied01 = 0f;
        BackToChase();
    }

    public static ThornGuardian NearestExposed(Vector3 position, float range)
    {
        ThornGuardian best = null;
        float bestDistance = range;
        foreach (ThornGuardian guardian in All)
        {
            float distance = Flat(position - guardian.transform.position).magnitude;
            if (!guardian.IsExposed || distance > bestDistance) continue;
            best = guardian;
            bestDistance = distance;
        }
        return best;
    }

    private void Resolve(bool accompanied)
    {
        PetalBurst.Spawn(transform.position, accompanied ? new Color(0.92f, 0.74f, 0.82f) : ThornColor, 26, accompanied ? 2f : 6f);
        gameObject.SetActive(false);
        Resolved?.Invoke(this, accompanied);
        Destroy(gameObject);
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}

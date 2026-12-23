using UnityEngine;

// El Sujeto: caminar, esquivar, encadenar golpes, disparar y recibir daño.
// Los golpes y su orden están en Attacks.cs. El remate está en Finisher.cs.
public class Player : MonoBehaviour
{
    private enum State { Free, Attack, Dodge, Hurt, Finisher, Dead }

    private const float ComboBuffer = 0.4f; // Un clic un poco adelantado también cuenta
    private const float ComboFade = 0.1f;   // Cuánto se funde cada golpe con el anterior
    private const float ComboMemory = 0.35f; // Al volver a caminar, cuánto tiempo más se puede seguir el combo
    private const float WalkCancel = 3f / 30f; // Tras un golpe, cuánto se espera para poder salir caminando
    private const float RunBrake = 11f;     // Qué tan rápido se gasta la carrera al empezar un golpe
    private const float DodgeTime = 0.42f;
    private const float ShotTime = 0.2f;
    private const float BigShotTime = 28f / 30f;
    private const float BigShotDelay = 13f / 30f; // Cuadro en que sale el chorro en DisparoFuerte

    [SerializeField] private Animator animator;
    [SerializeField] private WeaponRack rack;
    [SerializeField] private CombatCamera view;
    [SerializeField] private Finisher finisher;
    [SerializeField] private Transform spine; // Se inclina para apuntar arriba y abajo
    [SerializeField] private Material shotMaterial;

    [SerializeField] private float runSpeed = 5.5f;
    [SerializeField] private float aimSpeed = 2.6f;
    [SerializeField] private float dodgeDistance = 4.6f;
    [SerializeField] private float maxHealth = 100f;

    private State state;
    private float stateTime;
    private Attack attack;
    private float comboUntil = -10f;
    private int nextHit;
    private float lungeDistance;
    private bool wantsHeavy;
    private float clickTime = -10f;
    private Vector3 push;           // Empujón al recibir daño; se frena solo
    private Vector3 dodgeDirection;
    private bool aiming;
    private float nextShot, bigShotAt = -1f;
    private Vector2 strafe;
    private float aimPitch;
    private float invulnerableUntil;
    private string playing;
    private Vector3 velocity;        // Arranca y frena en unos cuadros, no de golpe
    private Vector3 attackDirection; // Hacia dónde va el golpe; el cuerpo gira hasta ahí
    private float lean, lastYaw;     // Se inclina hacia adentro de las curvas

    public float Health { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsAiming => aiming && state != State.Finisher && state != State.Dead;
    public bool IsDead => state == State.Dead;
    public Finisher Finisher => finisher;
    public Animator Animator => animator;
    public WeaponRack Rack => rack;
    public CombatCamera View => view;

    // Para la pantalla
    public int ComboCount { get; private set; }
    public float LastHitTime { get; private set; } = -10f;
    public string AttackTitle { get; private set; } = "";
    public float AttackTitleTime { get; private set; } = -10f;
    public float HurtTime { get; private set; } = -10f;

    void Start()
    {
        Health = maxHealth;
        PlayClip("Quieto_T", 0f);
    }

    void Update()
    {
        if (Time.unscaledTime - LastHitTime > 2.5f) ComboCount = 0;
        stateTime += Time.deltaTime;
        push = Vector3.Lerp(push, Vector3.zero, 1f - Mathf.Exp(-9f * Time.deltaTime));

        bool input = CombatCamera.Playing;
        Vector3 move = input ? MoveInput() : Vector3.zero;

        if (input && state != State.Finisher && state != State.Dead) ReadButtons(move);

        switch (state)
        {
            case State.Free: UpdateFree(move, input); break;
            case State.Attack: UpdateAttack(move); break;
            case State.Dodge: UpdateDodge(); break;
            case State.Hurt: if (stateTime > 0.4f) Enter(State.Free); break;
        }
        if (state != State.Finisher) transform.position = Arena.Clamp(transform.position + push * Time.deltaTime);
    }

    void LateUpdate()
    {
        // La animación apunta al frente; aquí el torso se inclina hacia donde mira la cámara
        aimPitch = Mathf.MoveTowards(aimPitch, IsAiming && state == State.Free ? view.Pitch : 0f, 240f * Time.deltaTime);
        if (Mathf.Abs(aimPitch) > 0.1f) spine.rotation = Quaternion.AngleAxis(aimPitch, transform.right) * spine.rotation;

        // Al correr en curva se inclina hacia adentro
        float yaw = transform.eulerAngles.y;
        if (Time.deltaTime > 0.0001f)
        {
            bool running = state == State.Free && !aiming && velocity.magnitude > 2f;
            float turning = running ? Mathf.DeltaAngle(lastYaw, yaw) / Time.deltaTime : 0f;
            lean = Mathf.Lerp(lean, Mathf.Clamp(turning * 0.04f, -14f, 14f), 1f - Mathf.Exp(-9f * Time.deltaTime));
        }
        lastYaw = yaw;
        if (Mathf.Abs(lean) > 0.1f) spine.rotation = Quaternion.AngleAxis(-lean, transform.forward) * spine.rotation;
    }

    // ---------- Entrada ----------

    private Vector3 MoveInput()
    {
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        return Quaternion.Euler(0f, view.Yaw, 0f) * Vector3.ClampMagnitude(input, 1f);
    }

    private void ReadButtons(Vector3 move)
    {
        if (Input.GetKeyDown(KeyCode.E) && state != State.Hurt && finisher.TryBegin()) return;

        if (Input.GetKeyDown(KeyCode.Space) && state != State.Hurt && !(state == State.Dodge && stateTime < DodgeTime * 0.8f))
        {
            StartDodge(move);
            return;
        }

        if (Input.GetKeyDown(KeyCode.F) && state != State.Hurt) SetAiming(!aiming);

        if (aiming) return;
        if (Input.GetMouseButtonDown(0)) Click(false);
        if (Input.GetMouseButtonDown(1)) Click(true);
    }

    private void Click(bool heavy)
    {
        clickTime = Time.time;
        wantsHeavy = heavy;
    }

    private bool HasClick => Time.time - clickTime <= ComboBuffer;

    // ---------- Caminar y disparar ----------

    private void UpdateFree(Vector3 move, bool input)
    {
        if (aiming)
        {
            UpdateAiming(move, input);
            return;
        }
        if (HasClick)
        {
            string next = Time.time < comboUntil ? (wantsHeavy ? attack.Heavy : attack.Light) : null;
            StartAttack(next ?? (wantsHeavy ? Attacks.FirstHeavy : Attacks.FirstLight), move);
            return;
        }

        Glide(move * runSpeed);
        bool hammer = rack.Current == Weapon.Hammer;
        if (move.sqrMagnitude > 0.01f)
        {
            Turn(move, 14f);
            PlayClip(hammer ? "Correr_M" : "Correr_T", 0.16f);
        }
        else if (playing == "Correr_T" || playing == "Correr_M" || AnimationEnded())
        {
            PlayClip(hammer ? "Quieto_M" : "Quieto_T", 0.24f); // El final de cada golpe se deja terminar
        }
    }

    private void Glide(Vector3 wanted)
    {
        velocity = Vector3.MoveTowards(velocity, wanted, 42f * Time.deltaTime);
        transform.position += velocity * Time.deltaTime;
    }

    private void SetAiming(bool on)
    {
        if (aiming == on) return;
        aiming = on;
        clickTime = -10f;
        bigShotAt = -1f;
        nextShot = Time.time + 0.18f; // Lo que tarda en levantar la regadera
        rack.Show(on ? Weapon.WateringCan : Weapon.Scissors);
        strafe = Vector2.zero;
        Enter(State.Free);
        animator.CrossFadeInFixedTime("Nada", 0.1f, 1, 0f);
        PlayClip(on ? "ModoDisparo" : "Quieto_T", 0.16f);
    }

    private void UpdateAiming(Vector3 move, bool input)
    {
        PlayClip("ModoDisparo", 0.16f);
        Turn(Quaternion.Euler(0f, view.Yaw, 0f) * Vector3.forward, 22f);

        Glide(move * aimSpeed);
        Vector3 local = Quaternion.Euler(0f, -view.Yaw, 0f) * move;
        strafe = Vector2.MoveTowards(strafe, new Vector2(local.x, local.z), 7f * Time.deltaTime);
        animator.SetFloat("X", strafe.x);
        animator.SetFloat("Y", strafe.y);

        if (bigShotAt >= 0f && Time.time >= bigShotAt)
        {
            bigShotAt = -1f;
            Fire(true);
        }
        if (!input || Time.time < nextShot) return;

        if (Input.GetMouseButtonDown(1))
        {
            nextShot = Time.time + BigShotTime;
            bigShotAt = Time.time + BigShotDelay;
            animator.CrossFadeInFixedTime("DisparoFuerte", 0.1f, 1, 0f);
        }
        else if (Input.GetMouseButton(0))
        {
            nextShot = Time.time + ShotTime;
            animator.CrossFadeInFixedTime("Disparo", 0.03f, 1, 0f);
            Fire(false);
        }
    }

    private void Fire(bool big)
    {
        // Sale de la flor, pero va hacia donde apunta el centro de la pantalla
        Ray ray = view.AimRay;
        float skip = Vector3.Dot(rack.Muzzle - ray.origin, ray.direction); // Lo que haya entre la cámara y el jugador no cuenta
        Vector3 target = Shot.FirstTarget(ray, Mathf.Max(skip, 0f), 60f);
        Vector3 direction = target - rack.Muzzle;
        if (Vector3.Dot(direction, ray.direction) <= 0f) direction = ray.direction;
        Shot.Spawn(rack.Muzzle, direction.normalized, big, shotMaterial, this);

        Effects.Petals(rack.Muzzle, rack.CurrentColor, big ? 24 : 5, big ? 5f : 2.5f);
        Sounds.Play(big ? Sounds.BigShot : Sounds.Shot, big ? 0.7f : 0.35f);
        view.Shake(big ? 0.35f : 0.06f);
        if (big) push = -transform.forward * 4f;
    }

    // ---------- Combos ----------

    private void StartAttack(string name, Vector3 move)
    {
        attack = Attacks.All[name];
        clickTime = -10f;
        nextHit = 0;
        float run = velocity.magnitude;
        Enter(State.Attack);
        rack.Show(attack.Weapon);
        PlayClip(attack.Clip, ComboFade, true);

        AttackTitle = attack.Title;
        AttackTitleTime = Time.unscaledTime;

        // Se gira hacia el enemigo más a mano y avanza lo justo para alcanzarlo
        Vector3 wanted = move.sqrMagnitude > 0.01f ? move.normalized : transform.forward;
        float room = 10f;
        lungeDistance = move.sqrMagnitude > 0.01f ? attack.Lunge : attack.Lunge * 0.6f;
        Enemy target = Enemy.Best(transform.position, wanted, 5.5f + attack.Lunge * 0.5f);
        if (target != null)
        {
            Vector3 to = Arena.Flat(target.transform.position - transform.position);
            wanted = Arena.Direction(transform.position, target.transform.position, wanted);
            float ideal = attack.Weapon == Weapon.Hammer ? 1.7f : 1.45f;
            room = Mathf.Max(0f, to.magnitude - ideal);
            lungeDistance = Mathf.Min(room, attack.Lunge + 1.2f);
        }
        // Si venía corriendo no se frena en seco: el impulso de la carrera es parte del avance
        float carried = Mathf.Min(run / RunBrake, room);
        velocity = wanted * carried * RunBrake;
        lungeDistance = Mathf.Max(0f, lungeDistance - carried);
        attackDirection = wanted;
        Sounds.Play(attack.Weapon == Weapon.Hammer ? Sounds.Whoosh : Sounds.Slash, 0.45f);
    }

    private void UpdateAttack(Vector3 move)
    {
        float from = attack.LungeFrom, to = attack.LungeTo;
        float now = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, stateTime));
        float before = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, stateTime - Time.deltaTime));
        velocity *= Mathf.Exp(-RunBrake * Time.deltaTime);
        transform.position += velocity * Time.deltaTime;
        transform.position += attackDirection * lungeDistance * (now - before);
        Turn(attackDirection, 24f);

        Hit last = attack.Hits[attack.Hits.Length - 1];
        rack.SetTrail(stateTime > attack.Hits[0].Time - 0.13f && stateTime < last.Time + 0.12f);

        while (nextHit < attack.Hits.Length && stateTime >= attack.Hits[nextHit].Time) Strike(attack.Hits[nextHit++]);

        if (stateTime >= attack.Chain && HasClick)
        {
            string next = wantsHeavy ? attack.Heavy : attack.Light;
            if (next != null)
            {
                StartAttack(next, move);
                return;
            }
        }
        bool walks = move.sqrMagnitude > 0.01f && stateTime >= attack.Chain + WalkCancel;
        if (stateTime < attack.End && !walks) return;
        comboUntil = Time.time + ComboMemory;
        Enter(State.Free);
    }

    private void Strike(Hit hit)
    {
        bool slam = hit.Kind == HitKind.Slam;
        Vector3 center = transform.position;
        if (slam)
        {
            center = Arena.Flat(rack.Tip);
            Effects.Ring(center, new Color(1f, 0.55f, 0.65f), hit.Reach);
            Effects.Petals(center, rack.CurrentColor, 40, 7f);
            Sounds.Play(Sounds.Slam, 0.6f);
            view.Shake(0.3f);
        }

        int landed = 0;
        foreach (Enemy enemy in Enemy.Snapshot())
        {
            Vector3 to = Arena.Flat(enemy.transform.position - center);
            if (to.magnitude > hit.Reach) continue;
            if (hit.HalfAngle < 180f && to.magnitude > 0.7f && Vector3.Angle(attackDirection, to) > hit.HalfAngle) continue;
            if (enemy.TakeHit(hit.Damage, hit.Kind, center, rack.CurrentColor)) landed++;
        }
        if (landed == 0) return;

        CountHits(landed);
        bool strong = hit.Kind != HitKind.Light;
        if (strong)
        {
            TimeControl.Freeze(0.035f, 0.35f);
            view.Shake(0.14f);
        }
        Sounds.Play(strong ? Sounds.HitHeavy : Sounds.HitLight, strong ? 0.75f : 0.55f);
        if (attack.Clip == "Tijera3") Sounds.Play(Sounds.Snip, 0.5f);
    }

    public void CountHits(int amount)
    {
        ComboCount += amount;
        LastHitTime = Time.unscaledTime;
    }

    // ---------- Esquivar ----------

    private void StartDodge(Vector3 move)
    {
        dodgeDirection = move.sqrMagnitude > 0.01f ? move.normalized : (aiming ? -transform.forward : transform.forward);
        clickTime = -10f;
        bigShotAt = -1f;
        Enter(State.Dodge);
        invulnerableUntil = Time.time + 0.34f;
        PlayClip("Esquivar", 0.08f, true);
        Effects.Petals(transform.position + Vector3.up, new Color(1f, 0.6f, 0.72f), 18, 3f);
        Sounds.Play(Sounds.Dodge, 0.4f);
    }

    private void UpdateDodge()
    {
        float t = Mathf.Clamp01(stateTime / DodgeTime), before = Mathf.Clamp01((stateTime - Time.deltaTime) / DodgeTime);
        transform.position += dodgeDirection * dodgeDistance * (EaseOut(t) - EaseOut(before));
        if (!aiming) Turn(dodgeDirection, 24f);
        if (t < 1f) return;
        Enter(State.Free);
        velocity = dodgeDirection * 2.5f; // Sale con algo de impulso
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    // ---------- Daño ----------

    public void TakeDamage(float amount, Vector3 from)
    {
        if (state == State.Dead || state == State.Finisher || Time.time < invulnerableUntil) return;

        Health = Mathf.Max(0f, Health - amount);
        HurtTime = Time.unscaledTime;
        ComboCount = 0;
        clickTime = -10f;
        bigShotAt = -1f;
        Vector3 away = Arena.Direction(from, transform.position, -transform.forward);
        push = away * 7f;
        view.Shake(0.4f);
        Sounds.Play(Sounds.Hurt, 0.7f);
        Effects.Petals(transform.position + Vector3.up * 1.2f, new Color(1f, 0.35f, 0.5f), 14, 3.5f);

        if (Health <= 0f)
        {
            aiming = false;
            Enter(State.Dead);
            PlayClip("Morir", 0.08f, true);
            return;
        }
        invulnerableUntil = Time.time + 0.9f;
        Enter(State.Hurt);
        if (!aiming) transform.rotation = Quaternion.LookRotation(-away);
        PlayClip("Herido", 0.07f, true);
    }

    public void Heal(float amount) => Health = Mathf.Min(maxHealth, Health + amount);

    // ---------- Remate ----------

    public bool CanFinish => state != State.Dead && state != State.Finisher;

    public void BeginFinisher()
    {
        aiming = false;
        clickTime = -10f;
        bigShotAt = -1f;
        push = Vector3.zero;
        Enter(State.Finisher);
    }

    public void EndFinisher(bool success, Vector3 enemy)
    {
        invulnerableUntil = Time.time + 1f;
        if (success)
        {
            rack.Show(Weapon.Scissors);
            Enter(State.Free);
            PlayClip("Quieto_T", 0.25f);
            return;
        }
        push = Arena.Direction(enemy, transform.position, -transform.forward) * 8f;
        Enter(State.Hurt);
        PlayClip("Herido", 0.05f, true);
    }

    // ---------- Animación ----------

    private void Enter(State next)
    {
        state = next;
        stateTime = 0f;
        velocity = Vector3.zero;
        if (next != State.Attack) rack.SetTrail(false);
        if (next != State.Attack && next != State.Free) comboUntil = -10f;
        if (next != State.Free) animator.CrossFadeInFixedTime("Nada", 0.1f, 1, 0f); // Corta el retroceso del disparo
    }

    private void Turn(Vector3 direction, float speed)
    {
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-speed * Time.deltaTime));
    }

    public void PlayClip(string clip, float fade, bool restart = false)
    {
        if (playing == clip && !restart) return;
        playing = clip;
        animator.CrossFadeInFixedTime(clip, fade, 0, 0f);
    }

    private bool AnimationEnded()
    {
        if (animator.IsInTransition(0)) return false;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return !info.loop && info.normalizedTime >= 1f;
    }
}

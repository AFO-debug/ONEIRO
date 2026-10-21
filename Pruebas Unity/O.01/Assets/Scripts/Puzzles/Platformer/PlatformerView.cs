using System.Collections.Generic;
using UnityEngine;

// Minijuego de plataformas estilo Mario, dentro de una tele vieja.
// Lo abre PlatformerCabinet y se crea solo. Usa su propia física por casillas
// (no la de Unity), porque el juego está en pausa mientras se juega.
// A/D o flechas: mover · Espacio/W/arriba: saltar · Esc: salir
public class PlatformerView : MonoBehaviour
{
    private const float TilePixels = 32f;
    private const int ViewWidth = 25;  // Casillas visibles
    private const int ViewHeight = PlatformerLevel.Height;
    private const float Step = 1f / 120f; // Paso fijo de física

    private const float Gravity = 60f;
    private const float JumpSpeed = 21f;
    private const float StompBounce = 13f;
    private const float MaxFallSpeed = 25f;
    private const float RunSpeed = 8f;
    private const float GroundAccel = 70f;
    private const float GroundFriction = 60f;
    private const float AirAccel = 45f;
    private const float CoyoteTime = 0.08f;   // Margen para saltar justo después de caer de un borde
    private const float JumpBufferTime = 0.12f; // Margen para pulsar salto justo antes de aterrizar
    private const float EnemySpeed = 2f;
    private const float DeathTime = 0.9f;

    private static readonly Color Background = new Color(0.07f, 0.09f, 0.15f);
    private static readonly Color Hills = new Color(0.11f, 0.14f, 0.22f);
    private static readonly Color StoneColor = new Color(0.40f, 0.43f, 0.52f);
    private static readonly Color SpikeColor = new Color(0.80f, 0.35f, 0.45f);
    private static readonly Color PetalColor = new Color(0.95f, 0.70f, 0.80f);
    private static readonly Color EnemyBody = new Color(0.10f, 0.05f, 0.08f);
    private static readonly Color EnemyPetals = new Color(0.35f, 0.45f, 0.80f);

    // Posición = esquina inferior izquierda, en casillas
    private class Body
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Size;
        public bool Grounded;
        public bool HitWall;
    }

    private class Walker : Body
    {
        public Vector2 Start;
        public float Direction = -1f;
        public bool Alive = true;
    }

    private enum State { Playing, Dead, Won }

    private static PlatformerView instance;

    private PlatformerCabinet cabinet;
    private PlayerInteractor interactor;
    private bool isOpen;
    private int openedFrame;
    private float previousTimeScale;

    private PlatformerLevel level;
    private readonly Body player = new Body { Size = new Vector2(0.75f, 0.9f) };
    private readonly List<Walker> enemies = new List<Walker>();
    private readonly HashSet<int> collectedPetals = new HashSet<int>();
    private Vector2 spawn;
    private int checkpointsReached;
    private float facing = 1f;
    private State state;
    private float stateTime;
    private float coyote;
    private float jumpBuffer;
    private bool jumpHeld;
    private float accumulator;
    private float cameraX;

    private GUIStyle hudStyle, hintStyle, bigStyle;

    public static bool IsOpen => instance != null && instance.isOpen;

    public static void Open(PlatformerCabinet cabinet, PlayerInteractor interactor)
    {
        if (instance == null) instance = new GameObject("PlatformerView").AddComponent<PlatformerView>();
        instance.Show(cabinet, interactor);
    }

    // ---------- Abrir / cerrar ----------

    private void Show(PlatformerCabinet newCabinet, PlayerInteractor newInteractor)
    {
        if (isOpen) return;

        cabinet = newCabinet;
        interactor = newInteractor;
        level = PlatformerLevel.Build();

        enemies.Clear();
        foreach (Vector2 start in level.EnemyStarts)
        {
            enemies.Add(new Walker { Start = start, Size = new Vector2(0.85f, 0.8f) });
        }
        collectedPetals.Clear();
        checkpointsReached = 0;
        spawn = level.PlayerStart;
        Respawn();

        isOpen = true;
        openedFrame = Time.frameCount;
        Modal.Push();
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close()
    {
        isOpen = false;
        Time.timeScale = previousTimeScale;
        Modal.Pop();
    }

    void OnDisable()
    {
        if (isOpen) Close();
    }

    private void Respawn()
    {
        player.Position = spawn;
        player.Velocity = Vector2.zero;
        facing = 1f;
        foreach (Walker enemy in enemies)
        {
            enemy.Position = enemy.Start;
            enemy.Velocity = Vector2.zero;
            enemy.Direction = -1f;
            enemy.Alive = true;
        }
        state = State.Playing;
        stateTime = 0f;
        cameraX = Mathf.Clamp(spawn.x - ViewWidth * 0.4f, 0f, level.Width - ViewWidth);
    }

    // ---------- Bucle ----------

    void Update()
    {
        if (!isOpen) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
        stateTime += dt;

        if (Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        switch (state)
        {
            case State.Playing:
                if (JumpPressed()) jumpBuffer = JumpBufferTime;
                jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

                accumulator += dt;
                while (accumulator >= Step && state == State.Playing)
                {
                    Simulate(Step);
                    accumulator -= Step;
                }
                break;

            case State.Dead:
                if (stateTime >= DeathTime) Respawn();
                break;

            case State.Won:
                if (Time.frameCount != openedFrame && Input.GetButtonDown("Interact"))
                {
                    Close();
                    cabinet.Complete(interactor);
                }
                break;
        }

        float targetCamera = Mathf.Clamp(player.Position.x - ViewWidth * 0.4f, 0f, level.Width - ViewWidth);
        cameraX = Mathf.Lerp(cameraX, targetCamera, 1f - Mathf.Exp(-dt * 8f));
    }

    private static bool JumpPressed()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
    }

    private void Simulate(float dt)
    {
        // Jugador
        float input = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input -= 1f;
        if (input != 0f) facing = input;

        float accel = player.Grounded ? (input != 0f ? GroundAccel : GroundFriction) : AirAccel;
        player.Velocity.x = Mathf.MoveTowards(player.Velocity.x, input * RunSpeed, accel * dt);

        coyote = player.Grounded ? CoyoteTime : coyote - dt;
        jumpBuffer -= dt;
        if (jumpBuffer > 0f && coyote > 0f)
        {
            player.Velocity.y = JumpSpeed;
            jumpBuffer = 0f;
            coyote = 0f;
        }

        // Soltar el salto antes corta la subida: salto corto o largo según cuánto se mantenga
        float gravity = !jumpHeld && player.Velocity.y > 0f ? Gravity * 2.5f : Gravity;
        player.Velocity.y = Mathf.Max(player.Velocity.y - gravity * dt, -MaxFallSpeed);

        float previousBottom = player.Position.y;
        MoveBody(player, dt);

        // Enemigos: caminan y se dan la vuelta en paredes y bordes
        foreach (Walker enemy in enemies)
        {
            if (!enemy.Alive) continue;

            enemy.Velocity.x = enemy.Direction * EnemySpeed;
            enemy.Velocity.y = Mathf.Max(enemy.Velocity.y - Gravity * dt, -MaxFallSpeed);
            MoveBody(enemy, dt);

            float frontX = enemy.Direction > 0f ? enemy.Position.x + enemy.Size.x + 0.05f : enemy.Position.x - 0.05f;
            bool ledgeAhead = enemy.Grounded && !level.IsSolid(Mathf.FloorToInt(frontX), Mathf.FloorToInt(enemy.Position.y - 0.5f));
            if (enemy.HitWall || ledgeAhead) enemy.Direction = -enemy.Direction;
        }

        CheckEnemies(previousBottom);
        if (state != State.Playing) return;
        CheckHazards();
        if (state != State.Playing) return;
        CheckPickups();
    }

    // Movimiento con colisión por casillas: primero en X, luego en Y
    private void MoveBody(Body body, float dt)
    {
        body.HitWall = false;
        body.Position.x += body.Velocity.x * dt;
        if (FindSolid(body, out int minX, out int maxX, out _, out _))
        {
            body.Position.x = body.Velocity.x > 0f ? minX - body.Size.x - 0.001f : maxX + 1.001f;
            body.Velocity.x = 0f;
            body.HitWall = true;
        }

        body.Grounded = false;
        body.Position.y += body.Velocity.y * dt;
        if (FindSolid(body, out _, out _, out int minY, out int maxY))
        {
            if (body.Velocity.y <= 0f)
            {
                body.Position.y = maxY + 1f;
                body.Grounded = true;
            }
            else
            {
                body.Position.y = minY - body.Size.y - 0.001f;
            }
            body.Velocity.y = 0f;
        }
    }

    // Busca casillas sólidas que toque el cuerpo y devuelve sus límites
    private bool FindSolid(Body body, out int minX, out int maxX, out int minY, out int maxY)
    {
        minX = minY = int.MaxValue;
        maxX = maxY = int.MinValue;
        bool found = false;

        int x0 = Mathf.FloorToInt(body.Position.x);
        int x1 = Mathf.FloorToInt(body.Position.x + body.Size.x - 0.0001f);
        int y0 = Mathf.FloorToInt(body.Position.y);
        int y1 = Mathf.FloorToInt(body.Position.y + body.Size.y - 0.0001f);

        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                if (!level.IsSolid(x, y)) continue;
                found = true;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
        }
        return found;
    }

    private static bool Overlaps(Body a, Body b)
    {
        return a.Position.x < b.Position.x + b.Size.x && a.Position.x + a.Size.x > b.Position.x
            && a.Position.y < b.Position.y + b.Size.y && a.Position.y + a.Size.y > b.Position.y;
    }

    // Caer sobre un enemigo lo aplasta; tocarlo de lado te mata
    private void CheckEnemies(float previousBottom)
    {
        foreach (Walker enemy in enemies)
        {
            if (!enemy.Alive || !Overlaps(player, enemy)) continue;

            float enemyTop = enemy.Position.y + enemy.Size.y;
            if (player.Velocity.y <= 0f && previousBottom >= enemyTop - 0.3f)
            {
                enemy.Alive = false;
                player.Velocity.y = StompBounce;
            }
            else
            {
                Die();
                return;
            }
        }
    }

    private void CheckHazards()
    {
        if (player.Position.y < -2f)
        {
            Die();
            return;
        }

        int x0 = Mathf.FloorToInt(player.Position.x);
        int x1 = Mathf.FloorToInt(player.Position.x + player.Size.x - 0.0001f);
        int y = Mathf.FloorToInt(player.Position.y);
        for (int x = x0; x <= x1; x++)
        {
            // Los pinchos ocupan la mitad inferior de su casilla
            if (level.IsSpike(x, y) && player.Position.y < y + 0.5f)
            {
                Die();
                return;
            }
        }
    }

    private void CheckPickups()
    {
        Vector2 center = player.Position + player.Size / 2f;

        for (int i = 0; i < level.Petals.Count; i++)
        {
            if (collectedPetals.Contains(i)) continue;
            if (Vector2.Distance(center, level.Petals[i] + new Vector2(0.5f, 0.5f)) < 0.75f) collectedPetals.Add(i);
        }

        while (checkpointsReached < level.Checkpoints.Count && player.Position.x >= level.Checkpoints[checkpointsReached])
        {
            spawn = new Vector2(level.Checkpoints[checkpointsReached], PlatformerLevel.GroundTop);
            checkpointsReached++;
        }

        if (player.Position.x + player.Size.x >= level.FlagX)
        {
            state = State.Won;
            stateTime = 0f;
        }
    }

    private void Die()
    {
        state = State.Dead;
        stateTime = 0f;
    }

    // ---------- Dibujo ----------

    void OnGUI()
    {
        if (!isOpen) return;

        EnsureStyles();
        Vector2 screen = GameHUD.BeginScaledGUI();

        // Fondo oscuro y marco de la tele
        HudTextures.DrawRect(new Rect(0f, 0f, screen.x, screen.y), new Color(0.02f, 0.03f, 0.05f, 0.95f));
        Rect tv = new Rect((screen.x - ViewWidth * TilePixels) / 2f, (screen.y - ViewHeight * TilePixels) / 2f,
            ViewWidth * TilePixels, ViewHeight * TilePixels);
        HudTextures.DrawRect(new Rect(tv.x - 22f, tv.y - 22f, tv.width + 44f, tv.height + 44f), new Color(0.13f, 0.12f, 0.12f));
        HudTextures.DrawRect(new Rect(tv.x - 6f, tv.y - 6f, tv.width + 12f, tv.height + 12f), new Color(0.04f, 0.04f, 0.05f));

        GUI.BeginGroup(tv);
        DrawWorld();
        GUI.EndGroup();

        GUI.Label(new Rect(tv.x, tv.y - 46f, 300f, 24f), $"Pétalos  {collectedPetals.Count} / {level.Petals.Count}", hudStyle);
        GUI.Label(new Rect(tv.x, tv.yMax + 28f, tv.width, 24f),
            "A/D  mover        Espacio  saltar (mantener = más alto)        Esc  salir", hintStyle);

        if (state == State.Won)
        {
            GameHUD.ShadowLabel(new Rect(tv.x, tv.y + tv.height * 0.35f, tv.width, 50f), "Lo lograste.", bigStyle);
            GameHUD.ShadowLabel(new Rect(tv.x, tv.y + tv.height * 0.35f + 56f, tv.width, 30f), "E  continuar", hintStyle);
        }
    }

    private void DrawWorld()
    {
        float time = Time.unscaledTime;
        HudTextures.DrawRect(new Rect(0f, 0f, ViewWidth * TilePixels, ViewHeight * TilePixels), Background);

        // Colinas lejanas que se mueven más lento (paralaje)
        for (int i = 0; i < 20; i++)
        {
            float x = (i * 9f - cameraX * 0.3f) * TilePixels;
            float h = (3f + (i * 7 % 5)) * TilePixels;
            HudTextures.DrawRect(new Rect(x, ViewHeight * TilePixels - h, 7f * TilePixels, h), Hills);
        }

        int firstX = Mathf.FloorToInt(cameraX);
        for (int x = firstX; x <= firstX + ViewWidth + 1; x++)
        {
            for (int y = 0; y < ViewHeight; y++)
            {
                if (level.IsSolid(x, y) && x >= 0 && x < level.Width)
                {
                    Rect r = WorldRect(x, y, 1f, 1f);
                    HudTextures.DrawRect(r, StoneColor);
                    if (!level.IsSolid(x, y + 1)) HudTextures.DrawRect(new Rect(r.x, r.y, r.width, 4f), GameHUD.PaleBlue);
                    HudTextures.DrawRect(new Rect(r.x, r.yMax - 2f, r.width, 2f), new Color(0f, 0f, 0f, 0.25f));
                }
                if (level.IsSpike(x, y)) DrawSpikes(WorldRect(x, y, 1f, 1f));
            }
        }

        // Puntos de control: farolas que se encienden
        for (int i = 0; i < level.Checkpoints.Count; i++)
        {
            Rect post = WorldRect(level.Checkpoints[i], PlatformerLevel.GroundTop, 0.15f, 2f);
            HudTextures.DrawRect(post, new Color(0.3f, 0.3f, 0.35f));
            Color lamp = i < checkpointsReached ? GameHUD.PaleBlue : new Color(0.25f, 0.27f, 0.32f);
            HudTextures.DrawRect(new Rect(post.x - 6f, post.y - 12f, 16f, 14f), lamp);
        }

        // Meta: una rosa roja en lo alto de un tallo
        Rect stem = WorldRect(level.FlagX, PlatformerLevel.GroundTop, 0.15f, 5f);
        HudTextures.DrawRect(stem, new Color(0.35f, 0.5f, 0.4f));
        HudTextures.DrawRect(new Rect(stem.x - 12f, stem.y - 22f, 28f, 24f), new Color(0.75f, 0.15f, 0.22f));
        HudTextures.DrawRect(new Rect(stem.x - 6f, stem.y - 28f, 16f, 10f), new Color(0.9f, 0.3f, 0.35f));

        // Pétalos flotando
        for (int i = 0; i < level.Petals.Count; i++)
        {
            if (collectedPetals.Contains(i)) continue;
            Vector2 p = level.Petals[i];
            float bob = Mathf.Sin(time * 3f + i) * 0.1f;
            HudTextures.DrawRect(WorldRect(p.x + 0.35f, p.y + 0.3f + bob, 0.3f, 0.4f), PetalColor);
        }

        // Enemigos: rosas negras que caminan
        foreach (Walker enemy in enemies)
        {
            if (!enemy.Alive) continue;
            Rect r = WorldRect(enemy.Position.x, enemy.Position.y, enemy.Size.x, enemy.Size.y);
            HudTextures.DrawRect(new Rect(r.x + 4f, r.y + 8f, r.width - 8f, r.height - 8f), EnemyBody);
            float step = Mathf.Sin(time * 10f + enemy.Start.x) * 2f;
            HudTextures.DrawRect(new Rect(r.x, r.y + step, 10f, 10f), EnemyPetals);
            HudTextures.DrawRect(new Rect(r.xMax - 10f, r.y - step, 10f, 10f), EnemyPetals);
            HudTextures.DrawRect(new Rect(r.center.x - 6f, r.y - 6f, 12f, 10f), EnemyPetals);
        }

        DrawPlayer(time);

        // Líneas de televisor viejo
        for (float y = 0f; y < ViewHeight * TilePixels; y += 4f)
        {
            HudTextures.DrawRect(new Rect(0f, y, ViewWidth * TilePixels, 1f), new Color(0f, 0f, 0f, 0.18f));
        }

        if (state == State.Dead)
        {
            float flash = 1f - stateTime / DeathTime;
            HudTextures.DrawRect(new Rect(0f, 0f, ViewWidth * TilePixels, ViewHeight * TilePixels),
                new Color(0.75f, 0.2f, 0.3f, 0.5f * flash));
        }
    }

    // El protagonista en miniatura: figura negra con contorno claro y un corazón tenue
    private void DrawPlayer(float time)
    {
        if (state == State.Dead && Mathf.FloorToInt(stateTime * 12f) % 2 == 0) return; // Parpadea al morir

        Rect r = WorldRect(player.Position.x, player.Position.y, player.Size.x, player.Size.y);
        HudTextures.DrawRect(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), GameHUD.BoneWhite * 0.8f);
        HudTextures.DrawRect(r, new Color(0.03f, 0.03f, 0.04f));

        // Cuencas de los ojos, mirando hacia donde camina
        float eyeX = r.center.x + facing * 3f;
        HudTextures.DrawRect(new Rect(eyeX - 7f, r.y + 6f, 4f, 4f), new Color(0.25f, 0.25f, 0.3f));
        HudTextures.DrawRect(new Rect(eyeX + 3f, r.y + 6f, 4f, 4f), new Color(0.25f, 0.25f, 0.3f));

        float beat = 0.5f + 0.5f * Mathf.Sin(time * 6f);
        HudTextures.DrawRect(new Rect(r.center.x - 3f, r.y + 15f, 6f, 6f), new Color(0.86f, 0.55f, 0.62f, 0.35f + beat * 0.4f));
    }

    private static void DrawSpikes(Rect tile)
    {
        // Dos pinchos hechos de rectángulos escalonados
        for (int s = 0; s < 2; s++)
        {
            float cx = tile.x + tile.width * (0.25f + 0.5f * s);
            for (int i = 0; i < 4; i++)
            {
                float w = 14f - i * 4f;
                HudTextures.DrawRect(new Rect(cx - w / 2f, tile.yMax - 4f * (i + 1), w, 4f), SpikeColor);
            }
        }
    }

    // Casillas (y hacia arriba) a píxeles de la tele (y hacia abajo)
    private Rect WorldRect(float x, float y, float w, float h)
    {
        return new Rect((x - cameraX) * TilePixels, (ViewHeight - y - h) * TilePixels, w * TilePixels, h * TilePixels);
    }

    private void EnsureStyles()
    {
        if (hudStyle != null) return;

        hudStyle = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Bold };
        hudStyle.normal.textColor = PetalColor;
        hintStyle = new GUIStyle { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = GameHUD.PaleBlue;
        bigStyle = new GUIStyle { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        bigStyle.normal.textColor = GameHUD.BoneWhite;
    }
}

using System.Collections.Generic;
using UnityEngine;

// MIEDO — "Un, dos, tres, calabaza".
// Tienes que cruzar hasta ella y tocarla, pero solo puedes moverte cuando no te
// mira. Antes de girarse tiembla (aviso); a veces amaga y no se gira. Si te ve
// moverte, el miedo te empuja hacia atrás. Con cada fusión, tus versiones
// anteriores también vigilan, cada una a su ritmo.
// Enfocar (F): ves cuánto falta para que cada una se gire.
public class FearGame : EncounterGame
{
    private const float StartX = 80f;
    private const float GoalX = 520f;   // Donde la alcanzas
    private const float HerX = 590f;
    private const float FloorY = 300f;
    private const float WalkSpeed = 140f;
    private const float PushBack = 120f;

    private enum Look { Away, Warning, Watching }

    private class Watcher
    {
        public float X;
        public float Scale;
        public Look State;
        public float Timer;
        public float Grace;  // Margen para frenar justo cuando se gira
        public float Seed;
    }

    private readonly List<Watcher> watchers = new List<Watcher>();
    private float playerX;
    private float caughtCooldown;
    private float flash;

    public override string Hint => "A/D  caminar        quédate quieto cuando te mira";

    protected override void Begin()
    {
        playerX = StartX;
        watchers.Clear();
        watchers.Add(NewWatcher(HerX, 1f));
        for (int i = 0; i < Fusion; i++)
        {
            watchers.Add(NewWatcher(HerX + 32f + i * 30f, 0.75f));
        }
    }

    private Watcher NewWatcher(float x, float scale)
    {
        Watcher w = new Watcher { X = x, Scale = scale, Seed = Random.value };
        TurnAway(w);
        w.Timer += Random.Range(0f, 1.5f); // Que no se giren todas a la vez
        return w;
    }

    private void TurnAway(Watcher w)
    {
        w.State = Look.Away;
        w.Timer = Random.Range(1.2f, 3f) * Mathf.Lerp(1f, 0.6f, Difficulty);
    }

    protected override void Step(float dt)
    {
        caughtCooldown -= dt;
        flash = Mathf.Max(0f, flash - dt * 2f);

        bool watched = false;
        foreach (Watcher w in watchers)
        {
            w.Timer -= dt;
            w.Grace -= dt;
            if (w.Timer <= 0f) Advance(w);
            if (w.State == Look.Watching && w.Grace <= 0f) watched = true;
        }

        float input = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input -= 1f;

        if (input != 0f && watched && caughtCooldown <= 0f)
        {
            // Te vio moverte
            AddFlood(0.22f);
            playerX = Mathf.Max(StartX, playerX - PushBack);
            caughtCooldown = 0.8f;
            flash = 1f;
            Host.Play(Host.ScareClip, 0.7f);
            Host.Shake(0.3f);
        }
        else if (caughtCooldown <= 0f)
        {
            playerX = Mathf.Clamp(playerX + input * WalkSpeed * dt, StartX, GoalX);
        }

        Progress = (playerX - StartX) / (GoalX - StartX);
    }

    private void Advance(Watcher w)
    {
        switch (w.State)
        {
            case Look.Away:
                w.State = Look.Warning;
                w.Timer = Mathf.Lerp(0.75f, 0.35f, Difficulty);
                break;

            case Look.Warning:
                // A veces amaga y no se gira: castiga a quien se frena antes de tiempo... y a quien no espera
                if (Random.value < 0.25f)
                {
                    TurnAway(w);
                }
                else
                {
                    w.State = Look.Watching;
                    w.Timer = Random.Range(1.2f, 2.2f);
                    w.Grace = Mathf.Lerp(0.18f, 0.07f, Difficulty);
                }
                break;

            case Look.Watching:
                TurnAway(w);
                break;
        }
    }

    public override void Draw(float time)
    {
        HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), new Color(0.05f, 0.05f, 0.08f));
        HudTextures.DrawRect(new Rect(0f, FloorY, ArenaWidth, ArenaHeight - FloorY), new Color(0.09f, 0.09f, 0.13f));
        HudTextures.DrawRect(new Rect(GoalX + 20f, FloorY - 2f, 4f, 4f), GameHUD.PaleBlue);

        // Tus versiones anteriores, detrás de ella
        for (int i = watchers.Count - 1; i >= 1; i--) DrawWatcher(watchers[i], time, 0.75f);
        DrawWatcher(watchers[0], time, 1f);

        float calm = Progress;
        int walkFrame = Mathf.FloorToInt(playerX / 14f) % 4; // Los pasos avanzan con la distancia
        EncounterView.DrawFigure(new Vector2(playerX, FloorY), 0.9f, true, EncounterView.EyeState.Sockets, calm, 0, Color.black, frame: walkFrame);

        if (flash > 0f) HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), new Color(0.6f, 0.05f, 0.15f, flash * 0.35f));
    }

    private void DrawWatcher(Watcher w, float time, float alpha)
    {
        Vector2 feet = new Vector2(w.X, FloorY);
        if (w.State == Look.Warning) feet.x += Mathf.Sin(time * 50f + w.Seed * 10f) * 2.5f; // Tiembla antes de girarse

        bool facingYou = w.State == Look.Watching;
        EncounterView.EyeState eyes = facingYou ? EncounterView.EyeState.Glowing : EncounterView.EyeState.Hidden;
        int roses = Mathf.RoundToInt(16 * (1f - Progress * 0.8f));
        EncounterView.DrawFigure(feet, w.Scale, !facingYou, eyes, 0f, roses, Host.RoseColor, alpha);

        // Enfocando, ves cuánto falta para que se gire
        if (Focusing && w.State != Look.Watching)
        {
            float total = w.State == Look.Away ? 3f : 0.75f;
            float fill = Mathf.Clamp01(w.Timer / total);
            Rect bar = new Rect(feet.x - 20f * w.Scale, feet.y - 215f * w.Scale, 40f * w.Scale, 4f);
            HudTextures.DrawRect(bar, new Color(0f, 0f, 0f, 0.6f));
            Color color = w.State == Look.Warning ? new Color(0.85f, 0.25f, 0.35f) : GameHUD.PaleBlue;
            HudTextures.DrawRect(new Rect(bar.x, bar.y, bar.width * fill, bar.height), color);
        }
    }
}

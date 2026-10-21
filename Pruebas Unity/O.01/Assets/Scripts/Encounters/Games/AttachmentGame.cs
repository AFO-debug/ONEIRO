using System.Collections.Generic;
using UnityEngine;

// APEGO — "Buscarla en la oscuridad".
// Todo está negro. Eres una lucecita que se mueve con WASD. Ella se esconde y
// deambula; la encuentras por su latido, que suena más fuerte cuanto más cerca
// estás y hacia el lado donde está (mejor con auriculares). Quédate a su lado
// para acompañarla. Manos de sombra salen de la oscuridad hacia ti: tu luz las
// hace retroceder, pero si te tocan, la oscuridad te inunda.
// Con cada fusión tu luz es más chica, hay más manos y ella se mueve más.
// Enfocar (F): tu luz se agranda y la ves aunque esté lejos.
public class AttachmentGame : EncounterGame
{
    private const float MoveSpeed = 160f;
    private const float NearDistance = 60f;   // A esta distancia la acompañas
    private const float RequiredTime = 6f;    // Segundos a su lado para calmarla

    private class Hand
    {
        public Vector2 Position;
        public float Life;
    }

    private readonly List<Hand> hands = new List<Hand>();
    private Vector2 you;
    private Vector2 her;
    private Vector2 herTarget;
    private float retarget;
    private float nearTime;
    private float nextHand;
    private float lightRadius;

    public override string Hint => "WASD  mover tu luz        sigue su latido y quédate a su lado";

    protected override void Begin()
    {
        you = new Vector2(80f, ArenaHeight / 2f);
        her = new Vector2(Random.Range(ArenaWidth * 0.55f, ArenaWidth - 40f), Random.Range(40f, ArenaHeight - 40f));
        herTarget = her;
        retarget = 0f;
        nearTime = 0f;
        nextHand = 2f;
        hands.Clear();
    }

    protected override void Step(float dt)
    {
        lightRadius = Mathf.Lerp(85f, 55f, Difficulty) * (Focusing ? 1.6f : 1f);

        // Tu luz
        Vector2 input = Vector2.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y -= 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y += 1f;
        if (input.sqrMagnitude > 1f) input.Normalize();
        you += input * MoveSpeed * dt;
        you = new Vector2(Mathf.Clamp(you.x, 10f, ArenaWidth - 10f), Mathf.Clamp(you.y, 10f, ArenaHeight - 10f));

        // Ella deambula; cuando estás cerca, se mueve más despacio (se deja acompañar)
        float distance = Vector2.Distance(you, her);
        retarget -= dt;
        if (retarget <= 0f || Vector2.Distance(her, herTarget) < 5f)
        {
            retarget = 3f;
            herTarget = new Vector2(Random.Range(40f, ArenaWidth - 40f), Random.Range(40f, ArenaHeight - 40f));
        }
        float herSpeed = Mathf.Lerp(25f, 45f, Difficulty) * (distance < NearDistance ? 0.35f : 1f);
        her = Vector2.MoveTowards(her, herTarget, herSpeed * dt);

        // Acompañarla
        if (distance < NearDistance) nearTime += dt;
        Progress = Mathf.Clamp01(nearTime / RequiredTime);

        // Su latido: más fuerte cerca y del lado en que está
        float closeness = 1f - Mathf.Clamp01(distance / 600f);
        Host.SetHeartLoop(Mathf.Lerp(0.12f, 1f, closeness * closeness), Mathf.Clamp((her.x - you.x) / 300f, -1f, 1f));

        UpdateHands(dt, distance);
    }

    private void UpdateHands(float dt, float distanceToHer)
    {
        nextHand -= dt;
        if (nextHand <= 0f)
        {
            nextHand = Mathf.Lerp(1.6f, 0.8f, Difficulty) * Random.Range(0.8f, 1.2f);
            hands.Add(new Hand { Position = RandomEdge(), Life = 1f });
        }

        // Cuanto más lejos de ella, más se atreven las manos
        float speed = Mathf.Lerp(40f, 70f, Difficulty) * (distanceToHer > 200f ? 1.3f : 1f);
        for (int i = hands.Count - 1; i >= 0; i--)
        {
            Hand hand = hands[i];
            Vector2 toYou = you - hand.Position;
            float d = toYou.magnitude;

            if (d < lightRadius * 0.9f)
            {
                // La luz las hace retroceder y se deshacen
                hand.Position -= toYou.normalized * 80f * dt;
                hand.Life -= dt * 1.5f;
            }
            else
            {
                hand.Position += toYou.normalized * speed * dt;
            }

            if (d < 14f)
            {
                AddFlood(0.18f);
                Host.Play(Host.ScareClip, 0.6f);
                Host.Shake(0.25f);
                hands.RemoveAt(i);
            }
            else if (hand.Life <= 0f)
            {
                hands.RemoveAt(i);
            }
        }
    }

    private Vector2 RandomEdge()
    {
        switch (Random.Range(0, 4))
        {
            case 0: return new Vector2(Random.Range(0f, ArenaWidth), -10f);
            case 1: return new Vector2(Random.Range(0f, ArenaWidth), ArenaHeight + 10f);
            case 2: return new Vector2(-10f, Random.Range(0f, ArenaHeight));
            default: return new Vector2(ArenaWidth + 10f, Random.Range(0f, ArenaHeight));
        }
    }

    public override void End()
    {
        Host.StopHeartLoop();
    }

    public override void Draw(float time)
    {
        HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), new Color(0.1f, 0.08f, 0.12f));

        // Ella: se ve solo dentro de tu luz (o enfocando)
        float distance = Vector2.Distance(you, her);
        float visibility = Focusing ? 0.8f : Mathf.Clamp01(1f - (distance - lightRadius * 0.6f) / (lightRadius * 0.6f));
        if (visibility > 0f)
        {
            int roses = Mathf.RoundToInt(14 * (1f - Progress * 0.8f));
            EncounterView.DrawFigure(her + new Vector2(0f, 40f), 0.45f, you.x > her.x, EncounterView.EyeState.Sockets,
                Progress, roses, Host.RoseColor, visibility, fused: Host.Fusion, armsForward: true);
        }

        // Manos de sombra: tres dedos que se estiran hacia ti
        foreach (Hand hand in hands)
        {
            Vector2 dir = (you - hand.Position).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Color color = new Color(0.02f, 0.01f, 0.03f, Mathf.Clamp01(hand.Life));
            HudTextures.DrawRect(new Rect(hand.Position.x - 7f, hand.Position.y - 7f, 14f, 14f), color);
            for (int f = -1; f <= 1; f++)
            {
                Vector2 tip = hand.Position + dir * 14f + side * f * 5f;
                HudTextures.DrawRect(new Rect(tip.x - 2f, tip.y - 2f, 4f, 4f), color);
            }
        }

        DrawDarkness();

        // Tu luz: el latido prestado que todavía no es tuyo
        float pulse = 0.7f + 0.3f * Mathf.Sin(time * 6f);
        HudTextures.DrawRect(new Rect(you.x - 5f, you.y - 5f, 10f, 10f), new Color(0.86f, 0.55f, 0.62f, pulse));
    }

    // Oscuridad con un hueco alrededor de tu luz
    private void DrawDarkness()
    {
        Color dark = new Color(0f, 0f, 0f, 0.97f);
        float size = lightRadius * 2.6f;
        Rect hole = new Rect(you.x - size / 2f, you.y - size / 2f, size, size);

        Color previous = GUI.color;
        GUI.color = dark;
        GUI.DrawTexture(hole, HudTextures.Vignette);
        GUI.color = previous;

        HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, Mathf.Max(0f, hole.y)), dark);
        HudTextures.DrawRect(new Rect(0f, hole.yMax, ArenaWidth, Mathf.Max(0f, ArenaHeight - hole.yMax)), dark);
        HudTextures.DrawRect(new Rect(0f, hole.y, Mathf.Max(0f, hole.x), size), dark);
        HudTextures.DrawRect(new Rect(hole.xMax, hole.y, Mathf.Max(0f, ArenaWidth - hole.xMax), size), dark);
    }
}

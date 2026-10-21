using System.Collections.Generic;
using UnityEngine;

// TRISTEZA — "Proteger su llama".
// Ella sostiene una llamita, lo último que le queda. Ráfagas de viento frío
// llegan desde cualquier lado (antes se anuncian con un brillo en el borde).
// Tus manos rodean la llama: muévelas con el ratón (o A/D) para taparla.
// Si la llama aguanta hasta el amanecer, ella se calma.
// Con cada fusión hay más ráfagas, más rápidas, y tus manos cubren menos.
// Enfocar (F): el viento va más lento.
public class SadnessGame : EncounterGame
{
    private const float Duration = 25f;      // Hasta el amanecer
    private const float ShieldRadius = 70f;
    private const float FlameRadius = 14f;

    private class Gust
    {
        public float Angle;     // En grados
        public float Radius;
        public float Speed;
        public float Warning;   // Mientras sea > 0, solo se anuncia en el borde
    }

    private readonly List<Gust> gusts = new List<Gust>();
    private readonly List<Vector3> sparks = new List<Vector3>(); // x, y, vida
    private Vector2 center;
    private float shieldAngle = -90f;
    private float shieldHalf;
    private float elapsed;
    private float nextGust;
    private Vector2 lastMouse;

    public override string Hint => "ratón o A/D  mover tus manos        tapa el viento";

    protected override void Begin()
    {
        center = new Vector2(ArenaWidth / 2f, ArenaHeight / 2f + 10f);
        shieldHalf = Mathf.Lerp(38f, 26f, Difficulty);
        elapsed = 0f;
        nextGust = 1.2f;
        gusts.Clear();
        sparks.Clear();
        lastMouse = Host.MouseInArena;
    }

    protected override void Step(float dt)
    {
        MoveHands(dt);

        float windDt = dt * (Focusing ? 0.5f : 1f);
        elapsed += dt;
        Progress = Mathf.Clamp01(elapsed / Duration);

        nextGust -= windDt;
        if (nextGust <= 0f)
        {
            nextGust = Mathf.Lerp(1.4f, 0.7f, Difficulty) * Random.Range(0.8f, 1.2f);
            SpawnGust(Random.Range(0f, 360f));
            if (Random.value < Mathf.Lerp(0f, 0.4f, Difficulty)) SpawnGust(Random.Range(0f, 360f));
        }

        for (int i = gusts.Count - 1; i >= 0; i--)
        {
            Gust g = gusts[i];
            if (g.Warning > 0f)
            {
                g.Warning -= windDt;
                if (g.Warning <= 0f) Host.Play(Host.WindClip, 0.5f);
                continue;
            }

            g.Radius -= g.Speed * windDt;

            // Lo tapan tus manos
            bool atHands = g.Radius <= ShieldRadius + 6f && g.Radius > ShieldRadius - 12f;
            if (atHands && Mathf.Abs(Mathf.DeltaAngle(g.Angle, shieldAngle)) <= shieldHalf)
            {
                Vector2 p = Polar(g.Angle, ShieldRadius + 4f);
                sparks.Add(new Vector3(p.x, p.y, 0.4f));
                gusts.RemoveAt(i);
                continue;
            }

            // Llega a la llama
            if (g.Radius <= FlameRadius)
            {
                AddFlood(0.22f);
                Host.Shake(0.25f);
                gusts.RemoveAt(i);
            }
        }

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Vector3 s = sparks[i];
            s.z -= dt;
            if (s.z <= 0f) sparks.RemoveAt(i);
            else sparks[i] = s;
        }
    }

    private void MoveHands(float dt)
    {
        float keys = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keys += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keys -= 1f;

        Vector2 mouse = Host.MouseInArena;
        if (keys != 0f)
        {
            shieldAngle += keys * 220f * dt;
        }
        else if ((mouse - lastMouse).sqrMagnitude > 1f)
        {
            Vector2 d = mouse - center;
            if (d.sqrMagnitude > 4f) shieldAngle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }
        lastMouse = mouse;
    }

    private void SpawnGust(float angle)
    {
        gusts.Add(new Gust
        {
            Angle = angle,
            Radius = EdgeRadius(angle),
            Speed = Mathf.Lerp(150f, 230f, Difficulty) * Random.Range(0.85f, 1.15f),
            Warning = Mathf.Lerp(0.9f, 0.45f, Difficulty),
        });
    }

    // Distancia desde la llama hasta el borde de la arena en esa dirección,
    // para que todas las ráfagas aparezcan justo en el borde visible
    private float EdgeRadius(float angle)
    {
        float r = angle * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        float tx = Mathf.Abs(dir.x) > 0.001f ? ((dir.x > 0f ? ArenaWidth : 0f) - center.x) / dir.x : float.MaxValue;
        float ty = Mathf.Abs(dir.y) > 0.001f ? ((dir.y > 0f ? ArenaHeight : 0f) - center.y) / dir.y : float.MaxValue;
        return Mathf.Min(tx, ty);
    }

    private Vector2 Polar(float angle, float radius)
    {
        float r = angle * Mathf.Deg2Rad;
        return center + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * radius;
    }

    public override void Draw(float time)
    {
        // La noche se va aclarando hacia el amanecer
        Color night = new Color(0.04f, 0.05f, 0.1f);
        Color dawn = new Color(0.32f, 0.3f, 0.42f);
        HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), Color.Lerp(night, dawn, Progress * 0.8f));

        // Ella, de rodillas, detrás de la llama
        int roses = Mathf.RoundToInt(16 * (1f - Progress * 0.8f));
        EncounterView.DrawFigure(center + new Vector2(0f, 95f), 0.7f, false, EncounterView.EyeState.Sockets, 0f, roses, Host.RoseColor,
            fused: Host.Fusion, kneeling: true);

        // La llama: más chica cuanto más viento recibió
        float strength = 1f - Flood;
        float flicker = 1f + Mathf.Sin(time * 17f) * 0.12f + Mathf.Sin(time * 29f) * 0.08f;
        float h = 26f * strength * flicker;
        HudTextures.DrawRect(new Rect(center.x - 6f * strength, center.y - h, 12f * strength, h), new Color(1f, 0.75f, 0.45f));
        HudTextures.DrawRect(new Rect(center.x - 3f * strength, center.y - h * 0.6f, 6f * strength, h * 0.6f), new Color(1f, 0.95f, 0.8f));

        // Tus manos: un arco alrededor de la llama
        for (float a = -shieldHalf; a <= shieldHalf; a += 6f)
        {
            Vector2 p = Polar(shieldAngle + a, ShieldRadius);
            HudTextures.DrawRect(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), new Color(GameHUD.BoneWhite.r, GameHUD.BoneWhite.g, GameHUD.BoneWhite.b, 0.85f));
        }

        foreach (Gust g in gusts)
        {
            if (g.Warning > 0f)
            {
                // Aviso: un brillo frío en el borde, desde donde vendrá
                Vector2 edge = Polar(g.Angle, EdgeRadius(g.Angle) - 14f);
                float pulse = 0.4f + 0.4f * Mathf.Sin(time * 20f);
                HudTextures.DrawRect(new Rect(edge.x - 8f, edge.y - 8f, 16f, 16f), new Color(0.7f, 0.8f, 1f, pulse));
                continue;
            }

            // La ráfaga: una estela que avanza hacia la llama
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = Polar(g.Angle, g.Radius + i * 12f);
                float alpha = 0.8f - i * 0.18f;
                HudTextures.DrawRect(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), new Color(0.75f, 0.85f, 1f, alpha));
            }
        }

        foreach (Vector3 s in sparks)
        {
            HudTextures.DrawRect(new Rect(s.x - 3f, s.y - 3f, 6f, 6f), new Color(1f, 0.9f, 0.7f, s.z / 0.4f));
        }
    }
}

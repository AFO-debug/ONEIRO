using System.Collections.Generic;
using UnityEngine;

// IRA — "Desenredar".
// Está atrapada en tallos espinosos que se cruzan. Arrastra los nudos con el
// ratón hasta que ningún tallo cruce a otro. Mientras haya cruces, la tensión
// crece (su ira te inunda), y cada tanto un nudo salta de lugar en un arranque.
// Siempre tiene solución: los tallos forman una red que se puede dibujar sin cruces.
// Con cada fusión hay más nudos y los arranques son más seguidos.
// Enfocar (F): la tensión deja de crecer mientras dure.
public class AngerGame : EncounterGame
{
    private const float NodeRadius = 11f;
    private const float Padding = 30f;

    private Vector2[] nodes;
    private readonly List<Vector2Int> edges = new List<Vector2Int>();
    private bool[] crossing;
    private int crossings;
    private int initialCrossings;
    private int dragged = -1;
    private float nextFlare;
    private float flareFlash;

    public override string Hint => "arrastra los nudos con el ratón        que ningún tallo se cruce";

    protected override void Begin()
    {
        // Red en cuadrícula con algunas diagonales: se puede ordenar sin cruces
        int cols = Fusion >= 1 ? 4 : 3;
        int rows = Fusion >= 3 ? 4 : 3;
        nodes = new Vector2[cols * rows];
        edges.Clear();
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                int i = y * cols + x;
                if (x < cols - 1) edges.Add(new Vector2Int(i, i + 1));
                if (y < rows - 1) edges.Add(new Vector2Int(i, i + cols));
                if (x < cols - 1 && y < rows - 1 && (x + y) % 2 == 0) edges.Add(new Vector2Int(i, i + cols + 1));
            }
        }
        crossing = new bool[edges.Count];

        // Se enreda: posiciones al azar, buscando que haya bastantes cruces
        for (int attempt = 0; attempt < 30; attempt++)
        {
            for (int i = 0; i < nodes.Length; i++) nodes[i] = RandomPoint();
            CountCrossings();
            if (crossings >= nodes.Length) break;
        }
        initialCrossings = Mathf.Max(1, crossings);
        nextFlare = FlareInterval;
        dragged = -1;
    }

    private float FlareInterval => Mathf.Lerp(9f, 5f, Difficulty);

    private Vector2 RandomPoint()
    {
        return new Vector2(Random.Range(Padding, ArenaWidth - Padding), Random.Range(Padding, ArenaHeight - Padding));
    }

    protected override void Step(float dt)
    {
        flareFlash = Mathf.Max(0f, flareFlash - dt * 2f);
        Vector2 mouse = Host.MouseInArena;

        if (Input.GetMouseButtonDown(0))
        {
            float best = NodeRadius * 2f;
            for (int i = 0; i < nodes.Length; i++)
            {
                float d = Vector2.Distance(mouse, nodes[i]);
                if (d < best)
                {
                    best = d;
                    dragged = i;
                }
            }
        }
        if (Input.GetMouseButtonUp(0)) dragged = -1;

        if (dragged >= 0)
        {
            nodes[dragged] = new Vector2(Mathf.Clamp(mouse.x, Padding, ArenaWidth - Padding), Mathf.Clamp(mouse.y, Padding, ArenaHeight - Padding));
        }

        CountCrossings();
        Progress = crossings == 0 ? 1f : Mathf.Clamp01(1f - crossings / (float)initialCrossings) * 0.95f;

        // La tensión crece mientras haya cruces
        if (!Focusing) AddFlood(crossings * Mathf.Lerp(0.0035f, 0.006f, Difficulty) * dt);

        // Un arranque de ira: un nudo salta a cualquier lado
        nextFlare -= dt;
        if (nextFlare <= 0f && crossings > 0)
        {
            nextFlare = FlareInterval;
            int victim = Random.Range(0, nodes.Length);
            if (victim != dragged) nodes[victim] = RandomPoint();
            flareFlash = 1f;
            Host.Play(Host.ScareClip, 0.5f);
            Host.Shake(0.25f);
        }
    }

    private void CountCrossings()
    {
        crossings = 0;
        for (int i = 0; i < crossing.Length; i++) crossing[i] = false;

        for (int a = 0; a < edges.Count; a++)
        {
            for (int b = a + 1; b < edges.Count; b++)
            {
                Vector2Int ea = edges[a];
                Vector2Int eb = edges[b];
                // Tallos que comparten un nudo no cuentan como cruce
                if (ea.x == eb.x || ea.x == eb.y || ea.y == eb.x || ea.y == eb.y) continue;
                if (!Intersect(nodes[ea.x], nodes[ea.y], nodes[eb.x], nodes[eb.y])) continue;
                crossings++;
                crossing[a] = crossing[b] = true;
            }
        }
    }

    private static bool Intersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
    {
        float d1 = Cross(q2 - q1, p1 - q1);
        float d2 = Cross(q2 - q1, p2 - q1);
        float d3 = Cross(p2 - p1, q1 - p1);
        float d4 = Cross(p2 - p1, q2 - p1);
        return d1 * d2 < 0f && d3 * d4 < 0f;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    public override void Draw(float time)
    {
        HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), new Color(0.07f, 0.04f, 0.05f));

        // Ella, atrapada detrás de los tallos
        int roses = Mathf.RoundToInt(12 * (1f - Progress));
        EncounterView.DrawFigure(new Vector2(ArenaWidth / 2f, ArenaHeight - 20f), 1.3f, false, EncounterView.EyeState.Sockets,
            0f, roses, Host.RoseColor, 0.35f, fused: Host.Fusion, thorns: true);

        for (int i = 0; i < edges.Count; i++)
        {
            Vector2 a = nodes[edges[i].x];
            Vector2 b = nodes[edges[i].y];
            Color color = crossing[i] ? new Color(0.75f, 0.18f, 0.25f) : new Color(0.3f, 0.5f, 0.35f);
            EncounterView.DrawLine(a, b, crossing[i] ? 4f : 3f, color);

            // Espinas en los tallos que se cruzan
            if (crossing[i])
            {
                Vector2 mid = (a + b) / 2f;
                HudTextures.DrawRect(new Rect(mid.x - 3f, mid.y - 3f, 6f, 6f), new Color(0.9f, 0.3f, 0.35f));
            }
        }

        Vector2 mouse = Host.MouseInArena;
        for (int i = 0; i < nodes.Length; i++)
        {
            bool hover = i == dragged || Vector2.Distance(mouse, nodes[i]) < NodeRadius * 2f;
            float r = hover ? NodeRadius + 3f : NodeRadius;
            HudTextures.DrawRect(new Rect(nodes[i].x - r - 2f, nodes[i].y - r - 2f, r * 2f + 4f, r * 2f + 4f), hover ? GameHUD.BoneWhite : new Color(0.55f, 0.55f, 0.62f));
            HudTextures.DrawRect(new Rect(nodes[i].x - r, nodes[i].y - r, r * 2f, r * 2f), new Color(0.15f, 0.1f, 0.1f));
        }

        if (flareFlash > 0f) HudTextures.DrawRect(new Rect(0f, 0f, ArenaWidth, ArenaHeight), new Color(0.7f, 0.1f, 0.1f, flareFlash * 0.3f));
    }
}

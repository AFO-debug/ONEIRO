using UnityEngine;

// Todo lo que se lee en pantalla: vida, combo, mira, remate, oleada y controles.
public class CombatHud : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Waves waves;

    private static readonly Color Pink = new Color(1f, 0.5f, 0.66f);
    private static readonly Color Dark = new Color(0.08f, 0.06f, 0.13f, 0.72f);

    private Texture2D ring, disc, mouseLeft, mouseRight, keyCap;
    private GUIStyle style;
    private bool help = true;
    private float shownHealth = 1f;
    private float scale;

    void Awake()
    {
        ring = Shape(128, (x, y) => Band(Mathf.Sqrt(x * x + y * y), 0.86f, 0.98f));
        disc = Shape(128, (x, y) => Band(Mathf.Sqrt(x * x + y * y), -1f, 0.98f));
        mouseLeft = Shape(96, (x, y) => Mouse(x, y, true));
        mouseRight = Shape(96, (x, y) => Mouse(x, y, false));
        keyCap = Shape(96, (x, y) => Box(x, y, 0.72f, 0.72f, 0.2f) * (1f - 0.85f * Box(x, y, 0.62f, 0.62f, 0.14f)));
    }

    void OnDestroy()
    {
        Destroy(ring);
        Destroy(disc);
        Destroy(mouseLeft);
        Destroy(mouseRight);
        Destroy(keyCap);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) help = !help;
        shownHealth = Mathf.MoveTowards(shownHealth, player.Health / player.MaxHealth, Time.unscaledDeltaTime * 0.7f);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
        scale = Screen.height / 1080f;

        HurtTint();
        DrawHealth();
        if (player.Finisher.IsActive) DrawFinisher();
        else
        {
            DrawCombo();
            DrawStunned();
            if (player.IsAiming) DrawCrosshair();
            DrawWave();
            if (help) DrawHelp();
        }
        if (player.IsDead) DrawEnd();
        else if (!CombatCamera.Playing) Text(new Vector2(Screen.width / 2f, Screen.height * 0.6f), "Clic para jugar", 40, Color.white);
        GUI.color = Color.white;
    }

    private void DrawHealth()
    {
        Rect bar = new Rect(48f * scale, 44f * scale, 420f * scale, 22f * scale);
        Fill(new Rect(bar.x - 4f, bar.y - 4f, bar.width + 8f, bar.height + 8f), Dark);
        Fill(new Rect(bar.x, bar.y, bar.width * shownHealth, bar.height), new Color(1f, 0.8f, 0.86f, 0.8f));
        Fill(new Rect(bar.x, bar.y, bar.width * player.Health / player.MaxHealth, bar.height), Pink);
    }

    private void HurtTint()
    {
        float t = 1f - (Time.unscaledTime - player.HurtTime) / 0.35f;
        if (t > 0f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.8f, 0.05f, 0.2f, t * 0.25f));
    }

    private void DrawCombo()
    {
        float right = Screen.width - 170f * scale;
        float sinceHit = Time.unscaledTime - player.LastHitTime;
        if (player.ComboCount > 1)
        {
            float pop = 1f + 0.35f * Mathf.Clamp01(1f - sinceHit / 0.15f);
            Text(new Vector2(right, 300f * scale), player.ComboCount.ToString(), Mathf.RoundToInt(92 * pop), Color.white);
            Text(new Vector2(right, 368f * scale), "GOLPES", 26, Pink);
        }
        float sinceAttack = Time.unscaledTime - player.AttackTitleTime;
        if (sinceAttack < 1.1f)
        {
            Text(new Vector2(right, 412f * scale), player.AttackTitle, 30, new Color(1f, 1f, 1f, Mathf.Clamp01((1.1f - sinceAttack) * 3f)));
        }
    }

    private void DrawStunned()
    {
        Enemy candidate = player.Finisher.Candidate;
        foreach (Enemy enemy in Enemy.All)
        {
            if (!enemy.IsStunned || !ToScreen(enemy.transform.position + Vector3.up * 2.35f, out Vector2 point)) continue;
            if (enemy == candidate)
            {
                float size = 66f * scale * (1f + 0.07f * Mathf.Sin(Time.unscaledTime * 9f));
                Picture(keyCap, point, size, Color.white);
                Text(point, "E", 32, Color.white);
                Text(point + Vector2.down * 48f * scale, "REMATAR", 24, Pink);
            }
            else Picture(ring, point, 26f * scale, Pink);
        }
    }

    private void DrawFinisher()
    {
        // Barras de cine
        Fill(new Rect(0f, 0f, Screen.width, 90f * scale), Color.black);
        Fill(new Rect(0f, Screen.height - 90f * scale, Screen.width, 90f * scale), Color.black);

        Finisher finisher = player.Finisher;
        Vector2 center = new Vector2(Screen.width / 2f, Screen.height * 0.74f);
        for (int i = 0; i < 3; i++)
        {
            Picture(disc, center + new Vector2((i - 1) * 34f, 118f) * scale, 16f * scale, i < finisher.Step ? Pink : new Color(1f, 1f, 1f, 0.35f));
        }

        if (finisher.PromptVisible)
        {
            // El aro se cierra sobre la tecla: hay que apretar antes de que llegue
            Color urgency = Color.Lerp(new Color(1f, 0.25f, 0.35f), Color.white, finisher.PromptLeft);
            Picture(disc, center, 150f * scale, Dark);
            Picture(ring, center, Mathf.Lerp(150f, 330f, finisher.PromptLeft) * scale, urgency);
            string word;
            switch (finisher.Prompt)
            {
                case PromptKey.LeftClick: Picture(mouseLeft, center, 96f * scale, Color.white); word = "CLIC IZQUIERDO"; break;
                case PromptKey.RightClick: Picture(mouseRight, center, 96f * scale, Color.white); word = "CLIC DERECHO"; break;
                default: Picture(keyCap, center, 92f * scale, Color.white); Text(center, "F", 46, Color.white); word = "DISPARO"; break;
            }
            Text(center + Vector2.up * 92f * scale, word, 24, Color.white);
            return;
        }

        float since = Time.unscaledTime - finisher.ResultTime;
        if (since < 0.35f && finisher.ResultGood)
        {
            Picture(ring, center, Mathf.Lerp(150f, 420f, since / 0.35f) * scale, new Color(1f, 0.6f, 0.75f, 1f - since / 0.35f));
        }
    }

    private void DrawCrosshair()
    {
        Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Picture(ring, center, 38f * scale, new Color(0.7f, 0.88f, 1f, 0.9f));
        Picture(disc, center, 6f * scale, Color.white);
    }

    private void DrawWave()
    {
        Text(new Vector2(Screen.width / 2f, 54f * scale), waves.Number == 0 ? "" : "Oleada " + waves.Number + "   ·   quedan " + waves.Left, 26, new Color(1f, 1f, 1f, 0.85f));
        float since = Time.unscaledTime - waves.WaveTime;
        if (since < 1.8f) Text(new Vector2(Screen.width / 2f, Screen.height * 0.3f), "OLEADA " + waves.Number, 74, new Color(1f, 1f, 1f, Mathf.Clamp01((1.8f - since) * 2f)));
    }

    private void DrawHelp()
    {
        string[] lines = player.IsAiming
            ? new[] { "Clic izq: disparar (mantener)", "Clic der: chorro fuerte", "F: volver a las armas de mano", "Espacio: esquivar", "F1: ocultar" }
            : new[] { "Clic izq: tijera", "Clic der: martillo", "Mézclalos: izq der, izq izq der, der izq...", "F: modo disparo", "Espacio: esquivar", "E: rematar a un aturdido", "F1: ocultar" };
        style.alignment = TextAnchor.MiddleLeft;
        for (int i = 0; i < lines.Length; i++)
        {
            Text(new Vector2(48f * scale, Screen.height - (44f + 32f * (lines.Length - 1 - i)) * scale), lines[i], 22, new Color(1f, 1f, 1f, 0.85f), true);
        }
        style.alignment = TextAnchor.MiddleCenter;
    }

    private void DrawEnd()
    {
        Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.05f, 0.03f, 0.1f, 0.6f));
        Text(new Vector2(Screen.width / 2f, Screen.height * 0.42f), "El sueño se deshizo", 72, Color.white);
        Text(new Vector2(Screen.width / 2f, Screen.height * 0.53f), "Llegaste a la oleada " + waves.Number + ".  R para volver a empezar", 30, Pink);
    }

    // ---------- Dibujo ----------

    private bool ToScreen(Vector3 world, out Vector2 point)
    {
        Vector3 p = player.View.View.WorldToScreenPoint(world);
        point = new Vector2(p.x, Screen.height - p.y);
        return p.z > 0f;
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    private static void Picture(Texture2D texture, Vector2 center, float size, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - size / 2f, center.y - size / 2f, size, size), texture);
    }

    private void Text(Vector2 position, string text, int size, Color color, bool fromLeft = false)
    {
        style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * scale));
        Rect rect = new Rect(fromLeft ? position.x : position.x - 600f, position.y - 100f, 1200f, 200f);
        GUI.color = new Color(0f, 0f, 0f, color.a * 0.7f);
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        GUI.color = color;
        GUI.Label(rect, text, style);
    }

    // Texturas dibujadas por código: x e y van de -1 a 1, y hacia arriba
    private static Texture2D Shape(int size, System.Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[size * size];
        for (int j = 0; j < size; j++)
        {
            for (int i = 0; i < size; i++)
            {
                pixels[j * size + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((i + 0.5f) / size * 2f - 1f, (j + 0.5f) / size * 2f - 1f)));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private static float Band(float r, float from, float to) => Mathf.Clamp01((r - from) * 40f) * Mathf.Clamp01((to - r) * 40f);

    private static float Box(float x, float y, float w, float h, float round)
    {
        float dx = Mathf.Max(Mathf.Abs(x) - w + round, 0f), dy = Mathf.Max(Mathf.Abs(y) - h + round, 0f);
        return Mathf.Clamp01((round - Mathf.Sqrt(dx * dx + dy * dy)) * 30f);
    }

    private static float Mouse(float x, float y, bool left)
    {
        float outer = Box(x, y, 0.58f, 0.88f, 0.5f), inner = Box(x, y, 0.49f, 0.79f, 0.42f);
        float line = outer - inner;
        bool button = y > 0.12f;
        if (button && Mathf.Abs(x) < 0.05f || Mathf.Abs(y - 0.12f) < 0.05f) line = outer;
        if (button && (left ? x < 0f : x > 0f)) line = outer;
        return Mathf.Max(line, outer * 0.15f);
    }
}

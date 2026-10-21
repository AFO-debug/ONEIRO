using System.Collections.Generic;
using UnityEngine;

// Cómo es una figura en pixel art: el protagonista o una versión fallida de él.
[System.Serializable]
public struct PixelFigure
{
    public Color RoseColor;
    [Range(0, 16)] public int Roses;       // Rosas pegadas al cuerpo
    [Range(0f, 1f)] public float HeartGlow; // Latido prestado en el pecho (0 = vacío)
    public bool GlowingEyes;                // Ojos encendidos (mira fijamente)
    public bool HideEyes;
    public bool Kneeling;                   // De rodillas (tristeza)
    public bool ArmsForward;                // Abrazando algo que no está (apego)
    public bool Thorns;                     // Envuelta en espinas (ira)
    public bool Flame;                      // Sostiene una llamita (tristeza)
    [Range(0, 4)] public int Fused;         // Tus cuerpos anteriores fundidos con ella
    public bool Resting;                    // Acostada, descansando

    public static PixelFigure Protagonist => new PixelFigure { HeartGlow = 0.25f };

    // Identifica el dibujo para no generarlo dos veces
    public string Key
    {
        get
        {
            Color32 c = RoseColor;
            int glow = Mathf.RoundToInt(HeartGlow * 3f);
            return $"{c.r},{c.g},{c.b}|{Roses}|{glow}|{GlowingEyes}{HideEyes}{Kneeling}{ArmsForward}{Thorns}{Flame}{Resting}|{Fused}";
        }
    }
}

// Genera los sprites de 64x64 de las figuras, píxel a píxel, y los guarda para reusarlos.
// Son dibujos provisionales: se pueden reemplazar por sprites hechos a mano.
// Cuadros: 0-3 caminar, 4-5 respirar quieto.
public static class PixelSpriteFactory
{
    public const int Size = 64;
    public const int FeetY = 4;                 // Fila de los pies
    public const float PixelsPerUnit = 26f;     // La figura (unos 50 px) mide unos 2 m

    public enum Facing { Front, Right, Back, Left }

    private static readonly Color32 Body = new Color32(14, 14, 18, 255);
    private static readonly Color32 FusedBody = new Color32(26, 20, 29, 255);
    private static readonly Color32 Outline = new Color32(140, 140, 158, 255);
    private static readonly Color32 FusedOutline = new Color32(165, 105, 120, 255);
    private static readonly Color32 Socket = new Color32(72, 72, 86, 255);
    private static readonly Color32 EyeGlow = new Color32(240, 240, 255, 255);
    private static readonly Color32 Heart = new Color32(220, 140, 158, 255);
    private static readonly Color32 Brow = new Color32(56, 56, 68, 255);
    private static readonly Color32 ThornColor = new Color32(118, 24, 32, 255);
    private static readonly Color32 FlameOuter = new Color32(255, 170, 90, 255);
    private static readonly Color32 FlameInner = new Color32(255, 240, 200, 255);

    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static Sprite GetSprite(PixelFigure figure, Facing facing, int frame)
    {
        string key = $"{figure.Key}|{facing}|{frame}";
        if (sprites.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;

        Texture2D texture = GetTexture(figure, facing, frame);
        sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, FeetY / (float)Size),
            PixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprites[key] = sprite;
        return sprite;
    }

    public static Texture2D GetTexture(PixelFigure figure, Facing facing, int frame)
    {
        string key = $"{figure.Key}|{facing}|{frame}";
        if (textures.TryGetValue(key, out Texture2D texture) && texture != null) return texture;

        Color32[] pixels = Draw(figure, facing, frame);
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = key,
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        textures[key] = texture;
        return texture;
    }

    // ---------- Dibujo ----------

    private struct Anchors
    {
        public Vector2Int Eye;     // Ojo izquierdo (de frente) o el único (de lado)
        public Vector2Int Chest;   // Centro del pecho
        public int TorsoBottom, TorsoTop;
    }

    private static Color32[] Draw(PixelFigure f, Facing facing, int frame)
    {
        Color32[] p = new Color32[Size * Size];
        bool side = facing == Facing.Right || facing == Facing.Left;

        if (f.Resting)
        {
            DrawResting(p, f);
        }
        else
        {
            // Primero tus cuerpos anteriores, detrás; luego ella encima
            for (int k = 0; k < f.Fused; k++)
            {
                int dx = (k % 2 == 0 ? -1 : 1) * (8 + (k / 2) * 5);
                DrawShape(p, side, frame, f, dx, -(k / 2), FusedBody);
            }
            Anchors a = DrawShape(p, side, frame, f, 0, 0, Body);

            DrawOutline(p);

            if (f.Thorns) DrawThorns(p);
            if (f.Roses > 0) DrawRoses(p, f, a);
            DrawFace(p, f, facing, a, side);
            if (f.Fused > 0) DrawFusedHearts(p, f, side, frame);
            if (f.Flame) DrawFlame(p, a, side);
        }

        // De lado izquierdo es el mismo dibujo, en espejo
        if (facing == Facing.Left) Mirror(p);
        return p;
    }

    // La silueta. Devuelve dónde quedaron los ojos y el pecho.
    private static Anchors DrawShape(Color32[] p, bool side, int frame, PixelFigure f, int dx, int dy, Color32 c)
    {
        bool walking = frame < 4;
        int breathe = frame == 5 ? 1 : 0;
        int liftLeft = walking && frame == 1 ? 2 : 0;
        int liftRight = walking && frame == 3 ? 2 : 0;
        int swing = !walking ? 0 : frame == 1 ? -2 : frame == 3 ? 2 : 0;

        int torsoBottom = f.Kneeling ? 11 : 22;
        int torsoTop = f.Kneeling ? 27 : 38;
        Anchors a = new Anchors { TorsoBottom = torsoBottom + dy, TorsoTop = torsoTop + dy };

        if (!side)
        {
            // De frente o de espaldas
            if (f.Kneeling)
            {
                Fill(p, 26 + dx, 4 + dy, 30 + dx, 9 + dy, c);
                Fill(p, 34 + dx, 4 + dy, 38 + dx, 9 + dy, c);
                Fill(p, 26 + dx, 8 + dy, 38 + dx, 11 + dy, c);
            }
            else
            {
                Fill(p, 27 + dx, 4 + liftLeft + dy, 30 + dx, 20 + dy, c);
                Fill(p, 34 + dx, 4 + liftRight + dy, 37 + dx, 20 + dy, c);
                Fill(p, 26 + dx, 19 + dy, 38 + dx, 22 + dy, c);
            }

            Fill(p, 25 + dx, torsoBottom + dy, 39 + dx, torsoTop + dy, c);
            Fill(p, 24 + dx, torsoTop - 2 + dy, 40 + dx, torsoTop + 1 + dy, c);

            if (f.ArmsForward)
            {
                // Brazos cruzados al frente, abrazando el aire
                Fill(p, 21 + dx, torsoBottom + 8 + dy, 23 + dx, torsoTop + dy, c);
                Fill(p, 41 + dx, torsoBottom + 8 + dy, 43 + dx, torsoTop + dy, c);
                Fill(p, 23 + dx, torsoBottom + 7 + dy, 41 + dx, torsoBottom + 10 + dy, c);
            }
            else
            {
                Fill(p, 21 + dx, torsoBottom + 2 - swing / 2 + dy, 23 + dx, torsoTop + dy, c);
                Fill(p, 41 + dx, torsoBottom + 2 + swing / 2 + dy, 43 + dx, torsoTop + dy, c);
            }

            Fill(p, 30 + dx, torsoTop + 1 + dy, 34 + dx, torsoTop + 3 + dy, c);
            int headY = torsoTop + 9 - breathe + dy;
            Ellipse(p, 32 + dx, headY, 6f, 7f, c);

            a.Eye = new Vector2Int(29 + dx, headY);
            a.Chest = new Vector2Int(32 + dx, torsoBottom + 11 + dy);
        }
        else
        {
            // De lado (mirando a la derecha)
            if (f.Kneeling)
            {
                Fill(p, 23 + dx, 4 + dy, 33 + dx, 7 + dy, c);
                Fill(p, 29 + dx, 7 + dy, 34 + dx, 11 + dy, c);
            }
            else if (frame == 1)
            {
                Fill(p, 33 + dx, 4 + dy, 36 + dx, 20 + dy, c);
                Fill(p, 28 + dx, 5 + dy, 31 + dx, 20 + dy, c);
            }
            else if (frame == 3)
            {
                Fill(p, 34 + dx, 5 + dy, 37 + dx, 20 + dy, c);
                Fill(p, 27 + dx, 4 + dy, 30 + dx, 20 + dy, c);
            }
            else
            {
                Fill(p, 30 + dx, 4 + dy, 34 + dx, 20 + dy, c);
            }

            Fill(p, 28 + dx, (f.Kneeling ? 8 : 19) + dy, 36 + dx, (f.Kneeling ? 11 : 22) + dy, c);
            Fill(p, 28 + dx, torsoBottom + dy, 37 + dx, torsoTop + dy, c);

            if (f.ArmsForward)
            {
                Fill(p, 34 + dx, torsoBottom + 8 + dy, 45 + dx, torsoBottom + 10 + dy, c);
            }
            else
            {
                Fill(p, 31 + swing + dx, torsoBottom + 2 + dy, 34 + swing + dx, torsoTop - 1 + dy, c);
            }

            Fill(p, 31 + dx, torsoTop + 1 + dy, 35 + dx, torsoTop + 3 + dy, c);
            int headY = torsoTop + 9 - breathe + dy;
            Ellipse(p, 33 + dx, headY, 5.5f, 7f, c);
            Fill(p, 39 + dx, headY - 1, 39 + dx, headY, c); // La frente: hacia dónde mira

            a.Eye = new Vector2Int(36 + dx, headY);
            a.Chest = new Vector2Int(35 + dx, torsoBottom + 11 + dy);
        }
        return a;
    }

    private static void DrawResting(Color32[] p, PixelFigure f)
    {
        for (int k = 0; k < f.Fused; k++)
        {
            int dy = 6 + k * 5;
            int dx = k % 2 == 0 ? -3 : 3;
            DrawLying(p, dx, dy, FusedBody);
        }
        DrawLying(p, 0, 0, Body);
        DrawOutline(p);
        if (f.HeartGlow > 0f) Fill(p, 33, 8, 35, 10, Color32.Lerp(Body, Heart, f.HeartGlow));
    }

    private static void DrawLying(Color32[] p, int dx, int dy, Color32 c)
    {
        Fill(p, 8 + dx, 5 + dy, 24 + dx, 10 + dy, c);   // Piernas
        Fill(p, 24 + dx, 4 + dy, 44 + dx, 13 + dy, c);  // Torso
        Fill(p, 44 + dx, 7 + dy, 46 + dx, 11 + dy, c);  // Cuello
        Ellipse(p, 52 + dx, 9 + dy, 6.5f, 5.5f, c);     // Cabeza
    }

    private static void DrawFace(Color32[] p, PixelFigure f, Facing facing, Anchors a, bool side)
    {
        if (facing == Facing.Back) return;

        if (!f.HideEyes)
        {
            Color32 eye = f.GlowingEyes ? EyeGlow : Socket;
            if (side)
            {
                Fill(p, a.Eye.x, a.Eye.y, a.Eye.x + 1, a.Eye.y + 1, eye);
                Fill(p, a.Eye.x - 1, a.Eye.y + 3, a.Eye.x + 2, a.Eye.y + 3, Brow);
            }
            else
            {
                Fill(p, a.Eye.x, a.Eye.y, a.Eye.x + 1, a.Eye.y + 1, eye);
                Fill(p, a.Eye.x + 5, a.Eye.y, a.Eye.x + 6, a.Eye.y + 1, eye);
            }
        }

        // El pecho: vacío, o con un latido prestado
        if (f.HeartGlow > 0f)
        {
            Color32 heart = Color32.Lerp(Body, Heart, Mathf.Round(f.HeartGlow * 3f) / 3f);
            if (side) Fill(p, a.Chest.x, a.Chest.y - 1, a.Chest.x + 1, a.Chest.y + 1, heart);
            else Fill(p, a.Chest.x - 1, a.Chest.y - 1, a.Chest.x + 1, a.Chest.y + 1, heart);
        }
    }

    // Rosas sobre el cuerpo, siempre en los mismos lugares para la misma figura
    private static void DrawRoses(Color32[] p, PixelFigure f, Anchors a)
    {
        Color32 rose = f.RoseColor;
        Color32 light = Color32.Lerp(rose, new Color32(255, 255, 255, 255), 0.35f);
        int placed = 0;
        for (int attempt = 0; attempt < 200 && placed < f.Roses; attempt++)
        {
            int x = 22 + Mathf.FloorToInt(Hash(attempt) * 21f);
            int y = 6 + Mathf.FloorToInt(Hash(attempt + 97) * (a.TorsoTop + 14 - 6));
            if (!Is(p, x, y, Body) || Mathf.Abs(y - a.Eye.y) < 3) continue;

            Fill(p, x - 1, y - 1, x + 1, y + 1, rose);
            Set(p, x, y, light);
            placed++;
        }
    }

    // Espinas: rayas oscuras que envuelven el cuerpo
    private static void DrawThorns(Color32[] p)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color32 c = p[y * Size + x];
                bool body = Same(c, Body) || Same(c, FusedBody);
                if (body && (x + 2 * y) % 7 == 0) p[y * Size + x] = ThornColor;
            }
        }
    }

    private static void DrawFusedHearts(Color32[] p, PixelFigure f, bool side, int frame)
    {
        for (int k = 0; k < f.Fused; k++)
        {
            int dx = (k % 2 == 0 ? -1 : 1) * (8 + (k / 2) * 5);
            int chestY = (f.Kneeling ? 22 : 33) - (k / 2);
            int x = (side ? 35 : 32) + dx;
            if (Is(p, x, chestY, FusedBody)) Fill(p, x, chestY, x + 1, chestY + 1, Heart);
        }
    }

    private static void DrawFlame(Color32[] p, Anchors a, bool side)
    {
        int x = side ? 41 : 32;
        int y = a.TorsoBottom + 4;
        Fill(p, x - 1, y, x + 1, y + 4, FlameOuter);
        Fill(p, x, y + 1, x, y + 3, FlameInner);
        Set(p, x, y + 5, FlameOuter);
    }

    // Contorno claro alrededor de todo lo dibujado, para que se lea en la oscuridad
    private static void DrawOutline(Color32[] p)
    {
        Color32[] source = (Color32[])p.Clone();
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (source[y * Size + x].a > 0) continue;

                Color32? neighbor = null;
                if (x > 0 && source[y * Size + x - 1].a > 0) neighbor = source[y * Size + x - 1];
                else if (x < Size - 1 && source[y * Size + x + 1].a > 0) neighbor = source[y * Size + x + 1];
                else if (y > 0 && source[(y - 1) * Size + x].a > 0) neighbor = source[(y - 1) * Size + x];
                else if (y < Size - 1 && source[(y + 1) * Size + x].a > 0) neighbor = source[(y + 1) * Size + x];

                if (neighbor.HasValue) p[y * Size + x] = Same(neighbor.Value, FusedBody) ? FusedOutline : Outline;
            }
        }
    }

    // ---------- Herramientas de píxeles ----------

    private static void Set(Color32[] p, int x, int y, Color32 c)
    {
        if (x >= 0 && y >= 0 && x < Size && y < Size) p[y * Size + x] = c;
    }

    private static void Fill(Color32[] p, int x0, int y0, int x1, int y1, Color32 c)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                Set(p, x, y, c);
    }

    private static void Ellipse(Color32[] p, int cx, int cy, float rx, float ry, Color32 c)
    {
        for (int y = cy - Mathf.CeilToInt(ry); y <= cy + Mathf.CeilToInt(ry); y++)
        {
            for (int x = cx - Mathf.CeilToInt(rx); x <= cx + Mathf.CeilToInt(rx); x++)
            {
                float nx = (x - cx) / rx;
                float ny = (y - cy) / ry;
                if (nx * nx + ny * ny <= 1f) Set(p, x, y, c);
            }
        }
    }

    private static bool Is(Color32[] p, int x, int y, Color32 c)
    {
        return x >= 0 && y >= 0 && x < Size && y < Size && Same(p[y * Size + x], c);
    }

    private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

    private static void Mirror(Color32[] p)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size / 2; x++)
            {
                int a = y * Size + x;
                int b = y * Size + (Size - 1 - x);
                (p[a], p[b]) = (p[b], p[a]);
            }
        }
    }

    private static float Hash(int i)
    {
        float v = Mathf.Sin(i * 127.1f + 311.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }
}

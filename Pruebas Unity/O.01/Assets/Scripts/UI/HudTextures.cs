using UnityEngine;

// Texturas simples generadas por código y compartidas por todo el HUD.
public static class HudTextures
{
    private static Texture2D pixel;
    private static Texture2D vignette;

    // Pixel blanco, para dibujar rectángulos del color que se quiera con GUI.color
    public static Texture2D Pixel
    {
        get
        {
            if (pixel == null)
            {
                pixel = new Texture2D(1, 1);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
            }
            return pixel;
        }
    }

    // Degradado radial: transparente en el centro, opaco en los bordes
    public static Texture2D Vignette
    {
        get
        {
            if (vignette == null)
            {
                const int size = 128;
                vignette = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
                Vector2 center = new Vector2(size / 2f, size / 2f);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                        float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.1f, distance));
                        vignette.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                vignette.Apply();
            }
            return vignette;
        }
    }

    public static void DrawFullScreen(Texture2D texture, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), texture, ScaleMode.StretchToFill);
        GUI.color = previous;
    }

    public static void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Pixel);
        GUI.color = previous;
    }
}

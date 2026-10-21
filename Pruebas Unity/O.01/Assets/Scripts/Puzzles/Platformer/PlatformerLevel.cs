using System.Collections.Generic;
using UnityEngine;

// Mapa del minijuego de plataformas, en casillas. La y crece hacia arriba:
// el suelo ocupa las filas 0 y 1, así que se camina a la altura 2.
// Para cambiar el nivel, edita Build(): cada línea añade suelo, plataformas,
// pinchos, enemigos o pétalos.
public class PlatformerLevel
{
    public const int Height = 15;
    public const int GroundTop = 2; // Altura a la que se camina sobre el suelo

    public readonly int Width;
    private readonly bool[,] solid;
    private readonly bool[,] spikes;

    public readonly List<Vector2> EnemyStarts = new List<Vector2>();
    public readonly List<Vector2> Petals = new List<Vector2>();
    public readonly List<float> Checkpoints = new List<float>();
    public Vector2 PlayerStart = new Vector2(2f, GroundTop);
    public float FlagX;

    private PlatformerLevel(int width)
    {
        Width = width;
        solid = new bool[width, Height];
        spikes = new bool[width, Height];
    }

    // Fuera de los lados hay pared; por debajo, vacío (caer = morir)
    public bool IsSolid(int x, int y)
    {
        if (x < 0 || x >= Width) return true;
        if (y < 0 || y >= Height) return false;
        return solid[x, y];
    }

    public bool IsSpike(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return false;
        return spikes[x, y];
    }

    // ---------- Herramientas para construir ----------

    private void Ground(int fromX, int toX)
    {
        for (int x = fromX; x <= toX; x++)
        {
            solid[x, 0] = true;
            solid[x, 1] = true;
        }
    }

    // Plataforma flotante: se pisa a la altura y + 1
    private void Platform(int x, int y, int length)
    {
        for (int i = 0; i < length; i++) solid[x + i, y] = true;
    }

    // Columna desde el suelo, como las tuberías de Mario
    private void Column(int x, int height)
    {
        for (int y = GroundTop; y < GroundTop + height; y++) solid[x, y] = true;
    }

    private void Spikes(int fromX, int toX)
    {
        for (int x = fromX; x <= toX; x++) spikes[x, GroundTop] = true;
    }

    private void Enemy(int x) => EnemyStarts.Add(new Vector2(x, GroundTop));

    private void Petal(float x, float y) => Petals.Add(new Vector2(x, y));

    // ---------- El nivel ----------

    public static PlatformerLevel Build()
    {
        PlatformerLevel level = new PlatformerLevel(100);

        // 1. Inicio tranquilo: aprender a saltar y aplastar
        level.Ground(0, 22);
        level.Petal(6, 4); level.Petal(7, 4); level.Petal(8, 4);
        level.Platform(11, 4, 3); // El salto alcanza unas 3.7 casillas de altura
        level.Petal(12, 6.5f);
        level.Enemy(17);

        // 2. Primer hueco
        level.Ground(26, 44);
        level.Petal(24, 6);

        // 3. Columnas con pinchos en medio
        level.Column(30, 2);
        level.Spikes(32, 34);
        level.Petal(33, 6);
        level.Column(36, 3);
        level.Enemy(40);
        level.Checkpoints.Add(42);

        // 4. Gran vacío con plataformas flotantes
        level.Platform(47, 4, 3);
        level.Petal(50, 8);
        level.Platform(52, 6, 3);
        level.Petal(55, 9);
        level.Platform(57, 4, 2);
        level.Petal(59.5f, 7);

        // 5. Recta final: dos enemigos, escalera y pinchos antes de la meta
        level.Ground(61, 99);
        level.Enemy(66);
        level.Enemy(72);
        level.Column(76, 1);
        level.Column(77, 2);
        level.Column(78, 3);
        level.Column(79, 4);
        level.Spikes(81, 83);
        level.Petal(82, 8);
        level.FlagX = 92;

        return level;
    }
}

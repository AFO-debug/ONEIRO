using System;
using System.Collections.Generic;
using UnityEngine;

// Lo que trae Assets/Mapa/mapa.json (lo escribe Arte/NivelCorazon/scripts/mapa_unity.py).
// Los nombres están en español porque son los del archivo.
[Serializable]
public class MapFile
{
    public MapMaterial[] materiales;
    public MapInfo[] mapas;
}

[Serializable]
public class MapMaterial
{
    public string nombre;
    public string textura;
    public string tipo;
    public float[] color;
}

[Serializable]
public class MapInfo
{
    public string nombre;
    public string clave;
    public float niebla;
    public float[] colorNiebla;
    public float ambiente;
    public float sol;
    public float lejos; // Más allá de esto la niebla ya tapa todo
    public MapZone[] zonas;
    public FarPiece[] lejanas;
    public MapView vista;
    public MapLight[] luces;
    public MapPoint[] puntos;

    public Color FogColor => new Color(colorNiebla[0], colorNiebla[1], colorNiebla[2]);
}

[Serializable]
public class MapZone
{
    public string archivo;
    public string lugar;
    public bool siempre; // El cielo y el campo del fondo nunca se descargan
    public float[] minimo;
    public float[] maximo;
    public MapPiece[] piezas;

    public Bounds Bounds
    {
        get
        {
            Bounds bounds = new Bounds();
            bounds.SetMinMax(MapView.V(minimo), MapView.V(maximo));
            return bounds;
        }
    }
}

[Serializable]
public class MapPiece
{
    public string nombre;
    public bool choque;
    public float sinNiebla;
    public bool cielo;
}

[Serializable]
public class FarPiece
{
    public int zona;
    public float sinNiebla;
}

[Serializable]
public class MapLight
{
    public string nombre;
    public float[] posicion;
    public float[] color;
    public float intensidad;
    public float alcance;
}

[Serializable]
public class MapPoint
{
    public string nombre;
    public float[] posicion;
    public float giro;

    public Vector3 Position => MapView.V(posicion);
    public Quaternion Rotation => Quaternion.Euler(0f, giro, 0f);
}

// El espacio dividido en casillas, y para cada casilla la lista de zonas que se ven desde ahí.
[Serializable]
public class MapView
{
    public float[] origen;
    public float[] casilla;
    public int[] cantidad;
    public int[] inicio;
    public int[] zonas;

    public static Vector3 V(float[] v) => new Vector3(v[0], v[1], v[2]);

    // Agrega a "result" las zonas que se ven desde cualquier casilla a menos de "margin" metros
    // (la mitad en altura). Fuera del mapa se usa la casilla más cercana.
    public void AddVisible(Vector3 point, float margin, HashSet<int> result)
    {
        Range(point.x, margin, 0, out int x0, out int x1);
        Range(point.y, margin * 0.5f, 1, out int y0, out int y1);
        Range(point.z, margin, 2, out int z0, out int z1);

        for (int z = z0; z <= z1; z++)
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int cell = x + cantidad[0] * (y + cantidad[1] * z);
            for (int i = inicio[cell]; i < inicio[cell + 1]; i++) result.Add(zonas[i]);
        }
    }

    private void Range(float value, float margin, int axis, out int from, out int to)
    {
        from = Mathf.Clamp(Mathf.FloorToInt((value - margin - origen[axis]) / casilla[axis]), 0, cantidad[axis] - 1);
        to = Mathf.Clamp(Mathf.FloorToInt((value + margin - origen[axis]) / casilla[axis]), 0, cantidad[axis] - 1);
    }
}

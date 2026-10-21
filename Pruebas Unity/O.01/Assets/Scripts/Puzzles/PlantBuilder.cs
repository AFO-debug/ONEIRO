using System.Collections.Generic;
using UnityEngine;

// Construye con formas básicas las macetas, plantas y la rosa del puzzle
// de las cinco estaciones. Estilo low-poly; se pueden reemplazar por modelos
// de Blockbench más adelante.
// Convención: +Z local es hacia la ventana (la luz).
public static class PlantBuilder
{
    public static readonly Color Stem = new Color(0.35f, 0.5f, 0.4f);
    public static readonly Color Soil = new Color(0.18f, 0.13f, 0.1f);
    public static readonly Color Terracotta = new Color(0.55f, 0.36f, 0.3f);
    public static readonly Color Stone = new Color(0.55f, 0.56f, 0.6f);
    public static readonly Color DarkMetal = new Color(0.3f, 0.3f, 0.35f);

    private static Material baseMaterial;
    private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    // ---------- Piezas básicas ----------

    public static Material GetMaterial(Color color)
    {
        if (baseMaterial == null)
        {
            // El material por defecto de Unity, sacado de una primitiva temporal
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = temp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(temp);
        }
        if (!materials.TryGetValue(color, out Material material) || material == null)
        {
            material = new Material(baseMaterial) { color = color };
            materials[color] = material;
        }
        return material;
    }

    // Primitiva sin collider (decoración), salvo que se pida mantenerlo
    public static Transform Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Color color, bool keepCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
        return go.transform;
    }

    // Tallo recto de a a b
    public static Transform Segment(Transform parent, Vector3 a, Vector3 b, float thickness, Color color)
    {
        Vector3 direction = b - a;
        Transform t = Part(PrimitiveType.Cylinder, parent, (a + b) / 2f,
            new Vector3(thickness, direction.magnitude / 2f, thickness), Vector3.zero, color);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
        return t;
    }

    private static Transform Empty(string name, Transform parent, Vector3 position, Vector3 euler)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    // Corona de pétalos alrededor de un centro, en el plano XZ local
    private static void PetalRing(Transform parent, int count, float radius, Vector3 petalScale, float tilt, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = i * 360f / count;
            Transform petal = Part(PrimitiveType.Sphere, parent, Vector3.zero, petalScale, Vector3.zero, color);
            petal.localRotation = Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(-tilt, 0f, 0f);
            petal.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, radius);
        }
    }

    // ---------- Maceta ----------

    // Devuelve el punto donde nace la planta (sobre la tierra)
    public static Transform BuildPot(Transform parent)
    {
        Part(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.18f, 0.36f), Vector3.zero, Terracotta);
        Part(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.35f, 0f), new Vector3(0.32f, 0.01f, 0.32f), Vector3.zero, Soil);
        return Empty("Plant", parent, new Vector3(0f, 0.35f, 0f), Vector3.zero);
    }

    // ---------- Las cinco plantas ----------

    public static void BuildPlant(int stage, Transform plant)
    {
        switch (stage)
        {
            case 0: BuildDenial(plant); break;
            case 1: BuildAnger(plant); break;
            case 2: BuildBargaining(plant); break;
            case 3: BuildDepression(plant); break;
            case 4: BuildAcceptance(plant); break;
        }
    }

    // Negación: da la espalda a la luz, capullo cerrado
    private static void BuildDenial(Transform plant)
    {
        Segment(plant, Vector3.zero, new Vector3(0f, 0.45f, 0f), 0.03f, Stem);
        Segment(plant, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 0.55f, -0.08f), 0.025f, Stem);
        Part(PrimitiveType.Sphere, plant, new Vector3(0f, 0.58f, -0.15f), new Vector3(0.09f, 0.16f, 0.09f),
            new Vector3(-60f, 0f, 0f), new Color(0.85f, 0.75f, 0.8f));
        Part(PrimitiveType.Sphere, plant, new Vector3(0.05f, 0.2f, -0.03f), new Vector3(0.1f, 0.015f, 0.05f),
            new Vector3(0f, 30f, -20f), Stem); // Hoja
    }

    // Ira: espinas enormes, pétalos chamuscados
    private static void BuildAnger(Transform plant)
    {
        Color thorn = new Color(0.22f, 0.16f, 0.13f);
        Segment(plant, Vector3.zero, new Vector3(0f, 0.5f, 0f), 0.045f, new Color(0.3f, 0.35f, 0.28f));
        for (int i = 0; i < 10; i++)
        {
            float angle = i * 137f; // Reparto en espiral
            float height = 0.06f + i * 0.04f;
            Vector3 dir = Quaternion.Euler(-25f, angle, 0f) * Vector3.forward;
            Transform t = Part(PrimitiveType.Cube, plant, new Vector3(0f, height, 0f) + dir * 0.07f,
                new Vector3(0.02f, 0.02f, 0.14f), Vector3.zero, thorn);
            t.localRotation = Quaternion.LookRotation(dir);
        }
        Transform head = Empty("Head", plant, new Vector3(0f, 0.55f, 0f), Vector3.zero);
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.12f, 0.1f, 0.12f), Vector3.zero, new Color(0.25f, 0.05f, 0.06f));
        PetalRing(head, 7, 0.07f, new Vector3(0.1f, 0.03f, 0.08f), 30f, new Color(0.15f, 0.07f, 0.07f));
    }

    // Negociación: enjaulada, ofrece un pétalo entre los barrotes
    private static void BuildBargaining(Transform plant)
    {
        Segment(plant, Vector3.zero, new Vector3(0f, 0.38f, 0f), 0.03f, Stem);
        Transform head = Empty("Head", plant, new Vector3(0f, 0.4f, 0f), Vector3.zero);
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.08f, 0.07f, 0.08f), Vector3.zero, new Color(0.9f, 0.85f, 0.6f));
        PetalRing(head, 5, 0.05f, new Vector3(0.08f, 0.025f, 0.06f), 25f, new Color(0.75f, 0.7f, 0.88f));

        // El pétalo ofrecido, ya fuera de la jaula
        Part(PrimitiveType.Sphere, plant, new Vector3(0f, 0.36f, 0.22f), new Vector3(0.06f, 0.02f, 0.09f),
            new Vector3(15f, 0f, 0f), new Color(0.75f, 0.7f, 0.88f));
        Segment(plant, new Vector3(0f, 0.38f, 0.04f), new Vector3(0f, 0.36f, 0.2f), 0.012f, Stem);

        for (int i = 0; i < 10; i++)
        {
            float angle = i * 36f * Mathf.Deg2Rad;
            Vector3 bottom = new Vector3(Mathf.Sin(angle) * 0.16f, 0f, Mathf.Cos(angle) * 0.16f);
            Segment(plant, bottom, bottom + Vector3.up * 0.6f, 0.012f, DarkMetal);
        }
        Part(PrimitiveType.Cylinder, plant, new Vector3(0f, 0.6f, 0f), new Vector3(0.36f, 0.012f, 0.36f), Vector3.zero, DarkMetal);
    }

    // Depresión: doblada hasta tocar la tierra
    private static void BuildDepression(Transform plant)
    {
        Vector3[] points =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0f, 0.18f, 0.02f), new Vector3(0f, 0.3f, 0.1f),
            new Vector3(0f, 0.33f, 0.22f), new Vector3(0f, 0.22f, 0.32f), new Vector3(0f, 0.02f, 0.36f),
        };
        for (int i = 0; i < points.Length - 1; i++) Segment(plant, points[i], points[i + 1], 0.025f, new Color(0.38f, 0.45f, 0.42f));

        Transform head = Empty("Head", plant, points[points.Length - 1], new Vector3(180f, 0f, 0f));
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.07f, 0.06f, 0.07f), Vector3.zero, new Color(0.35f, 0.38f, 0.45f));
        PetalRing(head, 6, 0.05f, new Vector3(0.08f, 0.02f, 0.06f), 50f, new Color(0.45f, 0.5f, 0.62f));
    }

    // Aceptación: pequeña, abierta, mirando hacia la luz
    private static void BuildAcceptance(Transform plant)
    {
        Segment(plant, Vector3.zero, new Vector3(0f, 0.26f, 0.03f), 0.025f, Stem);
        Part(PrimitiveType.Sphere, plant, new Vector3(-0.05f, 0.12f, 0f), new Vector3(0.09f, 0.015f, 0.05f),
            new Vector3(0f, -20f, 25f), Stem); // Hoja
        Transform head = Empty("Head", plant, new Vector3(0f, 0.28f, 0.05f), new Vector3(40f, 0f, 0f));
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.05f, 0.04f, 0.05f), Vector3.zero, new Color(0.95f, 0.85f, 0.55f));
        PetalRing(head, 6, 0.05f, new Vector3(0.08f, 0.02f, 0.06f), 15f, new Color(0.96f, 0.82f, 0.86f));
    }

    // ---------- La rosa azul ----------

    // Construye la rosa en capullo. Devuelve el capullo y la corona de pétalos (escala 0 hasta florecer)
    public static void BuildRose(Transform rose, out Transform bud, out Transform petals)
    {
        Color blue = new Color(0.4f, 0.55f, 0.9f);
        Segment(rose, Vector3.zero, new Vector3(0f, 0.55f, 0f), 0.03f, Stem);
        Part(PrimitiveType.Sphere, rose, new Vector3(0.06f, 0.25f, 0f), new Vector3(0.12f, 0.015f, 0.06f),
            new Vector3(0f, 0f, 20f), Stem);
        Part(PrimitiveType.Sphere, rose, new Vector3(-0.05f, 0.38f, 0.02f), new Vector3(0.1f, 0.015f, 0.05f),
            new Vector3(0f, 20f, -20f), Stem);

        bud = Part(PrimitiveType.Sphere, rose, new Vector3(0f, 0.62f, 0f), new Vector3(0.09f, 0.15f, 0.09f),
            Vector3.zero, new Color(0.22f, 0.3f, 0.65f));

        petals = Empty("Petals", rose, new Vector3(0f, 0.6f, 0f), Vector3.zero);
        PetalRing(petals, 5, 0.06f, new Vector3(0.12f, 0.03f, 0.1f), 45f, blue);
        Transform outer = Empty("Outer", petals, new Vector3(0f, -0.02f, 0f), new Vector3(0f, 36f, 0f));
        PetalRing(outer, 5, 0.1f, new Vector3(0.15f, 0.03f, 0.12f), 20f, blue * 0.9f);
        petals.localScale = Vector3.zero;
    }
}

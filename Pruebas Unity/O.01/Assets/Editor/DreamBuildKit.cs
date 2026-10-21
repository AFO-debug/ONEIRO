using System;
using System.Collections.Generic;
using Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Herramientas compartidas por los constructores de escenas con la estética del sueño
// (la plaza del ojo, el camino de rosas): texturas pixeladas, formas octogonales
// low-poly, materiales, piezas, el ojo del cielo, las ruinas flotantes, los marcos-portal,
// el jugador y las cámaras fijas. Todo lo que crea se guarda en la carpeta de la escena.
public static class DreamBuildKit
{
    public static readonly Color FogColor = new Color(0.8f, 0.79f, 0.87f);
    public static readonly Color Lilac = new Color(0.72f, 0.62f, 0.78f);
    public static readonly Color Pink = new Color(0.88f, 0.74f, 0.8f);
    public static readonly Color Bone = new Color(0.9f, 0.87f, 0.82f);
    public static readonly Color RoseRed = new Color(0.72f, 0.12f, 0.2f);
    public static readonly Color RosePink = new Color(0.86f, 0.5f, 0.62f);
    public static readonly Color RoseLilac = new Color(0.66f, 0.48f, 0.74f);
    public static readonly Color RoseBlue = new Color(0.42f, 0.52f, 0.86f);
    public static readonly Color Leaves = new Color(0.17f, 0.26f, 0.2f);
    public static readonly Color LavenderStone = new Color(0.6f, 0.55f, 0.66f);
    public static readonly Color PaleStone = new Color(0.82f, 0.8f, 0.85f);

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    private static string folder;
    private static System.Random random;

    public static Transform Root { get; private set; }

    // Empieza una construcción: carpeta para guardar lo generado y semilla del azar
    public static void Begin(string rootFolder, string rootName, int seed)
    {
        folder = rootFolder;
        string parent = rootFolder.Substring(0, rootFolder.LastIndexOf('/'));
        string name = rootFolder.Substring(rootFolder.LastIndexOf('/') + 1);
        if (!AssetDatabase.IsValidFolder(rootFolder)) AssetDatabase.CreateFolder(parent, name);
        foreach (string sub in new[] { "Items", "Meshes", "Textures" })
        {
            if (!AssetDatabase.IsValidFolder($"{rootFolder}/{sub}")) AssetDatabase.CreateFolder(rootFolder, sub);
        }

        materials.Clear();
        meshes.Clear();
        textures.Clear();
        random = new System.Random(seed);
        Root = new GameObject(rootName).transform;
    }

    public static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    public static bool Chance(float p) => random.NextDouble() < p;

    // ---------- Ambiente: luz blanca difusa, niebla lavanda ----------

    public static void Environment(float fogDensity)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.7f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = FogColor;

        Light sun = new GameObject("Luz del cielo nublado").AddComponent<Light>();
        sun.transform.SetParent(Root, false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        sun.color = new Color(0.95f, 0.93f, 1f);
        sun.intensity = 0.8f;
        sun.shadows = LightShadows.Soft;
    }

    // ---------- Piezas ----------

    public static Transform Group(string name, Transform parent = null)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent != null ? parent : Root, false);
        return t;
    }

    public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        bool collider = true, Quaternion? rotation = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
        SetWorldScale(go.transform, scale);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    public static GameObject Shape(string name, Transform parent, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale,
        Material material, bool collider = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(position, rotation);
        SetWorldScale(go.transform, scale);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    // La escala pedida es la del mundo, aunque el padre esté escalado
    private static void SetWorldScale(Transform t, Vector3 scale)
    {
        Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
    }

    public static GameObject Quad(string name, Transform parent, Vector3 localPosition, Vector2 size, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    public static void PointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        Light light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, true);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    // Un rosal: mata de hojas y varias rosas encima
    public static void Bush(Transform parent, Vector3 position, Color roseColor, int roses = 5)
    {
        Shape("Mata", parent, Frustum(6, 0.55f, 0.45f, 0.8f), position, Quaternion.Euler(0f, Range(0f, 60f), 0f),
            Vector3.one * Range(0.9f, 1.3f), Mat("Hojas", Leaves));
        Material rose = RoseMaterial(roseColor);
        for (int i = 0; i < roses; i++)
        {
            Vector3 p = position + new Vector3(Range(-0.45f, 0.45f), Range(0.7f, 1f), Range(-0.45f, 0.45f));
            Shape("Rosa", parent, RoseMesh(), p, Quaternion.Euler(Range(-25f, 25f), Range(0f, 360f), 0f), Vector3.one * Range(0.7f, 1f), rose);
        }
    }

    public static Material RoseMaterial(Color color)
    {
        if (color == RoseRed) return Mat("Rosa roja", RoseRed);
        if (color == RoseLilac) return Mat("Rosa lila", RoseLilac);
        if (color == RoseBlue) return Mat("Rosa azul", RoseBlue);
        return Mat("Rosa rosada", RosePink);
    }

    // ---------- Muchas piezas iguales, unidas en pocas mallas (para miles de rosas) ----------

    public class Batcher
    {
        private readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();

        public void Add(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (!parts.TryGetValue(material, out List<CombineInstance> list))
            {
                list = new List<CombineInstance>();
                parts[material] = list;
            }
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
        }

        public void Bush(Vector3 position, Color roseColor, int roses)
        {
            Add(Frustum(6, 0.55f, 0.45f, 0.8f), Mat("Hojas", Leaves), position, Quaternion.Euler(0f, Range(0f, 60f), 0f), Vector3.one * Range(0.7f, 1.1f));
            for (int i = 0; i < roses; i++)
            {
                Vector3 p = position + new Vector3(Range(-0.4f, 0.4f), Range(0.6f, 0.9f), Range(-0.4f, 0.4f));
                Add(RoseMesh(), RoseMaterial(roseColor), p, Quaternion.Euler(Range(-25f, 25f), Range(0f, 360f), 0f), Vector3.one * Range(0.6f, 0.95f));
            }
        }

        // Une todo en una malla por material y la guarda como archivo
        public void Flush(string name, Transform parent)
        {
            Transform group = Group(name, parent);
            int index = 0;
            foreach (KeyValuePair<Material, List<CombineInstance>> part in parts)
            {
                Mesh mesh = new Mesh { name = $"{name} {index}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(part.Value.ToArray(), true, true);
                string path = $"{folder}/Meshes/{name} {index}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);

                GameObject go = new GameObject($"{name} ({part.Key.name})");
                go.transform.SetParent(group, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = part.Key;
                index++;
            }
            parts.Clear();
        }
    }

    // ---------- Mallas low-poly (guardadas como archivo) ----------

    // Una rosa: copa octogonal más ancha arriba
    public static Mesh RoseMesh() => Frustum(8, 0.22f, 0.38f, 0.32f);

    // Prisma o tronco de pirámide de "sides" caras, con caras planas (aspecto facetado)
    public static Mesh Frustum(int sides, float bottomRadius, float topRadius, float height)
    {
        string key = $"Tronco_{sides}_{bottomRadius:0.00}_{topRadius:0.00}_{height:0.00}".Replace(',', '.');
        if (meshes.TryGetValue(key, out Mesh cached)) return cached;

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 b0 = new Vector3(Mathf.Sin(a0) * bottomRadius, 0f, Mathf.Cos(a0) * bottomRadius);
            Vector3 b1 = new Vector3(Mathf.Sin(a1) * bottomRadius, 0f, Mathf.Cos(a1) * bottomRadius);
            Vector3 t0 = new Vector3(Mathf.Sin(a0) * topRadius, height, Mathf.Cos(a0) * topRadius);
            Vector3 t1 = new Vector3(Mathf.Sin(a1) * topRadius, height, Mathf.Cos(a1) * topRadius);

            int s = vertices.Count;
            vertices.AddRange(new[] { b0, b1, t1, t0 });
            uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            triangles.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });

            s = vertices.Count;
            vertices.AddRange(new[] { new Vector3(0f, height, 0f), t0, t1 });
            uvs.AddRange(new[] { new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            triangles.AddRange(new[] { s, s + 1, s + 2 });

            s = vertices.Count;
            vertices.AddRange(new[] { Vector3.zero, b0, b1 });
            uvs.AddRange(new[] { new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1f, 0f) });
            triangles.AddRange(new[] { s, s + 2, s + 1 });
        }

        Mesh mesh = new Mesh { name = key };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path = $"{folder}/Meshes/{key}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        meshes[key] = mesh;
        return mesh;
    }

    // ---------- Texturas pixeladas (cada una se guarda una sola vez por construcción) ----------

    private static Texture2D Cached(string name, int w, int h, Action<Texture2D> paint, bool clamp = false, bool smooth = false)
    {
        if (textures.TryGetValue(name, out Texture2D existing)) return existing;

        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point,
            wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
            name = name,
        };
        paint(t);
        t.Apply();
        string path = $"{folder}/Textures/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(t, path);
        textures[name] = t;
        return t;
    }

    private static Color Noise(Color c, float amount)
    {
        float n = Range(-amount, amount);
        return new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), c.a);
    }

    // Baldosas en damero lila y rosa, con alguna blanco hueso
    public static Texture2D CheckerTexture() => Cached("Damero", 64, 64, t =>
    {
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                int cx = x / 16, cy = y / 16;
                Color c = (cx + cy) % 2 == 0 ? Lilac : ((cx * 3 + cy) % 4 == 0 ? Bone : Pink);
                if (x % 16 == 0 || y % 16 == 0) c *= 0.85f;
                c.a = 1f;
                t.SetPixel(x, y, Noise(c, 0.035f));
            }
        }
    });

    public static Texture2D StoneTexture(string name, Color baseColor) => Cached(name, 32, 32, t =>
    {
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                int row = y / 8;
                bool joint = y % 8 == 0 || (x + (row % 2) * 8) % 16 == 0;
                Color c = joint ? baseColor * 0.82f : baseColor;
                c.a = 1f;
                t.SetPixel(x, y, Noise(c, 0.05f));
            }
        }
    });

    // Losas de un camino: piedras irregulares claras
    public static Texture2D PathTexture() => Cached("Losas", 32, 32, t =>
    {
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool joint = y % 11 == 0 || (x + (y / 11) * 7) % 13 == 0;
                Color c = joint ? Bone * 0.78f : Bone * 0.95f;
                c.a = 1f;
                t.SetPixel(x, y, Noise(c, 0.04f));
            }
        }
    });

    public static Texture2D WoodTexture() => Cached("Madera", 16, 32, t =>
    {
        Color wood = new Color(0.45f, 0.32f, 0.25f);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 16; x++)
                t.SetPixel(x, y, Noise(x % 5 == 0 ? wood * 0.8f : wood, 0.04f));
    });

    public static Texture2D DarkWoodTexture() => Cached("Madera oscura", 16, 32, t =>
    {
        Color wood = new Color(0.3f, 0.22f, 0.18f);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 16; x++)
                t.SetPixel(x, y, Noise(x % 4 == 0 ? wood * 0.75f : wood, 0.03f));
    });

    public static Texture2D GoldTexture() => Cached("Dorado", 16, 16, t =>
    {
        Color gold = new Color(0.78f, 0.62f, 0.3f);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                t.SetPixel(x, y, Noise((x + y) % 6 == 0 ? new Color(0.95f, 0.82f, 0.5f) : gold, 0.05f));
    });

    // Un campo de rosas visto de lejos: verde oscuro con manchas rojas y rosas
    public static Texture2D RoseFieldTexture() => Cached("Campo de rosas", 64, 64, t =>
    {
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                t.SetPixel(x, y, Noise(Leaves, 0.04f));
        for (int i = 0; i < 160; i++)
        {
            int cx = random.Next(64), cy = random.Next(64);
            Color c = Chance(0.25f) ? RosePink : RoseRed;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) < 2) t.SetPixel((cx + dx + 64) % 64, (cy + dy + 64) % 64, Noise(c, 0.05f));
        }
    });

    // Seto: hojas oscuras con algún punto de rosa
    public static Texture2D HedgeTexture() => Cached("Seto", 32, 32, t =>
    {
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                t.SetPixel(x, y, Noise(Chance(0.04f) ? RosePink : Leaves * (0.85f + 0.3f * (float)random.NextDouble()), 0.03f));
    });

    // El blanco del ojo, con forma de almendra y bordes suaves
    public static Texture2D EyeTexture() => Cached("Ojo", 128, 64, t =>
    {
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float nx = (x - 63.5f) / 64f, ny = (y - 31.5f) / 32f;
                float limit = Mathf.Pow(Mathf.Max(0f, 1f - nx * nx), 0.8f);
                float edge = Mathf.Abs(ny) / Mathf.Max(0.001f, limit);
                Color c = Color.Lerp(new Color(0.96f, 0.9f, 0.92f), new Color(0.8f, 0.6f, 0.68f), edge * edge);
                c.a = Mathf.Clamp01((1f - edge) * 6f);
                t.SetPixel(x, y, c);
            }
        }
    }, clamp: true);

    // Iris rojo con pupila negra
    public static Texture2D IrisTexture() => Cached("Iris", 64, 64, t =>
    {
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float streak = 0.85f + 0.15f * Mathf.Sin(Mathf.Atan2(dy, dx) * 14f);
                Color c = r < 0.38f ? new Color(0.05f, 0.03f, 0.05f) : new Color(0.72f, 0.14f, 0.2f) * streak;
                if (r > 0.85f) c = new Color(0.45f, 0.08f, 0.12f);
                c.a = r < 1f ? 1f : 0f;
                t.SetPixel(x, y, c);
            }
        }
    }, clamp: true);

    public static Texture2D CloudTexture() => Cached("Nube", 64, 64, t =>
    {
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.SmoothStep(0.3f, 1f, r))));
            }
        }
    }, clamp: true, smooth: true);

    // ---------- Materiales ----------

    public static Material Mat(string name, Color color, Texture2D texture = null, float tiling = 1f, bool emission = false, float smoothness = 0.1f)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;

        Material material = new Material(Shader.Find("Standard")) { color = color, name = name };
        if (texture != null)
        {
            material.mainTexture = texture;
            material.mainTextureScale = Vector2.one * tiling;
        }
        material.SetFloat("_Glossiness", smoothness);
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.9f);
        }
        return materials[name] = SaveMaterial(name, material);
    }

    public static Material GlowMat(string name, Color color, Texture2D texture, int renderQueue)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;

        Material material = new Material(Shader.Find("Oneiro/GlowTint")) { color = color, name = name };
        if (texture != null) material.mainTexture = texture;
        material.renderQueue = renderQueue;
        return materials[name] = SaveMaterial(name, material);
    }

    public static Material SaveMaterial(string name, Material material)
    {
        string path = $"{folder}/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Materiales de uso común
    public static Material StoneMat() => Mat("Piedra lavanda", Color.white, StoneTexture("Piedra", LavenderStone), 4f);
    public static Material PaleStoneMat() => Mat("Piedra clara", Color.white, StoneTexture("Piedra clara", PaleStone), 3f);
    public static Material GoldMat() => Mat("Dorado", Color.white, GoldTexture(), 1f);
    public static Material RoseFieldMat(float tiling) => Mat("Campo de rosas", Color.white, RoseFieldTexture(), tiling);

    // ---------- El cielo: el ojo, nubes y ruinas ----------

    // El ojo gigante (un ofanim) hundido entre nubes, mirando hacia "lookAt"
    public static void SkyEyeInClouds(Transform parent, Vector3 position, Vector3 lookAt, float width)
    {
        Transform eye = new GameObject("Ojo del cielo (ofanim)").transform;
        eye.SetParent(parent, false);
        eye.SetPositionAndRotation(position, Quaternion.LookRotation(position - lookAt));

        // El globo (lo que parpadea) va aparte de las nubes que lo rodean
        Transform globe = new GameObject("Globo").transform;
        globe.SetParent(eye, false);
        Quad("Blanco del ojo", globe, Vector3.zero, new Vector2(width, width / 2f), GlowMat("Ojo", Color.white, EyeTexture(), 3001));
        Transform iris = Quad("Iris", globe, new Vector3(0f, 0f, -0.05f), Vector2.one * width * 0.33f, GlowMat("Iris", Color.white, IrisTexture(), 3002)).transform;
        global::SkyEye skyEye = globe.gameObject.AddComponent<global::SkyEye>();
        SetObject(skyEye, "iris", iris);
        SetVector2(skyEye, "maxOffset", new Vector2(width * 0.13f, width * 0.07f));

        Material cloud = GlowMat("Nube", new Color(0.86f, 0.85f, 0.92f, 0.92f), CloudTexture(), 3003);
        float k = width / 26f;
        Vector2[] around = { new Vector2(-15f, 0f), new Vector2(15f, 0f), new Vector2(-10f, 6.5f), new Vector2(10f, 6.5f),
            new Vector2(-10f, -6.5f), new Vector2(10f, -6.5f), new Vector2(0f, 8.5f), new Vector2(0f, -8.5f) };
        foreach (Vector2 p in around)
        {
            float size = Range(11f, 15f) * k;
            Quad("Nube", eye, new Vector3(p.x * k, p.y * k, -0.2f), new Vector2(size * 1.4f, size), cloud);
        }
    }

    // Nubes sueltas lejanas, de cara a "lookAt"
    public static void FarClouds(Transform parent, Vector3 center, Vector3 lookAt, int count, float minDistance, float maxDistance)
    {
        Material farCloud = GlowMat("Nube lejana", new Color(0.88f, 0.87f, 0.93f, 0.55f), CloudTexture(), 2999);
        for (int i = 0; i < count; i++)
        {
            float angle = Range(-80f, 80f) * Mathf.Deg2Rad;
            float distance = Range(minDistance, maxDistance);
            Vector3 position = center + new Vector3(Mathf.Sin(angle) * distance, Range(14f, 40f), Mathf.Cos(angle) * distance);
            GameObject puff = Quad("Nube", parent, Vector3.zero, new Vector2(Range(22f, 34f), Range(12f, 18f)), farCloud);
            puff.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - lookAt));
        }
    }

    // Una torre en ruinas con un estandarte rojo, flotando en la niebla
    public static void FloatingRuin(Transform parent, Vector3 t)
    {
        Material ruin = Mat("Ruina", Color.white, StoneTexture("Piedra", LavenderStone), 1f);
        Material banner = Mat("Estandarte", new Color(0.62f, 0.16f, 0.24f));
        Transform tower = Group("Ruina flotante", parent);
        tower.position = t;
        Box("Base", tower, t, new Vector3(3f, 6f, 3f), ruin, collider: false);
        Box("Cuerpo", tower, t + Vector3.up * 4.5f, new Vector3(2f, 3f, 2f), ruin, collider: false);
        Box("Aguja", tower, t + Vector3.up * 6.8f, new Vector3(0.9f, 1.8f, 0.9f), ruin, collider: false, Quaternion.Euler(0f, 45f, 0f));
        Shape("Raíz", tower, Frustum(6, 0.3f, 1.8f, 3f), t + Vector3.down * 6f, Quaternion.identity, Vector3.one, ruin);
        Box("Estandarte", tower, t + new Vector3(1.6f, 0.5f, 0f), new Vector3(0.08f, 4.5f, 1.3f), banner, collider: false);
        FloatBob bob = tower.gameObject.AddComponent<FloatBob>();
        SetFloat(bob, "amplitude", 0.6f);
        SetFloat(bob, "spin", 1.5f);
    }

    // ---------- Marcos-portal ----------

    // Un marco dorado de pie: a través se ve "destination" (construido por buildDestination),
    // y acercarse hasta cruzarlo carga la escena "scenePath", donde apareces en "arrivalPoint".
    // El eje Z del marco apunta hacia dentro. Deja también, frente al marco, el punto
    // "arrivalHere" donde aparece quien vuelve por él.
    public static Transform GoldenFrame(string name, Vector3 position, float yaw, Vector3 destinationOrigin, Action<Transform> buildDestination,
        string scenePath, string arrivalPoint, string arrivalHere, Color otherSky, bool otherFog, string missingMessage)
    {
        Material gold = GoldMat();
        GameObject anchor = new GameObject(name);
        anchor.transform.SetParent(Root, false);
        anchor.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Transform a = anchor.transform;
        Box("Lado", a, a.TransformPoint(new Vector3(-1.22f, 1.75f, 0f)), new Vector3(0.24f, 3.7f, 0.3f), gold, rotation: a.rotation);
        Box("Lado", a, a.TransformPoint(new Vector3(1.22f, 1.75f, 0f)), new Vector3(0.24f, 3.7f, 0.3f), gold, rotation: a.rotation);
        Box("Arriba", a, a.TransformPoint(new Vector3(0f, 3.6f, 0f)), new Vector3(2.68f, 0.24f, 0.3f), gold, rotation: a.rotation);
        Box("Abajo", a, a.TransformPoint(new Vector3(0f, 0.08f, 0f)), new Vector3(2.68f, 0.16f, 0.3f), gold, collider: false, rotation: a.rotation);

        Transform destination = Group($"Del otro lado de {name}");
        destination.SetPositionAndRotation(destinationOrigin, Quaternion.Euler(0f, yaw, 0f));
        buildDestination(destination);

        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
        surface.name = "Vista del otro lado";
        Object.DestroyImmediate(surface.GetComponent<Collider>());
        surface.transform.SetParent(a, false);
        surface.transform.localPosition = new Vector3(0f, 1.75f, 0f);
        surface.transform.localScale = new Vector3(2.2f, 3.3f, 1f);
        surface.GetComponent<Renderer>().sharedMaterial = SaveMaterial($"Portal {name}", new Material(Shader.Find("Oneiro/PortalSurface")));
        PortalView view = surface.AddComponent<PortalView>();
        SetObject(view, "portalAnchor", a);
        SetObject(view, "destination", destination);
        SetColor(view, "skyColor", otherSky);
        SetBool(view, "fogOnTheOtherSide", otherFog);

        // Basta con llegar al hueco: el trigger sobresale un poco hacia este lado
        BoxCollider trigger = anchor.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.7f, -0.2f);
        trigger.size = new Vector3(2.2f, 3.2f, 0.9f);
        global::PortalFrame portal = anchor.AddComponent<global::PortalFrame>();
        SetString(portal, "scenePath", scenePath);
        SetString(portal, "arrivalPoint", arrivalPoint);
        SetString(portal, "missingMessage", missingMessage);

        // Quien vuelve aparece a dos pasos del marco, de espaldas a él
        Transform arrival = Group(arrivalHere);
        arrival.SetPositionAndRotation(a.TransformPoint(new Vector3(0f, 0f, -2.2f)), Quaternion.Euler(0f, yaw + 180f, 0f));
        return a;
    }

    // ---------- La estatua encapuchada, sin rostro, con una rosa en las manos ----------

    // "position" es la base; "s" la escala. Si "watches", gira despacio para mirarte.
    public static Transform HoodedStatue(string name, Transform parent, Vector3 position, float yaw, float s, bool crown, bool watches)
    {
        Transform statue = new GameObject(name).transform;
        statue.SetParent(parent, true);
        statue.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Material stone = PaleStoneMat();
        Quaternion r = statue.rotation;
        Vector3 P(float x, float y, float z) => statue.TransformPoint(new Vector3(x, y, z) * s);

        Shape("Túnica", statue, Frustum(8, 0.75f, 0.35f, 2.6f), P(0f, 0f, 0f), r, Vector3.one * s, stone);
        Shape("Capucha", statue, Frustum(8, 0.42f, 0.12f, 0.75f), P(0f, 2.5f, 0f), r, Vector3.one * s, stone);
        Box("Rostro vacío", statue, P(0f, 2.72f, 0.2f), new Vector3(0.3f, 0.32f, 0.12f) * s, Mat("Vacío", new Color(0.06f, 0.05f, 0.08f)), collider: false, r);
        if (crown) Shape("Corona", statue, Frustum(8, 0.2f, 0.24f, 0.16f), P(0f, 3.15f, 0f), r, Vector3.one * s, GoldMat());
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Brazo", statue, P(side * 0.18f, 1.95f, 0.3f), new Vector3(0.16f, 0.16f, 0.5f) * s, stone, collider: false,
                r * Quaternion.Euler(-25f, -side * 20f, 0f));
        }
        Shape("Rosa", statue, RoseMesh(), P(0f, 2f, 0.55f), r * Quaternion.Euler(-60f, 0f, 0f), Vector3.one * 0.5f * s, Mat("Rosa roja", RoseRed));

        CapsuleCollider body = statue.gameObject.AddComponent<CapsuleCollider>();
        body.center = new Vector3(0f, 1.4f * s, 0f);
        body.radius = 0.6f * s;
        body.height = 2.9f * s;
        if (watches) statue.gameObject.AddComponent<WatchPlayer>();
        return statue;
    }

    // ---------- Jugador y cámaras fijas ----------

    public static GameObject Player(Vector3 position, float yaw, float speed)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Object.DestroyImmediate(player.GetComponent<Collider>());
        player.GetComponent<Renderer>().sharedMaterial = Mat("Jugador", new Color(0.1f, 0.1f, 0.12f));
        player.AddComponent<CharacterController>().stepOffset = 0.4f;
        player.AddComponent<PlayerMovement>().speed = speed;
        return player; // GameBootstrap le agrega el resto, incluido el cuerpo casi invisible
    }

    public static CinemachineVirtualCamera FixedCamera(string name, Vector3 position, Vector3 lookAt, float fov)
    {
        GameObject camGo = new GameObject(name);
        camGo.transform.SetParent(Root, false);
        camGo.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
        CinemachineVirtualCamera vcam = camGo.AddComponent<CinemachineVirtualCamera>();
        vcam.m_Lens.FieldOfView = fov;
        vcam.m_Lens.NearClipPlane = 0.2f;
        vcam.m_Lens.FarClipPlane = 600f;
        vcam.Priority = 0;
        return vcam;
    }

    // Zona (de "min" a "max" en X y Z) en la que manda esa cámara. Es alta (12 m)
    // para que siga valiendo si subes una escalera o a un balcón.
    public static void CameraArea(CinemachineVirtualCamera vcam, Vector2 min, Vector2 max)
    {
        GameObject zoneGo = new GameObject($"{vcam.name} (zona)");
        zoneGo.transform.SetParent(Root, false);
        zoneGo.transform.position = new Vector3((min.x + max.x) / 2f, 4.5f, (min.y + max.y) / 2f);
        BoxCollider zone = zoneGo.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = new Vector3(max.x - min.x, 12f, max.y - min.y);
        CameraZone cameraZone = zoneGo.AddComponent<CameraZone>();
        SetObject(cameraZone, "zoneCamera", vcam);
    }

    // La cámara gira suavemente para seguir a "target", dejándolo en ese punto de la pantalla
    public static void Composer(CinemachineVirtualCamera vcam, Transform target, float screenX, float screenY)
    {
        vcam.LookAt = target;
        CinemachineComposer composer = vcam.AddCinemachineComponent<CinemachineComposer>();
        composer.m_ScreenX = screenX;
        composer.m_ScreenY = screenY;
        composer.m_DeadZoneWidth = 0.15f;
        composer.m_DeadZoneHeight = 0.1f;
        composer.m_HorizontalDamping = 1.5f;
        composer.m_VerticalDamping = 1.5f;
    }

    // Una pared que no se ve: el borde del sueño
    public static void InvisibleWall(Transform parent, Vector2 from, Vector2 to)
    {
        GameObject wall = new GameObject("Borde invisible");
        wall.transform.SetParent(parent, false);
        Vector2 middle = (from + to) / 2f;
        wall.transform.position = new Vector3(middle.x, 3f, middle.y);
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Max(0.5f, Mathf.Abs(to.x - from.x)), 6f, Mathf.Max(0.5f, Mathf.Abs(to.y - from.y)));
    }

    public static void MainCamera(CinemachineVirtualCamera start)
    {
        start.Priority = 10;
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        camera.farClipPlane = 600f;
        go.AddComponent<AudioListener>();
        CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
        go.AddComponent<RetroPixelFilter>(); // Look PS1; tecla P para comparar
        go.transform.SetPositionAndRotation(start.transform.position, start.transform.rotation);
    }

    // ---------- Objetos ----------

    public static ItemData Item(string key, string displayName, string description)
    {
        string path = $"{folder}/Items/{key}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }
        item.displayName = displayName;
        item.description = description;
        EditorUtility.SetDirty(item);
        return item;
    }

    // Un brillo flotante que se recoge
    public static GameObject GlowPickup(string name, Vector3 position, ItemData item, Color color, float size)
    {
        GameObject pickup = new GameObject(name);
        pickup.transform.SetParent(Root, false);
        pickup.transform.position = position;

        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glow.name = "Brillo";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(pickup.transform, false);
        glow.transform.localScale = Vector3.one * size;
        glow.GetComponent<Renderer>().sharedMaterial = GlowMat($"Brillo {name}", color, null, 3000);
        FloatBob bob = glow.AddComponent<FloatBob>();
        SetFloat(bob, "amplitude", 0.15f);
        SetFloat(bob, "speed", 1.5f);
        PointLight("Luz", pickup.transform, position, new Color(color.r, color.g, color.b), 1.2f, 3f);

        SphereCollider zone = pickup.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 1.4f;
        PickupItem pick = pickup.AddComponent<PickupItem>();
        SetObject(pick, "item", item);
        SetString(pick, "promptLabel", "Recoger");
        return pickup;
    }

    // Pétalos sueltos que se apartan a tu paso, repartidos con "place" (devuelve null para saltar uno)
    public static void Petals(string name, int count, Func<Vector3?> place)
    {
        Transform field = Group(name);
        for (int i = 0; i < count; i++)
        {
            Vector3? position = place();
            if (!position.HasValue) continue;
            Box("Pétalo", field, position.Value, new Vector3(0.12f, 0.01f, 0.08f), Chance(0.33f) ? Mat("Rosa roja", RoseRed) : Mat("Rosa rosada", RosePink),
                collider: false, Quaternion.Euler(0f, Range(0f, 360f), 0f));
        }
        field.gameObject.AddComponent<PetalField>();
    }

    // ---------- Asignar campos serializados (aunque sean privados) ----------

    public static void SetObject(Object target, string property, Object value) => Edit(target, property, p => p.objectReferenceValue = value);
    public static void SetString(Object target, string property, string value) => Edit(target, property, p => p.stringValue = value);
    public static void SetFloat(Object target, string property, float value) => Edit(target, property, p => p.floatValue = value);
    public static void SetBool(Object target, string property, bool value) => Edit(target, property, p => p.boolValue = value);
    public static void SetColor(Object target, string property, Color value) => Edit(target, property, p => p.colorValue = value);
    public static void SetVector2(Object target, string property, Vector2 value) => Edit(target, property, p => p.vector2Value = value);
    public static void SetVector3(Object target, string property, Vector3 value) => Edit(target, property, p => p.vector3Value = value);

    private static void Edit(Object target, string property, Action<SerializedProperty> set)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"{target.GetType().Name} no tiene el campo \"{property}\"");
            return;
        }
        set(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

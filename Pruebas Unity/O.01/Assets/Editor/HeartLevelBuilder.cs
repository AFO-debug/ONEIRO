using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static DreamBuildKit;
using Object = UnityEngine.Object;

// Arma en Unity el nivel del corazón que se modeló en Blender (Arte/NivelCorazon).
// Lee Assets/NivelCorazon/nivel_corazon.json y coloca los modelos con sus materiales, choques,
// niebla, luces, marcos que llevan de un lugar a otro y el jugador de acción.
// Menú: Oneiro > Construir nivel del corazón (Blender). Crea tres escenas en Assets/Scenes.
public static class HeartLevelBuilder
{
    private const string Folder = "Assets/NivelCorazon";

    [Serializable] private class LevelData { public MaterialData[] materiales; public SceneData[] escenas; }
    [Serializable] private class MaterialData { public string nombre; public string textura; public string tipo; public float[] color; }
    [Serializable] private class LightData { public string nombre; public float[] posicion; public float[] color; public float intensidad; public float alcance; }
    [Serializable] private class PointData { public string nombre; public float[] posicion; public float giro; public float radio; }
    [Serializable] private class FogData { public string nombre; public float cuanto; }
    [Serializable] private class Position { public float x; public float y; public float z; }
    [Serializable] private class SceneData
    {
        public string nombre;
        public string archivo;
        public float niebla;
        public float[] colorNiebla;
        public float ambiente;
        public string[] modelos;
        public string[] decoracion;
        public FogData[] sinNiebla;
        public Position[] apoyos;
        public LightData[] luces;
        public PointData[] puntos;
    }

    private static LevelData level;
    private static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();

    [MenuItem("Oneiro/Construir nivel del corazón (Blender)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Nivel del corazón",
                "Se crean (o se reemplazan) las tres escenas NivelCorazon en Assets/Scenes. Tarda un poco la primera vez.",
                "Construir", "Cancelar"))
        {
            return;
        }

        level = JsonUtility.FromJson<LevelData>(File.ReadAllText($"{Folder}/nivel_corazon.json"));
        made.Clear();
        ImportSettings();
        foreach (SceneData data in level.escenas) BuildScene(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath(level.escenas[0].archivo));
        EditorUtility.DisplayDialog("Nivel del corazón",
            "Listo. Dale a Play en NivelCorazon_1_Plaza.\n\nLas losas rosas transparentes son apoyos provisionales: " +
            "están donde harán falta el Hilo y la Caída lenta, que todavía no existen.", "Vamos");
    }

    private static string ScenePath(string file) => $"Assets/Scenes/{file}.unity";
    private static Vector3 V(float[] v) => new Vector3(v[0], v[1], v[2]);

    // Texturas pixeladas, y modelos con caras planas
    private static void ImportSettings()
    {
        foreach (string path in Directory.GetFiles($"{Folder}/Texturas", "*.png"))
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            if (importer.textureCompression == TextureImporterCompression.Uncompressed) continue;
            importer.filterMode = path.Contains("cielo.png") && !path.Contains("cuadro") ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        foreach (string path in Directory.GetFiles($"{Folder}/Modelos", "*.fbx"))
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            if (importer.importNormals == ModelImporterNormals.Calculate) continue;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 0f;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }
    }

    private static Material LevelMaterial(string name, float noFog)
    {
        string key = noFog > 0f ? $"{name} (sin niebla {noFog:0.00})".Replace(',', '.') : name;
        if (made.TryGetValue(key, out Material cached)) return cached;

        MaterialData data = level.materiales.FirstOrDefault(m => m.nombre == name);
        if (data == null)
        {
            Debug.LogWarning($"El material \"{name}\" no está en nivel_corazon.json");
            return null;
        }

        bool glass = data.tipo == "alfa" || data.tipo == "nube";
        Material material = new Material(Shader.Find(glass ? "Oneiro/LevelGlass" : "Oneiro/LevelSurface"))
        {
            color = new Color(data.color[0], data.color[1], data.color[2], 1f)
        };
        if (!string.IsNullOrEmpty(data.textura))
        {
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Texturas/{data.textura}.png");
        }
        if (!glass)
        {
            bool sky = data.tipo == "cielo";
            material.SetFloat("_Glow", data.tipo == "luz" || sky ? 1f : 0f);
            material.SetFloat("_NoFog", sky ? 1f : noFog);
            if (sky) material.renderQueue = (int)RenderQueue.Background;
        }
        return made[key] = SaveMaterial(key, material);
    }

    private static void BuildScene(SceneData data)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Begin($"{Folder}/Generado", data.nombre, 21);
        Environment(data.niebla);
        RenderSettings.fogColor = new Color(data.colorNiebla[0], data.colorNiebla[1], data.colorNiebla[2]);
        RenderSettings.ambientLight *= data.ambiente;
        bool inside = data.ambiente < 1f;
        if (inside) Root.GetComponentInChildren<Light>().intensity = 0.15f; // Dentro de la iglesia casi no hay cielo

        PlaceModels(data);
        foreach (LightData l in data.luces)
        {
            PointLight(l.nombre, Root, V(l.posicion), new Color(l.color[0], l.color[1], l.color[2]), l.intensidad, l.alcance);
        }
        PlaceTestSteps(data);
        PlacePoints(data);

        string path = ScenePath(data.archivo);
        EditorSceneManager.SaveScene(scene, path);
        EyePlazaBuilder.AddToBuild(path);
    }

    private static void PlaceModels(SceneData data)
    {
        HashSet<string> decoration = new HashSet<string>(data.decoracion);
        Dictionary<string, float> noFog = data.sinNiebla.ToDictionary(f => f.nombre, f => f.cuanto);
        PointData churchPoint = data.puntos.FirstOrDefault(p => p.nombre.StartsWith("PIVOTE iglesia"));

        foreach (string model in data.modelos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Modelos/{model}.fbx");
            GameObject instance = Object.Instantiate(prefab, Root);
            // Unity importa estos FBX mirando hacia atrás (x y z con el signo cambiado): media vuelta los deja en su lugar
            instance.transform.RotateAround(Vector3.zero, Vector3.up, 180f);
            instance.name = model.Replace('_', ' ');

            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                GameObject go = renderer.gameObject;
                noFog.TryGetValue(go.name, out float amount);
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m == null ? null : LevelMaterial(m.name, amount)).ToArray();

                bool church = go.name.StartsWith("Iglesia - "); // Encoge, así que no lleva choque
                bool blocked = go.name.StartsWith("Muro de espinas"); // Se podrá romper con el Golpe pesado
                if (!decoration.Contains(go.name) && !church && !blocked) go.AddComponent<MeshCollider>();
                Animate(go);
            }

            if (churchPoint != null) ShrinkingChurch(instance, V(churchPoint.posicion));
        }
    }

    private static void Animate(GameObject go)
    {
        string n = go.name;
        if (n.Contains("Estatua que mira") || n.Contains("te sigue con la mirada")) Pivot(go.transform).AddComponent<WatchPlayer>();
        else if (n.Contains("- aspas")) go.AddComponent<SpinAxis>();
        else if (n.StartsWith("Latido ") || n.StartsWith("Brillo del recorrido") || n.StartsWith("El corazón") || n.StartsWith("Rosa roja sobre"))
        {
            FloatBob bob = go.AddComponent<FloatBob>();
            SetFloat(bob, "amplitude", 0.12f);
            SetFloat(bob, "speed", 1.5f);
            SetFloat(bob, "spin", 20f);
        }
    }

    // Las estatuas de Blender miran hacia su -Z: este padre mira hacia donde mira su capucha
    private static GameObject Pivot(Transform statue)
    {
        GameObject pivot = new GameObject(statue.name + " (giro)");
        pivot.transform.SetParent(statue.parent, false);
        pivot.transform.SetPositionAndRotation(statue.position, Quaternion.LookRotation(-statue.forward, Vector3.up));
        statue.SetParent(pivot.transform, true);
        return pivot;
    }

    private static void ShrinkingChurch(GameObject instance, Vector3 door)
    {
        List<Transform> parts = instance.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Iglesia - ")).ToList();
        if (parts.Count == 0) return;
        Transform pivot = Group("Iglesia que encoge");
        pivot.position = door;
        foreach (Transform part in parts) part.SetParent(pivot, true);
        ShrinkOnApproach shrink = pivot.gameObject.AddComponent<ShrinkOnApproach>();
        SetVector3(shrink, "from", new Vector3(0f, 0f, door.z - 22f));
        SetVector3(shrink, "to", new Vector3(0f, 0f, door.z - 2f));
        SetFloat(shrink, "minScale", 0.25f);
    }

    // Losas para poder recorrer el nivel antes de que existan todas las habilidades
    private static void PlaceTestSteps(SceneData data)
    {
        if (data.apoyos.Length == 0) return;
        Transform group = Group("Apoyos provisionales (borrar cuando existan el Hilo y la Caída lenta)");
        Material material = SaveMaterial("Apoyo provisional", new Material(Shader.Find("Oneiro/LevelGlass")) { color = new Color(0.95f, 0.55f, 0.68f, 0.45f) });
        foreach (Position p in data.apoyos) Box("Apoyo provisional", group, new Vector3(p.x, p.y - 0.1f, p.z), new Vector3(1.6f, 0.2f, 1.6f), material);
    }

    private static void PlacePoints(SceneData data)
    {
        Transform group = Group("Puntos de juego");
        foreach (PointData p in data.puntos)
        {
            Transform point = Group(p.nombre, group);
            point.SetPositionAndRotation(V(p.posicion), Quaternion.Euler(0f, p.giro, 0f));
            if (p.nombre.StartsWith("PORTAL")) Portal(point);
            if (p.nombre.StartsWith("INICIO")) PlacePlayer(point);
        }
    }

    private static void Portal(Transform point)
    {
        string plaza = level.escenas[0].archivo, path = level.escenas[1].archivo, church = level.escenas[2].archivo;
        string scene = plaza, arrival = "INICIO jugador"; // Los marcos del final de cada ala vuelven a la plaza
        if (point.name.Contains("marco dorado")) (scene, arrival) = (path, "INICIO jugador (camino)");
        else if (point.name.Contains("puerta de la iglesia")) (scene, arrival) = (church, "INICIO jugador (iglesia)");
        else if (point.name == "PORTAL a la plaza") arrival = "Llegada desde el camino";

        BoxCollider trigger = point.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.2f, 3.2f, 0.9f);
        PortalFrame portal = point.gameObject.AddComponent<PortalFrame>();
        SetString(portal, "scenePath", ScenePath(scene));
        SetString(portal, "arrivalPoint", arrival);
        SetString(portal, "missingMessage", "El marco no lleva a ningún lado todavía.");

        if (point.name.Contains("marco dorado"))
        {
            Transform back = Group("Llegada desde el camino");
            Vector3 position = point.position - point.forward * 2.4f;
            back.SetPositionAndRotation(new Vector3(position.x, 0f, position.z), Quaternion.LookRotation(-point.forward));
        }
    }

    private static void PlacePlayer(Transform start)
    {
        GameObject player = ActionPlazaBuilder.BuildPlayer();
        player.transform.SetPositionAndRotation(start.position + Vector3.up * 1.05f, start.rotation);
        ActionPlazaBuilder.BuildCamera(player.transform);
        Camera camera = Object.FindObjectOfType<Camera>();
        camera.farClipPlane = 900f;
        camera.backgroundColor = RenderSettings.fogColor;
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Arma las escenas a partir de Assets/Mapa: una por zona, una con la versión lejana de cada mapa
// y "Explorar", que es la que se juega. La primera vez que se abre el proyecto lo hace solo.
// Si cambia el mapa en Blender: volver a pasar mapa_unity.py y usar Mapa > Volver a construir.
public static class MapBuilder
{
    public const string Folder = "Assets/Mapa";
    private const string MaterialFolder = Folder + "/Materiales";
    private const string DataPath = Folder + "/mapa.json";
    private const string MainScene = "Assets/Scenes/Explorar.unity";

    private static MapFile file;
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static readonly List<string> problems = new List<string>();

    [InitializeOnLoadMethod]
    private static void BuildFirstTime()
    {
        if (Application.isBatchMode || File.Exists(MainScene)) return;
        EditorApplication.delayCall += WaitForImport;
    }

    private static void WaitForImport()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) EditorApplication.delayCall += WaitForImport;
        else if (!File.Exists(MainScene)) Build();
    }

    [MenuItem("Mapa/Volver a construir")]
    private static void BuildFromMenu()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (EditorUtility.DisplayDialog("Mapa", "Se reemplazan todas las escenas del mapa. Lo que hayas cambiado en ellas se pierde.", "Construir", "Cancelar")) Build();
    }

    // En Explorar solo están las luces y el jugador: el mapa aparece al jugar. Esto lo abre todo para mirarlo en el editor.
    [MenuItem("Mapa/Ver la plaza entera en el editor")] private static void OpenPlaza() => OpenWhole(0);
    [MenuItem("Mapa/Ver el camino entero en el editor")] private static void OpenPath() => OpenWhole(1);
    [MenuItem("Mapa/Ver la iglesia entera en el editor")] private static void OpenChurch() => OpenWhole(2);

    private static void OpenWhole(int index)
    {
        if (EditorApplication.isPlaying || !File.Exists(MainScene) || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Load();
        EditorSceneManager.OpenScene(MainScene);
        foreach (MapZone zone in file.mapas[index].zonas)
        {
            EditorSceneManager.OpenScene(ZoneStreamer.ZonePath(zone.archivo), OpenSceneMode.Additive);
        }
    }

    private static void Load() => file = JsonUtility.FromJson<MapFile>(File.ReadAllText(DataPath));

    private static void Build()
    {
        Load();
        materials.Clear();
        problems.Clear();
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory(ZoneStreamer.ZoneFolder);
        AssetDatabase.Refresh();

        List<string> scenes = new List<string> { MainScene };
        try
        {
            float total = file.mapas.Sum(m => m.zonas.Length + 1);
            foreach (MapInfo map in file.mapas)
            {
                foreach (MapZone zone in map.zonas)
                {
                    EditorUtility.DisplayProgressBar("Construyendo el mapa", $"{map.nombre}: {zone.lugar}", scenes.Count / total);
                    scenes.Add(BuildZone(zone));
                }
                EditorUtility.DisplayProgressBar("Construyendo el mapa", $"{map.nombre}: vista de lejos", scenes.Count / total);
                scenes.Add(BuildFarVersion(map));
            }
            BuildMainScene();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorBuildSettings.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        AssetDatabase.SaveAssets();
        foreach (string problem in problems.Distinct()) Debug.LogWarning(problem);
        EditorUtility.DisplayDialog("Mapa", problems.Count == 0
            ? "El mapa está listo. Dale a Play."
            : "El mapa se construyó, pero algo no salió como se esperaba. Los detalles están en la ventana Console.", "Vamos");
    }

    // ---------- Zonas ----------

    private static string BuildZone(MapZone zone)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Bounds? bounds = null;
        foreach (MeshRenderer renderer in PlaceModel(zone.archivo, zone.lugar, zone.piezas.Length))
        {
            MapPiece piece = zone.piezas[PieceIndex(renderer)];
            GameObject go = renderer.gameObject;
            go.name = piece.nombre;
            if (piece.cielo)
            {
                go.layer = Explorer.SkyLayer;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            SetMaterials(renderer, piece.sinNiebla);
            if (piece.choque) go.AddComponent<MeshCollider>();

            if (bounds == null) bounds = renderer.bounds;
            else { Bounds sum = bounds.Value; sum.Encapsulate(renderer.bounds); bounds = sum; }
        }

        // Si Unity importara el modelo girado, espejado o con otra escala, se notaría aquí
        if (bounds == null || (bounds.Value.min - zone.Bounds.min).magnitude > 0.1f || (bounds.Value.max - zone.Bounds.max).magnitude > 0.1f)
        {
            problems.Add($"La zona {zone.archivo} ({zone.lugar}) no quedó donde debía: ocupa {bounds} y se esperaba {zone.Bounds}.");
        }
        return Save(scene, zone.archivo);
    }

    // Cada pieza lleva por nombre el número de su zona: así la encuentra ZoneStreamer
    private static string BuildFarVersion(MapInfo map)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (MeshRenderer renderer in PlaceModel(map.clave + "_lejos", "Versión de lejos", map.lejanas.Length))
        {
            FarPiece piece = map.lejanas[PieceIndex(renderer)];
            renderer.gameObject.name = piece.zona.ToString();
            SetMaterials(renderer, piece.sinNiebla);
        }
        return Save(scene, map.clave + "_lejos");
    }

    private static MeshRenderer[] PlaceModel(string model, string name, int expected)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Modelos/{model}.fbx");
        if (prefab == null) throw new FileNotFoundException($"Falta el modelo {model}.fbx en {Folder}/Modelos");
        GameObject instance = Object.Instantiate(prefab);
        instance.name = name;
        // Unity importa estos FBX mirando hacia atrás (x y z con el signo cambiado): media vuelta los deja en su lugar
        instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * instance.transform.rotation;
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length != expected) problems.Add($"{model}.fbx trajo {renderers.Length} piezas y se esperaban {expected}.");
        return renderers;
    }

    // Las mallas se llaman p000, p001...
    private static int PieceIndex(MeshRenderer renderer)
    {
        return int.Parse(renderer.GetComponent<MeshFilter>().sharedMesh.name.Substring(1));
    }

    private static string Save(Scene scene, string name)
    {
        string path = ZoneStreamer.ZonePath(name);
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    // ---------- Materiales ----------

    private static void SetMaterials(MeshRenderer renderer, float noFog)
    {
        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null : MapMaterial(m.name, noFog)).ToArray();
    }

    private static Material MapMaterial(string name, float noFog)
    {
        string key = noFog > 0f ? $"{name} (sin niebla {Mathf.RoundToInt(noFog * 100f)})" : name;
        if (materials.TryGetValue(key, out Material cached)) return cached;

        MapMaterial data = file.materiales.FirstOrDefault(m => m.nombre == name);
        if (data == null)
        {
            problems.Add($"El material \"{name}\" no está en mapa.json.");
            return materials[key] = null;
        }

        bool glass = data.tipo == "alfa" || data.tipo == "nube";
        bool sky = data.tipo == "cielo";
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
            material.SetFloat("_Glow", data.tipo == "luz" || sky ? 1f : 0f);
            material.SetFloat("_NoFog", sky ? 1f : noFog);
            if (sky) material.renderQueue = (int)RenderQueue.Background;
        }

        string path = $"{MaterialFolder}/{key}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(material, path);
        return materials[key] = material;
    }

    // ---------- La escena que se juega ----------

    private static void BuildMainScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MapInfo first = file.mapas[0];
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.7f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = first.niebla;
        RenderSettings.fogColor = first.FogColor;

        Light sun = new GameObject("Luz del cielo nublado").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        sun.color = new Color(0.95f, 0.93f, 1f);
        sun.intensity = first.sol;
        sun.shadows = LightShadows.Soft;

        GameObject[] lights = file.mapas.Select(BuildLights).ToArray();

        GameObject player = new GameObject("Jugador");
        MapPoint start = first.puntos.First(p => p.nombre.StartsWith("INICIO"));
        player.transform.SetPositionAndRotation(start.Position, start.Rotation);
        CharacterController body = player.AddComponent<CharacterController>();
        body.height = 1.8f;
        body.radius = 0.35f;
        body.center = Vector3.up * 0.95f;
        body.stepOffset = 0.55f; // Los escalones de la casa miden 0.5
        Explorer explorer = player.AddComponent<Explorer>();

        GameObject eye = new GameObject("Main Camera") { tag = "MainCamera" };
        eye.transform.SetParent(player.transform, false);
        eye.transform.localPosition = Vector3.up * 1.65f;
        eye.AddComponent<AudioListener>();
        Camera camera = eye.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = first.FogColor;
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 1500f;

        GameObject system = new GameObject("Zonas");
        ZoneStreamer streamer = system.AddComponent<ZoneStreamer>();
        ExploreHud hud = system.AddComponent<ExploreHud>();

        Set(streamer, "mapFile", AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath));
        Set(streamer, "explorer", explorer);
        Set(streamer, "sun", sun);
        Set(streamer, "mapLights", lights);
        Set(explorer, "view", camera);
        Set(explorer, "streamer", streamer);
        Set(hud, "streamer", streamer);
        Set(hud, "explorer", explorer);

        EditorSceneManager.SaveScene(scene, MainScene);
    }

    private static GameObject BuildLights(MapInfo map)
    {
        GameObject group = new GameObject("Luces: " + map.nombre);
        foreach (MapLight data in map.luces)
        {
            Light light = new GameObject(data.nombre).AddComponent<Light>();
            light.transform.SetParent(group.transform, false);
            light.transform.position = MapView.V(data.posicion);
            light.type = LightType.Point;
            light.color = new Color(data.color[0], data.color[1], data.color[2]);
            light.intensity = data.intensidad;
            light.range = data.alcance;
        }
        group.SetActive(map == file.mapas[0]);
        return group;
    }

    private static void Set(Object target, string field, params Object[] values)
    {
        SerializedObject data = new SerializedObject(target);
        SerializedProperty property = data.FindProperty(field);
        if (property.isArray)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        else
        {
            property.objectReferenceValue = values[0];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Mantiene en memoria solo la parte del mapa que hace falta:
//  - Cada zona es una escena aparte. La versión completa se carga cuando estás cerca y se suelta al alejarte.
//  - De lejos se ve una versión ligera, así nunca queda un hueco.
//  - Lo que está tapado desde donde estás (detrás de muros, dentro de otra casa) no se dibuja.
// Lo que queda fuera de la pantalla ya lo descarta Unity solo.
public class ZoneStreamer : MonoBehaviour
{
    public const string ZoneFolder = "Assets/Scenes/Zonas";

    [SerializeField] private TextAsset mapFile;
    [SerializeField] private Explorer explorer;
    [SerializeField] private Light sun;
    [SerializeField] private GameObject[] mapLights; // Un grupo de luces por mapa, en el orden del archivo

    [Header("Distancias, en metros")]
    [SerializeField] private float detailDistance = 30f; // Hasta aquí se carga la versión completa
    [SerializeField] private float extraToUnload = 8f;   // Margen para no cargar y soltar la misma zona en el borde
    [SerializeField] private float loadMargin = 7f;      // Se prepara lo que se verá al avanzar esto
    [SerializeField] private float drawMargin = 2.5f;    // Se dibuja lo que se ve desde aquí alrededor
    [SerializeField] private float shadowDistance = 60f;

    private class Zone
    {
        public MapZone info;
        public string path;
        public Bounds bounds;
        public Renderer[] full; // null mientras no está cargada
        public readonly List<Renderer> far = new List<Renderer>();
        public float distance;
        public bool wanted;
    }

    private const float RefreshInterval = 0.1f;
    private const float GroundRadius = 4f;
    private const int UnloadsBeforeCleaning = 5;

    private MapFile file;
    private MapInfo map;
    private readonly List<Zone> zones = new List<Zone>();
    private readonly HashSet<int> visible = new HashSet<int>();
    private readonly HashSet<int> ready = new HashSet<int>();
    private float nextRefresh;
    private int unloads;
    private bool changing;

    public string MapName => map != null ? map.nombre : "";
    public string PlaceName { get; private set; } = "";
    public int ZoneCount => zones.Count;
    public int LoadedCount { get; private set; }
    public int HiddenCount { get; private set; }
    public float Fade { get; private set; } = 1f; // 1 = pantalla cubierta

    // El suelo de alrededor ya está cargado: se puede caminar sin caerse
    public bool GroundReady { get; private set; }

    void Awake()
    {
        file = JsonUtility.FromJson<MapFile>(mapFile.text);
        QualitySettings.shadowDistance = shadowDistance;
        Application.backgroundLoadingPriority = ThreadPriority.Low; // Carga de a poco, sin tirones
    }

    void Start()
    {
        StartCoroutine(Work());
        GoToMap(0);
    }

    void Update()
    {
        if (map == null || changing) return;

        for (int i = 0; i < file.mapas.Length; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { GoToMap(i); return; }
        }
        CheckPortals();
        if (!changing && Time.unscaledTime >= nextRefresh) Refresh();
    }

    // ---------- Qué hace falta ahora ----------

    private void Refresh()
    {
        nextRefresh = Time.unscaledTime + RefreshInterval;
        Vector3 eye = explorer.EyePosition;
        visible.Clear();
        ready.Clear();
        map.vista.AddVisible(eye, drawMargin, visible);
        map.vista.AddVisible(eye, loadMargin, ready);

        GroundReady = true;
        LoadedCount = 0;
        HiddenCount = 0;
        float nearest = float.MaxValue;
        for (int i = 0; i < zones.Count; i++)
        {
            Zone zone = zones[i];
            bool loaded = zone.full != null;
            zone.distance = Mathf.Sqrt(zone.bounds.SqrDistance(eye));

            float limit = loaded ? detailDistance + extraToUnload : detailDistance;
            zone.wanted = zone.info.siempre || zone.distance < GroundRadius || (ready.Contains(i) && zone.distance < limit);
            if (!loaded && (zone.info.siempre || zone.distance < GroundRadius)) GroundReady = false;

            bool draw = zone.info.siempre || visible.Contains(i);
            Show(zone.full, draw);
            Show(zone.far, draw && !loaded);

            if (loaded) LoadedCount++;
            if (!draw) HiddenCount++;
            if (!zone.info.siempre && zone.bounds.size.sqrMagnitude < nearest && zone.distance <= 0f)
            {
                nearest = zone.bounds.size.sqrMagnitude; // De las zonas en las que estás, la más chica
                PlaceName = zone.info.lugar;
            }
        }
    }

    private static void Show(IEnumerable<Renderer> renderers, bool show)
    {
        if (renderers == null) return;
        foreach (Renderer r in renderers) r.forceRenderingOff = !show;
    }

    // ---------- Carga y descarga, de a una zona por vez ----------

    private IEnumerator Work()
    {
        while (true)
        {
            Zone next = changing ? null : NextToLoad();
            if (next != null)
            {
                yield return Load(next);
                continue;
            }

            Zone old = changing ? null : zones.Find(z => z.full != null && !z.wanted);
            if (old != null)
            {
                yield return Unload(old);
                if (++unloads >= UnloadsBeforeCleaning)
                {
                    unloads = 0;
                    yield return Resources.UnloadUnusedAssets(); // Aquí se libera la memoria de verdad
                }
                continue;
            }
            yield return null;
        }
    }

    private Zone NextToLoad()
    {
        Zone best = null;
        foreach (Zone zone in zones)
        {
            if (zone.full != null || !zone.wanted) continue;
            if (best == null || zone.distance < best.distance) best = zone;
        }
        return best;
    }

    private bool busy; // Hay una escena entrando o saliendo

    private IEnumerator Load(Zone zone)
    {
        busy = true;
        yield return SceneManager.LoadSceneAsync(zone.path, LoadSceneMode.Additive);
        zone.full = RenderersIn(zone.path);
        Show(zone.full, false); // Refresh decide si se ve, en este mismo cuadro
        busy = false;
        if (!changing) Refresh();
    }

    private IEnumerator Unload(Zone zone)
    {
        busy = true;
        zone.full = null;
        if (!changing) Refresh(); // Primero vuelve la versión ligera
        yield return SceneManager.UnloadSceneAsync(zone.path);
        busy = false;
    }

    private static Renderer[] RenderersIn(string path)
    {
        List<Renderer> found = new List<Renderer>();
        foreach (GameObject root in SceneManager.GetSceneByPath(path).GetRootGameObjects())
        {
            found.AddRange(root.GetComponentsInChildren<Renderer>(true));
        }
        return found.ToArray();
    }

    public static string ZonePath(string file) => $"{ZoneFolder}/{file}.unity";

    // ---------- Pasar de un mapa a otro ----------

    private void CheckPortals()
    {
        foreach (MapPoint point in map.puntos)
        {
            if (!point.nombre.StartsWith("PORTAL")) continue;
            Vector3 local = Quaternion.Inverse(point.Rotation) * (explorer.Center - point.Position);
            if (Mathf.Abs(local.x) > 1.1f || Mathf.Abs(local.y) > 1.6f || Mathf.Abs(local.z) > 0.8f) continue;

            if (point.nombre.Contains("marco dorado")) GoToMap(1);
            else if (point.nombre.Contains("puerta de la iglesia")) GoToMap(2);
            else GoToMap(0, point.nombre == "PORTAL a la plaza"); // Los marcos del final de cada ala vuelven al inicio
            return;
        }
    }

    private void GoToMap(int index, bool besideFrame = false)
    {
        if (!changing) StartCoroutine(Change(file.mapas[index], mapLights[index], besideFrame));
    }

    private IEnumerator Change(MapInfo next, GameObject lights, bool besideFrame)
    {
        changing = true;
        GroundReady = false;
        while (Fade < 1f)
        {
            Fade = Mathf.MoveTowards(Fade, 1f, Time.unscaledDeltaTime * 3f);
            yield return null;
        }
        while (busy) yield return null;

        // Se suelta el mapa anterior. También lo que haya quedado abierto en el editor.
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene != gameObject.scene) yield return SceneManager.UnloadSceneAsync(scene);
        }
        zones.Clear();
        yield return Resources.UnloadUnusedAssets();

        map = next;
        RenderSettings.fogDensity = map.niebla;
        RenderSettings.fogColor = map.FogColor;
        RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.7f) * map.ambiente;
        sun.intensity = map.sol;
        foreach (GameObject group in mapLights) group.SetActive(group == lights);
        explorer.SetView(map.FogColor, map.lejos);
        PlaceExplorer(besideFrame);

        foreach (MapZone info in map.zonas)
        {
            zones.Add(new Zone { info = info, path = ZonePath(info.archivo), bounds = info.Bounds });
        }
        yield return LoadFarVersion();

        changing = false;
        Refresh();
        while (!GroundReady) yield return null;
        while (Fade > 0f && !changing)
        {
            Fade = Mathf.MoveTowards(Fade, 0f, Time.unscaledDeltaTime * 2f);
            yield return null;
        }
    }

    // Las piezas de esta escena se llaman como el número de su zona
    private IEnumerator LoadFarVersion()
    {
        string path = ZonePath(map.clave + "_lejos");
        yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
        foreach (Renderer r in RenderersIn(path)) zones[int.Parse(r.name)].far.Add(r);
    }

    private void PlaceExplorer(bool besideFrame)
    {
        MapPoint start = System.Array.Find(map.puntos, p => p.nombre.StartsWith("INICIO"));
        Vector3 position = start.Position;
        Quaternion rotation = start.Rotation;
        if (besideFrame)
        {
            MapPoint frame = System.Array.Find(map.puntos, p => p.nombre.Contains("marco dorado"));
            rotation = frame.Rotation * Quaternion.Euler(0f, 180f, 0f);
            position = frame.Position + rotation * Vector3.forward * 2.4f;
            position.y = 0f;
        }
        explorer.Place(position, rotation);
    }
}

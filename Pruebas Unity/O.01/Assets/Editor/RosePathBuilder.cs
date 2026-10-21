using System.Collections.Generic;
using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Construye el prototipo del camino de rosas (nivel 1, segunda parte):
// sales por la gran puerta, caminas entre campos de rosas con la iglesia gigante
// al fondo, la música se apaga, cruzas un laberinto de setos y llegas a una
// iglesia que encoge a medida que te acercas. Cámaras fijas estilo God of War.
// Menú: Oneiro > Construir camino de rosas. Crea Assets/Scenes/CaminoDeRosas.unity.
//
// Recorrido hacia +Z:  puerta (z 0) · camino (z 0-115) · laberinto (z 115-143) · iglesia (z 165)
public static class RosePathBuilder
{
    private const string RootFolder = "Assets/RosePath";
    private const string ScenePath = "Assets/Scenes/CaminoDeRosas.unity";

    private const float PathEndZ = 115f;
    private const int MazeSize = 7;           // Celdas por lado
    private const float MazeCell = 4f;
    private const float MazeOriginX = -MazeSize * MazeCell / 2f;
    private const float MazeOriginZ = PathEndZ;
    private const float MazeEndZ = MazeOriginZ + MazeSize * MazeCell;
    private const float ChurchZ = 165f;
    private const float HedgeHeight = 2.6f;
    private const float HedgeThickness = 0.8f;

    private static readonly Color FogColor = new Color(0.8f, 0.82f, 0.9f);
    private static readonly Color Pink = new Color(0.92f, 0.55f, 0.65f);
    private static readonly Color Red = new Color(0.75f, 0.18f, 0.28f);
    private static readonly Color Pale = new Color(0.95f, 0.82f, 0.86f);
    private static readonly Color Blue = new Color(0.45f, 0.55f, 0.9f);
    private static readonly Color Leaves = new Color(0.17f, 0.27f, 0.22f);
    private static readonly Color Wood = new Color(0.3f, 0.22f, 0.17f);

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static readonly Dictionary<string, List<CombineInstance>> batches = new Dictionary<string, List<CombineInstance>>();
    private static Mesh cubeMesh;
    private static Transform root;
    private static Transform player;
    private static System.Random random;

    [MenuItem("Oneiro/Construir camino de rosas")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Camino de rosas",
                "La escena CaminoDeRosas ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "RosePath");
        materials.Clear();
        batches.Clear();
        random = new System.Random(12); // Siempre el mismo campo y el mismo laberinto

        GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tempCube);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Camino de rosas").transform;
        SetupEnvironment();

        BuildGroundAndPath();
        BuildGate();
        BuildRoseFields();
        bool[,] eastWalls, northWalls;
        GenerateMaze(out eastWalls, out northWalls);
        BuildMaze(eastWalls, northWalls);
        BuildChurch();
        BuildSky();
        FlushBatches();

        player = CreatePlayer(new Vector3(0f, 1.05f, 2.5f)).transform;
        BuildCameras();
        CreateMainCamera();
        BuildAudio();

        EditorSceneManager.SaveScene(scene, ScenePath);
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player.gameObject;

        EditorUtility.DisplayDialog("Camino de rosas",
            "Listo. Se creó la escena CaminoDeRosas.\n\nCamina hacia la iglesia. Sin prisa.", "Vamos");
    }

    // ---------- Ambiente: niebla pálida que deja ver la silueta de la iglesia ----------

    private static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.58f, 0.58f, 0.66f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 15f;
        RenderSettings.fogEndDistance = 240f;
        RenderSettings.fogColor = FogColor;

        Light sun = new GameObject("Luz del sueño").AddComponent<Light>();
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        sun.color = new Color(0.92f, 0.9f, 1f);
        sun.intensity = 0.7f;
        sun.shadows = LightShadows.Soft;
    }

    // ---------- Suelo, camino y la puerta por la que sales ----------

    private static void BuildGroundAndPath()
    {
        Box("Suelo", root, new Vector3(0f, -0.1f, 100f), new Vector3(320f, 0.2f, 420f), Mat("Pasto", new Color(0.24f, 0.3f, 0.27f)));
        Box("Camino", root, new Vector3(0f, 0.005f, PathEndZ / 2f), new Vector3(3f, 0.02f, PathEndZ), Mat("Piedra", new Color(0.72f, 0.7f, 0.68f)), collider: false);
        Box("Camino a la iglesia", root, new Vector3(0f, 0.005f, (MazeEndZ + ChurchZ) / 2f), new Vector3(3f, 0.02f, ChurchZ - MazeEndZ),
            Mat("Piedra", new Color(0.72f, 0.7f, 0.68f)), collider: false);

        // Pétalos sueltos sobre el camino
        for (int i = 0; i < 500; i++)
        {
            float z = Range(0f, ChurchZ - 1f);
            if (z > MazeOriginZ && z < MazeEndZ) continue;
            Batch(RandomRoseColor(), new Vector3(Range(-1.4f, 1.4f), 0.02f, z), Quaternion.Euler(0f, Range(0f, 360f), 0f), new Vector3(0.08f, 0.01f, 0.06f));
        }
    }

    private static void BuildGate()
    {
        // La fachada de la casa, a tus espaldas, con la gran puerta abierta
        Material wall = Mat("Fachada", new Color(0.28f, 0.27f, 0.32f));
        Box("Fachada izquierda", root, new Vector3(-9f, 6f, -1f), new Vector3(15f, 12f, 1f), wall);
        Box("Fachada derecha", root, new Vector3(9f, 6f, -1f), new Vector3(15f, 12f, 1f), wall);
        Box("Dintel", root, new Vector3(0f, 9f, -1f), new Vector3(3f, 6f, 1f), wall);
        Box("Hoja izquierda", root, new Vector3(-2.3f, 3f, 0.2f), new Vector3(0.2f, 6f, 1.6f), Mat("Madera", Wood));
        Box("Hoja derecha", root, new Vector3(2.3f, 3f, 0.2f), new Vector3(0.2f, 6f, 1.6f), Mat("Madera", Wood));
    }

    // ---------- Miles de rosas, unidas en pocas mallas para que no pese ----------

    private static void BuildRoseFields()
    {
        for (float z = 1f; z < PathEndZ - 2f; z += 0.9f)
        {
            for (float x = 2.2f; x < 24f; x += 0.9f)
            {
                Rose(new Vector3(x + Range(-0.3f, 0.3f), 0f, z + Range(-0.3f, 0.3f)));
                Rose(new Vector3(-x + Range(-0.3f, 0.3f), 0f, z + Range(-0.3f, 0.3f)));
            }
        }

        // Rosas también a los lados del último tramo, hasta la iglesia
        for (float z = MazeEndZ + 1f; z < ChurchZ - 2f; z += 0.9f)
        {
            for (float x = 2.2f; x < 10f; x += 0.9f)
            {
                Rose(new Vector3(x + Range(-0.3f, 0.3f), 0f, z));
                Rose(new Vector3(-x + Range(-0.3f, 0.3f), 0f, z));
            }
        }
    }

    // Un rosal: mata de hojas, tallo y una flor (casi siempre rosa o roja, a veces azul)
    private static void Rose(Vector3 position)
    {
        float height = Range(0.45f, 0.8f);
        Quaternion spin = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        Batch("Hojas", position + Vector3.up * 0.2f, spin, new Vector3(Range(0.3f, 0.45f), 0.3f, Range(0.3f, 0.45f)));
        Batch("Hojas", position + Vector3.up * height / 2f, spin, new Vector3(0.04f, height, 0.04f));
        Batch(RandomRoseColor(), position + Vector3.up * height, spin * Quaternion.Euler(Range(-15f, 15f), 0f, 0f), Vector3.one * Range(0.13f, 0.19f));
    }

    private static string RandomRoseColor()
    {
        double r = random.NextDouble();
        if (r < 0.05) return "Rosa azul";
        if (r < 0.45) return "Rosa roja";
        if (r < 0.85) return "Rosa rosada";
        return "Rosa pálida";
    }

    // ---------- Laberinto de setos ----------

    // Laberinto perfecto (un solo camino entre dos puntos) con búsqueda en profundidad
    private static void GenerateMaze(out bool[,] eastWalls, out bool[,] northWalls)
    {
        eastWalls = new bool[MazeSize, MazeSize];
        northWalls = new bool[MazeSize, MazeSize];
        bool[,] visited = new bool[MazeSize, MazeSize];
        for (int x = 0; x < MazeSize; x++)
            for (int y = 0; y < MazeSize; y++)
                eastWalls[x, y] = northWalls[x, y] = true;

        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(MazeSize / 2, 0);
        visited[start.x, start.y] = true;
        stack.Push(start);
        Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        while (stack.Count > 0)
        {
            Vector2Int cell = stack.Peek();
            List<Vector2Int> options = new List<Vector2Int>();
            foreach (Vector2Int d in directions)
            {
                Vector2Int n = cell + d;
                if (n.x >= 0 && n.y >= 0 && n.x < MazeSize && n.y < MazeSize && !visited[n.x, n.y]) options.Add(n);
            }

            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            Vector2Int next = options[random.Next(options.Count)];
            if (next.x > cell.x) eastWalls[cell.x, cell.y] = false;
            else if (next.x < cell.x) eastWalls[next.x, next.y] = false;
            else if (next.y > cell.y) northWalls[cell.x, cell.y] = false;
            else northWalls[next.x, next.y] = false;

            visited[next.x, next.y] = true;
            stack.Push(next);
        }
    }

    private static void BuildMaze(bool[,] eastWalls, bool[,] northWalls)
    {
        Transform maze = new GameObject("Laberinto de rosas").transform;
        maze.SetParent(root, false);
        int door = MazeSize / 2; // Entrada al sur y salida al norte, en la celda del medio

        for (int x = 0; x < MazeSize; x++)
        {
            float cx = MazeOriginX + (x + 0.5f) * MazeCell;
            if (x != door) Hedge(maze, new Vector3(cx, 0f, MazeOriginZ), alongX: true);
            if (x != door) Hedge(maze, new Vector3(cx, 0f, MazeEndZ), alongX: true);
        }
        for (int y = 0; y < MazeSize; y++)
        {
            float cz = MazeOriginZ + (y + 0.5f) * MazeCell;
            Hedge(maze, new Vector3(MazeOriginX, 0f, cz), alongX: false);
            Hedge(maze, new Vector3(MazeOriginX + MazeSize * MazeCell, 0f, cz), alongX: false);
        }

        for (int x = 0; x < MazeSize; x++)
        {
            for (int y = 0; y < MazeSize; y++)
            {
                if (x < MazeSize - 1 && eastWalls[x, y])
                {
                    Hedge(maze, new Vector3(MazeOriginX + (x + 1) * MazeCell, 0f, MazeOriginZ + (y + 0.5f) * MazeCell), alongX: false);
                }
                if (y < MazeSize - 1 && northWalls[x, y])
                {
                    Hedge(maze, new Vector3(MazeOriginX + (x + 0.5f) * MazeCell, 0f, MazeOriginZ + (y + 1) * MazeCell), alongX: true);
                }
            }
        }
    }

    // Un tramo de seto con rosas asomando por arriba y por los lados
    private static void Hedge(Transform parent, Vector3 center, bool alongX)
    {
        float length = MazeCell + HedgeThickness;
        Vector3 size = alongX ? new Vector3(length, HedgeHeight, HedgeThickness) : new Vector3(HedgeThickness, HedgeHeight, length);
        Box("Seto", parent, center + Vector3.up * HedgeHeight / 2f, size, Mat("Seto", Leaves));

        Vector3 along = alongX ? Vector3.right : Vector3.forward;
        Vector3 side = alongX ? Vector3.forward : Vector3.right;
        for (int i = 0; i < 9; i++)
        {
            float t = Range(-length / 2f, length / 2f);
            float sideSign = random.NextDouble() < 0.5 ? -1f : 1f;
            bool onTop = random.NextDouble() < 0.4;
            Vector3 position = onTop
                ? center + along * t + Vector3.up * HedgeHeight + side * Range(-0.3f, 0.3f)
                : center + along * t + Vector3.up * Range(0.6f, HedgeHeight - 0.2f) + side * sideSign * (HedgeThickness / 2f + 0.02f);
            Batch(RandomRoseColor(), position, Quaternion.Euler(Range(0f, 30f), Range(0f, 360f), 0f), Vector3.one * Range(0.14f, 0.2f));
        }
    }

    // ---------- La iglesia de madera ----------

    private static void BuildChurch()
    {
        // El pivote está en la base del frente: al encoger, la puerta se queda en su sitio
        Transform church = new GameObject("Iglesia de madera").transform;
        church.SetParent(root, false);
        church.position = new Vector3(0f, 0f, ChurchZ);

        Material wood = Mat("Madera", Wood);
        Material darkWood = Mat("Madera oscura", new Color(0.18f, 0.13f, 0.11f));
        Material glow = Mat("Vitral", new Color(0.95f, 0.7f, 0.8f), emission: true);

        Part(church, "Nave", new Vector3(0f, 11f, 20f), new Vector3(24f, 22f, 40f), wood);
        Part(church, "Tejado izquierdo", new Vector3(-6.5f, 26f, 20f), new Vector3(15f, 1f, 41f), darkWood, new Vector3(0f, 0f, 38f));
        Part(church, "Tejado derecho", new Vector3(6.5f, 26f, 20f), new Vector3(15f, 1f, 41f), darkWood, new Vector3(0f, 0f, -38f));
        Part(church, "Torre", new Vector3(0f, 22f, 3f), new Vector3(9f, 44f, 9f), wood);
        Part(church, "Aguja", new Vector3(0f, 52f, 3f), new Vector3(5f, 18f, 5f), darkWood, new Vector3(0f, 45f, 0f));
        Part(church, "Cruz", new Vector3(0f, 64f, 3f), new Vector3(0.6f, 6f, 0.6f), darkWood);
        Part(church, "Cruz brazo", new Vector3(0f, 65f, 3f), new Vector3(3f, 0.6f, 0.6f), darkWood);
        Part(church, "Puerta", new Vector3(0f, 4.5f, -1.4f), new Vector3(5f, 9f, 0.4f), darkWood);
        Part(church, "Rosetón", new Vector3(0f, 32f, -1.6f), new Vector3(5f, 0.3f, 5f), glow, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
        Part(church, "Ventana izquierda", new Vector3(-8f, 12f, -0.05f), new Vector3(2f, 8f, 0.2f), glow);
        Part(church, "Ventana derecha", new Vector3(8f, 12f, -0.05f), new Vector3(2f, 8f, 0.2f), glow);

        ShrinkOnApproach shrink = church.gameObject.AddComponent<ShrinkOnApproach>();
        SerializedObject so = new SerializedObject(shrink);
        so.FindProperty("from").vector3Value = new Vector3(0f, 0f, MazeEndZ);
        so.FindProperty("to").vector3Value = new Vector3(0f, 0f, ChurchZ - 2f);
        so.FindProperty("minScale").floatValue = 0.25f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // La puerta, ya de tu tamaño cuando llegas (no encoge con la iglesia)
        GameObject end = new GameObject("Puerta de la iglesia");
        end.transform.SetParent(root, false);
        end.transform.position = new Vector3(0f, 0f, ChurchZ - 1.5f);
        SphereCollider zone = end.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 2f;
        zone.center = Vector3.up;
        InteractableObject examine = end.AddComponent<InteractableObject>();
        SerializedObject e = new SerializedObject(examine);
        e.FindProperty("promptLabel").stringValue = "Entrar";
        e.FindProperty("examineMessage").stringValue =
            "Desde lejos era inmensa. Ahora la puerta es de tu tamaño. Dentro se oye un latido. (Fin del prototipo.)";
        e.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Part(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material,
        Vector3 euler = default, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    // ---------- El cielo: el número del experimento, apenas visible ----------

    private static void BuildSky()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject sky = new GameObject("exp 1.3.q");
        sky.transform.SetParent(root, false);
        sky.transform.position = new Vector3(-10f, 95f, 280f);
        TextMesh text = sky.AddComponent<TextMesh>();
        text.text = "exp 1.3.q";
        text.font = font;
        text.fontSize = 64;
        text.characterSize = 3f;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(0.45f, 0.48f, 0.6f, 0.12f);
        sky.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    // ---------- Cámaras estilo God of War ----------

    private static void BuildCameras()
    {
        // 1. Plano general desde la puerta: te alejas hacia la iglesia y te haces pequeño
        CinemachineVirtualCamera gate = Vcam("Cámara 1 - la puerta", new Vector3(-3.2f, 7f, 1.2f), 38f);
        gate.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 8f, ChurchZ) - gate.transform.position);
        gate.Priority = 10;
        Zone(gate, new Vector3(0f, 0f, 17.5f), new Vector3(60f, 6f, 35f));

        // 2. Cámara sobre un riel, de lado: te acompaña mientras caminas
        CinemachineVirtualCamera rail = Vcam("Cámara 2 - el riel", new Vector3(12f, 3.5f, 30f), 45f);
        GameObject pathObject = new GameObject("Riel de la cámara");
        pathObject.transform.SetParent(root, false);
        CinemachineSmoothPath track = pathObject.AddComponent<CinemachineSmoothPath>();
        track.m_Waypoints = new[]
        {
            new CinemachineSmoothPath.Waypoint { position = new Vector3(12f, 3.5f, 28f) },
            new CinemachineSmoothPath.Waypoint { position = new Vector3(13f, 4.5f, 55f) },
            new CinemachineSmoothPath.Waypoint { position = new Vector3(11f, 3f, 82f) },
        };
        rail.Follow = player;
        rail.LookAt = player;
        CinemachineTrackedDolly dolly = rail.AddCinemachineComponent<CinemachineTrackedDolly>();
        dolly.m_Path = track;
        CinemachineTrackedDolly.AutoDolly autoDolly = dolly.m_AutoDolly;
        autoDolly.m_Enabled = true;
        dolly.m_AutoDolly = autoDolly;
        Composer(rail, screenX: 0.42f, screenY: 0.62f);
        Zone(rail, new Vector3(0f, 0f, 57.5f), new Vector3(60f, 6f, 45f));

        // 3. Teleobjetivo bajo, desde atrás: la iglesia se ve inmensa sobre ti
        CinemachineVirtualCamera tele = Vcam("Cámara 3 - el teleobjetivo", new Vector3(5f, 1.3f, 72f), 26f);
        tele.LookAt = player;
        Composer(tele, screenX: 0.5f, screenY: 0.8f);
        Zone(tele, new Vector3(0f, 0f, 97.5f), new Vector3(60f, 6f, 35f));

        // 4. El laberinto: una cámara alta por cada cuarto, que gira para seguirte
        float half = MazeSize * MazeCell / 2f;
        float midZ = MazeOriginZ + half;
        MazeCamera("Cámara 4 - laberinto SO", new Vector3(-half - 4f, 15f, MazeOriginZ - 4f), new Vector3(-half / 2f, 0f, MazeOriginZ + half / 2f));
        MazeCamera("Cámara 5 - laberinto SE", new Vector3(half + 4f, 15f, MazeOriginZ - 4f), new Vector3(half / 2f, 0f, MazeOriginZ + half / 2f));
        MazeCamera("Cámara 6 - laberinto NO", new Vector3(-half - 4f, 15f, midZ - 2f), new Vector3(-half / 2f, 0f, midZ + half / 2f));
        MazeCamera("Cámara 7 - laberinto NE", new Vector3(half + 4f, 15f, midZ - 2f), new Vector3(half / 2f, 0f, midZ + half / 2f));

        // 5. Saliendo del laberinto: desde abajo, mirando la iglesia que encoge
        CinemachineVirtualCamera end = Vcam("Cámara 8 - la iglesia", new Vector3(4.5f, 1.2f, MazeEndZ + 1f), 55f);
        end.LookAt = player;
        Composer(end, screenX: 0.5f, screenY: 0.82f);
        Zone(end, new Vector3(0f, 0f, (MazeEndZ + ChurchZ) / 2f), new Vector3(40f, 6f, ChurchZ - MazeEndZ + 1f));
    }

    private static void MazeCamera(string name, Vector3 position, Vector3 zoneCenter)
    {
        CinemachineVirtualCamera cam = Vcam(name, position, 45f);
        cam.LookAt = player;
        Composer(cam, screenX: 0.5f, screenY: 0.55f);
        float quarter = MazeSize * MazeCell / 2f + 1f;
        Zone(cam, zoneCenter, new Vector3(quarter, 6f, quarter));
    }

    private static CinemachineVirtualCamera Vcam(string name, Vector3 position, float fov)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = position;
        CinemachineVirtualCamera vcam = go.AddComponent<CinemachineVirtualCamera>();
        vcam.m_Lens.FieldOfView = fov;
        vcam.m_Lens.NearClipPlane = 0.2f;
        vcam.m_Lens.FarClipPlane = 600f;
        vcam.Priority = 0;
        return vcam;
    }

    // La cámara gira suavemente para seguir al jugador, dejándolo en ese punto de la pantalla
    private static void Composer(CinemachineVirtualCamera vcam, float screenX, float screenY)
    {
        CinemachineComposer composer = vcam.AddCinemachineComponent<CinemachineComposer>();
        composer.m_ScreenX = screenX;
        composer.m_ScreenY = screenY;
        composer.m_DeadZoneWidth = 0.15f;
        composer.m_DeadZoneHeight = 0.1f;
        composer.m_HorizontalDamping = 1.5f;
        composer.m_VerticalDamping = 1.5f;
    }

    private static void Zone(CinemachineVirtualCamera vcam, Vector3 center, Vector3 size)
    {
        GameObject zoneGo = new GameObject($"{vcam.name} (zona)");
        zoneGo.transform.SetParent(root, false);
        zoneGo.transform.position = center + Vector3.up * size.y / 2f;
        BoxCollider zone = zoneGo.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = size;
        CameraZone cameraZone = zoneGo.AddComponent<CameraZone>();
        SerializedObject so = new SerializedObject(cameraZone);
        so.FindProperty("zoneCamera").objectReferenceValue = vcam;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateMainCamera()
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        camera.farClipPlane = 600f;
        go.AddComponent<AudioListener>();
        CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
        go.AddComponent<RetroPixelFilter>(); // Aspecto pixelado estilo PS1 / Signalis (tecla P para comparar)
        go.transform.SetPositionAndRotation(new Vector3(-3.2f, 7f, 1.2f),
            Quaternion.LookRotation(new Vector3(0f, 8f, ChurchZ) - new Vector3(-3.2f, 7f, 1.2f)));
    }

    // ---------- Jugador y sonido ----------

    private static GameObject CreatePlayer(Vector3 position)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Player";
        go.tag = "Player";
        go.transform.position = position;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = Mat("Jugador", new Color(0.1f, 0.1f, 0.12f));
        go.AddComponent<CharacterController>();
        PlayerMovement movement = go.AddComponent<PlayerMovement>();
        movement.speed = 3.5f; // Más lento: esta caminata no tiene prisa

        Box("Frente", go.transform, position + new Vector3(0f, 0.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.25f),
            Mat("Jugador frente", new Color(0.25f, 0.25f, 0.3f)), collider: false);
        Box("Corazón", go.transform, position + new Vector3(0f, 0.3f, 0.47f), Vector3.one * 0.14f,
            Mat("Corazón", new Color(0.86f, 0.55f, 0.62f), emission: true), collider: false, type: PrimitiveType.Sphere);
        return go;
    }

    private static void BuildAudio()
    {
        GameObject music = new GameObject("Música que se apaga");
        music.transform.SetParent(root, false);
        music.AddComponent<AudioSource>();
        AmbientDrone drone = music.AddComponent<AmbientDrone>();
        SerializedObject so = new SerializedObject(drone);
        so.FindProperty("from").vector3Value = new Vector3(0f, 0f, 5f);
        so.FindProperty("to").vector3Value = new Vector3(0f, 0f, PathEndZ);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Utilidades ----------

    private static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

    // Guarda un cubo para unirlo después en una sola malla por material
    private static void Batch(string material, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        if (!batches.TryGetValue(material, out List<CombineInstance> list))
        {
            list = new List<CombineInstance>();
            batches[material] = list;
        }
        list.Add(new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(position, rotation, scale) });
    }

    private static void FlushBatches()
    {
        Transform parent = new GameObject("Rosas (mallas unidas)").transform;
        parent.SetParent(root, false);
        Dictionary<string, Color> colors = new Dictionary<string, Color>
        {
            { "Hojas", Leaves }, { "Rosa roja", Red }, { "Rosa rosada", Pink }, { "Rosa pálida", Pale }, { "Rosa azul", Blue },
        };

        foreach (KeyValuePair<string, List<CombineInstance>> batch in batches)
        {
            Mesh mesh = new Mesh { name = batch.Key, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(batch.Value.ToArray(), true, true);

            // La malla se guarda como archivo; si no, se perdería al cerrar la escena
            string path = $"{RootFolder}/{batch.Key}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            GameObject go = new GameObject(batch.Key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(batch.Key, colors[batch.Key]);
        }
    }

    private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        bool collider = true, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static Material Mat(string name, Color color, bool emission = false)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;

        string path = $"{RootFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.enableInstancing = true;
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.8f);
        }
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }
}

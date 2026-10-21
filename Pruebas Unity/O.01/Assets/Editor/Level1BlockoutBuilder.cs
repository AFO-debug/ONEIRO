using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Construye el boceto jugable de la planta baja del nivel 1 (la "Casa de las rosas"):
// 20 salas en cuadrícula, paredes con huecos de puerta, puertas cerradas con llaves,
// atajos, objetos, puzzles, enemigos, luces, niebla y una cámara fija por sala.
// Menú: Oneiro > Construir boceto del nivel 1. Crea Assets/Scenes/Nivel1_Boceto.unity.
// Todo lo generado son objetos normales: se pueden mover y editar después.
public static class Level1BlockoutBuilder
{
    private const string RootFolder = "Assets/Level1Blockout";
    private const string ScenePath = "Assets/Scenes/Nivel1_Boceto.unity";

    private const float Cell = 8f;          // Tamaño de cada sala
    private const float WallHeight = 3.5f;
    private const float WallThickness = 0.3f;
    private const float DoorWidth = 1.6f;
    private const float DoorHeight = 2.6f;
    private const int Rows = 4;

    private enum Wing { West, Center, East, Outdoor }

    private class Room
    {
        public string Name;
        public int Col, Row;
        public Wing Wing;
        public Transform Root;
        public Light Light;
        public Vector3 Center => new Vector3(Col * Cell, 0f, (Rows - 1 - Row) * Cell);
    }

    // Mismo plano que el boceto: columna, fila (0 = norte), nombre, ala
    private static readonly Room[] Rooms =
    {
        new Room { Col = 0, Row = 0, Name = "Invernadero", Wing = Wing.West },
        new Room { Col = 1, Row = 0, Name = "Las puertas", Wing = Wing.West },
        new Room { Col = 2, Row = 0, Name = "Gran puerta", Wing = Wing.Center },
        new Room { Col = 3, Row = 0, Name = "Galería", Wing = Wing.East },
        new Room { Col = 4, Row = 0, Name = "Escalera N", Wing = Wing.Center },
        new Room { Col = 0, Row = 1, Name = "Taller", Wing = Wing.West },
        new Room { Col = 1, Row = 1, Name = "Corredor O", Wing = Wing.West },
        new Room { Col = 2, Row = 1, Name = "Atrio", Wing = Wing.Center },
        new Room { Col = 3, Row = 1, Name = "Corredor E", Wing = Wing.East },
        new Room { Col = 4, Row = 1, Name = "Sala TV", Wing = Wing.East },
        new Room { Col = 0, Row = 2, Name = "Patio tumba", Wing = Wing.Outdoor },
        new Room { Col = 1, Row = 2, Name = "Cocina", Wing = Wing.West },
        new Room { Col = 2, Row = 2, Name = "Vestíbulo", Wing = Wing.Center },
        new Room { Col = 3, Row = 2, Name = "Comedor", Wing = Wing.East },
        new Room { Col = 4, Row = 2, Name = "Biblioteca", Wing = Wing.East },
        new Room { Col = 0, Row = 3, Name = "Capilla", Wing = Wing.West },
        new Room { Col = 1, Row = 3, Name = "Cuarto cama", Wing = Wing.Center },
        new Room { Col = 2, Row = 3, Name = "Entrada", Wing = Wing.Center },
        new Room { Col = 3, Row = 3, Name = "Baño espejo", Wing = Wing.East },
        new Room { Col = 4, Row = 3, Name = "Despensa", Wing = Wing.Center },
    };

    // Pasos entre salas (huecos en la pared). Los que llevan puerta se crean aparte.
    private static readonly (string a, string b)[] Openings =
    {
        ("Invernadero", "Las puertas"), ("Corredor O", "Atrio"), ("Corredor E", "Sala TV"),
        ("Vestíbulo", "Comedor"), ("Cuarto cama", "Entrada"), ("Taller", "Patio tumba"),
        ("Patio tumba", "Capilla"), ("Las puertas", "Corredor O"), ("Corredor O", "Cocina"),
        ("Atrio", "Vestíbulo"), ("Vestíbulo", "Entrada"), ("Comedor", "Baño espejo"),
        ("Sala TV", "Biblioteca"), ("Biblioteca", "Despensa"),
        // Con puerta:
        ("Taller", "Corredor O"), ("Comedor", "Biblioteca"), ("Galería", "Corredor E"),
        ("Galería", "Escalera N"), ("Atrio", "Corredor E"), ("Gran puerta", "Atrio"),
    };

    private static readonly Dictionary<string, Room> roomsByName = new Dictionary<string, Room>();
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>();
    private static Transform levelRoot;
    private static Font font;

    [MenuItem("Oneiro/Construir boceto del nivel 1")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Boceto del nivel 1",
                "La escena Nivel1_Boceto ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        EnsureFolder("Assets", "Level1Blockout");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Items");
        materials.Clear();
        roomsByName.Clear();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateItems();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupEnvironment();
        levelRoot = new GameObject("Nivel 1 - Planta baja (boceto)").transform;

        foreach (Room room in Rooms)
        {
            roomsByName[room.Name] = room;
            BuildRoom(room);
        }
        BuildWalls();
        BuildDoorsAndContent();

        GameObject player = CreatePlayer(roomsByName["Entrada"].Center + new Vector3(0f, 1.05f, -1.5f));
        CreateMainCamera();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Boceto del nivel 1",
            "Listo. Se creó la escena Nivel1_Boceto con la planta baja.\n\nDale a Play para recorrerla. Empiezas en la Entrada.",
            "Vamos");
    }

    // ---------- Entorno ----------

    private static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.13f, 0.14f, 0.19f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.09f);

        Light moon = new GameObject("Luz ambiente").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
        moon.color = new Color(0.6f, 0.68f, 0.9f);
        moon.intensity = 0.15f;
    }

    private static void CreateMainCamera()
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        camera.nearClipPlane = 0.1f;
        go.AddComponent<AudioListener>();

        CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);

        Transform start = roomsByName["Entrada"].Root.Find("Camara");
        go.transform.SetPositionAndRotation(start.position, start.rotation);
    }

    private static GameObject CreatePlayer(Vector3 position)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = position;
        Object.DestroyImmediate(player.GetComponent<Collider>()); // El CharacterController ya es su collider
        player.GetComponent<Renderer>().sharedMaterial = GetMaterial("Jugador", new Color(0.1f, 0.1f, 0.12f));

        player.AddComponent<CharacterController>();
        player.AddComponent<PlayerMovement>();

        // "Nariz" para ver hacia dónde mira (controles tanque) y el corazón tenue
        Box("Frente", player.transform, position + new Vector3(0f, 0.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.25f),
            GetMaterial("Jugador frente", new Color(0.25f, 0.25f, 0.3f)), collider: false);
        Box("Corazón", player.transform, position + new Vector3(0f, 0.3f, 0.47f), Vector3.one * 0.14f,
            GetMaterial("Corazón", new Color(0.86f, 0.55f, 0.62f), emission: true), collider: false, type: PrimitiveType.Sphere);
        return player;
    }

    // ---------- Salas ----------

    private static void BuildRoom(Room room)
    {
        Vector3 c = room.Center;
        room.Root = new GameObject(room.Name).transform;
        room.Root.SetParent(levelRoot, false);
        room.Root.position = c;

        Box("Suelo", room.Root, c + new Vector3(0f, -0.1f, 0f), new Vector3(Cell, 0.2f, Cell), FloorMaterial(room.Wing));

        // Nombre en el suelo, para orientarse en el boceto
        GameObject label = new GameObject("Nombre");
        label.transform.SetParent(room.Root, false);
        label.transform.position = c + new Vector3(0f, 0.02f, -Cell / 2f + 0.9f);
        label.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        TextMesh text = label.AddComponent<TextMesh>();
        text.text = room.Name;
        text.font = font;
        text.fontSize = 48;
        text.characterSize = 0.1f;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 1f, 1f, 0.35f);
        label.GetComponent<MeshRenderer>().sharedMaterial = font.material;

        room.Light = new GameObject("Luz").AddComponent<Light>();
        room.Light.transform.SetParent(room.Root, false);
        room.Light.transform.position = c + new Vector3(0f, 2.9f, 0f);
        room.Light.type = LightType.Point;
        room.Light.range = 9f;
        room.Light.intensity = 1.2f;
        room.Light.color = LightColor(room.Wing);

        CreateRoomCamera(room);
    }

    // Cámara fija en una esquina alta, mirando hacia la esquina contraria.
    // La esquina cambia de sala en sala para variar los ángulos.
    private static void CreateRoomCamera(Room room)
    {
        int[] signX = { -1, 1, 1, -1 };
        int[] signZ = { -1, -1, 1, 1 };
        int corner = (room.Col + room.Row) % 4;
        Vector3 c = room.Center;

        GameObject camGo = new GameObject("Camara");
        camGo.transform.SetParent(room.Root, false);
        camGo.transform.position = c + new Vector3(signX[corner] * 3.3f, 3.1f, signZ[corner] * 3.3f);
        Vector3 target = c + new Vector3(-signX[corner] * 1f, 0.5f, -signZ[corner] * 1f);
        camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position);

        CinemachineVirtualCamera vcam = camGo.AddComponent<CinemachineVirtualCamera>();
        vcam.m_Lens.FieldOfView = 65f;
        vcam.m_Lens.NearClipPlane = 0.1f;
        vcam.Priority = room.Name == "Entrada" ? 10 : 0;

        // Zona que activa la cámara: un poco más grande que la sala, para que en
        // las puertas se solape con la vecina y el cambio sea limpio
        GameObject zoneGo = new GameObject("Zona de cámara");
        zoneGo.transform.SetParent(room.Root, false);
        zoneGo.transform.position = c + Vector3.up * 1.5f;
        BoxCollider zone = zoneGo.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = new Vector3(Cell + 0.6f, 3f, Cell + 0.6f);
        CameraZone cameraZone = zoneGo.AddComponent<CameraZone>();
        Set(cameraZone, "zoneCamera", vcam);
    }

    // ---------- Paredes ----------

    private static void BuildWalls()
    {
        Transform walls = new GameObject("Paredes").transform;
        walls.SetParent(levelRoot, false);
        Material wallMaterial = GetMaterial("Pared", new Color(0.33f, 0.35f, 0.42f));

        HashSet<string> openings = new HashSet<string>();
        foreach ((string a, string b) in Openings) openings.Add(EdgeKey(roomsByName[a], roomsByName[b]));

        int cols = 5;
        // Paredes norte-sur (separan columnas), incluidas las exteriores
        for (int col = -1; col < cols; col++)
        {
            for (int row = 0; row < Rows; row++)
            {
                Room left = Find(col, row);
                Room right = Find(col + 1, row);
                bool hasDoor = left != null && right != null && openings.Contains(EdgeKey(left, right));
                Vector3 center = new Vector3(col * Cell + Cell / 2f, 0f, (Rows - 1 - row) * Cell);
                BuildWall(walls, center, alongZ: true, hasDoor, wallMaterial);
            }
        }

        // Paredes este-oeste (separan filas)
        for (int row = -1; row < Rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                Room top = Find(col, row);
                Room bottom = Find(col, row + 1);
                bool hasDoor = top != null && bottom != null && openings.Contains(EdgeKey(top, bottom));
                Vector3 center = new Vector3(col * Cell, 0f, (Rows - 1 - row) * Cell - Cell / 2f);
                BuildWall(walls, center, alongZ: false, hasDoor, wallMaterial);
            }
        }
    }

    private static void BuildWall(Transform parent, Vector3 center, bool alongZ, bool hasDoor, Material material)
    {
        Vector3 along = alongZ ? Vector3.forward : Vector3.right;

        if (!hasDoor)
        {
            Box("Pared", parent, center + Vector3.up * WallHeight / 2f,
                WallScale(alongZ, Cell + WallThickness, WallHeight), material);
            return;
        }

        // Dos tramos a los lados del hueco y un dintel encima
        float segment = (Cell - DoorWidth) / 2f + WallThickness / 2f;
        float offset = DoorWidth / 2f + segment / 2f;
        Box("Pared", parent, center + along * offset + Vector3.up * WallHeight / 2f, WallScale(alongZ, segment, WallHeight), material);
        Box("Pared", parent, center - along * offset + Vector3.up * WallHeight / 2f, WallScale(alongZ, segment, WallHeight), material);
        float lintel = WallHeight - DoorHeight;
        Box("Dintel", parent, center + Vector3.up * (DoorHeight + lintel / 2f), WallScale(alongZ, DoorWidth, lintel), material);
    }

    private static Vector3 WallScale(bool alongZ, float length, float height)
    {
        return alongZ ? new Vector3(WallThickness, height, length) : new Vector3(length, height, WallThickness);
    }

    private static Room Find(int col, int row)
    {
        foreach (Room room in Rooms)
        {
            if (room.Col == col && room.Row == row) return room;
        }
        return null;
    }

    private static string EdgeKey(Room a, Room b)
    {
        return string.CompareOrdinal(a.Name, b.Name) < 0 ? $"{a.Name}|{b.Name}" : $"{b.Name}|{a.Name}";
    }

    // Centro del hueco entre dos salas vecinas, y la rotación de una puerta en él
    private static void EdgeTransform(Room a, Room b, out Vector3 position, out Quaternion rotation)
    {
        position = (a.Center + b.Center) / 2f;
        rotation = a.Row == b.Row ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
    }

    // ---------- Puertas y contenido ----------

    private static void BuildDoorsAndContent()
    {
        // Puertas con llave
        KeyDoor("Taller", "Corredor O", "LlaveOjo", "Una cerradura con un ojo grabado.");
        KeyDoor("Comedor", "Biblioteca", "LlaveBoca", "Una cerradura con forma de boca cerrada.");
        KeyDoor("Galería", "Corredor E", "LlaveMano", "Una cerradura con una mano abierta.");
        KeyDoor("Galería", "Escalera N", "Recuerdo", "Junto a la puerta hay un marco vacío. Le falta una foto.");

        // Atajo: atrancado desde el corredor este; solo se abre desde ese lado
        LockedDoor shortcut = CreateDoor("Atrio", "Corredor E", "Puerta atrancada");
        Set(shortcut, "requiresItem", false);
        Set(shortcut, "hasPuzzle", false);
        Set(shortcut, "openOnlyFromFront", true);
        Set(shortcut, "blockedMessage", "Está atrancada desde el otro lado.");
        Set(shortcut, "promptLabel", "Abrir");

        // Gran puerta: se abre al poner las dos rosas en la estatua
        GameObject greatDoor = Blocker("Atrio", "Gran puerta", "Gran puerta (sellada)",
            "Una puerta enorme, sellada. La estatua del atrio tiene las manos vacías.");

        // El paso al invernadero aparece al esperar en el pasillo de las puertas
        GameObject greenhouseDoor = Blocker("Las puertas", "Invernadero", "Puerta del invernadero (cerrada)",
            "No se abre. Desde el otro lado llega olor a tierra mojada.");

        BuildWestWing(greenhouseDoor);
        BuildCenter(greatDoor);
        BuildEastWing();
    }

    private static void BuildCenter(GameObject greatDoor)
    {
        Room entrance = roomsByName["Entrada"];
        Examine("Puerta de entrada", entrance, new Vector3(0f, 0f, -3.4f), new Vector3(1.6f, 2.6f, 0.15f),
            new Color(0.25f, 0.2f, 0.18f), "Examinar", "La puerta por la que entraste ya no está. Solo hay pared.");

        Room bedroom = roomsByName["Cuarto cama"];
        Examine("Cama", bedroom, new Vector3(-2f, 0f, 1.5f), new Vector3(1.4f, 0.5f, 2.2f),
            new Color(0.75f, 0.75f, 0.8f), "Dormir", "Te acuestas un momento y la pantalla dice: soñar. (El guardado aún no existe.)");

        Room hall = roomsByName["Vestíbulo"];
        Examine("Plano de la casa", hall, new Vector3(2.5f, 0f, 2.5f), new Vector3(0.6f, 1.1f, 0.4f),
            new Color(0.5f, 0.42f, 0.32f), "Leer", "Un plano de la casa dibujado a crayón. Alguien tachó una habitación del piso de arriba.");

        // La estatua de las dos manos
        Room atrium = roomsByName["Atrio"];
        GameObject statue = InteractRoot("Estatua", atrium, new Vector3(0f, 0f, 0.5f), 1.8f);
        Box("Pedestal", statue.transform, statue.transform.position + Vector3.up * 0.4f, new Vector3(1.4f, 0.8f, 1.4f),
            GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)));
        Box("Figura", statue.transform, statue.transform.position + Vector3.up * 1.7f, new Vector3(0.6f, 0.9f, 0.6f),
            GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)), type: PrimitiveType.Capsule);
        Box("Mano izquierda", statue.transform, statue.transform.position + new Vector3(-0.5f, 1.6f, -0.3f), new Vector3(0.25f, 0.08f, 0.3f),
            GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)), collider: false);
        Box("Mano derecha", statue.transform, statue.transform.position + new Vector3(0.5f, 1.6f, -0.3f), new Vector3(0.25f, 0.08f, 0.3f),
            GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)), collider: false);

        ItemReceiver receiver = statue.AddComponent<ItemReceiver>();
        Set(receiver, "promptLabel", "Examinar estatua");
        SetArray(receiver, "requiredItems", new Object[] { items["RosaRoja"], items["RosaAzul"] });
        Set(receiver, "consumeItems", true);
        Set(receiver, "lockedMessage", "En una mano, lo que amaste. En la otra, lo que perdiste. Nadie despierta con las manos vacías.");
        Set(receiver, "completedMessage", "Las manos de la estatua se cierran. Al norte, algo enorme se abre.");
        AddSetActiveListener(receiver, "onCompleted", greatDoor, false);

        Room great = roomsByName["Gran puerta"];
        Examine("Más allá", great, new Vector3(0f, 0f, 3.2f), new Vector3(2.5f, 2.8f, 0.2f),
            new Color(0.6f, 0.68f, 0.9f), "Mirar", "Más allá: el campo de rosas, la niebla y la iglesia. (Fin del boceto.)");

        Room pantry = roomsByName["Despensa"];
        Examine("Cama de la despensa", pantry, new Vector3(2.2f, 0f, -1.5f), new Vector3(1.2f, 0.5f, 2.2f),
            new Color(0.75f, 0.75f, 0.8f), "Dormir", "Otro lugar seguro. (El guardado aún no existe.)");
        Examine("Trampilla", pantry, new Vector3(-2.5f, 0f, 2.5f), new Vector3(1f, 0.05f, 1f),
            new Color(0.25f, 0.2f, 0.18f), "Examinar", "Una trampilla atrancada desde abajo. Lleva al túnel del sótano. (Sótano sin construir.)");

        Room upstairs = roomsByName["Escalera N"];
        Examine("Escalera", upstairs, new Vector3(2.5f, 0f, 0f), new Vector3(2f, 1.5f, 4f),
            new Color(0.4f, 0.35f, 0.3f), "Subir", "La planta alta aún no está construida. Arriba esperan el dormitorio del reflejo y el cuarto de la niña.");
        Pickup("Rosa roja", upstairs, new Vector3(-1.5f, 0f, 0f), "RosaRoja", new Color(0.8f, 0.15f, 0.22f), PrimitiveType.Sphere);
    }

    private static void BuildWestWing(GameObject greenhouseDoor)
    {
        Room corridor = roomsByName["Corredor O"];
        CreateEnemy("Rosa negra", corridor, new Vector3(2.5f, 0f, 2.5f), visibleOnlyWhileFocusing: false, detectionRange: 6f);

        Room kitchen = roomsByName["Cocina"];
        Box("Mesada", kitchen.Root, kitchen.Center + new Vector3(-2.8f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 5f),
            GetMaterial("Madera", new Color(0.4f, 0.3f, 0.24f)));
        Pickup("Llave del ojo", kitchen, new Vector3(-2.8f, 0.9f, 1f), "LlaveOjo", new Color(0.85f, 0.7f, 0.35f), PrimitiveType.Cube);

        Room workshop = roomsByName["Taller"];
        Pickup("Pala", workshop, new Vector3(-2f, 0f, 2f), "Pala", new Color(0.5f, 0.5f, 0.55f), PrimitiveType.Cube);

        // La tumba: cavar con la pala revela la llave de la boca
        Room yard = roomsByName["Patio tumba"];
        GameObject mouthKey = Pickup("Llave de la boca", yard, new Vector3(0f, 0f, -1.2f), "LlaveBoca",
            new Color(0.85f, 0.7f, 0.35f), PrimitiveType.Cube);
        mouthKey.SetActive(false);

        GameObject grave = InteractRoot("Tumba sin nombre", yard, new Vector3(0f, 0f, 0.5f), 1.8f);
        Box("Lápida", grave.transform, grave.transform.position + new Vector3(0f, 0.6f, 0.8f), new Vector3(1f, 1.2f, 0.2f),
            GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)));
        Box("Tierra", grave.transform, grave.transform.position + new Vector3(0f, 0.1f, -0.2f), new Vector3(1.1f, 0.2f, 1.8f),
            GetMaterial("Tierra", new Color(0.2f, 0.15f, 0.12f)));
        ItemReceiver graveReceiver = grave.AddComponent<ItemReceiver>();
        Set(graveReceiver, "promptLabel", "Examinar tumba");
        SetArray(graveReceiver, "requiredItems", new Object[] { items["Pala"] });
        Set(graveReceiver, "consumeItems", false);
        Set(graveReceiver, "lockedMessage", "Una tumba sin nombre: alguien lo raspó de la lápida. La tierra está blanda. Necesitarías algo para cavar.");
        Set(graveReceiver, "completedMessage", "Cavas hasta que la pala choca con algo metálico.");
        AddSetActiveListener(graveReceiver, "onCompleted", mouthKey, true);

        Examine("Nota", yard, new Vector3(2.8f, 0f, 2.8f), new Vector3(0.4f, 0.8f, 0.4f), new Color(0.9f, 0.88f, 0.82f), "Leer",
            "\"Dicen que el duelo tiene cinco estaciones. Yo las pasé todas, en orden, frente a su tumba.\"");

        Room chapel = roomsByName["Capilla"];
        Examine("Escalera al sótano", chapel, new Vector3(0f, 0f, -2.5f), new Vector3(2f, 0.1f, 2f), new Color(0.12f, 0.12f, 0.15f),
            "Bajar", "Los escalones bajan hasta el agua. (El sótano aún no está construido.)");

        // El pasillo de las puertas: esperar a oscuras abre el invernadero
        Room doorsHall = roomsByName["Las puertas"];
        Vector3 c = doorsHall.Center;
        Vector3[] fakeDoors = { new Vector3(-2.5f, 0f, 3.75f), new Vector3(0f, 0f, 3.75f), new Vector3(2.5f, 0f, 3.75f) };
        foreach (Vector3 offset in fakeDoors)
        {
            Examine("Puerta", doorsHall, offset, new Vector3(1.2f, 2.4f, 0.15f), new Color(0.3f, 0.24f, 0.2f),
                "Abrir", "La abres... y del otro lado está este mismo pasillo.");
        }
        Examine("Nota de las puertas", doorsHall, new Vector3(3f, 0f, -2.5f), new Vector3(0.4f, 0.8f, 0.4f),
            new Color(0.9f, 0.88f, 0.82f), "Leer", "\"No importa por dónde entres. Importa cuánto te atreves a quedarte.\"");

        GameObject waitZone = new GameObject("Zona de espera");
        waitZone.transform.SetParent(doorsHall.Root, false);
        waitZone.transform.position = c + Vector3.up * 1.5f;
        BoxCollider waitCollider = waitZone.AddComponent<BoxCollider>();
        waitCollider.isTrigger = true;
        waitCollider.size = new Vector3(Cell - 1f, 3f, Cell - 1f);
        WaitToOpen wait = waitZone.AddComponent<WaitToOpen>();
        Set(wait, "requiredSeconds", 20f);
        Set(wait, "blocker", greenhouseDoor);
        SetArray(wait, "lights", new Object[] { doorsHall.Light });

        // Invernadero: el altar de las cinco estaciones da la rosa azul
        Room greenhouse = roomsByName["Invernadero"];
        GameObject altar = Box("Altar de las estaciones", greenhouse.Root, greenhouse.Center + new Vector3(0f, 0.45f, 0.5f),
            new Vector3(1.4f, 0.9f, 0.9f), GetMaterial("Piedra", new Color(0.55f, 0.56f, 0.6f)));
        SeasonsAltar seasons = altar.AddComponent<SeasonsAltar>();
        Set(seasons, "roseItem", items["RosaAzul"]);
        Set(seasons, "promptLabel", "Examinar altar");
    }

    private static void BuildEastWing()
    {
        Room tvRoom = roomsByName["Sala TV"];
        GameObject tv = Box("Televisor", tvRoom.Root, tvRoom.Center + new Vector3(0f, 0.55f, 2.8f), new Vector3(1.2f, 0.9f, 0.7f),
            GetMaterial("Televisor", new Color(0.15f, 0.15f, 0.17f)));
        Box("Pantalla", tv.transform, tv.transform.position + new Vector3(0f, 0.05f, -0.36f), new Vector3(0.9f, 0.6f, 0.02f),
            GetMaterial("Pantalla", new Color(0.6f, 0.7f, 0.9f), emission: true), collider: false);
        PlatformerCabinet cabinet = tv.AddComponent<PlatformerCabinet>();
        Set(cabinet, "reward", items["Recuerdo"]);
        Set(cabinet, "promptLabel", "Encender la tele");

        Room library = roomsByName["Biblioteca"];
        for (int i = 0; i < 3; i++)
        {
            Box("Estantería", library.Root, library.Center + new Vector3(3.3f, 1.2f, -2.5f + i * 2.5f), new Vector3(0.6f, 2.4f, 2f),
                GetMaterial("Madera", new Color(0.4f, 0.3f, 0.24f)));
        }
        Pickup("Llave de la mano", library, new Vector3(-1.5f, 0f, 1.5f), "LlaveMano", new Color(0.85f, 0.7f, 0.35f), PrimitiveType.Cube);

        Room dining = roomsByName["Comedor"];
        Examine("Mesa", dining, Vector3.zero, new Vector3(3f, 0.8f, 1.4f), new Color(0.4f, 0.3f, 0.24f),
            "Examinar", "Una mesa puesta para tres. Uno de los platos está lleno de pétalos.");

        Room bathroom = roomsByName["Baño espejo"];
        Examine("Espejo", bathroom, new Vector3(0f, 0.8f, 3.75f), new Vector3(1.2f, 1.4f, 0.08f), new Color(0.7f, 0.75f, 0.8f),
            "Mirar", "Por dos segundos, el reflejo muestra un laboratorio: tubos, cables y un número, 1.3.q. Luego, solo tú.");

        Room gallery = roomsByName["Galería"];
        float[] portraitX = { -2.5f, 0f, 2.5f };
        foreach (float x in portraitX)
        {
            Examine("Retrato", gallery, new Vector3(x, 1.2f, 3.75f), new Vector3(1f, 1.3f, 0.08f), new Color(0.35f, 0.3f, 0.32f),
                "Mirar", "Un retrato de familia. Donde deberían estar los rostros, la pintura está raspada.");
        }

        Room eastCorridor = roomsByName["Corredor E"];
        CreateEnemy("Remanente", eastCorridor, new Vector3(-2.5f, 0f, -2.5f), visibleOnlyWhileFocusing: true, detectionRange: 8f);
    }

    // ---------- Piezas reutilizables ----------

    private static void KeyDoor(string roomA, string roomB, string itemKey, string message)
    {
        LockedDoor door = CreateDoor(roomA, roomB, $"Puerta ({items[itemKey].displayName})");
        Set(door, "requiresItem", true);
        Set(door, "requiredItem", items[itemKey]);
        Set(door, "consumeItem", true);
        Set(door, "hasPuzzle", false);
        Set(door, "lockedMessage", message);
        Set(door, "promptLabel", "Abrir");
    }

    private static LockedDoor CreateDoor(string roomA, string roomB, string name)
    {
        EdgeTransform(roomsByName[roomA], roomsByName[roomB], out Vector3 position, out Quaternion rotation);
        GameObject door = Box(name, levelRoot, position + Vector3.up * DoorHeight / 2f,
            new Vector3(DoorWidth, DoorHeight, 0.2f), GetMaterial("Puerta", new Color(0.3f, 0.22f, 0.18f)));
        door.transform.rotation = rotation;
        return door.AddComponent<LockedDoor>();
    }

    // Puerta que no se abre con interacción: la quita otro evento (estatua, espera)
    private static GameObject Blocker(string roomA, string roomB, string name, string message)
    {
        EdgeTransform(roomsByName[roomA], roomsByName[roomB], out Vector3 position, out Quaternion rotation);
        GameObject root = new GameObject(name);
        root.transform.SetParent(levelRoot, false);
        root.transform.SetPositionAndRotation(position, rotation);

        GameObject door = Box("Puerta", root.transform, position + Vector3.up * DoorHeight / 2f,
            new Vector3(DoorWidth, DoorHeight, 0.2f), GetMaterial("Puerta sellada", new Color(0.22f, 0.2f, 0.24f)));
        door.transform.rotation = rotation;

        SphereCollider zone = root.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 1.6f;
        zone.center = Vector3.up;
        InteractableObject examine = root.AddComponent<InteractableObject>();
        Set(examine, "promptLabel", "Examinar");
        Set(examine, "examineMessage", message);
        return root;
    }

    // Objeto vacío con zona de interacción, para montar encima piezas visibles
    private static GameObject InteractRoot(string name, Room room, Vector3 offset, float radius)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(room.Root, false);
        root.transform.position = room.Center + offset;
        SphereCollider zone = root.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = radius;
        zone.center = Vector3.up;
        return root;
    }

    private static void Examine(string name, Room room, Vector3 offset, Vector3 size, Color color, string prompt, string message)
    {
        GameObject root = InteractRoot(name, room, offset, 1.5f);
        Box("Forma", root.transform, root.transform.position + Vector3.up * size.y / 2f, size, GetMaterial(name, color));
        InteractableObject examine = root.AddComponent<InteractableObject>();
        Set(examine, "promptLabel", prompt);
        Set(examine, "examineMessage", message);
    }

    private static GameObject Pickup(string name, Room room, Vector3 offset, string itemKey, Color color, PrimitiveType shape)
    {
        // Pedestal (queda en su sitio) y el objeto encima
        Vector3 basePosition = room.Center + offset;
        if (offset.y <= 0f)
        {
            Box("Soporte", room.Root, basePosition + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 0.5f),
                GetMaterial("Soporte", new Color(0.3f, 0.3f, 0.34f)));
            basePosition += Vector3.up * 0.8f;
        }

        GameObject root = new GameObject(name);
        root.transform.SetParent(room.Root, false);
        root.transform.position = basePosition;
        Vector3 size = shape == PrimitiveType.Sphere ? Vector3.one * 0.25f : new Vector3(0.35f, 0.08f, 0.15f);
        if (itemKey == "Pala") size = new Vector3(0.12f, 0.08f, 0.8f);
        Box("Forma", root.transform, basePosition + Vector3.up * 0.15f, size, GetMaterial(name, color), collider: false, type: shape);

        SphereCollider zone = root.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 1.2f;
        PickupItem pickup = root.AddComponent<PickupItem>();
        Set(pickup, "item", items[itemKey]);
        Set(pickup, "promptLabel", "Recoger");
        return root;
    }

    private static void CreateEnemy(string name, Room room, Vector3 offset, bool visibleOnlyWhileFocusing, float detectionRange)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = name;
        enemy.transform.SetParent(room.Root, false);
        enemy.transform.position = room.Center + offset + Vector3.up * 1.05f;
        enemy.GetComponent<Renderer>().sharedMaterial = GetMaterial(name, new Color(0.08f, 0.05f, 0.09f));
        Enemy component = enemy.AddComponent<Enemy>();
        Set(component, "onlyVisibleWhileFocusing", visibleOnlyWhileFocusing);
        Set(component, "detectionRange", detectionRange);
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

    // ---------- Objetos (ItemData) ----------

    private static void CreateItems()
    {
        items.Clear();
        CreateItem("LlaveOjo", "Llave del ojo", "Una llave fría con un ojo grabado. Parece que te mira.");
        CreateItem("Pala", "Pala", "Una pala pequeña de jardín. Tiene tierra seca en el borde.");
        CreateItem("LlaveBoca", "Llave de la boca", "Estaba enterrada. Tiene una boca grabada, cerrada, como si guardara un nombre.");
        CreateItem("LlaveMano", "Llave de la mano", "Una llave con una mano abierta grabada. Está tibia.");
        CreateItem("Recuerdo", "Recuerdo",
            "Una foto vieja, desenfocada. Alguien sonríe junto a una tele encendida. No recuerdas haberla vivido, pero duele igual.");
        CreateItem("RosaAzul", "Rosa azul", "Florece solo para quien acepta lo que perdió.");
        CreateItem("RosaRoja", "Rosa roja", "Late despacio, como un corazón pequeño. (De prueba: en el juego final está en la planta alta.)");
    }

    private static void CreateItem(string key, string displayName, string description)
    {
        string path = $"{RootFolder}/Items/{key}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }
        item.displayName = displayName;
        item.description = description;
        EditorUtility.SetDirty(item);
        items[key] = item;
    }

    // ---------- Materiales ----------

    private static Material FloorMaterial(Wing wing)
    {
        switch (wing)
        {
            case Wing.West: return GetMaterial("Suelo oeste", new Color(0.22f, 0.26f, 0.34f));
            case Wing.East: return GetMaterial("Suelo este", new Color(0.34f, 0.25f, 0.29f));
            case Wing.Outdoor: return GetMaterial("Suelo patio", new Color(0.18f, 0.24f, 0.2f));
            default: return GetMaterial("Suelo centro", new Color(0.28f, 0.28f, 0.31f));
        }
    }

    private static Color LightColor(Wing wing)
    {
        switch (wing)
        {
            case Wing.West: return new Color(0.6f, 0.7f, 1f);
            case Wing.East: return new Color(1f, 0.72f, 0.8f);
            case Wing.Outdoor: return new Color(0.65f, 0.75f, 0.85f);
            default: return new Color(0.85f, 0.85f, 0.9f);
        }
    }

    private static Material GetMaterial(string name, Color color, bool emission = false)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;

        string path = $"{RootFolder}/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }

    // ---------- Utilidades del editor ----------

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }

    private static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Asigna un campo serializado (aunque sea privado) como si se hiciera en el Inspector
    private static void Set(Object target, string property, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"{target.GetType().Name} no tiene el campo \"{property}\"");
            return;
        }

        switch (value)
        {
            case bool b: p.boolValue = b; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case string s: p.stringValue = s; break;
            case Object o: p.objectReferenceValue = o; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string property, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Añade al evento (por ejemplo On Completed) una llamada a GameObject.SetActive
    private static void AddSetActiveListener(Component component, string eventField, GameObject target, bool active)
    {
        FieldInfo field = component.GetType().GetField(eventField, BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEvent unityEvent = (UnityEvent)field.GetValue(component);
        if (unityEvent == null)
        {
            unityEvent = new UnityEvent();
            field.SetValue(component, unityEvent);
        }
        UnityEventTools.AddBoolPersistentListener(unityEvent, target.SetActive, active);
        EditorUtility.SetDirty(component);
    }
}

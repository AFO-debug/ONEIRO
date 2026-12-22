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
using static DreamBuildKit;

// Construye "la plaza del ojo", el espacio central del nivel 1, basada en el boceto:
// la casa con la puerta rosa, el damero lila, la fuente con la estatua encapuchada,
// el arco, las ruinas flotando en la niebla, el ojo gigante en el cielo y el marco
// dorado que es un portal: a través de él se ve el campo de rosas con la iglesia
// muy a lo lejos, y acercarte hasta él te lleva al camino del laberinto.
// También es la prueba del protagonista casi invisible: hay 4 latidos para recoger
// y la estatua, con los cuatro, te da el corazón.
// Menú: Oneiro > Construir plaza del ojo. Crea Assets/Scenes/PlazaDelOjo.unity.
public static class EyePlazaBuilder
{
    public const string ScenePath = "Assets/Scenes/PlazaDelOjo.unity";
    public const string ArrivalFromPath = "Llegada desde el camino";

    internal static readonly Vector3 FountainCenter = new Vector3(4f, 0f, 1f);
    private static readonly Vector3 FramePosition = new Vector3(10.5f, 0f, -2f);
    private static readonly Vector3 DestinationOrigin = new Vector3(0f, -400f, 0f);
    private const float FrameYaw = 57.5f;

    [MenuItem("Oneiro/Construir plaza del ojo")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Plaza del ojo",
                "La escena PlazaDelOjo ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Begin("Assets/PlazaDelOjo", "Plaza del ojo", 21);

        Environment(0.018f);
        BuildPlaza();
        BuildHouse();
        BuildArchAndField();
        BuildFountain(out GameObject heartPickup);
        BuildFrame();
        BuildSky();
        Petals("Pétalos", 140, () =>
        {
            Vector3 p = new Vector3(Range(-9f, 11f), 0.02f, Range(-11f, 9f));
            return Vector3.Distance(new Vector3(p.x, 0f, p.z), FountainCenter) < 5.4f ? (Vector3?)null : p;
        });
        BuildBeats(heartPickup);

        GameObject player = Player(new Vector3(-2f, 1.05f, -7f), 40f, 4f);
        BuildCameras();

        SceneIntroMessage intro = Root.gameObject.AddComponent<SceneIntroMessage>();
        SetString(intro, "message", "Casi no existes. Muévete, enfoca (F) y busca los cuatro latidos.");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Plaza del ojo",
            "Listo. Se creó la escena PlazaDelOjo.\n\nCasi no existes: busca los cuatro latidos y llévalos a la estatua.\n" +
            "El marco dorado lleva al camino del laberinto (genéralo con Oneiro > Construir camino al laberinto).", "Vamos");
    }

    public static void AddToBuild(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- La plaza flotando en la niebla ----------

    internal static void BuildPlaza()
    {
        Box("Plaza", Root, new Vector3(1f, -0.25f, -1f), new Vector3(22f, 0.5f, 22f), Mat("Damero", Color.white, CheckerTexture(), 3.7f));

        // La roca bajo la plaza, que se pierde en la niebla
        Material rock = Mat("Roca", new Color(0.55f, 0.5f, 0.6f), StoneTexture("Piedra", LavenderStone), 4f);
        Box("Roca", Root, new Vector3(1f, -2.6f, -1f), new Vector3(21f, 4.2f, 21f), rock, collider: false);
        Shape("Raíz de roca", Root, Frustum(8, 1.5f, 11f, 6f), new Vector3(1f, -10.5f, -1f), Quaternion.identity, Vector3.one, rock);

        // Piedras rotas en el borde que da al vacío
        for (int i = 0; i < 14; i++)
        {
            bool rightEdge = i % 2 == 0;
            Vector3 position = rightEdge
                ? new Vector3(12f, Range(-0.2f, 0.4f), Range(-12f, 9f))
                : new Vector3(Range(-1f, 12f), Range(-0.2f, 0.4f), 10f);
            Box("Piedra rota", Root, position, new Vector3(Range(0.6f, 1.4f), Range(0.3f, 0.9f), Range(0.6f, 1.4f)), rock)
                .transform.rotation = Quaternion.Euler(Range(-15f, 15f), Range(0f, 90f), Range(-15f, 15f));
        }

        // El borde del sueño: no se puede caer de la plaza
        Transform edges = Group("Bordes");
        InvisibleWall(edges, new Vector2(-10f, -12.3f), new Vector2(12f, -12.3f));
        InvisibleWall(edges, new Vector2(12.3f, -12f), new Vector2(12.3f, 10f));
        InvisibleWall(edges, new Vector2(-10f, 10.3f), new Vector2(12f, 10.3f));
        InvisibleWall(edges, new Vector2(-10.3f, -12f), new Vector2(-10.3f, 10f));
    }

    // ---------- La casa: puerta rosa, farol, cuadro, escalera, balcón y banco ----------

    internal static void BuildHouse()
    {
        Transform house = Group("Casa de las rosas");
        Material stone = StoneMat();
        Material wood = Mat("Madera", Color.white, WoodTexture(), 1f);
        Material gold = GoldMat();

        Box("Muro", house, new Vector3(-13.5f, 4.5f, -3f), new Vector3(7f, 9f, 18f), stone);

        // Puerta rosa con una rosa roja en el picaporte
        Box("Puerta", house, new Vector3(-9.92f, 1.4f, -8f), new Vector3(0.12f, 2.8f, 1.6f), Mat("Puerta rosa", new Color(0.9f, 0.68f, 0.74f)));
        Shape("Rosa del picaporte", house, RoseMesh(), new Vector3(-9.78f, 1.3f, -7.45f), Quaternion.Euler(0f, 0f, 90f), Vector3.one * 0.35f, Mat("Rosa roja", RoseRed));

        // Farol con luz cálida
        Box("Farol", house, new Vector3(-9.72f, 2.55f, -6.5f), new Vector3(0.28f, 0.42f, 0.28f),
            Mat("Farol", new Color(1f, 0.82f, 0.55f), emission: true), collider: false);
        Box("Soporte del farol", house, new Vector3(-9.85f, 2.85f, -6.5f), new Vector3(0.3f, 0.06f, 0.06f), gold, collider: false);
        PointLight("Luz del farol", house, new Vector3(-9.3f, 2.55f, -6.5f), new Color(1f, 0.78f, 0.55f), 1.6f, 5f);

        // Cuadro de un cielo con nubes
        Box("Marco del cuadro", house, new Vector3(-9.94f, 3.2f, -5.2f), new Vector3(0.08f, 1.5f, 2f), gold, collider: false);
        Box("Cielo del cuadro", house, new Vector3(-9.88f, 3.2f, -5.2f), new Vector3(0.02f, 1.2f, 1.7f),
            Mat("Cielo pintado", new Color(0.62f, 0.76f, 0.95f), emission: true), collider: false);

        // Ventanas del segundo piso
        foreach (float z in new[] { -9.5f, -6f })
        {
            Box("Ventana", house, new Vector3(-9.95f, 6.6f, z), new Vector3(0.1f, 1.6f, 1.1f), Mat("Ventana oscura", new Color(0.22f, 0.24f, 0.32f)), collider: false);
        }

        // Escalera exterior que sube hacia el balcón
        for (int i = 0; i < 9; i++)
        {
            float height = (i + 1) * 0.5f;
            Box("Escalón", house, new Vector3(-8.4f, height / 2f, -3f + i * 0.55f), new Vector3(1.4f, height, 0.55f), stone);
        }
        Box("Balcón", house, new Vector3(-8.8f, 4.62f, 4f), new Vector3(2.4f, 0.25f, 4f), stone);
        for (float z = 2.2f; z <= 5.8f; z += 0.45f)
        {
            Shape("Balaustre", house, Frustum(6, 0.07f, 0.05f, 0.8f), new Vector3(-7.7f, 4.75f, z), Quaternion.identity, Vector3.one, stone);
        }
        Box("Baranda", house, new Vector3(-7.7f, 5.6f, 4f), new Vector3(0.16f, 0.12f, 4f), stone);

        // Banco de madera contra la pared
        Box("Asiento", house, new Vector3(-9.45f, 0.45f, -4.6f), new Vector3(0.6f, 0.1f, 1.8f), wood);
        Box("Respaldo", house, new Vector3(-9.72f, 0.8f, -4.6f), new Vector3(0.08f, 0.5f, 1.8f), wood, collider: false);
        foreach (float z in new[] { -5.3f, -3.9f })
        {
            Box("Pata", house, new Vector3(-9.45f, 0.2f, z), new Vector3(0.5f, 0.4f, 0.08f), wood, collider: false);
        }

        // Rosales junto a la entrada
        for (int i = 0; i < 14; i++)
        {
            Bush(house, new Vector3(Range(-9.6f, -5f), 0f, Range(-12f, -9.6f)), i % 3 == 0 ? RoseLilac : RosePink);
        }
    }

    // ---------- El arco al fondo, por el que se ve el campo de rosas ----------

    internal static void BuildArchAndField()
    {
        Transform arch = Group("Arco");
        Material stone = StoneMat();
        Box("Columna", arch, new Vector3(-6.6f, 2.1f, 9.5f), new Vector3(0.8f, 4.2f, 0.8f), stone);
        Box("Columna", arch, new Vector3(-3.4f, 2.1f, 9.5f), new Vector3(0.8f, 4.2f, 0.8f), stone);
        Box("Dintel", arch, new Vector3(-5f, 4.6f, 9.5f), new Vector3(4f, 0.8f, 0.8f), stone);
        Box("Muro roto", arch, new Vector3(-1.4f, 1.3f, 9.6f), new Vector3(2.2f, 2.6f, 0.7f), stone, rotation: Quaternion.Euler(0f, 0f, -6f));

        // Un campo de rosas más allá del arco, sobre la niebla
        Transform field = Group("Campo de rosas (tras el arco)");
        Box("Suelo del campo", field, new Vector3(-5f, -0.45f, 28f), new Vector3(16f, 0.3f, 34f), RoseFieldMat(6f), collider: false);
        for (int i = 0; i < 120; i++)
        {
            Vector3 position = new Vector3(Range(-12f, 2f), -0.3f, Range(12f, 32f));
            Shape("Rosa", field, RoseMesh(), position, Quaternion.Euler(0f, Range(0f, 360f), 0f), Vector3.one * Range(0.5f, 0.8f),
                RoseMaterial(i % 4 == 0 ? RosePink : RoseRed));
        }
    }

    // ---------- La fuente y la estatua encapuchada ----------

    internal static void BuildFountain(out GameObject heartPickup)
    {
        Transform fountain = Group("Fuente");
        fountain.position = FountainCenter;
        Material paleStone = PaleStoneMat();
        Material darkStone = Mat("Piedra oscura", new Color(0.5f, 0.48f, 0.56f));
        Vector3 c = FountainCenter;
        Quaternion octagon = Quaternion.Euler(0f, 22.5f, 0f);

        // Dos escalones octogonales y el muro del estanque
        Shape("Escalón 1", fountain, Frustum(8, 5.2f, 5.2f, 0.3f), c, octagon, Vector3.one, paleStone, collider: true);
        Shape("Escalón 2", fountain, Frustum(8, 4.6f, 4.6f, 0.3f), c + Vector3.up * 0.3f, octagon, Vector3.one, paleStone, collider: true);
        Shape("Fondo del estanque", fountain, Frustum(8, 3.7f, 3.7f, 0.15f), c + Vector3.up * 0.6f, octagon, Vector3.one, darkStone, collider: true);
        float side = 2f * 4f * Mathf.Tan(22.5f * Mathf.Deg2Rad);
        for (int k = 0; k < 8; k++)
        {
            Quaternion facing = Quaternion.Euler(0f, k * 45f, 0f);
            Box("Muro del estanque", fountain, c + facing * Vector3.forward * 3.8f + Vector3.up * 0.9f, new Vector3(side + 0.4f, 0.6f, 0.4f), paleStone, rotation: facing);
        }
        Shape("Agua", fountain, Frustum(8, 3.65f, 3.65f, 0.05f), c + Vector3.up * 1.0f, octagon, Vector3.one,
            Mat("Agua", new Color(0.5f, 0.62f, 0.85f), smoothness: 0.95f));

        // Pedestal cubierto de rosas
        Shape("Pedestal", fountain, Frustum(8, 1.1f, 0.95f, 0.8f), c + Vector3.up * 1.0f, Quaternion.identity, Vector3.one, paleStone);
        for (int i = 0; i < 18; i++)
        {
            float angle = i * 20f + Range(-6f, 6f);
            Vector3 position = c + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Range(0.75f, 1.05f) + Vector3.up * Range(1.7f, 2.1f);
            Shape("Rosa", fountain, RoseMesh(), position, Quaternion.Euler(Range(-20f, 20f), angle, 0f), Vector3.one * Range(0.5f, 0.75f),
                RoseMaterial(i % 3 == 0 ? RoseRed : RosePink));
        }

        // La estatua: túnica, capucha sin rostro, una pequeña corona y una rosa roja en las manos.
        // Mira hacia la entrada de la plaza.
        Transform statue = HoodedStatue("Estatua encapuchada", fountain, c + Vector3.up * 1.8f, -150f, 1f, crown: true, watches: false);

        // El corazón: aparece frente a la fuente cuando le llevas los cuatro latidos
        Vector3 heartPosition = c + statue.forward * 4.7f + Vector3.up * 1.5f;
        heartPickup = GlowPickup("Corazón", heartPosition, Item("Corazon", "Corazón",
            "Late solo. Está hecho de todo lo que sentiste por ellas. Por primera vez, algo en ti es tuyo."),
            new Color(0.95f, 0.35f, 0.48f, 1f), 0.35f);
        heartPickup.SetActive(false);
    }

    // ---------- El marco dorado: un portal al camino del laberinto ----------

    internal static void BuildFrame()
    {
        GoldenFrame("Marco dorado", FramePosition, FrameYaw, DestinationOrigin, BuildDestination,
            RoseApproachBuilder.ScenePath, RoseApproachBuilder.ArrivalFromPlaza, ArrivalFromPath,
            new Color(0.86f, 0.84f, 0.93f), false,
            "El marco no lleva a ningún lado todavía. (Genera el camino con Oneiro > Construir camino al laberinto.)");
    }

    // Del otro lado: un camino entre rosas, un arco y, muy a lo lejos, la iglesia
    private static void BuildDestination(Transform d)
    {
        Quaternion r = d.rotation;
        Box("Campo", d, d.TransformPoint(new Vector3(0f, -0.1f, 90f)), new Vector3(200f, 0.2f, 200f), RoseFieldMat(30f), collider: false, r);
        for (int i = 0; i < 18; i++)
        {
            Box("Losa", d, d.TransformPoint(new Vector3(0f, 0.01f, 1.5f + i * 3f)), new Vector3(3f, 0.04f, 3f),
                Mat("Losas", Color.white, PathTexture(), 1f), collider: false, r);
        }

        Material stone = PaleStoneMat();
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Box("Columna", d, d.TransformPoint(new Vector3(x, 2.1f, 23f)), new Vector3(0.7f, 4.2f, 0.7f), stone, collider: false, r);
        }
        Box("Dintel", d, d.TransformPoint(new Vector3(0f, 4.55f, 23f)), new Vector3(5.1f, 0.7f, 0.7f), stone, collider: false, r);

        for (int i = 0; i < 220; i++)
        {
            float x = Range(-26f, 26f);
            if (Mathf.Abs(x) < 2f) x += 3f * Mathf.Sign(x == 0f ? 1f : x);
            Shape("Rosa", d, RoseMesh(), d.TransformPoint(new Vector3(x, 0f, Range(2f, 45f))), Quaternion.Euler(0f, Range(0f, 360f), 0f),
                Vector3.one * Range(0.55f, 0.85f), RoseMaterial(i % 5 == 0 ? RosePink : RoseRed));
        }

        // La iglesia de madera, pequeña en el horizonte
        Material wood = Mat("Madera oscura", Color.white, DarkWoodTexture(), 1f);
        Vector3 church = new Vector3(0f, 0f, 58f);
        Box("Nave", d, d.TransformPoint(church + new Vector3(0f, 2.5f, 5f)), new Vector3(6f, 5f, 10f), wood, collider: false, r);
        Box("Tejado", d, d.TransformPoint(church + new Vector3(-1.7f, 5.8f, 5f)), new Vector3(4f, 0.3f, 10.4f), wood, collider: false, r * Quaternion.Euler(0f, 0f, 38f));
        Box("Tejado", d, d.TransformPoint(church + new Vector3(1.7f, 5.8f, 5f)), new Vector3(4f, 0.3f, 10.4f), wood, collider: false, r * Quaternion.Euler(0f, 0f, -38f));
        Box("Torre", d, d.TransformPoint(church + new Vector3(0f, 5f, 0.5f)), new Vector3(2.4f, 10f, 2.4f), wood, collider: false, r);
        Shape("Aguja", d, Frustum(4, 1.1f, 0.05f, 4f), d.TransformPoint(church + new Vector3(0f, 10f, 0.5f)), r * Quaternion.Euler(0f, 45f, 0f), Vector3.one, wood);
        Box("Puerta encendida", d, d.TransformPoint(church + new Vector3(0f, 1.2f, -0.75f)), new Vector3(1.2f, 2.2f, 0.1f),
            Mat("Puerta encendida", new Color(1f, 0.6f, 0.75f), emission: true), collider: false, r);
    }

    // ---------- El cielo: el ojo, las nubes y las ruinas flotando ----------

    internal static void BuildSky()
    {
        Transform sky = Group("Cielo");
        Vector3 plaza = new Vector3(1f, 2f, -1f);
        SkyEyeInClouds(sky, new Vector3(16f, 30f, 58f), plaza, 26f);
        FarClouds(sky, Vector3.zero, plaza, 14, 55f, 85f);

        Vector3[] towers = { new Vector3(-22f, 16f, 38f), new Vector3(-9f, 24f, 50f), new Vector3(16f, 13f, 36f),
            new Vector3(30f, 21f, 48f), new Vector3(38f, 11f, 24f), new Vector3(-32f, 9f, 26f) };
        foreach (Vector3 t in towers) FloatingRuin(sky, t);
    }

    // ---------- Los cuatro latidos y la estatua que los espera ----------

    private static void BuildBeats(GameObject heartPickup)
    {
        (string key, string name, string description, Vector3 position)[] beats =
        {
            ("LatidoMiedo", "Latido del miedo", "Late rápido y a destiempo.", new Vector3(-4f, 0f, 7.5f)),
            ("LatidoTristeza", "Latido de la tristeza", "Late despacio, pesado, como si cada latido costara.", new Vector3(-7.2f, 0f, 4.5f)),
            ("LatidoIra", "Latido de la ira", "Golpea fuerte, como un puño contra una puerta.", new Vector3(7f, 0f, 8f)),
            ("LatidoApego", "Latido del apego", "Dos latidos que se buscan y casi se encuentran.", new Vector3(7.5f, 0f, -9f)),
        };

        List<Object> required = new List<Object>();
        foreach (var beat in beats)
        {
            ItemData item = Item(beat.key, beat.name, beat.description);
            required.Add(item);
            GlowPickup(beat.name, beat.position + Vector3.up * 1.1f, item, new Color(0.95f, 0.55f, 0.68f, 1f), 0.22f);
        }

        // La estatua: con los cuatro latidos, aparece el corazón
        GameObject statueZone = new GameObject("Estatua (llevar los latidos)");
        statueZone.transform.SetParent(Root, false);
        statueZone.transform.position = FountainCenter;
        SphereCollider zone = statueZone.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 5.8f;
        zone.center = Vector3.up;
        ItemReceiver receiver = statueZone.AddComponent<ItemReceiver>();
        SerializedObject so = new SerializedObject(receiver);
        so.FindProperty("promptLabel").stringValue = "Mirar la estatua";
        so.FindProperty("consumeItems").boolValue = false; // Los latidos se quedan contigo
        so.FindProperty("lockedMessage").stringValue = "La estatua aprieta una rosa contra el pecho. Parece esperar algo que late.";
        so.FindProperty("completedMessage").stringValue = "Cuatro latidos laten a la vez. Algo se forma frente a la estatua.";
        SerializedProperty list = so.FindProperty("requiredItems");
        list.arraySize = required.Count;
        for (int i = 0; i < required.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = required[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        FieldInfo field = typeof(ItemReceiver).GetField("onCompleted", BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEvent completed = (UnityEvent)field.GetValue(receiver);
        if (completed == null)
        {
            completed = new UnityEvent();
            field.SetValue(receiver, completed);
        }
        UnityEventTools.AddBoolPersistentListener(completed, heartPickup.SetActive, true);
        EditorUtility.SetDirty(receiver);
    }

    // ---------- Cámaras fijas: cinco planos que cubren la plaza sin puntos ciegos ----------
    //
    // La plaza va de x -10 a 12 y de z -12 a 10. La casa está a la izquierda (x < -10),
    // así que ninguna cámara se pone detrás de ella: todas miran desde la plaza o desde el vacío.
    //
    //   z 10 ┌───────────────┬──────────────┐
    //        │   3. el arco   │ 5. detrás de │
    //   z 4.5├──────┬────────┤   la fuente  │ z 4
    //        │2. la │1. la   ├──────────────┤
    //        │ casa │entrada │ 4. la fuente │
    //        │      │        │   y el marco │
    //  z -12 └──────┴────────┴──────────────┘
    //      x -10  -5.5       3             12

    private static void BuildCameras()
    {
        CinemachineVirtualCamera entrance = FixedCamera("Cámara 1 - la entrada", new Vector3(-7.5f, 11f, -21f), new Vector3(-0.5f, 0f, 1f), 50f);
        CameraArea(entrance, new Vector2(-5.5f, -12f), new Vector2(3f, 4.5f));

        CinemachineVirtualCamera house = FixedCamera("Cámara 2 - la casa", new Vector3(1f, 7f, -13f), new Vector3(-8.5f, 2f, -3f), 60f);
        CameraArea(house, new Vector2(-10f, -12f), new Vector2(-5.5f, 4.5f));

        CinemachineVirtualCamera arch = FixedCamera("Cámara 3 - el arco", new Vector3(-1f, 7f, -4f), new Vector3(-5f, 1f, 8.5f), 55f);
        CameraArea(arch, new Vector2(-10f, 4.5f), new Vector2(3f, 10f));

        CinemachineVirtualCamera frame = FixedCamera("Cámara 4 - la fuente y el marco", new Vector3(14f, 8f, -15f), new Vector3(6f, 1f, -3f), 55f);
        CameraArea(frame, new Vector2(3f, -12f), new Vector2(12f, 4f));

        CinemachineVirtualCamera back = FixedCamera("Cámara 5 - detrás de la fuente", new Vector3(13f, 7f, 13f), new Vector3(5.5f, 1f, 4.5f), 55f);
        CameraArea(back, new Vector2(3f, 4f), new Vector2(12f, 10f));

        MainCamera(entrance);
    }
}

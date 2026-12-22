using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DreamBuildKit;

// Construye el primer prototipo de acción: la misma plaza del ojo, pero con el
// movimiento y el combate nuevos, para responder una sola pregunta:
// ¿es divertido moverse y pegar cinco minutos sin nada más?
// - Recorrido de saltos: escalera, balcón, arco y piedras flotantes hasta un brillo.
// - Combate: una espinada que embiste al ritmo del latido (ActionArena).
// No toca la escena PlazaDelOjo, que sigue siendo la de exploración.
// Menú: Oneiro > Construir prueba de acción. Crea Assets/Scenes/PruebaAccion.unity.
public static class ActionPlazaBuilder
{
    private const string ScenePath = "Assets/Scenes/PruebaAccion.unity";
    private const int IgnoreRaycast = 2; // Capa que no empuja la cámara

    [MenuItem("Oneiro/Construir prueba de acción")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Prueba de acción",
                "La escena PruebaAccion ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Begin("Assets/PruebaAccion", "Prueba de acción", 21);

        Environment(0.018f);
        EyePlazaBuilder.BuildPlaza();
        EyePlazaBuilder.BuildHouse();
        EyePlazaBuilder.BuildArchAndField();
        EyePlazaBuilder.BuildFountain(out GameObject heartPickup);
        Object.DestroyImmediate(heartPickup); // Aquí no se consigue el corazón
        EyePlazaBuilder.BuildFrame();
        foreach (PortalFrame portal in Object.FindObjectsOfType<PortalFrame>()) Object.DestroyImmediate(portal); // El marco se ve, pero no te saca de la prueba
        EyePlazaBuilder.BuildSky();
        RaiseEdges();
        BuildJumpCourse();

        GameObject player = BuildPlayer();
        BuildCamera(player.transform);
        Root.gameObject.AddComponent<ActionArena>();
        SetSpawnPoints(Root.GetComponent<ActionArena>(), new Vector3(-3f, 1.2f, 3f), new Vector3(8f, 1.2f, -8.5f), new Vector3(-6.5f, 1.2f, -8f));

        SceneIntroMessage intro = Root.gameObject.AddComponent<SceneIntroMessage>();
        SetString(intro, "message", "Escucha tu corazón. Muévete, salta, golpea en el pulso.");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Prueba de acción",
            "Listo. Se creó la escena PruebaAccion.\n\nDale a Play. Los controles aparecen en pantalla.\n" +
            "El recorrido de saltos empieza en la escalera de la casa.", "Vamos");
    }

    // Los bordes invisibles, más altos (ahora se salta) y sin empujar la cámara
    private static void RaiseEdges()
    {
        foreach (BoxCollider edge in Root.Find("Bordes").GetComponentsInChildren<BoxCollider>())
        {
            edge.gameObject.layer = IgnoreRaycast;
            edge.size = new Vector3(edge.size.x, 24f, edge.size.z);
            edge.center = Vector3.up * 9f;
        }
    }

    // Del balcón al arco, y del arco a las piedras flotantes sobre la plaza.
    // Un salto corriendo cruza unos 4.5 m; el último hueco es más largo y pide
    // Parpadeo en el aire. Si te caes, vuelves a la plaza sin perder nada.
    private static void BuildJumpCourse()
    {
        Transform course = Group("Recorrido de saltos");
        FloatingStone(course, new Vector3(-8.7f, 5f, 8.4f), new Vector2(1.8f, 1.8f));
        // Aquí se pisa el dintel del arco, a 5 m de alto
        FloatingStone(course, new Vector3(-0.2f, 5.3f, 8.6f), new Vector2(2f, 1.8f));
        FloatingStone(course, new Vector3(4.2f, 5.8f, 8.4f), new Vector2(2f, 2f));
        FloatingStone(course, new Vector3(10.4f, 5.6f, 2.8f), new Vector2(2.2f, 2.2f));

        // El brillo del final
        GameObject star = new GameObject("Brillo del recorrido");
        star.transform.SetParent(course, false);
        star.transform.position = new Vector3(10.4f, 6.9f, 2.8f);
        SphereCollider zone = star.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 0.7f;
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glow.name = "Brillo";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(star.transform, false);
        glow.transform.localScale = Vector3.one * 0.4f;
        glow.GetComponent<Renderer>().sharedMaterial = GlowMat("Brillo del recorrido", new Color(0.95f, 0.55f, 0.68f, 1f), null, 3000);
        PointLight("Luz", glow.transform, star.transform.position, new Color(0.95f, 0.55f, 0.68f), 1.2f, 4f);
        SetObject(star.AddComponent<DreamStar>(), "visual", glow);
    }

    // "top" es el centro de la cara de arriba
    private static void FloatingStone(Transform parent, Vector3 top, Vector2 size)
    {
        Box("Piedra flotante", parent, top + Vector3.down * 0.25f, new Vector3(size.x, 0.5f, size.y), PaleStoneMat());
        Shape("Raíz", parent, Frustum(6, 0.2f, 0.8f, 1.2f), top + Vector3.down * 1.7f, Quaternion.identity, Vector3.one, StoneMat());
    }

    internal static GameObject BuildPlayer()
    {
        GameObject player = Player(new Vector3(-2f, 1.05f, -7f), 20f, 6f);
        Object.DestroyImmediate(player.GetComponent<PlayerMovement>()); // Se cambia por ActionMovement
        player.layer = IgnoreRaycast;
        player.GetComponent<CharacterController>().stepOffset = 0.55f;  // Los escalones de la casa miden 0.5
        player.AddComponent<ActionMovement>();
        player.AddComponent<PulseClock>();
        player.AddComponent<Existence>();
        player.AddComponent<ThornCombo>();
        player.AddComponent<ActionHud>();
        return player; // GameBootstrap le agrega el resto
    }

    internal static void BuildCamera(Transform player)
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 600f;
        go.AddComponent<AudioListener>();
        go.AddComponent<RetroPixelFilter>(); // Look PS1; tecla P para comparar
        SetObject(go.AddComponent<FollowCamera>(), "target", player);
        go.transform.SetPositionAndRotation(player.position - player.forward * 6f + Vector3.up * 2.5f, player.rotation);
    }

    private static void SetSpawnPoints(ActionArena arena, params Vector3[] points)
    {
        SerializedObject so = new SerializedObject(arena);
        SerializedProperty list = so.FindProperty("spawnPoints");
        list.arraySize = points.Length;
        for (int i = 0; i < points.Length; i++) list.GetArrayElementAtIndex(i).vector3Value = points[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

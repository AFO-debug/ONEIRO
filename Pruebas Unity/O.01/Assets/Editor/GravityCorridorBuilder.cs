using System.Collections.Generic;
using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Construye el pasillo de prueba de gravedades (estilo "Relatividad" de Escher).
// Menú: Oneiro > Construir pasillo de gravedades. Crea Assets/Scenes/PasilloGravedades.unity.
//
// Recorrido (el pasillo avanza hacia +Z, 4 m de ancho y 5 m de alto):
//  z 0-10   Suelo normal. La pared derecha clara invita a subirse.
//  z 10-16  Vacío: solo se cruza caminando por la pared derecha. Luego bajas al suelo.
//  z 16-22  Una placa te hace "caer hacia arriba" hasta el techo.
//  z 22-32  Vacío debajo: caminas boca abajo por el techo y subes una escalera colgante.
//  z 32-42  Otra placa te devuelve al suelo. Al final, algo te espera.
public static class GravityCorridorBuilder
{
    private const string RootFolder = "Assets/GravityCorridor";
    private const string ScenePath = "Assets/Scenes/PasilloGravedades.unity";
    private const float HalfWidth = 2f;
    private const float Height = 5f;
    private const float Length = 42f;
    private const float Thickness = 0.3f;

    // Paleta dreamcore: claro = se puede caminar, azul grisáceo = no te sostiene
    private static readonly Color WalkableColor = new Color(0.9f, 0.88f, 0.82f);
    private static readonly Color SolidColor = new Color(0.42f, 0.46f, 0.56f);
    private static readonly Color FogColor = new Color(0.86f, 0.88f, 0.93f);
    private static readonly Color PadColor = new Color(0.62f, 0.75f, 0.95f);

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static Transform root;
    private static Font font;

    [MenuItem("Oneiro/Construir pasillo de gravedades")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Pasillo de gravedades",
                "La escena PasilloGravedades ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "GravityCorridor");
        materials.Clear();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Pasillo de gravedades").transform; // Antes del ambiente: las lámparas cuelgan de aquí
        SetupEnvironment();

        BuildShell();
        BuildCeilingStairs();
        BuildPads();
        BuildDecor();
        BuildCameras();
        GameObject player = CreatePlayer();
        CreateMainCamera();

        EditorSceneManager.SaveScene(scene, ScenePath);
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Pasillo de gravedades",
            "Listo. Se creó la escena PasilloGravedades.\n\nRegla: las superficies claras te sostienen. Camina hacia ellas.",
            "Vamos");
    }

    // ---------- Ambiente dreamcore: luz pálida y niebla blanca ----------

    private static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.64f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.045f;
        RenderSettings.fogColor = FogColor;

        Light sun = new GameObject("Luz pálida").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(60f, 20f, 0f);
        sun.color = new Color(0.95f, 0.93f, 1f);
        sun.intensity = 0.4f;

        for (float z = 4f; z < Length; z += 8f)
        {
            Light lamp = new GameObject("Lámpara").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.position = new Vector3(0f, Height * 0.5f, z);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 0.9f;
            lamp.color = new Color(0.9f, 0.9f, 1f);
        }
    }

    // ---------- Suelo, paredes y techo ----------

    private static void BuildShell()
    {
        // Suelo (con dos vacíos)
        Floor(0f, 10f);
        Floor(16f, 22f);
        Floor(32f, Length);

        // Techo: caminable solo sobre la parte de la placa y la escalera
        Ceiling(0f, 18f, walkable: false);
        Ceiling(18f, 34f, walkable: true);
        Ceiling(34f, Length, walkable: false);

        // Pared derecha: caminable sobre el primer vacío
        SideWall(HalfWidth, 0f, 4f, walkable: false);
        SideWall(HalfWidth, 4f, 16f, walkable: true);
        SideWall(HalfWidth, 16f, Length, walkable: false);

        // Pared izquierda: nunca te sostiene
        SideWall(-HalfWidth, 0f, Length, walkable: false);

        // Fondos
        Panel("Fondo inicio", new Vector3(0f, Height / 2f, -Thickness / 2f), new Vector3(HalfWidth * 2f, Height, Thickness), false);
        Panel("Fondo final", new Vector3(0f, Height / 2f, Length + Thickness / 2f), new Vector3(HalfWidth * 2f, Height, Thickness), false);
    }

    private static void Floor(float fromZ, float toZ)
    {
        Panel("Suelo", new Vector3(0f, -Thickness / 2f, (fromZ + toZ) / 2f), new Vector3(HalfWidth * 2f, Thickness, toZ - fromZ), true);
    }

    private static void Ceiling(float fromZ, float toZ, bool walkable)
    {
        Panel(walkable ? "Techo caminable" : "Techo", new Vector3(0f, Height + Thickness / 2f, (fromZ + toZ) / 2f),
            new Vector3(HalfWidth * 2f, Thickness, toZ - fromZ), walkable);
    }

    private static void SideWall(float x, float fromZ, float toZ, bool walkable)
    {
        float offset = Mathf.Sign(x) * Thickness / 2f;
        Panel(walkable ? "Pared caminable" : "Pared", new Vector3(x + offset, Height / 2f, (fromZ + toZ) / 2f),
            new Vector3(Thickness, Height, toZ - fromZ), walkable);
    }

    private static GameObject Panel(string name, Vector3 position, Vector3 size, bool walkable)
    {
        GameObject panel = Box(name, root, position, size, walkable ? Material("Caminable", WalkableColor) : Material("Sólido", SolidColor));
        if (walkable) panel.AddComponent<GravitySurface>();
        return panel;
    }

    // ---------- Escalera colgada del techo ----------
    // Para quien camina boca abajo, sube desde el techo (y = 5) hasta un descanso a y = 3.

    private static void BuildCeilingStairs()
    {
        Vector3 top = new Vector3(0f, Height, 24f);
        Vector3 bottom = new Vector3(0f, 3f, 29f);
        Vector3 along = (bottom - top).normalized;
        Vector3 underside = Vector3.Cross(Vector3.right, along).normalized; // Normal hacia abajo de la rampa
        if (underside.y > 0f) underside = -underside;

        // Rampa invisible que se camina (los escalones son solo visuales)
        GameObject ramp = new GameObject("Rampa de la escalera");
        ramp.transform.SetParent(root, false);
        ramp.transform.position = (top + bottom) / 2f - underside * 0.15f;
        ramp.transform.rotation = Quaternion.LookRotation(along, -underside);
        BoxCollider rampCollider = ramp.AddComponent<BoxCollider>();
        rampCollider.size = new Vector3(HalfWidth * 2f - 0.2f, 0.3f, Vector3.Distance(top, bottom));

        int steps = 10;
        for (int i = 0; i < steps; i++)
        {
            float z = 24f + (i + 0.5f) * 0.5f;
            float hang = 0.2f * (i + 1); // Cuánto cuelga cada escalón desde el techo
            Box("Escalón", root, new Vector3(0f, Height - hang / 2f, z), new Vector3(HalfWidth * 2f - 0.4f, hang, 0.5f),
                Material("Escalón", WalkableColor * 0.95f), collider: false);
        }

        // Descanso colgante al final de la escalera
        Box("Descanso", root, new Vector3(0f, 3.15f, 31f), new Vector3(HalfWidth * 2f - 0.2f, 0.3f, 4f),
            Material("Escalón", WalkableColor * 0.95f));
        Box("Soporte del descanso", root, new Vector3(0f, 4.15f, 32.8f), new Vector3(HalfWidth * 2f - 0.2f, 1.7f, 0.2f),
            Material("Sólido", SolidColor));
    }

    // ---------- Placas de gravedad y puntos seguros ----------

    private static void BuildPads()
    {
        // En el suelo: caes hacia el techo
        Pad("Placa: hacia el techo", new Vector3(0f, 0.01f, 20f), Quaternion.identity, Vector3.down,
            triggerCenter: new Vector3(0f, 0.35f, 20f));
        // Bajo el descanso colgante: vuelves a caer al suelo
        Pad("Placa: hacia el suelo", new Vector3(0f, 2.99f, 32.2f), Quaternion.Euler(180f, 0f, 0f), Vector3.up,
            triggerCenter: new Vector3(0f, 2.65f, 32.2f));

        Checkpoint(new Vector3(0f, 1f, 1.5f));
        Checkpoint(new Vector3(0f, 1f, 17.5f));
        Checkpoint(new Vector3(0f, 1f, 35f));
    }

    private static void Pad(string name, Vector3 position, Quaternion rotation, Vector3 newUp, Vector3 triggerCenter)
    {
        GameObject visual = Box(name, root, position, new Vector3(1.6f, 0.02f, 1.6f), Material("Placa", PadColor, emission: true), collider: false);
        visual.transform.rotation = rotation;

        GameObject trigger = new GameObject($"{name} (zona)");
        trigger.transform.SetParent(root, false);
        trigger.transform.position = triggerCenter;
        BoxCollider zone = trigger.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = new Vector3(1.6f, 0.7f, 1.6f);
        GravityPad pad = trigger.AddComponent<GravityPad>();
        SerializedObject so = new SerializedObject(pad);
        so.FindProperty("newUp").vector3Value = newUp;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Checkpoint(Vector3 position)
    {
        GameObject checkpoint = new GameObject("Punto seguro");
        checkpoint.transform.SetParent(root, false);
        checkpoint.transform.position = position;
        BoxCollider zone = checkpoint.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = new Vector3(HalfWidth * 2f, 2f, 1f);
        checkpoint.AddComponent<GravityCheckpoint>();
    }

    // ---------- Detalles imposibles ----------

    private static void BuildDecor()
    {
        Text("Las superficies claras te sostienen.", new Vector3(0f, 0.02f, 3f), Quaternion.Euler(90f, 0f, 0f));
        Text("Camina hacia ellas.", new Vector3(0f, 0.02f, 4.2f), Quaternion.Euler(90f, 0f, 0f));
        Text("Mira hacia el suelo y camina.", new Vector3(HalfWidth - 0.02f, 2.5f, 15f), Quaternion.Euler(0f, 90f, 90f));

        // Una puerta de lado en la pared y otra boca abajo en el techo, como en Escher
        Box("Puerta de lado", root, new Vector3(HalfWidth - 0.05f, 1.2f, 8f), new Vector3(0.05f, 1f, 2.2f), Material("Puerta", new Color(0.55f, 0.45f, 0.42f)), collider: false);
        Box("Puerta del techo", root, new Vector3(0f, Height - 1.2f - 0.05f, 21f), new Vector3(1f, 2.2f, 0.05f), Material("Puerta", new Color(0.55f, 0.45f, 0.42f)), collider: false);
        Box("Lámpara invertida", root, new Vector3(-1.4f, 0.6f, 18f), new Vector3(0.05f, 1.2f, 0.05f), Material("Sólido", SolidColor), collider: false);
        Box("Bombilla", root, new Vector3(-1.4f, 1.25f, 18f), Vector3.one * 0.18f, Material("Placa", PadColor, emission: true), collider: false, type: PrimitiveType.Sphere);

        // Al final del pasillo
        GameObject end = new GameObject("Final del pasillo");
        end.transform.SetParent(root, false);
        end.transform.position = new Vector3(0f, 0f, 40f);
        Box("Pedestal", end.transform, new Vector3(0f, 0.45f, 40f), new Vector3(0.6f, 0.9f, 0.6f), Material("Caminable", WalkableColor));
        Box("Rosa", end.transform, new Vector3(0f, 1.05f, 40f), Vector3.one * 0.25f, Material("Rosa", new Color(0.8f, 0.2f, 0.3f)), collider: false, type: PrimitiveType.Sphere);
        SphereCollider zone = end.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 1.5f;
        zone.center = Vector3.up;
        InteractableObject examine = end.AddComponent<InteractableObject>();
        SerializedObject so = new SerializedObject(examine);
        so.FindProperty("promptLabel").stringValue = "Mirar";
        so.FindProperty("examineMessage").stringValue = "Una rosa que crece hacia el suelo, como si el arriba nunca hubiera existido. (Fin de la prueba.)";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Text(string content, Vector3 position, Quaternion rotation)
    {
        GameObject go = new GameObject("Texto");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(position, rotation);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = content;
        text.font = font;
        text.fontSize = 48;
        text.characterSize = 0.06f;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(0.35f, 0.38f, 0.48f);
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    // ---------- Cámaras fijas por tramo ----------

    private static void BuildCameras()
    {
        // Desde el inicio, mirando el pasillo
        CameraSection("Cámara 1 - inicio", 0f, 10.5f, new Vector3(-1.6f, 4.5f, 0.4f), new Vector3(1f, 1f, 8f), active: true);
        // Desde arriba a la izquierda, mirando la pared por la que se cruza el vacío
        CameraSection("Cámara 2 - la pared", 10f, 17f, new Vector3(-1.7f, 4.6f, 9.5f), new Vector3(2f, 1.8f, 14f));
        // Desde el suelo, mirando hacia el techo: se ve la caída hacia arriba
        CameraSection("Cámara 3 - la placa", 16.5f, 24f, new Vector3(-1.7f, 0.5f, 16.3f), new Vector3(0.5f, 3.5f, 22f));
        // Desde abajo, viendo al jugador boca abajo en la escalera colgante
        CameraSection("Cámara 4 - el techo", 23.5f, 33f, new Vector3(1.7f, 0.4f, 23f), new Vector3(-0.5f, 3.5f, 30f));
        // El final
        CameraSection("Cámara 5 - final", 32.5f, Length, new Vector3(1.6f, 4.5f, 32.5f), new Vector3(-0.5f, 0.5f, 40f));
    }

    private static void CameraSection(string name, float fromZ, float toZ, Vector3 cameraPosition, Vector3 lookAt, bool active = false)
    {
        GameObject camGo = new GameObject(name);
        camGo.transform.SetParent(root, false);
        camGo.transform.position = cameraPosition;
        camGo.transform.rotation = Quaternion.LookRotation(lookAt - cameraPosition);
        CinemachineVirtualCamera vcam = camGo.AddComponent<CinemachineVirtualCamera>();
        vcam.m_Lens.FieldOfView = 70f;
        vcam.m_Lens.NearClipPlane = 0.1f;
        vcam.Priority = active ? 10 : 0;

        GameObject zoneGo = new GameObject($"{name} (zona)");
        zoneGo.transform.SetParent(root, false);
        zoneGo.transform.position = new Vector3(0f, Height / 2f, (fromZ + toZ) / 2f);
        BoxCollider zone = zoneGo.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = new Vector3(HalfWidth * 2f, Height, toZ - fromZ);
        CameraZone cameraZone = zoneGo.AddComponent<CameraZone>();
        SerializedObject so = new SerializedObject(cameraZone);
        so.FindProperty("zoneCamera").objectReferenceValue = vcam;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Jugador y cámara principal ----------

    private static GameObject CreatePlayer()
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 1.05f, 1.5f);
        player.GetComponent<Renderer>().sharedMaterial = Material("Jugador", new Color(0.1f, 0.1f, 0.12f));

        // Sin fricción: el movimiento lo controla el script, así no se pega a las paredes
        string frictionPath = $"{RootFolder}/SinFriccion.physicMaterial";
        PhysicMaterial noFriction = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(frictionPath);
        if (noFriction == null)
        {
            noFriction = new PhysicMaterial("SinFriccion")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicMaterialCombine.Minimum,
                bounceCombine = PhysicMaterialCombine.Minimum,
            };
            AssetDatabase.CreateAsset(noFriction, frictionPath);
        }
        player.GetComponent<CapsuleCollider>().sharedMaterial = noFriction;

        player.AddComponent<Rigidbody>();
        player.AddComponent<GravityWalker>();

        Box("Frente", player.transform, player.transform.position + new Vector3(0f, 0.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.25f),
            Material("Jugador frente", new Color(0.25f, 0.25f, 0.3f)), collider: false);
        Box("Corazón", player.transform, player.transform.position + new Vector3(0f, 0.3f, 0.47f), Vector3.one * 0.14f,
            Material("Corazón", new Color(0.86f, 0.55f, 0.62f), emission: true), collider: false, type: PrimitiveType.Sphere);
        return player;
    }

    private static void CreateMainCamera()
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        camera.nearClipPlane = 0.1f;
        go.AddComponent<AudioListener>();
        CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
        go.transform.SetPositionAndRotation(new Vector3(-1.6f, 4.5f, 0.4f), Quaternion.LookRotation(new Vector3(2.6f, -3.5f, 7.6f)));
    }

    // ---------- Utilidades ----------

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

    private static Material Material(string name, Color color, bool emission = false)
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
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
        }
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }
}

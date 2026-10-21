using System.Collections.Generic;
using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Construye la escena de prueba de encuentros: una sala de setos con cuatro
// versiones fallidas de ti, una por emoción, cada una con su minijuego:
//   norte: miedo (un, dos, tres, calabaza)    este: tristeza (proteger su llama)
//   oeste: ira (desenredar)                   sur: apego (buscarla en la oscuridad)
// Empiezas en el centro. Si pierdes, te fusionas con ella y la próxima vez es más difícil.
// Menú: Oneiro > Construir prueba de encuentro. Crea Assets/Scenes/PruebaEncuentro.unity.
public static class EncounterPrototypeBuilder
{
    private const string RootFolder = "Assets/EncounterPrototype";
    private const string ScenePath = "Assets/Scenes/PruebaEncuentro.unity";
    private const float HalfSize = 10f;
    private const float FigureDistance = 7.5f;

    private static readonly Color FogColor = new Color(0.45f, 0.47f, 0.57f);
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static Transform root;

    private class FailedSelf
    {
        public EncounterCreature.Emotion Emotion;
        public string Label;
        public string Name;
        public Vector3 Position;
        public Color RoseColor;
        public Color LightColor;
        public string Intro;
        public string[] Lines;
        public string Resolved;
        public string Lost;
        public string Reward;
        public string RewardDescription;
    }

    [MenuItem("Oneiro/Construir prueba de encuentro")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Prueba de encuentro",
                "La escena PruebaEncuentro ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "EncounterPrototype");
        materials.Clear();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Prueba de encuentros").transform;
        SetupEnvironment();
        BuildRoom();

        foreach (FailedSelf self in Definitions()) BuildFailedSelf(self);

        GameObject player = CreatePlayer(new Vector3(0f, 1.05f, 0f));
        CameraZone("Cámara - la sala", new Vector3(0f, 15f, -15f), Vector3.zero, Vector3.zero, new Vector3(HalfSize * 2f, 3f, HalfSize * 2f), 55f, true);
        CreateMainCamera(new Vector3(0f, 15f, -15f), Vector3.zero);

        EditorSceneManager.SaveScene(scene, ScenePath);
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Prueba de encuentros",
            "Listo. Se creó la escena PruebaEncuentro.\n\nCuatro versiones de ti esperan, una en cada lado de la sala.", "Vamos");
    }

    // ---------- Las cuatro versiones fallidas ----------

    private static IEnumerable<FailedSelf> Definitions()
    {
        yield return new FailedSelf
        {
            Emotion = EncounterCreature.Emotion.Fear, Label = "Miedo", Name = "Versión 1.3.f",
            Position = new Vector3(0f, 0f, FigureDistance),
            RoseColor = new Color(0.12f, 0.04f, 0.1f), LightColor = new Color(0.7f, 0.6f, 0.9f),
            Intro = "Una versión de ti, cubierta de rosas negras. Tiembla y te da la espalda.",
            Lines = new[] { "¿Tú también lo oyes?", "Algo viene. Siempre viene.", "Si no te mueves, no te ve.", "...ya casi no se oye." },
            Resolved = "Te quedaste quieto conmigo. Gracias.",
            Lost = "Te vio moverte. Ahora eres una de ellas.",
            Reward = "Latido del miedo", RewardDescription = "Late rápido y a destiempo. Es lo primero que sientes, aunque no sea tuyo.",
        };
        yield return new FailedSelf
        {
            Emotion = EncounterCreature.Emotion.Sadness, Label = "Tristeza", Name = "Versión 1.3.h",
            Position = new Vector3(FigureDistance, 0f, 0f),
            RoseColor = new Color(0.2f, 0.3f, 0.65f), LightColor = new Color(0.55f, 0.65f, 1f),
            Intro = "Una versión de ti, de rodillas, cubierta de rosas azules. Sostiene una llama muy pequeña.",
            Lines = new[] { "No dejes que se apague.", "Es lo último que me queda de ella.", "Hace tanto frío aquí.", "...ya casi amanece." },
            Resolved = "Gracias por no intentar arreglarlo. Solo por quedarte.",
            Lost = "La llama se apaga. Y tú con ella.",
            Reward = "Latido de la tristeza", RewardDescription = "Late despacio, pesado, como si cada latido costara.",
        };
        yield return new FailedSelf
        {
            Emotion = EncounterCreature.Emotion.Anger, Label = "Ira", Name = "Versión 1.3.k",
            Position = new Vector3(-FigureDistance, 0f, 0f),
            RoseColor = new Color(0.55f, 0.08f, 0.12f), LightColor = new Color(1f, 0.55f, 0.5f),
            Intro = "Una versión de ti, atrapada en tallos espinosos que se aprietan cada vez más.",
            Lines = new[] { "¡No me toques!", "Todo esto es culpa de ellos.", "Me prometieron que iba a ser humana.", "...afloja. Ya afloja." },
            Resolved = "No me soltaste aunque te grité. Nadie había hecho eso.",
            Lost = "Las espinas se cierran. Ahora tú también estás atrapada.",
            Reward = "Latido de la ira", RewardDescription = "Golpea fuerte, como un puño contra una puerta.",
        };
        yield return new FailedSelf
        {
            Emotion = EncounterCreature.Emotion.Attachment, Label = "Apego", Name = "Versión 1.3.m",
            Position = new Vector3(0f, 0f, -FigureDistance),
            RoseColor = new Color(0.75f, 0.4f, 0.55f), LightColor = new Color(1f, 0.7f, 0.8f),
            Intro = "Una versión de ti que abraza algo que no está. Se esconde en la oscuridad.",
            Lines = new[] { "¿La viste? Estaba aquí.", "No apagues la luz.", "Si me quedo quieta, vuelve.", "...tú también te quedaste." },
            Resolved = "Ya no busco a nadie. Me encontraste tú.",
            Lost = "La oscuridad te abraza. No te suelta.",
            Reward = "Latido del apego", RewardDescription = "Dos latidos que se buscan y casi se encuentran.",
        };
    }

    private static void BuildFailedSelf(FailedSelf self)
    {
        Vector3 toCenter = (-self.Position).normalized;
        float yaw = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg; // Mira hacia el centro de la sala
        Material body = Mat("Versión fallida", new Color(0.08f, 0.08f, 0.1f));
        Material roseMat = Mat($"Rosa {self.Label}", self.RoseColor);

        GameObject creatureRoot = new GameObject($"{self.Name} ({self.Label})");
        creatureRoot.transform.SetParent(root, false);
        creatureRoot.transform.position = self.Position;

        bool kneeling = self.Emotion == EncounterCreature.Emotion.Sadness;
        Vector3 bodyCenter = self.Position + Vector3.up * (kneeling ? 0.75f : 1.05f);
        GameObject figure = Box("Cuerpo", creatureRoot.transform, bodyCenter, kneeling ? new Vector3(1f, 0.7f, 1f) : Vector3.one,
            body, type: PrimitiveType.Capsule);
        figure.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 front = figure.transform.forward;
        Box("Frente", figure.transform, bodyCenter + Vector3.up * 0.4f + front * 0.45f, new Vector3(0.3f, 0.15f, 0.25f),
            Mat("Jugador frente", new Color(0.25f, 0.25f, 0.3f)), collider: false);
        Box("Pecho vacío", figure.transform, bodyCenter + Vector3.up * 0.2f + front * 0.46f, Vector3.one * 0.16f,
            Mat("Vacío", Color.black), collider: false, type: PrimitiveType.Sphere);

        // Las rosas que la cubren (y los detalles de cada emoción): desaparecen cuando descansa
        GameObject roses = new GameObject("Rosas");
        roses.transform.SetParent(creatureRoot.transform, false);
        System.Random random = new System.Random(self.Label.Length * 31);
        for (int i = 0; i < 22; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float height = 0.2f + (float)random.NextDouble() * (kneeling ? 1.2f : 1.8f);
            Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.52f, height, Mathf.Sin(angle) * 0.52f);
            Box("Rosa", roses.transform, self.Position + offset, Vector3.one * (0.16f + (float)random.NextDouble() * 0.1f),
                roseMat, collider: false, type: PrimitiveType.Sphere);
        }
        BuildEmotionDetails(self, roses.transform, bodyCenter, front, random);

        // Tus cuerpos anteriores (uno por cada vez que mueras aquí), ocultos al principio
        Material fusedBody = Mat("Cuerpo anterior", new Color(0.1f, 0.09f, 0.11f));
        Material borrowedBeat = Mat("Latido prestado", new Color(0.86f, 0.55f, 0.62f), emission: true);
        Vector3 side = Vector3.Cross(Vector3.up, front);
        GameObject[] stages = new GameObject[ExperimentState.MaxFusion];
        for (int i = 0; i < stages.Length; i++)
        {
            float s = i % 2 == 0 ? -1f : 1f;
            Vector3 offset = side * s * (0.38f + i * 0.08f) - front * (0.15f + i * 0.05f) - Vector3.up * 0.05f * i;
            GameObject stage = Box($"Fusión {i + 1}", figure.transform, bodyCenter + offset, new Vector3(0.9f, 0.95f, 0.9f),
                fusedBody, collider: false, type: PrimitiveType.Capsule);
            stage.transform.rotation = Quaternion.Euler(0f, yaw + s * 20f, s * 18f);
            Box("Latido prestado", stage.transform, stage.transform.position + stage.transform.forward * 0.45f + Vector3.up * 0.3f,
                Vector3.one * 0.12f, borrowedBeat, collider: false, type: PrimitiveType.Sphere);
            for (int r = 0; r < 4; r++)
            {
                Vector3 roseOffset = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() * 1.4f - 0.5f, (float)random.NextDouble() - 0.5f);
                Box("Rosa", stage.transform, stage.transform.position + roseOffset, Vector3.one * 0.18f, roseMat, collider: false, type: PrimitiveType.Sphere);
            }
            stage.SetActive(false);
            stages[i] = stage;
        }

        // Su luz, su nombre en el suelo y la zona donde empieza el encuentro
        Light light = new GameObject("Luz").AddComponent<Light>();
        light.transform.SetParent(creatureRoot.transform, false);
        light.transform.position = self.Position + Vector3.up * 3f + toCenter * 1.5f;
        light.type = LightType.Point;
        light.color = self.LightColor;
        light.intensity = 1.4f;
        light.range = 6f;

        FloorText(self.Label, self.Position + toCenter * 3.2f, yaw + 180f);

        SphereCollider zone = creatureRoot.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 2.2f;
        zone.center = Vector3.up;

        EncounterCreature creature = creatureRoot.AddComponent<EncounterCreature>();
        SerializedObject so = new SerializedObject(creature);
        so.FindProperty("emotion").enumValueIndex = (int)self.Emotion;
        so.FindProperty("creatureName").stringValue = self.Name;
        so.FindProperty("introText").stringValue = self.Intro;
        SetStrings(so.FindProperty("lines"), self.Lines);
        so.FindProperty("resolvedLine").stringValue = self.Resolved;
        so.FindProperty("lostLine").stringValue = self.Lost;
        so.FindProperty("rewardName").stringValue = self.Reward;
        so.FindProperty("rewardDescription").stringValue = self.RewardDescription;
        so.FindProperty("restingBody").objectReferenceValue = figure.transform;
        SetObjects(so.FindProperty("removeOnResolve"), new Object[] { roses });
        SetObjects(so.FindProperty("fusionStages"), stages);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Una cámara propia que la encuadra cuando te acercas
        Vector3 cameraPosition = self.Position + toCenter * 5f + side * 2.5f + Vector3.up * 2.6f;
        CameraZone($"Cámara - {self.Label}", cameraPosition, self.Position + Vector3.up * 1.1f,
            self.Position + toCenter * 2.5f, new Vector3(6f, 3f, 6f), 50f, false);
    }

    // Lo que hace reconocible a cada emoción también en el mundo 3D
    private static void BuildEmotionDetails(FailedSelf self, Transform parent, Vector3 bodyCenter, Vector3 front, System.Random random)
    {
        switch (self.Emotion)
        {
            case EncounterCreature.Emotion.Sadness:
                // La llamita entre sus manos
                Box("Llama", parent, bodyCenter + front * 0.6f + Vector3.up * 0.05f, new Vector3(0.08f, 0.14f, 0.08f),
                    Mat("Llama", new Color(1f, 0.75f, 0.45f), emission: true), collider: false, type: PrimitiveType.Sphere);
                break;

            case EncounterCreature.Emotion.Anger:
                // Tallos espinosos que la envuelven
                Material thorns = Mat("Espinas", new Color(0.18f, 0.08f, 0.08f));
                for (int i = 0; i < 8; i++)
                {
                    GameObject stem = Box("Tallo espinoso", parent, bodyCenter + Vector3.up * (-0.7f + i * 0.2f),
                        new Vector3(0.05f, 0.75f, 0.05f), thorns, collider: false, type: PrimitiveType.Cylinder);
                    stem.transform.rotation = Quaternion.Euler(90f, i * 47f, 0f);
                }
                break;

            case EncounterCreature.Emotion.Attachment:
                // Brazos que abrazan algo que no está
                Material arms = Mat("Versión fallida", new Color(0.08f, 0.08f, 0.1f));
                Vector3 side = Vector3.Cross(Vector3.up, front);
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject arm = Box("Brazo", parent, bodyCenter + front * 0.55f + side * s * 0.25f + Vector3.up * 0.15f,
                        new Vector3(0.14f, 0.35f, 0.14f), arms, collider: false, type: PrimitiveType.Capsule);
                    arm.transform.rotation = Quaternion.LookRotation(Vector3.up, front) * Quaternion.Euler(0f, 0f, s * 25f);
                }
                break;
        }
    }

    // ---------- La sala ----------

    private static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.33f, 0.34f, 0.43f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = FogColor;

        Light moon = new GameObject("Luz").AddComponent<Light>();
        moon.transform.SetParent(root, false);
        moon.type = LightType.Directional;
        moon.transform.rotation = Quaternion.Euler(55f, -20f, 0f);
        moon.color = new Color(0.75f, 0.8f, 1f);
        moon.intensity = 0.5f;
        moon.shadows = LightShadows.Soft;
    }

    private static void BuildRoom()
    {
        Material hedge = Mat("Seto", new Color(0.15f, 0.24f, 0.19f));
        float wall = HalfSize + 0.4f;
        Box("Suelo", root, new Vector3(0f, -0.1f, 0f), new Vector3(HalfSize * 2f + 2f, 0.2f, HalfSize * 2f + 2f), Mat("Piedra", new Color(0.55f, 0.53f, 0.52f)));
        Box("Seto norte", root, new Vector3(0f, 1.5f, wall), new Vector3(HalfSize * 2f + 1.6f, 3f, 0.8f), hedge);
        Box("Seto sur", root, new Vector3(0f, 1.5f, -wall), new Vector3(HalfSize * 2f + 1.6f, 3f, 0.8f), hedge);
        Box("Seto este", root, new Vector3(wall, 1.5f, 0f), new Vector3(0.8f, 3f, HalfSize * 2f), hedge);
        Box("Seto oeste", root, new Vector3(-wall, 1.5f, 0f), new Vector3(0.8f, 3f, HalfSize * 2f), hedge);

        FloorText("Cuatro versiones de ti. Acércate a cada una.", new Vector3(0f, 0f, -1.6f), 0f);
    }

    private static void FloorText(string content, Vector3 position, float yaw)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject go = new GameObject("Texto");
        go.transform.SetParent(root, false);
        go.transform.position = position + Vector3.up * 0.02f;
        go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = content;
        text.font = font;
        text.fontSize = 48;
        text.characterSize = 0.07f;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(0.9f, 0.88f, 0.85f, 0.6f);
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    // ---------- Cámaras ----------

    private static void CameraZone(string name, Vector3 position, Vector3 lookAt, Vector3 zoneCenter, Vector3 zoneSize, float fov, bool active)
    {
        GameObject camGo = new GameObject(name);
        camGo.transform.SetParent(root, false);
        camGo.transform.position = position;
        camGo.transform.rotation = Quaternion.LookRotation(lookAt - position);
        CinemachineVirtualCamera vcam = camGo.AddComponent<CinemachineVirtualCamera>();
        vcam.m_Lens.FieldOfView = fov;
        vcam.Priority = active ? 10 : 0;

        GameObject zoneGo = new GameObject($"{name} (zona)");
        zoneGo.transform.SetParent(root, false);
        zoneGo.transform.position = zoneCenter + Vector3.up * zoneSize.y / 2f;
        BoxCollider zone = zoneGo.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.size = zoneSize;
        CameraZone cameraZone = zoneGo.AddComponent<CameraZone>();
        SerializedObject so = new SerializedObject(cameraZone);
        so.FindProperty("zoneCamera").objectReferenceValue = vcam;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateMainCamera(Vector3 position, Vector3 lookAt)
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        go.AddComponent<AudioListener>();
        CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
    }

    // ---------- Jugador y utilidades ----------

    private static GameObject CreatePlayer(Vector3 position)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Player";
        go.tag = "Player";
        go.transform.position = position;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = Mat("Jugador", new Color(0.1f, 0.1f, 0.12f));
        go.AddComponent<CharacterController>();
        go.AddComponent<PlayerMovement>();

        Box("Frente", go.transform, position + new Vector3(0f, 0.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.25f),
            Mat("Jugador frente", new Color(0.25f, 0.25f, 0.3f)), collider: false);
        return go;
    }

    private static void SetStrings(SerializedProperty property, string[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    private static void SetObjects(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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

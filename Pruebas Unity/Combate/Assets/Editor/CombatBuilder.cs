using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Arma la escena "Combate" a partir de los modelos: materiales, animaciones, enemigo, jugador y claro.
// La primera vez que se abre el proyecto lo hace solo. Después: menú Combate > Volver a construir.
public static class CombatBuilder
{
    public const string ModelFolder = "Assets/Modelos";
    private const string Textures = ModelFolder + "/Texturas";
    private const string Generated = "Assets/Generado";
    private const string ScenePath = "Assets/Scenes/Combate.unity";

    [Serializable] private class MapMaterial { public string nombre, textura, tipo; public float[] color; }
    [Serializable] private class MapFile { public MapMaterial[] materiales; public string[] choques; }

    private static readonly List<string> problems = new List<string>();
    private static MapFile map;

    [InitializeOnLoadMethod]
    private static void BuildFirstTime()
    {
        if (Application.isBatchMode || File.Exists(ScenePath)) return;
        EditorApplication.delayCall += WaitForImport;
    }

    private static void WaitForImport()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) EditorApplication.delayCall += WaitForImport;
        else if (!File.Exists(ScenePath)) Build();
    }

    [MenuItem("Combate/Volver a construir")]
    private static void BuildFromMenu()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (EditorUtility.DisplayDialog("Combate", "Se reemplaza la escena Combate. Lo que hayas cambiado en ella se pierde.", "Construir", "Cancelar")) Build();
    }

    private static void Build()
    {
        problems.Clear();
        Directory.CreateDirectory(Generated);
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();
        map = JsonUtility.FromJson<MapFile>(File.ReadAllText(ModelFolder + "/claro.json"));

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildSky();
        Vector3 eye = BuildMap();
        Material glow = SaveMaterial("Brillo", "Oneiro/Brillo");
        BuildEffects(glow);
        Enemy enemy = BuildEnemy();
        BuildPlayer(eye, enemy, glow);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        foreach (string problem in problems.Distinct()) Debug.LogWarning(problem);
        EditorUtility.DisplayDialog("Combate", problems.Count == 0
            ? "La prueba de combate está lista. Dale a Play."
            : "La escena se construyó, pero algo no salió como se esperaba. Los detalles están en la ventana Console.", "Vamos");
    }

    // ---------- Escenario ----------

    private static void BuildSky()
    {
        Color fog = new Color(0.8f, 0.79f, 0.87f);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.47f, 0.6f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.009f;
        RenderSettings.fogColor = fog;

        Light sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        sun.color = new Color(1f, 0.94f, 0.95f);
        sun.intensity = 0.95f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
    }

    // Devuelve dónde está el ojo del cielo: hacia ahí empieza mirando el jugador
    private static Vector3 BuildMap()
    {
        GameObject claro = Object.Instantiate(Load<GameObject>(ModelFolder + "/Claro.fbx"));
        claro.name = "Claro";
        Vector3 eye = Vector3.forward * 100f;
        foreach (MeshRenderer renderer in claro.GetComponentsInChildren<MeshRenderer>())
        {
            bool sky = renderer.name == "Cielo" || renderer.name == "Ojo del cielo" || renderer.name == "Nubes";
            if (sky) renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (renderer.name == "Ojo del cielo") eye = renderer.bounds.center;
            float noFog = renderer.name == "Ojo del cielo" ? 0.7f : 0f;
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null : GetMapMaterial(m.name, noFog)).ToArray();
        }
        Transform ground = Find(claro.transform, "Suelo");
        if (ground != null)
        {
            Bounds bounds = ground.GetComponent<Renderer>().bounds;
            if (Mathf.Abs(bounds.max.y) > 0.1f || bounds.size.x < 60f || bounds.size.x > 90f) problems.Add($"El suelo no quedó donde debía: ocupa {bounds}.");
        }
        return eye;
    }

    private static Material GetMapMaterial(string name, float noFog)
    {
        MapMaterial data = map.materiales.FirstOrDefault(m => m.nombre == name);
        if (data == null)
        {
            problems.Add($"El material \"{name}\" no está en claro.json.");
            return null;
        }
        bool glass = data.tipo == "alfa" || data.tipo == "nube", sky = data.tipo == "cielo";
        Material material = SaveMaterial(noFog > 0f ? name + " (sin niebla)" : name, glass ? "Oneiro/LevelGlass" : "Oneiro/LevelSurface");
        material.color = new Color(data.color[0], data.color[1], data.color[2], 1f);
        if (!string.IsNullOrEmpty(data.textura)) material.mainTexture = Load<Texture2D>($"{Textures}/{data.textura}.png");
        if (glass) return material;
        material.SetFloat("_Glow", data.tipo == "luz" || sky ? 1f : 0f);
        material.SetFloat("_NoFog", sky ? 1f : noFog);
        if (sky) material.renderQueue = (int)RenderQueue.Background;
        return material;
    }

    private static void BuildEffects(Material glow)
    {
        GameObject go = new GameObject("Efectos");
        go.AddComponent<TimeControl>();
        Effects effects = go.AddComponent<Effects>();

        ParticleSystem petals = new GameObject("Pétalos").AddComponent<ParticleSystem>();
        petals.transform.SetParent(go.transform, false);
        ParticleSystem.MainModule main = petals.main;
        main.playOnAwake = true; // Siempre andando: los pétalos los suelta Effects cuando hacen falta
        main.loop = true;
        main.maxParticles = 2000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.45f;
        main.startRotation3D = true;
        ParticleSystem.EmissionModule emission = petals.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = petals.shape;
        shape.enabled = false;
        ParticleSystem.LimitVelocityOverLifetimeModule air = petals.limitVelocityOverLifetime; // El aire los frena
        air.enabled = true;
        air.limit = 1.5f;
        air.dampen = 0.08f;
        ParticleSystem.SizeOverLifetimeModule size = petals.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f)));
        ParticleSystemRenderer renderer = petals.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = SaveMesh("Pétalo", PetalMesh());
        renderer.alignment = ParticleSystemRenderSpace.World;
        renderer.sharedMaterial = glow;

        Set(effects, "petals", petals);
        Set(effects, "ringMesh", SaveMesh("Onda", RingMesh()));
        Set(effects, "glow", glow);
    }

    private static Mesh PetalMesh()
    {
        Vector3[] v =
        {
            new Vector3(0f, 0f, -0.5f), new Vector3(-0.32f, 0.1f, -0.1f), new Vector3(0.32f, 0.1f, -0.1f),
            new Vector3(-0.3f, 0.12f, 0.3f), new Vector3(0.3f, 0.12f, 0.3f), new Vector3(0f, 0.05f, 0.5f), new Vector3(0f, 0f, 0.05f)
        };
        return MakeMesh(v, Enumerable.Repeat(Color.white, v.Length).ToArray(), new[] { 0, 1, 6, 0, 6, 2, 1, 3, 6, 6, 4, 2, 3, 5, 6, 6, 5, 4 });
    }

    // Aro plano de radio 1, transparente por dentro
    private static Mesh RingMesh()
    {
        const int sides = 48;
        Vector3[] v = new Vector3[sides * 2];
        Color[] c = new Color[sides * 2];
        int[] t = new int[sides * 6];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v[i * 2] = d * 0.7f;
            v[i * 2 + 1] = d;
            c[i * 2] = new Color(1f, 1f, 1f, 0f);
            c[i * 2 + 1] = Color.white;
            int n = (i + 1) % sides;
            int[] quad = { i * 2, n * 2, i * 2 + 1, i * 2 + 1, n * 2, n * 2 + 1 };
            quad.CopyTo(t, i * 6);
        }
        return MakeMesh(v, c, t);
    }

    private static Mesh MakeMesh(Vector3[] vertices, Color[] colors, int[] triangles)
    {
        Mesh mesh = new Mesh { vertices = vertices, colors = colors, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Enemigo ----------

    private static Enemy BuildEnemy()
    {
        GameObject root = new GameObject("Estatua");
        GameObject model = PlaceModel("Estatua", root.transform, 1.08f);
        Material stone = CharacterMaterial("Estatua", "Estatua", false);
        stone.SetColor("_RimColor", new Color(0.8f, 0.55f, 0.9f));
        SkinnedMeshRenderer body = model.GetComponentsInChildren<SkinnedMeshRenderer>().First();
        body.sharedMaterials = body.sharedMaterials.Select(m => stone).ToArray();
        body.updateWhenOffscreen = true;

        Animator animator = GetAnimator(model);
        animator.runtimeAnimatorController = BuildController("Estatua", false, model);

        Enemy enemy = root.AddComponent<Enemy>();
        Set(enemy, "animator", animator);
        Set(enemy, "body", body);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Generated + "/Estatua.prefab");
        Object.DestroyImmediate(root);
        return prefab.GetComponent<Enemy>();
    }

    // ---------- Jugador ----------

    private static void BuildPlayer(Vector3 eye, Enemy enemy, Material glow)
    {
        GameObject root = new GameObject("El Sujeto");
        root.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0f), Quaternion.LookRotation(Arena.Flat(eye).normalized));
        GameObject model = PlaceModel("Sujeto", root.transform, 1f);

        Material body = CharacterMaterial("Sujeto", "Sujeto", false);
        Material heart = CharacterMaterial("Corazon", "Sujeto", false);
        heart.SetTexture("_GlowTex", Load<Texture2D>(Textures + "/Sujeto_color.png"));
        heart.SetFloat("_Glow", 1.3f);

        string[] weapons = { "Tijeras", "Capilla", "Regadera" };   // En el orden de Weapon
        string[] boneNames = { "tijeras", "capilla", "regadera" };
        Transform[] bones = new Transform[3], tips = new Transform[3];
        Renderer[] renderers = new Renderer[3];
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            renderer.updateWhenOffscreen = true;
            int w = Array.FindIndex(weapons, n => renderer.name == "Arma_" + n);
            if (w < 0)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m != null && m.name.StartsWith("Corazon") ? heart : body).ToArray();
                continue;
            }
            Material material = CharacterMaterial("Arma_" + weapons[w], weapons[w], true);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => material).ToArray();
            renderers[w] = renderer;
            bones[w] = Need(model.transform, boneNames[w]);
            tips[w] = new GameObject("Punta").transform;
            Transform holder = w == 2 ? Need(model.transform, "rosa") : bones[w];
            tips[w].SetParent(holder, false);
            if (w != 2) tips[w].localPosition = FarthestPoint(renderer, bones[w]);
        }
        if (renderers.Any(r => r == null)) problems.Add("Falta alguna de las tres armas en Sujeto.fbx.");

        Animator animator = GetAnimator(model);
        animator.runtimeAnimatorController = BuildController("Sujeto", true, model);

        WeaponTrail trail = new GameObject("Estela").AddComponent<WeaponTrail>();
        MeshRenderer trailRenderer = trail.GetComponent<MeshRenderer>();
        trailRenderer.sharedMaterial = glow;
        trailRenderer.shadowCastingMode = ShadowCastingMode.Off;

        WeaponRack rack = root.AddComponent<WeaponRack>();
        Set(rack, "bones", bones);
        Set(rack, "tips", tips);
        Set(rack, "renderers", renderers);
        Set(rack, "trail", trail);

        Player player = root.AddComponent<Player>();
        Finisher finisher = root.AddComponent<Finisher>();

        GameObject eyeObject = new GameObject("Main Camera") { tag = "MainCamera" };
        eyeObject.AddComponent<AudioListener>();
        Camera camera = eyeObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 1500f;
        CombatCamera view = eyeObject.AddComponent<CombatCamera>();
        Set(view, "player", player);

        Material water = SaveMaterial("Agua de la regadera", "Oneiro/Brillo");
        water.color = new Color(0.55f, 0.82f, 1f, 0.95f);
        Set(player, "animator", animator);
        Set(player, "rack", rack);
        Set(player, "view", view);
        Set(player, "finisher", finisher);
        Set(player, "spine", Need(model.transform, "columna"));
        Set(player, "shotMaterial", water);
        Set(finisher, "player", player);

        GameObject game = new GameObject("Partida");
        Waves waves = game.AddComponent<Waves>();
        Set(waves, "player", player);
        Set(waves, "enemyPrefab", enemy);
        CombatHud hud = game.AddComponent<CombatHud>();
        Set(hud, "player", player);
        Set(hud, "waves", waves);
    }

    // La punta del arma: el vértice más lejano del puño, medido en el espacio del hueso
    private static Vector3 FarthestPoint(SkinnedMeshRenderer renderer, Transform bone)
    {
        int index = Array.IndexOf(renderer.bones, bone);
        if (index < 0)
        {
            problems.Add($"El hueso {bone.name} no mueve a {renderer.name}.");
            return Vector3.up;
        }
        Matrix4x4 toBone = renderer.sharedMesh.bindposes[index];
        return renderer.sharedMesh.vertices.Select(v => toBone.MultiplyPoint3x4(v)).OrderByDescending(v => v.sqrMagnitude).First();
    }

    // ---------- Modelos ----------

    // Pone el modelo mirando hacia adelante y con su altura, sin importar cómo lo haya girado o escalado el importador
    private static GameObject PlaceModel(string name, Transform parent, float size)
    {
        Transform pivot = new GameObject("Modelo").transform;
        pivot.SetParent(parent, false);
        pivot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        GameObject model = Object.Instantiate(Load<GameObject>($"{ModelFolder}/{name}.fbx"));
        model.name = name;
        model.transform.SetParent(pivot, false);

        Transform head = Need(model.transform, "cabeza"), front = Need(model.transform, "estola1"), back = Need(model.transform, "falda1.atrR"), back2 = Need(model.transform, "falda1.atrL");
        float height = head.position.y;
        if (height < 0.001f) problems.Add($"{name}.fbx no quedó de pie.");
        else pivot.localScale = Vector3.one * (1.52f * size / height);

        Vector3 facing = Arena.Flat(front.position - (back.position + back2.position) * 0.5f);
        pivot.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(facing, Vector3.forward, Vector3.up), Vector3.up);
        pivot.localRotation = pivot.rotation; // El padre puede estar girado
        return model;
    }

    private static Animator GetAnimator(GameObject model)
    {
        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return animator;
    }

    // ---------- Animaciones ----------

    // Un estado por movimiento, con su mismo nombre: quién va después de quién lo decide el código
    private static AnimatorController BuildController(string name, bool player, GameObject model)
    {
        Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath($"{ModelFolder}/{name}.fbx")
            .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);

        string path = $"{Generated}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (AnimationClip clip in clips.Values)
        {
            AnimatorState state = machine.AddState(clip.name);
            state.motion = clip;
            if (clip.name == (player ? "Quieto_T" : "Quieto")) machine.defaultState = state;
        }

        string[] needed = player
            ? Attacks.All.Keys.Concat(new[] { "Quieto_T", "Quieto_M", "Correr_T", "Correr_M", "Esquivar", "Herido", "Morir", "Apuntar", "ApuntarAdelante", "ApuntarAtras", "ApuntarDerecha", "ApuntarIzquierda", "Disparo", "DisparoFuerte", "RemateEspera", "RemateTijera", "RemateMartillo", "RemateDisparo" }).ToArray()
            : new[] { "Quieto", "Andar", "Atacar", "GolpeA", "GolpeB", "Aire", "Tirado", "Aturdida", "Morir", "RemateTijera", "RemateMartillo", "RemateDisparo" };
        string[] missing = needed.Where(n => !clips.ContainsKey(n)).ToArray();
        if (missing.Length > 0)
        {
            problems.Add($"A {name}.fbx le faltan movimientos: {string.Join(", ", missing)}");
            return controller;
        }
        if (!player) return controller;

        // Caminar apuntando mezcla cuatro direcciones
        controller.AddParameter("X", AnimatorControllerParameterType.Float);
        controller.AddParameter("Y", AnimatorControllerParameterType.Float);
        controller.CreateBlendTreeInController("ModoDisparo", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.SimpleDirectional2D;
        tree.blendParameter = "X";
        tree.blendParameterY = "Y";
        tree.AddChild(clips["Apuntar"], Vector2.zero);
        tree.AddChild(clips["ApuntarAdelante"], Vector2.up);
        tree.AddChild(clips["ApuntarAtras"], Vector2.down);
        tree.AddChild(clips["ApuntarDerecha"], Vector2.right);
        tree.AddChild(clips["ApuntarIzquierda"], Vector2.left);

        // El retroceso del disparo solo mueve del torso para arriba, así se puede disparar caminando
        AvatarMask mask = new AvatarMask { name = "Torso" };
        mask.AddTransformPath(model.transform, true);
        for (int i = 0; i < mask.transformCount; i++) mask.SetTransformActive(i, mask.GetTransformPath(i).Contains("/columna"));
        AssetDatabase.AddObjectToAsset(mask, controller);

        AnimatorStateMachine torso = new AnimatorStateMachine { name = "Torso", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(torso, controller);
        AnimatorState nothing = torso.AddState("Nada");
        torso.defaultState = nothing;
        foreach (string shot in new[] { "Disparo", "DisparoFuerte" })
        {
            AnimatorState state = torso.AddState(shot);
            state.motion = clips[shot];
            AnimatorStateTransition back = state.AddTransition(nothing);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.hasFixedDuration = true;
            back.duration = 0.08f;
        }
        controller.AddLayer(new AnimatorControllerLayer
        {
            name = "Torso", stateMachine = torso, avatarMask = mask, defaultWeight = 1f, blendingMode = AnimatorLayerBlendingMode.Override
        });
        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------- Ayudas ----------

    private static Material CharacterMaterial(string name, string texture, bool weapon)
    {
        Material material = SaveMaterial(name, "Oneiro/Personaje");
        material.mainTexture = Load<Texture2D>($"{Textures}/{texture}_color.png");
        if (!weapon) return material;
        material.SetTexture("_BumpMap", Load<Texture2D>($"{Textures}/{texture}_normal.png"));
        material.SetTexture("_GlowTex", Load<Texture2D>($"{Textures}/{texture}_luz.png"));
        return material;
    }

    private static Material SaveMaterial(string name, string shader)
    {
        string path = $"{Generated}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }
        material = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = $"{Generated}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new FileNotFoundException("Falta " + path);
        return asset;
    }

    private static Transform Find(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }

    private static Transform Need(Transform root, string name)
    {
        Transform found = Find(root, name);
        if (found == null) throw new Exception($"No está el hueso \"{name}\" en {root.name}");
        return found;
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
        else property.objectReferenceValue = values[0];
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}

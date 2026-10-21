using System.Collections.Generic;
using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DreamBuildKit;

// Construye el camino al laberinto con la estética de la plaza del ojo:
// sales del marco dorado sobre un resto de la plaza, caminas por un camino de losas
// entre campos de rosas low-poly, bajo arcos cada vez más rotos y estatuas encapuchadas
// que giran para mirarte. La música se apaga, cruzas un laberinto de setos y llegas a
// una iglesia de madera que encoge a medida que te acercas. El ojo te mira desde el cielo.
// Cámaras fijas estilo God of War. El marco del principio te devuelve a la plaza.
// Menú: Oneiro > Construir camino al laberinto. Crea Assets/Scenes/CaminoAlLaberinto.unity.
//
// Recorrido hacia +Z:  marco (z -2) · camino (z 5-115) · laberinto (z 115-143) · iglesia (z 165)
public static class RoseApproachBuilder
{
    public const string ScenePath = "Assets/Scenes/CaminoAlLaberinto.unity";
    public const string ArrivalFromPlaza = "Llegada desde la plaza";

    private const float PathEndZ = 115f;
    private const int MazeSize = 7;           // Celdas por lado
    private const float MazeCell = 4f;
    private const float MazeOriginX = -MazeSize * MazeCell / 2f;
    private const float MazeOriginZ = PathEndZ;
    private const float MazeEndZ = MazeOriginZ + MazeSize * MazeCell;
    private const float ChurchZ = 165f;
    private const float HedgeHeight = 2.6f;
    private const float HedgeThickness = 0.8f;
    private const float FieldHalfWidth = 17f;  // Hasta dónde se puede caminar entre las rosas

    private static readonly Vector3 FramePosition = new Vector3(0f, 0f, -2f);
    private static readonly Vector3 DestinationOrigin = new Vector3(0f, -400f, 0f);
    private static readonly Vector3[] Statues =
    {
        new Vector3(3.6f, 0f, 16f), new Vector3(-3.6f, 0f, 38f), new Vector3(3.6f, 0f, 62f),
        new Vector3(-3.6f, 0f, 87f), new Vector3(3.6f, 0f, 108f),
    };

    private static Batcher roses;

    [MenuItem("Oneiro/Construir camino al laberinto")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Camino al laberinto",
                "La escena CaminoAlLaberinto ya existe. ¿Reemplazarla? Se perderán los cambios que hiciste en ella.",
                "Reemplazar", "Cancelar"))
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Begin("Assets/CaminoAlLaberinto", "Camino al laberinto", 12); // Siempre el mismo campo y el mismo laberinto
        roses = new Batcher();

        Environment(0.0085f); // Menos niebla que en la plaza: la iglesia tiene que verse desde el principio
        BuildArrival();
        BuildPath();
        BuildArches();
        BuildStatues();
        BuildRoseFields();
        GenerateMaze(out bool[,] eastWalls, out bool[,] northWalls);
        BuildMaze(eastWalls, northWalls);
        BuildChurch();
        BuildSky();
        BuildBorders();
        roses.Flush("Rosas (mallas unidas)", Root);
        Petals("Pétalos del camino", 320, () =>
        {
            float z = Range(4f, ChurchZ - 3f);
            return z > MazeOriginZ - 0.5f && z < MazeEndZ + 0.5f ? (Vector3?)null : new Vector3(Range(-1.4f, 1.4f), 0.05f, z);
        });

        Transform player = Player(new Vector3(0f, 1.05f, 0.5f), 0f, 3.5f).transform; // Más lento: esta caminata no tiene prisa
        BuildCameras(player);
        BuildAudio();

        SceneIntroMessage intro = Root.gameObject.AddComponent<SceneIntroMessage>();
        SetString(intro, "message", "Del otro lado del marco, la música se va apagando. Camina hacia la iglesia.");

        EditorSceneManager.SaveScene(scene, ScenePath);
        EyePlazaBuilder.AddToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player.gameObject;

        EditorUtility.DisplayDialog("Camino al laberinto",
            "Listo. Se creó la escena CaminoAlLaberinto.\n\nCamina hacia la iglesia. Sin prisa.\n" +
            "El marco dorado del principio te devuelve a la plaza.", "Vamos");
    }

    // ---------- La llegada: un resto de la plaza y el marco por el que saliste ----------

    private static void BuildArrival()
    {
        Transform arrival = Group("Llegada");
        Box("Resto de la plaza", arrival, new Vector3(0f, -0.23f, -0.5f), new Vector3(9f, 0.5f, 9f), Mat("Damero", Color.white, CheckerTexture(), 1.5f));
        Material stone = StoneMat();
        for (int i = 0; i < 10; i++)
        {
            float angle = Range(0f, 360f);
            Vector3 position = new Vector3(0f, 0f, -0.5f) + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Range(4.8f, 6f);
            if (Mathf.Abs(position.x) < 2.2f && position.z > 0f) continue; // Que no caigan sobre el camino
            Box("Baldosa rota", arrival, position + Vector3.up * Range(-0.1f, 0.15f), new Vector3(Range(0.6f, 1.3f), Range(0.2f, 0.5f), Range(0.6f, 1.3f)),
                stone, rotation: Quaternion.Euler(Range(-12f, 12f), Range(0f, 90f), Range(-12f, 12f)));
        }

        // El marco mira hacia -Z: de frente lo ves al darte vuelta, y a través de él, la plaza
        GoldenFrame("Marco dorado (a la plaza)", FramePosition, 180f, DestinationOrigin, BuildPlazaGlimpse,
            EyePlazaBuilder.ScenePath, EyePlazaBuilder.ArrivalFromPath, ArrivalFromPlaza, FogColor, true,
            "El marco no lleva a ningún lado todavía. (Genera la plaza con Oneiro > Construir plaza del ojo.)");
        PointLight("Brillo del marco", arrival, FramePosition + new Vector3(0f, 2f, 0.8f), new Color(1f, 0.85f, 0.6f), 0.8f, 4f);
    }

    // Lo que se ve a través del marco: la plaza, con su fuente y la casa de la puerta rosa
    private static void BuildPlazaGlimpse(Transform d)
    {
        Quaternion r = d.rotation;
        Vector3 W(float x, float y, float z) => d.TransformPoint(new Vector3(x, y, z));

        Box("Damero", d, W(0f, -0.25f, 9f), new Vector3(22f, 0.5f, 22f), Mat("Damero", Color.white, CheckerTexture(), 1.5f), collider: false, r);
        Material pale = PaleStoneMat();
        Shape("Fuente", d, Frustum(8, 5.2f, 5.2f, 0.3f), W(1f, 0f, 10f), r * Quaternion.Euler(0f, 22.5f, 0f), Vector3.one, pale);
        Shape("Fuente", d, Frustum(8, 4.2f, 4.2f, 1.2f), W(1f, 0.3f, 10f), r * Quaternion.Euler(0f, 22.5f, 0f), Vector3.one, pale);
        HoodedStatue("Estatua", d, W(1f, 1.5f, 10f), 0f, 1f, crown: true, watches: false); // Mira hacia el marco
        Box("Casa", d, W(-11f, 4.5f, 8f), new Vector3(6f, 9f, 16f), StoneMat(), collider: false, r);
        Box("Puerta rosa", d, W(-7.95f, 1.4f, 4f), new Vector3(0.12f, 2.8f, 1.6f), Mat("Puerta rosa", new Color(0.9f, 0.68f, 0.74f)), collider: false, r);
        FloatingRuin(d, W(10f, 9f, 26f));
    }

    // ---------- El camino de losas ----------

    private static void BuildPath()
    {
        Box("Campo", Root, new Vector3(0f, -0.25f, 110f), new Vector3(300f, 0.5f, 320f), RoseFieldMat(40f));

        Transform path = Group("Camino de losas");
        Material slabs = Mat("Losas", Color.white, PathTexture(), 1f);
        void Segment(float fromZ, float toZ)
        {
            for (float z = fromZ; z < toZ; z += 3f)
            {
                Box("Losa", path, new Vector3(Range(-0.05f, 0.05f), 0.02f, z + 1.5f), new Vector3(3f, 0.04f, 3f), slabs, collider: false,
                    Quaternion.Euler(0f, Range(-1.5f, 1.5f), 0f));
            }
        }
        Segment(4f, PathEndZ);
        Segment(MazeEndZ, ChurchZ - 1f);
    }

    // Cuatro arcos de piedra a lo largo del camino, cada uno más roto que el anterior
    private static void BuildArches()
    {
        Transform arches = Group("Arcos");
        Material stone = PaleStoneMat();
        float[] zs = { 25f, 50f, 75f, 100f };
        for (int i = 0; i < zs.Length; i++)
        {
            float z = zs[i];
            float ruin = i / 3f; // 0 entero, 1 casi caído
            Box("Columna", arches, new Vector3(-2.4f, 2.2f, z), new Vector3(0.7f, 4.4f, 0.7f), stone);
            float rightHeight = Mathf.Lerp(4.4f, 2.2f, ruin);
            Box("Columna", arches, new Vector3(2.4f, rightHeight / 2f, z), new Vector3(0.7f, rightHeight, 0.7f), stone);
            if (i < 3)
            {
                Box("Dintel", arches, new Vector3(0f, 4.75f, z), new Vector3(5.5f, 0.7f, 0.7f), stone,
                    rotation: Quaternion.Euler(0f, 0f, -ruin * 9f));
            }
            else
            {
                // El último dintel ya cayó: está tirado junto al camino
                Box("Dintel caído", arches, new Vector3(3.6f, 0.35f, z + 1.2f), new Vector3(5.5f, 0.7f, 0.7f), stone,
                    rotation: Quaternion.Euler(0f, 62f, 4f));
            }
            Box("Estandarte", arches, new Vector3(-2.4f, 3.2f, z - 0.4f), new Vector3(0.6f, 2.2f, 0.05f), Mat("Estandarte", new Color(0.62f, 0.16f, 0.24f)), collider: false);
        }
    }

    // Estatuas encapuchadas junto al camino: te siguen con la mirada (sin rostro)
    private static void BuildStatues()
    {
        Transform group = Group("Estatuas que miran");
        foreach (Vector3 p in Statues)
        {
            Shape("Pedestal", group, Frustum(8, 0.75f, 0.65f, 0.5f), p, Quaternion.identity, Vector3.one, PaleStoneMat(), collider: true);
            HoodedStatue("Estatua encapuchada", group, p + Vector3.up * 0.5f, p.x > 0f ? -90f : 90f, 0.85f, crown: false, watches: true);
        }
    }

    // ---------- Miles de rosas low-poly, unidas en pocas mallas para que no pese ----------

    private static void BuildRoseFields()
    {
        void Field(float fromZ, float toZ, float maxX)
        {
            for (float z = fromZ; z < toZ; z += 1.25f)
            {
                for (float x = 2.6f; x < maxX; x += 1.25f)
                {
                    foreach (float sign in new[] { 1f, -1f })
                    {
                        Vector3 p = new Vector3(sign * x + Range(-0.35f, 0.35f), 0f, z + Range(-0.35f, 0.35f));
                        if (NearStatueOrArch(p)) continue;
                        roses.Bush(p, RandomRoseColor(), 2);
                    }
                }
            }
        }
        Field(5f, PathEndZ - 1.5f, 15f);
        Field(MazeEndZ + 1.5f, ChurchZ - 3f, 10.5f);
    }

    private static bool NearStatueOrArch(Vector3 p)
    {
        foreach (Vector3 s in Statues)
        {
            if ((new Vector2(p.x, p.z) - new Vector2(s.x, s.z)).sqrMagnitude < 1.4f * 1.4f) return true;
        }
        foreach (float z in new[] { 25f, 50f, 75f, 100f })
        {
            if (Mathf.Abs(p.z - z) < 1f && Mathf.Abs(Mathf.Abs(p.x) - 2.4f) < 1f) return true;
        }
        return Mathf.Abs(p.z - 101.2f) < 1.5f && p.x > 0.8f && p.x < 6.5f; // El dintel caído
    }

    private static Color RandomRoseColor()
    {
        float r = Range(0f, 1f);
        if (r < 0.05f) return RoseBlue;
        if (r < 0.15f) return RoseLilac;
        if (r < 0.55f) return RoseRed;
        return RosePink;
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

            Vector2Int next = options[Mathf.Min(options.Count - 1, (int)Range(0f, options.Count))];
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
        Transform maze = Group("Laberinto de rosas");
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

        // Arcos de piedra en la entrada y en la salida
        Material stone = PaleStoneMat();
        foreach (float z in new[] { MazeOriginZ, MazeEndZ })
        {
            foreach (float x in new[] { -2.1f, 2.1f })
            {
                Box("Columna", maze, new Vector3(x, 1.8f, z), new Vector3(0.6f, 3.6f, 0.9f), stone);
            }
            Box("Dintel", maze, new Vector3(0f, 3.85f, z), new Vector3(4.8f, 0.5f, 0.9f), stone);
        }

        // Dos estatuas escondidas en rincones del laberinto, que también te miran
        Cell(maze, 0, MazeSize - 1);
        Cell(maze, MazeSize - 1, 2);
    }

    private static void Cell(Transform maze, int x, int y)
    {
        Vector3 center = new Vector3(MazeOriginX + (x + 0.5f) * MazeCell, 0f, MazeOriginZ + (y + 0.5f) * MazeCell);
        HoodedStatue("Estatua del laberinto", maze, center, 180f, 0.7f, crown: false, watches: true);
    }

    // Un tramo de seto con rosas asomando por arriba y por los lados
    private static void Hedge(Transform parent, Vector3 center, bool alongX)
    {
        float length = MazeCell + HedgeThickness;
        Vector3 size = alongX ? new Vector3(length, HedgeHeight, HedgeThickness) : new Vector3(HedgeThickness, HedgeHeight, length);
        Box("Seto", parent, center + Vector3.up * HedgeHeight / 2f, size, Mat("Seto", Color.white, HedgeTexture(), 1f));

        Vector3 along = alongX ? Vector3.right : Vector3.forward;
        Vector3 side = alongX ? Vector3.forward : Vector3.right;
        for (int i = 0; i < 8; i++)
        {
            float t = Range(-length / 2f, length / 2f);
            bool onTop = Chance(0.45f);
            Vector3 outward = side * (Chance(0.5f) ? -1f : 1f);
            Vector3 position = onTop
                ? center + along * t + Vector3.up * (HedgeHeight - 0.05f) + side * Range(-0.3f, 0.3f)
                : center + along * t + Vector3.up * Range(0.6f, HedgeHeight - 0.3f) + outward * (HedgeThickness / 2f - 0.05f);
            Quaternion rotation = onTop
                ? Quaternion.Euler(Range(-20f, 20f), Range(0f, 360f), 0f)
                : Quaternion.LookRotation(Vector3.up, outward); // La copa de la rosa (su eje Y) asoma hacia afuera
            roses.Add(RoseMesh(), RoseMaterial(RandomRoseColor()), position, rotation, Vector3.one * Range(0.45f, 0.65f));
        }
    }

    // ---------- La iglesia de madera ----------

    private static void BuildChurch()
    {
        // El pivote está en la base del frente: al encoger, la puerta se queda en su sitio
        Transform church = Group("Iglesia de madera");
        church.position = new Vector3(0f, 0f, ChurchZ);
        Vector3 W(float x, float y, float z) => church.TransformPoint(new Vector3(x, y, z));

        Material wood = Mat("Madera", Color.white, WoodTexture(), 1f);
        Material darkWood = Mat("Madera oscura", Color.white, DarkWoodTexture(), 1f);
        Material glow = Mat("Vitral", new Color(0.95f, 0.62f, 0.75f), emission: true);

        Box("Nave", church, W(0f, 11f, 20f), new Vector3(24f, 22f, 40f), wood);
        Box("Tejado izquierdo", church, W(-6.5f, 26f, 20f), new Vector3(15f, 1f, 41f), darkWood, collider: false, Quaternion.Euler(0f, 0f, 38f));
        Box("Tejado derecho", church, W(6.5f, 26f, 20f), new Vector3(15f, 1f, 41f), darkWood, collider: false, Quaternion.Euler(0f, 0f, -38f));
        Box("Torre", church, W(0f, 22f, 3f), new Vector3(9f, 44f, 9f), wood);
        Shape("Aguja", church, Frustum(4, 4.6f, 0.1f, 18f), W(0f, 44f, 3f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, darkWood);
        Box("Cruz", church, W(0f, 64f, 3f), new Vector3(0.6f, 6f, 0.6f), darkWood, collider: false);
        Box("Cruz brazo", church, W(0f, 65f, 3f), new Vector3(3f, 0.6f, 0.6f), darkWood, collider: false);
        Box("Puerta", church, W(0f, 4.5f, -1.6f), new Vector3(5f, 9f, 0.4f), Mat("Puerta encendida", new Color(1f, 0.6f, 0.75f), emission: true));
        Shape("Rosetón", church, Frustum(8, 2.6f, 2.6f, 0.3f), W(0f, 32f, -1.5f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one, glow);
        Box("Ventana izquierda", church, W(-8f, 12f, -0.1f), new Vector3(2f, 8f, 0.2f), glow, collider: false);
        Box("Ventana derecha", church, W(8f, 12f, -0.1f), new Vector3(2f, 8f, 0.2f), glow, collider: false);
        PointLight("Luz de la puerta", church, W(0f, 3f, -4f), new Color(1f, 0.6f, 0.75f), 2f, 9f);

        ShrinkOnApproach shrink = church.gameObject.AddComponent<ShrinkOnApproach>();
        SetVector3(shrink, "from", new Vector3(0f, 0f, MazeEndZ));
        SetVector3(shrink, "to", new Vector3(0f, 0f, ChurchZ - 2f));
        SetFloat(shrink, "minScale", 0.25f);

        // La puerta, ya de tu tamaño cuando llegas (no encoge con la iglesia)
        GameObject end = new GameObject("Puerta de la iglesia");
        end.transform.SetParent(Root, false);
        end.transform.position = new Vector3(0f, 0f, ChurchZ - 1.5f);
        SphereCollider zone = end.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 2f;
        zone.center = Vector3.up;
        InteractableObject examine = end.AddComponent<InteractableObject>();
        SetString(examine, "promptLabel", "Entrar");
        SetString(examine, "examineMessage",
            "Desde lejos era inmensa. Ahora la puerta es de tu tamaño. Dentro se oye un latido. (Fin del prototipo.)");
    }

    // ---------- El cielo: el ojo sobre la iglesia, nubes y ruinas ----------

    private static void BuildSky()
    {
        Transform sky = Group("Cielo");
        SkyEyeInClouds(sky, new Vector3(0f, 85f, 250f), new Vector3(0f, 0f, 60f), 70f);
        FarClouds(sky, new Vector3(0f, 0f, 90f), new Vector3(0f, 2f, 60f), 22, 70f, 150f);

        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            FloatingRuin(sky, new Vector3(side * Range(28f, 45f), Range(10f, 24f), 20f + i * 18f + Range(-5f, 5f)));
        }
    }

    // ---------- Bordes: el sueño termina donde terminan las rosas ----------

    private static void BuildBorders()
    {
        Transform borders = Group("Bordes");
        float w = FieldHalfWidth, mazeHalf = MazeSize * MazeCell / 2f + HedgeThickness / 2f, endHalf = 11f;
        InvisibleWall(borders, new Vector2(-w, -5.5f), new Vector2(w, -5.5f));
        InvisibleWall(borders, new Vector2(-w, -5.5f), new Vector2(-w, MazeOriginZ));
        InvisibleWall(borders, new Vector2(w, -5.5f), new Vector2(w, MazeOriginZ));
        InvisibleWall(borders, new Vector2(-w, MazeOriginZ), new Vector2(-mazeHalf, MazeOriginZ));
        InvisibleWall(borders, new Vector2(mazeHalf, MazeOriginZ), new Vector2(w, MazeOriginZ));
        InvisibleWall(borders, new Vector2(-mazeHalf, MazeEndZ), new Vector2(-endHalf, MazeEndZ));
        InvisibleWall(borders, new Vector2(endHalf, MazeEndZ), new Vector2(mazeHalf, MazeEndZ));
        InvisibleWall(borders, new Vector2(-endHalf, MazeEndZ), new Vector2(-endHalf, ChurchZ + 8f));
        InvisibleWall(borders, new Vector2(endHalf, MazeEndZ), new Vector2(endHalf, ChurchZ + 8f));
        InvisibleWall(borders, new Vector2(-endHalf, ChurchZ + 8f), new Vector2(endHalf, ChurchZ + 8f));
    }

    // ---------- Cámaras estilo God of War ----------

    private static void BuildCameras(Transform player)
    {
        // 1. Desde detrás del marco: a través de él ves el camino y, al fondo, la iglesia
        CinemachineVirtualCamera arrival = FixedCamera("Cámara 1 - la llegada", new Vector3(-2f, 3.2f, -7.5f), new Vector3(0f, 1.5f, 30f), 45f);
        CameraArea(arrival, new Vector2(-FieldHalfWidth, -5.5f), new Vector2(FieldHalfWidth, 30f));

        // 2. Cámara sobre un riel, de lado: te acompaña mientras caminas
        CinemachineVirtualCamera rail = FixedCamera("Cámara 2 - el riel", new Vector3(12f, 3.5f, 30f), new Vector3(0f, 1f, 40f), 45f);
        GameObject railObject = new GameObject("Riel de la cámara");
        railObject.transform.SetParent(Root, false);
        CinemachineSmoothPath track = railObject.AddComponent<CinemachineSmoothPath>();
        track.m_Waypoints = new[]
        {
            new CinemachineSmoothPath.Waypoint { position = new Vector3(12f, 3.5f, 28f) },
            new CinemachineSmoothPath.Waypoint { position = new Vector3(13f, 4.5f, 52f) },
            new CinemachineSmoothPath.Waypoint { position = new Vector3(11f, 3f, 74f) },
        };
        rail.Follow = player;
        CinemachineTrackedDolly dolly = rail.AddCinemachineComponent<CinemachineTrackedDolly>();
        dolly.m_Path = track;
        CinemachineTrackedDolly.AutoDolly autoDolly = dolly.m_AutoDolly;
        autoDolly.m_Enabled = true;
        dolly.m_AutoDolly = autoDolly;
        Composer(rail, player, 0.42f, 0.62f);
        CameraArea(rail, new Vector2(-FieldHalfWidth, 30f), new Vector2(FieldHalfWidth, 72f));

        // 3. Teleobjetivo bajo, desde atrás: la iglesia se ve inmensa sobre ti
        CinemachineVirtualCamera tele = FixedCamera("Cámara 3 - el teleobjetivo", new Vector3(1.9f, 1.5f, 69f), new Vector3(0f, 1f, 90f), 26f);
        Composer(tele, player, 0.5f, 0.8f);
        CameraArea(tele, new Vector2(-FieldHalfWidth, 72f), new Vector2(FieldHalfWidth, MazeOriginZ - 1f));

        // 4. El laberinto: una cámara alta por cada cuarto, que gira para seguirte
        float half = MazeSize * MazeCell / 2f + 1f;
        float midZ = MazeOriginZ + MazeSize * MazeCell / 2f;
        MazeCamera("Cámara 4 - laberinto SO", new Vector3(-half - 3f, 15f, MazeOriginZ - 4f), player, new Vector2(-half, MazeOriginZ - 1f), new Vector2(0f, midZ));
        MazeCamera("Cámara 5 - laberinto SE", new Vector3(half + 3f, 15f, MazeOriginZ - 4f), player, new Vector2(0f, MazeOriginZ - 1f), new Vector2(half, midZ));
        MazeCamera("Cámara 6 - laberinto NO", new Vector3(-half - 3f, 15f, midZ - 2f), player, new Vector2(-half, midZ), new Vector2(0f, MazeEndZ + 1f));
        MazeCamera("Cámara 7 - laberinto NE", new Vector3(half + 3f, 15f, midZ - 2f), player, new Vector2(0f, midZ), new Vector2(half, MazeEndZ + 1f));

        // 5. Saliendo del laberinto: desde abajo, mirando la iglesia que encoge
        CinemachineVirtualCamera end = FixedCamera("Cámara 8 - la iglesia", new Vector3(2.2f, 1.3f, MazeEndZ + 1.5f), new Vector3(0f, 6f, ChurchZ), 55f);
        Composer(end, player, 0.5f, 0.82f);
        CameraArea(end, new Vector2(-12f, MazeEndZ + 1f), new Vector2(12f, ChurchZ + 8f));

        MainCamera(arrival);
    }

    private static void MazeCamera(string name, Vector3 position, Transform player, Vector2 min, Vector2 max)
    {
        Vector2 center = (min + max) / 2f;
        CinemachineVirtualCamera cam = FixedCamera(name, position, new Vector3(center.x, 0f, center.y), 45f);
        Composer(cam, player, 0.5f, 0.55f);
        CameraArea(cam, min, max);
    }

    // ---------- Música que se apaga ----------

    private static void BuildAudio()
    {
        GameObject music = new GameObject("Música que se apaga");
        music.transform.SetParent(Root, false);
        music.AddComponent<AudioSource>();
        AmbientDrone drone = music.AddComponent<AmbientDrone>();
        SetVector3(drone, "from", new Vector3(0f, 0f, 4f));
        SetVector3(drone, "to", new Vector3(0f, 0f, PathEndZ));
    }
}

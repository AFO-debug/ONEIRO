using System.Collections.Generic;
using UnityEngine;

// La estela que deja el filo: una cinta entre la mitad y la punta del arma.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[DefaultExecutionOrder(200)] // Después de que la animación y WeaponRack muevan el arma
public class WeaponTrail : MonoBehaviour
{
    private struct Sample
    {
        public Vector3 Base, Tip;
        public float Time;
    }

    private const float Life = 0.13f;
    private const int Steps = 4; // Puntos intermedios, para que las vueltas rápidas no se vean cuadradas

    private readonly List<Sample> samples = new List<Sample>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();

    private Transform hilt, tip;
    private Color color;
    private bool emitting;
    private Mesh mesh;

    void Awake()
    {
        mesh = new Mesh { name = "Estela" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy() => Destroy(mesh);

    public void Begin(Transform hilt, Transform tip, Color color)
    {
        this.hilt = hilt;
        this.tip = tip;
        this.color = color;
        if (!emitting) samples.Clear();
        emitting = true;
    }

    public void End() => emitting = false;

    void LateUpdate()
    {
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // Los puntos están en el mundo
        if (emitting)
        {
            samples.Add(new Sample { Base = Vector3.Lerp(hilt.position, tip.position, 0.45f), Tip = tip.position, Time = Time.time });
        }
        samples.RemoveAll(s => Time.time - s.Time > Life);

        mesh.Clear();
        if (samples.Count < 2) return;

        vertices.Clear();
        colors.Clear();
        triangles.Clear();
        for (int i = 0; i < samples.Count - 1; i++)
        {
            for (int k = 0; k < Steps; k++) AddPoint(i, k / (float)Steps);
        }
        AddPoint(samples.Count - 2, 1f);
        for (int i = 0; i + 3 < vertices.Count; i += 2)
        {
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i + 2); triangles.Add(i + 1); triangles.Add(i + 3);
        }
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    private void AddPoint(int i, float t)
    {
        Sample before = samples[Mathf.Max(i - 1, 0)], a = samples[i], b = samples[i + 1], after = samples[Mathf.Min(i + 2, samples.Count - 1)];
        float age = (Time.time - Mathf.Lerp(a.Time, b.Time, t)) / Life;
        float alpha = Mathf.Clamp01(1f - age);
        vertices.Add(Curve(before.Base, a.Base, b.Base, after.Base, t));
        vertices.Add(Curve(before.Tip, a.Tip, b.Tip, after.Tip, t));
        Color edge = Color.Lerp(color, Color.white, 0.45f);
        colors.Add(new Color(color.r, color.g, color.b, 0f));
        colors.Add(new Color(edge.r, edge.g, edge.b, alpha * 0.75f));
    }

    private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }
}

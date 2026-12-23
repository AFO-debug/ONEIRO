using System.Collections.Generic;
using UnityEngine;

// Pétalos y ondas de impacto. Hay uno en la escena; se usa con Effects.Petals(...) y Effects.Ring(...).
public class Effects : MonoBehaviour
{
    private class Wave
    {
        public Vector3 Position;
        public Color Color;
        public float Radius, Age, Life;
    }

    [SerializeField] private ParticleSystem petals;
    [SerializeField] private Mesh ringMesh;
    [SerializeField] private Material glow;

    private static Effects instance;

    private readonly List<Wave> waves = new List<Wave>();
    private MaterialPropertyBlock block;

    void Awake()
    {
        instance = this;
        block = new MaterialPropertyBlock();
    }

    public static void Petals(Vector3 position, Color color, int count, float speed = 4f)
    {
        if (instance == null) return;
        for (int i = 0; i < count; i++)
        {
            ParticleSystem.EmitParams petal = new ParticleSystem.EmitParams
            {
                position = position + Random.insideUnitSphere * 0.25f,
                velocity = Random.insideUnitSphere * speed + Vector3.up * speed * 0.45f,
                startColor = Color.Lerp(color, Color.white, Random.value * 0.35f),
                startSize = Random.Range(0.09f, 0.2f),
                startLifetime = Random.Range(0.5f, 1.1f),
                rotation3D = Random.insideUnitSphere * 180f,
                angularVelocity3D = Random.insideUnitSphere * 500f
            };
            instance.petals.Emit(petal, 1);
        }
    }

    public static void Ring(Vector3 position, Color color, float radius, float life = 0.4f)
    {
        if (instance == null) return;
        instance.waves.Add(new Wave { Position = position, Color = color, Radius = radius, Life = life });
    }

    void Update()
    {
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            Wave wave = waves[i];
            wave.Age += Time.deltaTime;
            float t = wave.Age / wave.Life;
            if (t >= 1f)
            {
                waves.RemoveAt(i);
                continue;
            }
            float size = wave.Radius * (1f - (1f - t) * (1f - t));
            block.SetColor("_Color", new Color(wave.Color.r, wave.Color.g, wave.Color.b, (1f - t) * 0.8f));
            Matrix4x4 place = Matrix4x4.TRS(wave.Position + Vector3.up * 0.08f, Quaternion.identity, new Vector3(size, 1f, size));
            Graphics.DrawMesh(ringMesh, place, glow, 0, null, 0, block);
        }
    }
}

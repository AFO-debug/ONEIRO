using UnityEngine;

// El claro es plano y redondo: con esto alcanza para que nadie se salga, sin usar físicas.
public static class Arena
{
    public const float Radius = 31f;

    public static Vector3 Clamp(Vector3 position, float radius = Radius)
    {
        Vector3 flat = Flat(position);
        if (flat.sqrMagnitude > radius * radius) flat = flat.normalized * radius;
        return new Vector3(flat.x, position.y, flat.z);
    }

    public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    public static Vector3 Direction(Vector3 from, Vector3 to, Vector3 fallback)
    {
        Vector3 flat = Flat(to - from);
        return flat.sqrMagnitude > 0.0001f ? flat.normalized : fallback;
    }
}

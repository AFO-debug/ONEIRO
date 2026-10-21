using UnityEngine;

// Copia la parte visible de un objeto (solo mallas y materiales, sin scripts ni colliders)
// para mostrarla en las pantallas de inspección e inventario.
public static class ModelCopier
{
    // Crea la copia como hija de parent, centrada en él y escalada para que su lado
    // más largo mida size. Si no hay objeto original, usa un cubo como sustituto.
    public static GameObject Copy(GameObject source, Transform parent, int layer, float size)
    {
        GameObject placeholder = null;
        if (source == null)
        {
            placeholder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            source = placeholder;
        }

        GameObject root = new GameObject("ModelCopy");
        root.layer = layer;
        root.transform.SetParent(parent, false);

        Transform sourceRoot = source.transform;
        Quaternion inverseRotation = Quaternion.Inverse(sourceRoot.rotation);

        foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshRenderer sourceRenderer = filter.GetComponent<MeshRenderer>();
            if (sourceRenderer == null || filter.sharedMesh == null) continue;

            GameObject part = new GameObject(filter.name);
            part.layer = layer;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = inverseRotation * (filter.transform.position - sourceRoot.position);
            part.transform.localRotation = inverseRotation * filter.transform.rotation;
            part.transform.localScale = filter.transform.lossyScale;

            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = sourceRenderer.sharedMaterials;
        }

        if (placeholder != null) Object.Destroy(placeholder);

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return root;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

        Vector3 center = parent.InverseTransformPoint(bounds.center);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        float scale = largest > 0f ? size / largest : 1f;

        root.transform.localScale = Vector3.one * scale;
        root.transform.localPosition = -center * scale;
        return root;
    }
}

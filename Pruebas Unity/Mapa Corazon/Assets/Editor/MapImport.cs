using UnityEditor;
using UnityEngine;

// Cómo entra el mapa a Unity: modelos con caras planas y texturas pixeladas.
public class MapImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(MapBuilder.Folder + "/Modelos")) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.importNormals = ModelImporterNormals.Calculate;
        importer.normalSmoothingAngle = 0f;
        importer.preserveHierarchy = true;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(MapBuilder.Folder + "/Texturas")) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.filterMode = assetPath.EndsWith("/cielo.png") ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
    }
}

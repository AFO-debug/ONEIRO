using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Cómo entran los modelos y las texturas de Blender.
public class CombatImport : AssetPostprocessor
{
    // Los movimientos que se repiten
    private static readonly HashSet<string> Loops = new HashSet<string>
    {
        "Quieto_T", "Quieto_M", "Correr_T", "Correr_M", "Apuntar", "ApuntarAdelante", "ApuntarAtras", "ApuntarDerecha", "ApuntarIzquierda",
        "RemateEspera", "Quieto", "Andar", "Aire", "Aturdida"
    };

    private bool Ours => assetPath.StartsWith(CombatBuilder.ModelFolder);

    void OnPreprocessModel()
    {
        if (!Ours) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.preserveHierarchy = true;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        if (assetPath.EndsWith("Claro.fbx"))
        {
            importer.importNormals = ModelImporterNormals.Calculate; // Caras planas, como el nivel del corazón
            importer.normalSmoothingAngle = 0f;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
        }
        else
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
        }
    }

    void OnPreprocessAnimation()
    {
        if (!Ours || assetPath.EndsWith("Claro.fbx")) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.name = clip.takeName.Split('|').Last(); // "Esqueleto|Tijera1" -> "Tijera1"
            clip.loopTime = Loops.Contains(clip.name);
        }
        importer.clipAnimations = clips;
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (name.EndsWith("_normal"))
        {
            importer.textureType = TextureImporterType.NormalMap;
            return;
        }
        if (name.EndsWith("_color") || name.EndsWith("_luz") || name.EndsWith("_metal")) return;

        // Las del claro son pixeladas, como en el nivel del corazón
        importer.filterMode = name == "cielo" ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
    }
}

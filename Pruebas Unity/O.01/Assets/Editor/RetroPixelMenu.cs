using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú: Oneiro > Poner filtro pixelado en esta escena.
// Agrega el filtro pixelado (RetroPixelFilter) a la cámara principal de la escena
// abierta y la guarda, sin tocar nada más de la escena.
public static class RetroPixelMenu
{
    [MenuItem("Oneiro/Poner filtro pixelado en esta escena")]
    public static void AddToOpenScene()
    {
        Camera camera = FindMainCamera();
        if (camera == null)
        {
            EditorUtility.DisplayDialog("Filtro pixelado", "No encontré una cámara principal (con el tag MainCamera) en esta escena.", "Ok");
            return;
        }

        RetroPixelFilter filter = camera.GetComponent<RetroPixelFilter>();
        if (filter == null) filter = Undo.AddComponent<RetroPixelFilter>(camera.gameObject);

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
        Selection.activeGameObject = camera.gameObject;

        EditorUtility.DisplayDialog("Filtro pixelado",
            "Listo. La cámara principal ya tiene el filtro pixelado.\n\nSe ve también sin darle a Play. En el juego, la tecla P lo prende y apaga.\n\nPara quitarlo, borra el componente Retro Pixel Filter de la cámara.",
            "Vamos");
    }

    private static Camera FindMainCamera()
    {
        if (Camera.main != null) return Camera.main;

        // Por si la cámara no tiene el tag: la que tenga el cerebro de Cinemachine
        CinemachineBrain brain = Object.FindObjectOfType<CinemachineBrain>();
        return brain != null ? brain.GetComponent<Camera>() : null;
    }
}

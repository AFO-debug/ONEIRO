using System.Collections;
using UnityEngine;

// Muestra un mensaje en pantalla poco después de empezar la escena.
public class SceneIntroMessage : MonoBehaviour
{
    [SerializeField, TextArea] private string message;
    [SerializeField] private float delay = 1.2f;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);
        if (!string.IsNullOrEmpty(message)) GameHUD.ShowMessage(message);
    }
}

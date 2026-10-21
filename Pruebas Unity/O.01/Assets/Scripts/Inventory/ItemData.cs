using UnityEngine;

// Definición de un objeto. Se crea desde el Project: clic derecho > Create > Oneiro > Item.
[CreateAssetMenu(menuName = "Oneiro/Item", fileName = "NuevoItem")]
public class ItemData : ScriptableObject
{
    public string displayName = "Objeto";
    [TextArea] public string description;
    public Sprite icon;

    // El objeto recogido (desactivado), para mostrarlo en 3D desde el inventario
    [System.NonSerialized] public GameObject worldModel;
}

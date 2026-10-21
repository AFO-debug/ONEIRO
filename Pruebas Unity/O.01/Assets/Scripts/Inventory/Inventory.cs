using System;
using System.Collections.Generic;
using UnityEngine;

// Va en el Player. Guarda los objetos recogidos.
public class Inventory : MonoBehaviour
{
    [SerializeField] private int capacity = 8;
    [SerializeField] private List<ItemData> items = new List<ItemData>();

    public event Action Changed;

    public IReadOnlyList<ItemData> Items => items;
    public int Capacity => capacity;
    public bool IsFull => items.Count >= capacity;

    public bool Add(ItemData item)
    {
        if (item == null || IsFull) return false;

        items.Add(item);
        Changed?.Invoke();
        return true;
    }

    public bool Remove(ItemData item)
    {
        if (!items.Remove(item)) return false;

        Changed?.Invoke();
        return true;
    }

    public bool Has(ItemData item) => items.Contains(item);
}

using System;
using UnityEngine;

// Vida genérica para el jugador y los enemigos.
public class Health : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float invulnerableTime = 0.5f; // Tras recibir daño, no se recibe más durante este tiempo

    private float invulnerableUntil;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
    public bool IsDead => Current <= 0f;

    // Cantidad de daño y posición de quien lo hizo
    public event Action<float, Vector3> Damaged;
    public event Action Died;

    void Awake()
    {
        Current = maxHealth;
    }

    public bool TakeDamage(float amount, Vector3 sourcePosition)
    {
        if (IsDead || amount <= 0f || Time.time < invulnerableUntil) return false;

        Current = Mathf.Max(0f, Current - amount);
        invulnerableUntil = Time.time + invulnerableTime;

        Damaged?.Invoke(amount, sourcePosition);
        if (IsDead) Died?.Invoke();
        return true;
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
    }
}

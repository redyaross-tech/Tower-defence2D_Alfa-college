using System;
using UnityEngine;

public class Base : MonoBehaviour
{
    // Fired whenever the base's health changes: (current, max).
    // The base is spawned at runtime by RoadPathRenderer, so the UI listens to this
    // instead of holding a direct reference to it.
    public static event Action<int, int> HealthChanged;

    [Header("References")]
    public int MaxHealth;
    public int CurrentHealth;
    [SerializeField] private GameObject enemyPref;

    void Start()
    {
        CurrentHealth = MaxHealth;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.gameObject.CompareTag("Enemy")) return;
        GameObject enemy = collision.gameObject;
        TakeDamage(collision.GetComponent<EnemyScript>().enemyData.Damage);
        Destroy(enemy);
    }

    void TakeDamage(int amount)
    {
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        if (CurrentHealth <= 0) Die();
    }

    void Die()
    {
        Destroy(gameObject);
    }
}

using UnityEngine;

public class Base : MonoBehaviour
{
    [Header("References")]
    public int maxHealth;
    public int currentHealth;
    [SerializeField] private GameObject enemyPref;


    void Start()
    {
        currentHealth = maxHealth;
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
        currentHealth -= amount;
        if (currentHealth <= 0) Die();
    }

    void Die()
    {
        Destroy(gameObject);
    }
}

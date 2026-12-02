using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;

    private GameObject target;
    private int damage;

    public void SetTarget(GameObject newTarget, int newDamage)
    {
        target = newTarget;
        damage = newDamage;
    }

    void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.transform.position) < 0.1f)
        {
            HitTarget();
        }
    }

    void HitTarget()
    {
        EnemyScript enemy = target.GetComponent<EnemyScript>();
        enemy.enemyData.CurrentHealth -= damage;

        if (enemy.enemyData.CurrentHealth <= 0)
        {
            Destroy(target);
        }

        Destroy(gameObject);
    }
}

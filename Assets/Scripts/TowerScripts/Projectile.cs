using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 15f;

    private GameObject target;
    private float damage;

    public void SetTarget(GameObject newTarget, float newDamage)
    {
        target = newTarget;
        damage = newDamage;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            target.transform.position,
            speed * Time.deltaTime);

        if (transform.position == target.transform.position)
        {
            target.GetComponent<EnemyScript>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
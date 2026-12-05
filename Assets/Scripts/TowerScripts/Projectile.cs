using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 15f;

    private GameObject target;
    private float damage;
    private Vector3 towerPosition;
    private float maxRange;

    public void SetTarget(GameObject newTarget, float newDamage, float newSpeed, Vector3 newTowerPosition, float newMaxRange)
    {
        target = newTarget;
        damage = newDamage;
        speed = newSpeed;
        towerPosition = newTowerPosition;
        maxRange = newMaxRange;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        if (IsOutOfRange())
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            target.transform.position,
            speed * Time.deltaTime);

        if (IsOutOfRange())
        {
            Destroy(gameObject);
            return;
        }

        if (transform.position == target.transform.position)
        {
            target.GetComponent<EnemyScript>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    private bool IsOutOfRange()
    {
        return (transform.position - towerPosition).sqrMagnitude > maxRange * maxRange;
    }
}
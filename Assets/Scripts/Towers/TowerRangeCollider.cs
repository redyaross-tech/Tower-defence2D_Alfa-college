using UnityEngine;

public class TowerRangeCollider : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Tower tower;


    void OnTriggerEnter2D(Collider2D collision)
    {
        tower.OnEnemyEnter(collision);
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        tower.OnEnemyExit(collision);
    }
}

using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CircleCollider2D rangeCollider;

    [Header("Settings")]
    [SerializeField] private float range;
    [SerializeField] private string targetedTag = "Enemy";

    void OnValidate()
    {
        if (rangeCollider != null)
        {
            rangeCollider.radius = range;
        }
    }

    void Awake()
    {
        rangeCollider.radius = range;
    }

    public void OnEnemyEnter(Collider2D other)
    {
        if (!other.CompareTag(targetedTag)) return;

        Debug.Log($"{other.name} is in the range");
    }

    public void OnEnemyExit(Collider2D other)
    {
        if (!other.CompareTag(targetedTag)) return;

        Debug.Log($"{other.name} has left the range");
    }
}

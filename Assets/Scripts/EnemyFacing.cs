using UnityEngine;

public sealed class EnemyFacing : MonoBehaviour
{
    private const float TurnSpeed = 720f;
    private const float MinimumDisplacementSquared = 0.000001f;

    private Vector2 previousPosition;
    private Quaternion targetRotation;

    private void OnEnable()
    {
        previousPosition = transform.position;
        targetRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 displacement = position - previousPosition;
        previousPosition = position;

        if (displacement.sqrMagnitude > MinimumDisplacementSquared)
        {
            float angle = Mathf.Atan2(displacement.y, displacement.x) * Mathf.Rad2Deg;
            targetRotation = Quaternion.Euler(0f, 0f, angle);
        }

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, TurnSpeed * Time.deltaTime);
    }
}

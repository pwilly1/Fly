using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 8f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float lookAhead = 4f;
    [SerializeField] private float followSharpness = 7f;
    [SerializeField] private float dodgeFramingFraction = 0.5f;
    [SerializeField] private float maxDodgeScreenOffset = 1.5f;

    private float accumulatedDodgeDistance;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 right = Vector3.ProjectOnPlane(target.right, Vector3.up).normalized;
        float dodgeScreenOffset = Mathf.Clamp(
            accumulatedDodgeDistance * dodgeFramingFraction,
            -maxDodgeScreenOffset, maxDodgeScreenOffset);
        Vector3 framingOffset = right * dodgeScreenOffset;
        Vector3 desiredPosition = target.position - target.forward * distance
            + Vector3.up * height - framingOffset;
        float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);

        Vector3 lookPoint = target.position + target.forward * lookAhead - framingOffset;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
    }

    public void SetTarget(Transform followTarget)
    {
        target = followTarget;
        ResetDodgeFraming();
    }

    public void AddDodgeDistance(float signedDistance)
    {
        accumulatedDodgeDistance += signedDistance;
    }

    public void ResetDodgeFraming()
    {
        accumulatedDodgeDistance = 0f;
    }
}

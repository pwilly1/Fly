using UnityEngine;
using UnityEngine.InputSystem;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 8f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float lookAhead = 4f;
    [SerializeField] private float followSharpness = 7f;

    [Header("Hold Right Click To Look Around")]
    [SerializeField] private float lookSensitivity = 0.2f;
    [SerializeField] private float minLookPitch = -55f;
    [SerializeField] private float maxLookPitch = 50f;
    [SerializeField] private float returnSharpness = 5f;

    private float lookYaw;
    private float lookPitch;
    private float lookWeight;
    private bool cursorCaptured;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void LateUpdate()
    {
        if (target == null) return;

        Mouse mouse = Mouse.current;
        bool lookingAround = Application.isFocused && Time.timeScale > 0f && mouse != null
            && mouse.rightButton.isPressed;
        if (lookingAround && !cursorCaptured) CaptureCursor();
        else if (!lookingAround && cursorCaptured) ReleaseCursor();

        UpdateCamera(lookingAround, lookingAround ? mouse.delta.ReadValue() : Vector2.zero);
    }

    private void UpdateCamera(bool lookingAround, Vector2 mouseDelta)
    {
        if (lookingAround)
        {
            lookYaw = Mathf.Repeat(lookYaw + mouseDelta.x * lookSensitivity + 180f, 360f) - 180f;
            lookPitch = Mathf.Clamp(lookPitch + mouseDelta.y * lookSensitivity,
                minLookPitch, maxLookPitch);
            lookWeight = 1f;
        }
        else
        {
            float returnBlend = 1f - Mathf.Exp(-returnSharpness * Time.deltaTime);
            lookYaw = Mathf.LerpAngle(lookYaw, 0f, returnBlend);
            lookPitch = Mathf.Lerp(lookPitch, 0f, returnBlend);
            lookWeight = Mathf.Lerp(lookWeight, 0f, returnBlend);
        }

        Vector3 chasePosition = target.position - target.forward * distance + Vector3.up * height;
        Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
        float orbitRadius = Mathf.Sqrt(distance * distance + height * height);
        float baseElevation = Mathf.Atan2(height, distance) * Mathf.Rad2Deg;
        float elevation = Mathf.Clamp(baseElevation + lookPitch, -70f, 80f) * Mathf.Deg2Rad;
        Vector3 orbitBack = -flatForward * (Mathf.Cos(elevation) * orbitRadius)
            + Vector3.up * (Mathf.Sin(elevation) * orbitRadius);
        orbitBack = Quaternion.AngleAxis(lookYaw, Vector3.up) * orbitBack;
        Vector3 birdCenter = target.position;
        Vector3 orbitPosition = birdCenter + orbitBack;
        Vector3 desiredPosition = Vector3.Lerp(chasePosition, orbitPosition, lookWeight);
        float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);

        Vector3 lookPoint = Vector3.Lerp(target.position + target.forward * lookAhead,
            birdCenter, lookWeight);
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        transform.rotation = lookingAround ? desiredRotation
            : Quaternion.Slerp(transform.rotation, desiredRotation, blend);
    }

    public void SetTarget(Transform followTarget)
    {
        target = followTarget;
        lookYaw = 0f;
        lookPitch = 0f;
        lookWeight = 0f;
        if (cursorCaptured) ReleaseCursor();
    }

    private void CaptureCursor()
    {
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cursorCaptured = true;
    }

    private void ReleaseCursor()
    {
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        cursorCaptured = false;
    }

    private void OnDisable()
    {
        if (cursorCaptured) ReleaseCursor();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && cursorCaptured) ReleaseCursor();
    }
}

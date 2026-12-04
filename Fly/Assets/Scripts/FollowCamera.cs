using UnityEngine;
using UnityEngine.InputSystem;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 8f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float followSharpness = 7f;

    [Header("Hold Right Click To Look Around")]
    [SerializeField] private float lookSensitivity = 0.2f;
    [SerializeField] private float minLookPitch = -55f;
    [SerializeField] private float maxLookPitch = 50f;
    [SerializeField] private float returnSharpness = 5f;

    [Header("Boost Field Of View")]
    [SerializeField] private float boostFovIncrease = 4f;
    [SerializeField] private float boostFovInSharpness = 9f;
    [SerializeField] private float boostFovOutSharpness = 4f;

    private Camera viewCamera;
    private BirdFlightController targetFlight;
    private float baseFieldOfView;

    private float lookYaw;
    private float lookPitch;
    private float lookWeight;
    private bool cursorCaptured;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        if (viewCamera != null) baseFieldOfView = viewCamera.fieldOfView;
        if (target != null) targetFlight = target.GetComponent<BirdFlightController>();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Mouse mouse = Mouse.current;
        bool lookingAround = Application.isFocused && Time.timeScale > 0f && mouse != null
            && mouse.rightButton.isPressed;
        if (lookingAround && !cursorCaptured) CaptureCursor();
        else if (!lookingAround && cursorCaptured) ReleaseCursor();

        UpdateCamera(lookingAround, lookingAround ? mouse.delta.ReadValue() : Vector2.zero);
        UpdateFieldOfView();
    }

    private void UpdateFieldOfView()
    {
        if (viewCamera == null) return;
        bool boosting = targetFlight != null && targetFlight.IsBoosting;
        float desired = baseFieldOfView + (boosting ? boostFovIncrease : 0f);
        float sharpness = boosting ? boostFovInSharpness : boostFovOutSharpness;
        float blend = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, desired, blend);
    }

    private void UpdateCamera(bool lookingAround, Vector2 mouseDelta)
    {
        if (lookingAround)
        {
            float sensitivity = lookSensitivity * GameSettings.LookSpeed;
            lookYaw = Mathf.Repeat(lookYaw + mouseDelta.x * sensitivity + 180f, 360f) - 180f;
            lookPitch = Mathf.Clamp(lookPitch + mouseDelta.y * sensitivity,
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

        Vector3 chaseOffset = -target.forward * distance + Vector3.up * height;
        Vector3 chasePosition = target.position + chaseOffset;
        Vector3 orbitRight = Vector3.Cross(Vector3.up, target.forward).normalized;
        if (orbitRight.sqrMagnitude < 0.001f) orbitRight = Vector3.right;
        Vector3 orbitBack = Quaternion.AngleAxis(lookYaw, Vector3.up)
            * (Quaternion.AngleAxis(lookPitch, orbitRight) * chaseOffset);
        Vector3 orbitPosition = target.position + orbitBack;
        Vector3 desiredPosition = Vector3.Lerp(chasePosition, orbitPosition, lookWeight);
        float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);

        Quaternion desiredRotation = Quaternion.LookRotation(target.position - transform.position, Vector3.up);
        transform.rotation = desiredRotation;
    }

    public void SetTarget(Transform followTarget)
    {
        target = followTarget;
        targetFlight = target != null ? target.GetComponent<BirdFlightController>() : null;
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
        if (viewCamera != null) viewCamera.fieldOfView = baseFieldOfView;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && cursorCaptured) ReleaseCursor();
    }
}

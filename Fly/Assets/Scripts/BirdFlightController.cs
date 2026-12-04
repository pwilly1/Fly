using UnityEngine;
using UnityEngine.InputSystem;

public class BirdFlightController : MonoBehaviour
{
    [Header("Steering")]
    [SerializeField] private float forwardSpeed = 8f;
    [SerializeField] private float turnSpeed = 95f;
    [SerializeField] private float turnAcceleration = 280f;
    [SerializeField] private float headingResponse = 7f;
    [SerializeField] private float pitchSpeed = 65f;
    [SerializeField] private float pitchInputResponse = 5f;
    [SerializeField] private float maxPitchAngle = 35f;

    [Header("Plane Controls Prototype")]
    [SerializeField] private float rollSpeed = 110f;
    [SerializeField] private float autoLevelSpeed = 80f;
    [SerializeField] private float bankTurnSpeed = 65f;
    [SerializeField] private float rudderTurnSpeed = 55f;

    [Header("Dodge")]
    [SerializeField] private float dodgeDistance = 4f;
    [SerializeField] private float dodgeDuration = 0.32f;
    [SerializeField] private float dodgeCooldown = 0.6f;
    [SerializeField] private float dodgeBankAngle = 28f;
    [SerializeField] private float dodgeRollDuration = 0.4f;

    [Header("Glide")]
    [SerializeField] private float speedAcceleration = 2.5f;
    [SerializeField] private float climbSpeedPenalty = 3f;
    [SerializeField] private float diveSpeedBonus = 3.5f;
    [SerializeField] private float glideSinkRate = 0.8f;
    [SerializeField] private float lowSpeedSinkMultiplier = 0.75f;
    [SerializeField] private float glideGravity = 5f;

    [Header("Dive")]
    [SerializeField] private float divePitchAngle = 55f;
    [SerializeField] private float divePitchSpeed = 140f;
    [SerializeField] private float diveRecoverySpeed = 45f;
    [SerializeField] private float diveExtraSpeed = 6.5f;
    [SerializeField] private float diveAcceleration = 18f;

    [Header("Boost")]
    [SerializeField] private float boostExtraSpeed = 8f;
    [SerializeField] private float boostDuration = 0.9f;
    [SerializeField] private float boostCooldown = 3.5f;
    [SerializeField] private float boostAcceleration = 32f;
    [SerializeField] private float boostFadeSpeed = 9f;

    [Header("Flap")]
    [SerializeField] private float flapImpulse = 5f;
    [SerializeField] private float maxVerticalSpeed = 6.5f;
    [SerializeField] private float flapCooldown = 0.7f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float bankAngle = 28f;
    [SerializeField] private float turnDipAngle = 4f;

    private float pitchAngle;
    private float pitchInput;
    private float turnRate;
    private float rollAngle;
    private float dodgeStartedAt = float.NegativeInfinity;
    private float nextDodgeTime;
    private float dodgeSide;
    private float dodgeLastProgress;
    private Vector3 dodgeWorldDirection;
    private bool planeControls;
    private Quaternion headingRotation;
    private float currentForwardSpeed;
    private float boostSpeed;
    private float boostEndTime;
    private float nextBoostTime;
    private float verticalVelocity;
    private Vector3 travelDirection;
    private float nextFlapTime;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Quaternion startVisualRotation;
    private Quaternion smoothedVisualRotation;
    private BirdWingMotion wingMotion;
    private Animator birdAnimator;
    private BirdFlightAudio flightAudio;
    private bool isFlying = true;
    private bool isDiving;
    private bool recoveringFromDive;

    public float CurrentForwardSpeed => currentForwardSpeed + boostSpeed;
    public float MaxForwardSpeed => forwardSpeed + diveSpeedBonus + diveExtraSpeed + boostExtraSpeed;
    public bool IsDiving => isDiving;
    public bool IsBoosting => isFlying && Time.time < boostEndTime;
    public bool PlaneControls => planeControls;
    public bool IsDodging => !planeControls && dodgeSide != 0f;
    public float BoostReadyFraction => boostCooldown <= 0f
        ? 1f : Mathf.Clamp01(1f - (nextBoostTime - Time.time) / boostCooldown);
    public float FlapReadyFraction => flapCooldown <= 0f
        ? 1f : Mathf.Clamp01(1f - (nextFlapTime - Time.time) / flapCooldown);

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        headingRotation = startRotation;
        currentForwardSpeed = forwardSpeed;
        travelDirection = transform.forward;
        if (visual != null)
        {
            startVisualRotation = visual.localRotation;
            smoothedVisualRotation = startVisualRotation;
        }
        if (visual != null) wingMotion = visual.GetComponent<BirdWingMotion>();
        if (visual != null) birdAnimator = visual.GetComponent<Animator>();
        if (visual != null && visual.GetComponentInChildren<SkinnedMeshRenderer>() == null
            && visual.GetComponent<BirdMeshBinder>() == null)
            visual.gameObject.AddComponent<BirdMeshBinder>();
        flightAudio = GetComponent<BirdFlightAudio>();
        if (flightAudio == null) flightAudio = gameObject.AddComponent<BirdFlightAudio>();
        if (GetComponent<BirdBoostTrails>() == null)
            gameObject.AddComponent<BirdBoostTrails>();
    }

    private void Update()
    {
        if (!isFlying || Time.timeScale == 0f) return;

        float steer = 0f;
        float rudder = 0f;
        float pitch = 0f;
        bool diveHeld = false;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed) steer -= 1f;
            if (keyboard.dKey.isPressed) steer += 1f;
            if (keyboard.qKey.isPressed) rudder -= 1f;
            if (keyboard.eKey.isPressed) rudder += 1f;
            if (keyboard.wKey.isPressed) pitch += 1f;
            if (keyboard.sKey.isPressed) pitch -= 1f;
            diveHeld = keyboard.fKey.isPressed;

            if (keyboard.tKey.wasPressedThisFrame)
            {
                turnRate = 0f;
                planeControls = !planeControls;
                rollAngle = 0f;
                dodgeSide = 0f;
                travelDirection = transform.forward;
            }

            if (!planeControls && Time.time >= nextDodgeTime)
            {
                if (keyboard.qKey.wasPressedThisFrame) StartDodge(-1f);
                else if (keyboard.eKey.wasPressedThisFrame) StartDodge(1f);
            }

            if (keyboard.spaceKey.wasPressedThisFrame && !diveHeld
                && Time.time >= nextFlapTime)
            {
                verticalVelocity = Mathf.Min(verticalVelocity + flapImpulse, maxVerticalSpeed);
                nextFlapTime = Time.time + flapCooldown;
                if (wingMotion != null) wingMotion.Flap();
                if (birdAnimator != null && !IsDodging) birdAnimator.SetTrigger("Flap");
                if (flightAudio != null) flightAudio.PlayFlap();
            }

            if (keyboard.leftShiftKey.wasPressedThisFrame
                || keyboard.rightShiftKey.wasPressedThisFrame)
                TryBoost();
        }

        float deltaTime = Time.deltaTime;
        if (planeControls)
        {
            float rollDelta = Mathf.Approximately(steer, 0f)
                ? Mathf.MoveTowards(rollAngle, 0f, autoLevelSpeed * deltaTime) - rollAngle
                : steer * rollSpeed * deltaTime;
            rollAngle = Mathf.DeltaAngle(0f, rollAngle + rollDelta);
        }

        float desiredTurnRate;
        if (planeControls)
        {
            desiredTurnRate = Mathf.Sin(rollAngle * Mathf.Deg2Rad) * bankTurnSpeed
                + rudder * rudderTurnSpeed;
        }
        else
        {
            desiredTurnRate = steer * turnSpeed;
        }
        turnRate = Mathf.MoveTowards(turnRate, desiredTurnRate,
            turnAcceleration * deltaTime);
        headingRotation = Quaternion.AngleAxis(turnRate * deltaTime, Vector3.up)
            * headingRotation;

        isDiving = diveHeld;
        if (birdAnimator != null) birdAnimator.SetBool("Diving", isDiving);
        float desiredPitch;
        if (isDiving)
        {
            pitchInput = 0f;
            recoveringFromDive = true;
            desiredPitch = Mathf.MoveTowards(pitchAngle,
                Mathf.Max(maxPitchAngle, divePitchAngle), divePitchSpeed * deltaTime);
        }
        else if (recoveringFromDive && Mathf.Approximately(pitch, 0f))
        {
            pitchInput = 0f;
            desiredPitch = Mathf.MoveTowards(pitchAngle, 0f, diveRecoverySpeed * deltaTime);
            if (Mathf.Approximately(desiredPitch, 0f)) recoveringFromDive = false;
        }
        else
        {
            pitchInput = Mathf.MoveTowards(pitchInput, pitch, pitchInputResponse * deltaTime);
            float pitchLimit = recoveringFromDive
                ? Mathf.Max(maxPitchAngle, divePitchAngle) : maxPitchAngle;
            desiredPitch = Mathf.Clamp(pitchAngle - pitchInput * pitchSpeed * deltaTime,
                -maxPitchAngle, pitchLimit);
            if (desiredPitch <= maxPitchAngle) recoveringFromDive = false;
        }
        transform.rotation = headingRotation
            * Quaternion.Euler(desiredPitch, 0f, 0f)
            * Quaternion.Euler(0f, 0f, planeControls ? -rollAngle : 0f);
        pitchAngle = desiredPitch;

        float effectivePitch = planeControls
            ? -Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg
            : pitchAngle;
        float climb = Mathf.Max(0f, -effectivePitch / maxPitchAngle);
        float dive = Mathf.Clamp01(effectivePitch / maxPitchAngle);
        float targetSpeed = forwardSpeed - climb * climbSpeedPenalty
            + dive * diveSpeedBonus + (isDiving ? diveExtraSpeed : 0f);
        currentForwardSpeed = Mathf.MoveTowards(
            currentForwardSpeed, targetSpeed,
            (isDiving ? diveAcceleration : speedAcceleration) * deltaTime);
        boostSpeed = Mathf.MoveTowards(boostSpeed,
            IsBoosting ? boostExtraSpeed : 0f,
            (IsBoosting ? boostAcceleration : boostFadeSpeed) * deltaTime);
        if (flightAudio != null)
            flightAudio.UpdateWind(CurrentForwardSpeed, forwardSpeed,
                diveSpeedBonus + diveExtraSpeed + boostExtraSpeed,
                isDiving, IsBoosting);

        float sinkRate = Mathf.Clamp(
            glideSinkRate + (forwardSpeed - CurrentForwardSpeed) * lowSpeedSinkMultiplier,
            0.25f, 3.2f);
        verticalVelocity = Mathf.MoveTowards(
            verticalVelocity, -sinkRate, glideGravity * deltaTime);
        travelDirection = Vector3.Slerp(
            travelDirection, transform.forward,
            1f - Mathf.Exp(-headingResponse * deltaTime)).normalized;
        transform.position += (travelDirection * CurrentForwardSpeed
            + Vector3.up * verticalVelocity) * deltaTime;

        if (dodgeSide != 0f)
        {
            float progress = Mathf.Clamp01((Time.time - dodgeStartedAt)
                / Mathf.Max(dodgeDuration, 0.01f));
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
            transform.position += dodgeWorldDirection
                * ((easedProgress - dodgeLastProgress) * dodgeDistance);
            dodgeLastProgress = easedProgress;
            if (progress >= 1f && Time.time - dodgeStartedAt >= dodgeRollDuration)
                dodgeSide = 0f;
        }
        if (birdAnimator != null) birdAnimator.SetBool("Dodging", IsDodging);

        if (visual != null)
        {
            float bankAmount = turnRate / Mathf.Max(turnSpeed, 0.01f);
            float dodgeProgress = Mathf.Clamp01((Time.time - dodgeStartedAt)
                / Mathf.Max(dodgeDuration, 0.01f));
            float dodgeLean = dodgeSide == 0f ? 0f
                : -dodgeSide * dodgeBankAngle * Mathf.Sin(dodgeProgress * Mathf.PI);
            Quaternion bank = planeControls ? startVisualRotation : startVisualRotation
                * Quaternion.Euler(Mathf.Abs(bankAmount) * turnDipAngle, 0f,
                    -bankAmount * bankAngle + dodgeLean);
            smoothedVisualRotation = Quaternion.Slerp(
                smoothedVisualRotation, bank, 1f - Mathf.Exp(-8f * deltaTime));
            float rollProgress = Mathf.Clamp01((Time.time - dodgeStartedAt)
                / Mathf.Max(dodgeRollDuration, 0.01f));
            float dodgeRollAngle = dodgeSide == 0f ? 0f : -dodgeSide * 360f
                * Mathf.SmoothStep(0f, 1f, rollProgress);
            visual.localRotation = smoothedVisualRotation
                * Quaternion.AngleAxis(dodgeRollAngle, Vector3.forward);
        }
    }

    private void StartDodge(float direction)
    {
        dodgeSide = direction;
        dodgeStartedAt = Time.time;
        nextDodgeTime = Time.time + Mathf.Max(
            dodgeCooldown, Mathf.Max(dodgeDuration, dodgeRollDuration));
        dodgeLastProgress = 0f;
        Vector3 right = headingRotation * Vector3.right;
        right.y = 0f;
        dodgeWorldDirection = right.normalized * direction;
        if (flightAudio != null) flightAudio.PlayDodge(direction);
        if (birdAnimator != null)
        {
            birdAnimator.ResetTrigger("Flap");
            birdAnimator.ResetTrigger("Boost");
        }
    }

    public void SetVisual(Transform birdVisual)
    {
        visual = birdVisual;
        if (visual != null)
        {
            startVisualRotation = visual.localRotation;
            smoothedVisualRotation = startVisualRotation;
        }
        wingMotion = visual != null ? visual.GetComponent<BirdWingMotion>() : null;
        birdAnimator = visual != null ? visual.GetComponent<Animator>() : null;
        if (birdAnimator != null) birdAnimator.SetBool("Diving", isDiving);
        if (birdAnimator != null) birdAnimator.SetBool("Dodging", IsDodging);
    }

    public void ResetFlight()
    {
        RespawnAt(startPosition, startRotation);
    }

    public bool TryBoost()
    {
        if (!isFlying || Time.timeScale == 0f || Time.time < nextBoostTime) return false;

        boostEndTime = Time.time + boostDuration;
        nextBoostTime = Time.time + boostCooldown;
        if (birdAnimator != null && !isDiving && !IsDodging
            && (Keyboard.current == null || !Keyboard.current.fKey.isPressed))
            birdAnimator.SetTrigger("Boost");
        return true;
    }

    public void RespawnAt(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        headingRotation = rotation;
        pitchAngle = 0f;
        pitchInput = 0f;
        turnRate = 0f;
        rollAngle = 0f;
        dodgeSide = 0f;
        dodgeStartedAt = float.NegativeInfinity;
        nextDodgeTime = 0f;
        dodgeLastProgress = 0f;
        dodgeWorldDirection = Vector3.zero;
        currentForwardSpeed = forwardSpeed;
        boostSpeed = 0f;
        boostEndTime = 0f;
        nextBoostTime = 0f;
        verticalVelocity = 0f;
        travelDirection = transform.forward;
        nextFlapTime = 0f;
        isDiving = false;
        recoveringFromDive = false;
        if (flightAudio != null) flightAudio.ResumeWind();
        if (wingMotion != null) wingMotion.ResetMotion();
        if (birdAnimator != null)
        {
            birdAnimator.SetBool("Diving", false);
            birdAnimator.SetBool("Dodging", false);
            birdAnimator.ResetTrigger("Flap");
            birdAnimator.ResetTrigger("Boost");
            birdAnimator.Play("Glide", 0, 0f);
        }
        smoothedVisualRotation = startVisualRotation;
        if (visual != null) visual.localRotation = startVisualRotation;
        isFlying = true;
    }

    public void StopFlight()
    {
        isFlying = false;
        isDiving = false;
        recoveringFromDive = false;
        if (birdAnimator != null) birdAnimator.SetBool("Diving", false);
        if (birdAnimator != null) birdAnimator.SetBool("Dodging", false);
        if (birdAnimator != null) birdAnimator.ResetTrigger("Boost");
        verticalVelocity = 0f;
        boostSpeed = 0f;
        boostEndTime = 0f;
        dodgeSide = 0f;
        if (flightAudio != null) flightAudio.StopWind();
    }
}

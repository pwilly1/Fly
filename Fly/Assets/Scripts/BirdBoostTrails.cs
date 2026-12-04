using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class BirdBoostTrails : MonoBehaviour
{
    private const string MaterialPath = "BirdEffects/BoostTrail";

    private BirdFlightController flight;
    private TrailRenderer leftTrail;
    private TrailRenderer rightTrail;
    private LineRenderer leftStreak;
    private LineRenderer rightStreak;
    private bool wasBoosting;

    private void Start()
    {
        flight = GetComponent<BirdFlightController>();
        Material material = Resources.Load<Material>(MaterialPath);
        if (material == null)
        {
            Debug.LogWarning("Boost trail material is missing from Resources/BirdEffects.", this);
            return;
        }

        leftTrail = CreateTrail("LeftFrontToeBase", "Left Boost Trail", material);
        rightTrail = CreateTrail("RightFrontToeBase", "Right Boost Trail", material);
        if (leftTrail == null || rightTrail == null)
            Debug.LogWarning("Bird wing tip bones were not found for boost trails.", this);
        else
        {
            leftStreak = CreateStreak(leftTrail.transform, "Left Boost Streak", material);
            rightStreak = CreateStreak(rightTrail.transform, "Right Boost Streak", material);
        }
    }

    private static LineRenderer CreateStreak(Transform tip, string objectName, Material material)
    {
        GameObject streakObject = new GameObject(objectName);
        streakObject.transform.SetParent(tip, false);
        LineRenderer streak = streakObject.AddComponent<LineRenderer>();
        streak.sharedMaterial = material;
        streak.useWorldSpace = true;
        streak.positionCount = 2;
        streak.widthMultiplier = 0.03f;
        streak.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        streak.numCapVertices = 2;
        streak.alignment = LineAlignment.View;
        streak.shadowCastingMode = ShadowCastingMode.Off;
        streak.receiveShadows = false;
        streak.enabled = false;
        return streak;
    }

    private TrailRenderer CreateTrail(string boneName, string objectName, Material material)
    {
        Transform bone = null;
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == boneName)
            {
                bone = child;
                break;
            }
        }
        if (bone == null) return null;

        GameObject trailObject = new GameObject(objectName);
        trailObject.transform.SetParent(bone, false);
        TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = 0.22f;
        trail.minVertexDistance = 0.035f;
        trail.widthMultiplier = 0.07f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.numCornerVertices = 2;
        trail.numCapVertices = 2;
        trail.alignment = LineAlignment.View;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;
        return trail;
    }

    private void LateUpdate()
    {
        bool boosting = flight != null && flight.IsBoosting;
        if (boosting != wasBoosting)
        {
            SetEmitting(leftTrail, boosting);
            SetEmitting(rightTrail, boosting);
            if (leftStreak != null) leftStreak.enabled = boosting;
            if (rightStreak != null) rightStreak.enabled = boosting;
            wasBoosting = boosting;
        }

        if (boosting)
        {
            PositionStreak(leftStreak, -1f);
            PositionStreak(rightStreak, 1f);
        }
    }

    private void PositionStreak(LineRenderer streak, float side)
    {
        if (streak == null) return;
        Vector3 tip = streak.transform.position;
        streak.SetPosition(0, tip);
        streak.SetPosition(1, tip - transform.forward * 0.55f
            + transform.right * (side * 0.22f) - Vector3.up * 0.05f);
    }

    private static void SetEmitting(TrailRenderer trail, bool emitting)
    {
        if (trail == null) return;
        if (emitting) trail.Clear();
        trail.emitting = emitting;
    }

    private void OnDisable()
    {
        SetEmitting(leftTrail, false);
        SetEmitting(rightTrail, false);
        if (leftStreak != null) leftStreak.enabled = false;
        if (rightStreak != null) rightStreak.enabled = false;
        wasBoosting = false;
    }
}

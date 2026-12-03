using UnityEngine;

public sealed class WindRingVisual : MonoBehaviour
{
    [SerializeField] private Transform[] flowingArcs;
    [SerializeField] private MeshRenderer[] glowRenderers;
    [SerializeField] private ParticleSystem motes;
    [SerializeField] private float[] arcDegreesPerSecond = { 9f, -6f };
    [SerializeField] private float pulseSpeed = 1.8f;

    private MaterialPropertyBlock propertyBlock;
    private bool cleared;
    private float clearedAt;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private void Update()
    {
        for (int i = 0; i < flowingArcs.Length; i++)
        {
            if (flowingArcs[i] == null) continue;
            float speed = i < arcDegreesPerSecond.Length ? arcDegreesPerSecond[i] : 0f;
            flowingArcs[i].localRotation = Quaternion.Euler(0f, 0f, Time.time * speed);
        }

        float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * pulseSpeed);
        float clearFade = cleared ? 0.12f : 1f;
        if (cleared)
        {
            float elapsed = Time.time - clearedAt;
            clearFade = Mathf.Lerp(1.8f, 0.12f, Mathf.Clamp01(elapsed / 0.45f));
        }

        if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
        foreach (MeshRenderer renderer in glowRenderers)
        {
            if (renderer == null || renderer.sharedMaterial == null) continue;
            Color color = renderer.sharedMaterial.GetColor(BaseColor);
            color.a = Mathf.Clamp01(color.a * pulse * clearFade);
            propertyBlock.Clear();
            propertyBlock.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    public void OnPassed()
    {
        if (cleared) return;
        cleared = true;
        clearedAt = Time.time;
        if (motes != null) motes.Emit(18);
    }

    public void ResetVisual()
    {
        cleared = false;
        clearedAt = 0f;
    }
}

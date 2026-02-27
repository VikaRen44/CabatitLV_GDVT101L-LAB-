using UnityEngine;

public class SilentHillFogController : MonoBehaviour
{
    [Header("Fog On/Off")]
    public bool enableFog = true;

    [Header("Fog Look")]
    public Color fogColor = new Color(0.78f, 0.78f, 0.78f, 1f);
    public FogMode fogMode = FogMode.ExponentialSquared;

    [Tooltip("For Exp/Exp2 modes.")]
    public float density = 0.015f;

    [Header("Optional Drift (Silent Hill vibe)")]
    public bool animateDensity = false;
    public float densityMin = 0.012f;
    public float densityMax = 0.020f;
    public float driftSpeed = 0.15f;

    void Start()
    {
        ApplyFogImmediate();
    }

    void Update()
    {
        if (!enableFog)
        {
            RenderSettings.fog = false;
            return;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogColor = fogColor;

        if (fogMode == FogMode.Exponential || fogMode == FogMode.ExponentialSquared)
        {
            if (!animateDensity)
            {
                RenderSettings.fogDensity = density;
            }
            else
            {
                float t = (Mathf.Sin(Time.time * driftSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                RenderSettings.fogDensity = Mathf.Lerp(densityMin, densityMax, t);
            }
        }
    }

    public void ApplyFogImmediate()
    {
        RenderSettings.fog = enableFog;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogColor = fogColor;
        if (fogMode == FogMode.Exponential || fogMode == FogMode.ExponentialSquared)
            RenderSettings.fogDensity = density;
    }
}

using UnityEngine;

public class SceneAtmosphereController : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool enable = true;
    [SerializeField] private Color fogColor = new Color(0.1f, 0.1f, 0.15f, 1f);
    [SerializeField] private float fogDensity = 0.08f;
    [SerializeField] private Color ambientLight = new Color(0.08f, 0.08f, 0.1f, 1f);
    [SerializeField] private float sunIntensity = 0.25f;
    [SerializeField] private Color sunColor = new Color(0.6f, 0.65f, 0.8f, 1f);
    [SerializeField] private float lerpDuration = 1.5f;
    [SerializeField] private float targetReflectionIntensity = 0.35f;
    [SerializeField] private float targetSkyboxExposureMultiplier = 0.3f;
    [SerializeField] private float targetSkyboxTintMultiplier = 0.6f;

    private bool applied;

    private bool initialFogEnabled;
    private Color initialFogColor;
    private float initialFogDensity;
    private Color initialAmbientLight;
    private Light sunLight;
    private float initialSunIntensity;
    private Color initialSunColor;

    private Material initialSkybox;
    private float initialReflectionIntensity;
    private float initialSkyboxExposure;

    private Material runtimeSkyboxInstance;
    private Coroutine routine;

    public bool IsApplied => applied;

    private void Awake()
    {
        CacheInitial();
    }

    public void Configure(
        bool enabled,
        Color fogColor,
        float fogDensity,
        Color ambientLight,
        float sunIntensity,
        Color sunColor,
        float lerpDuration)
    {
        enable = enabled;
        this.fogColor = fogColor;
        this.fogDensity = fogDensity;
        this.ambientLight = ambientLight;
        this.sunIntensity = sunIntensity;
        this.sunColor = sunColor;
        this.lerpDuration = lerpDuration;
    }

    public void Apply()
    {
        if (!enable || applied) return;
        StartLerp(true);
    }

    public void Restore()
    {
        if (!applied) return;
        StartLerp(false);
    }

    private void StartLerp(bool toDark)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(LerpRoutine(toDark));
    }

    private void CacheInitial()
    {
        initialFogEnabled = RenderSettings.fog;
        initialFogColor = RenderSettings.fogColor;
        initialFogDensity = RenderSettings.fogDensity;
        initialAmbientLight = RenderSettings.ambientLight;

        sunLight = RenderSettings.sun;
        if (sunLight != null)
        {
            initialSunIntensity = sunLight.intensity;
            initialSunColor = sunLight.color;
        }

        initialSkybox = RenderSettings.skybox;
        initialReflectionIntensity = RenderSettings.reflectionIntensity;

        if (initialSkybox != null && initialSkybox.HasProperty("_Exposure"))
        {
            initialSkyboxExposure = initialSkybox.GetFloat("_Exposure");
        }
    }

    private System.Collections.IEnumerator LerpRoutine(bool toDark)
    {
        float duration = Mathf.Max(0.01f, lerpDuration);

        bool startFogEnabled = RenderSettings.fog;
        Color startFogColor = RenderSettings.fogColor;
        float startFogDensity = RenderSettings.fogDensity;
        Color startAmbient = RenderSettings.ambientLight;
        float startReflection = RenderSettings.reflectionIntensity;

        float startSunIntensity = sunLight != null ? sunLight.intensity : 0f;
        Color startSunColor = sunLight != null ? sunLight.color : Color.white;

        Material startSkybox = RenderSettings.skybox;
        float startExposure = initialSkyboxExposure;
        Color startTint = Color.white;
        if (startSkybox != null)
        {
            if (startSkybox.HasProperty("_Exposure")) startExposure = startSkybox.GetFloat("_Exposure");
            if (startSkybox.HasProperty("_Tint")) startTint = startSkybox.GetColor("_Tint");
        }

        bool targetFogEnabled = toDark ? true : initialFogEnabled;
        Color targetFogColor = toDark ? fogColor : initialFogColor;
        float targetFogDensity = toDark ? fogDensity : initialFogDensity;
        Color targetAmbient = toDark ? ambientLight : initialAmbientLight;
        float targetReflection = toDark ? targetReflectionIntensity : initialReflectionIntensity;

        float targetSunIntensity = sunLight != null ? (toDark ? sunIntensity : initialSunIntensity) : 0f;
        Color targetSunColor = sunLight != null ? (toDark ? sunColor : initialSunColor) : Color.white;

        float targetExposure = startExposure;
        Color targetTint = startTint;

        if (toDark && initialSkybox != null)
        {
            if (runtimeSkyboxInstance == null)
                runtimeSkyboxInstance = new Material(initialSkybox);

            RenderSettings.skybox = runtimeSkyboxInstance;

            if (runtimeSkyboxInstance.HasProperty("_Exposure"))
                targetExposure = Mathf.Max(0.1f, initialSkyboxExposure * targetSkyboxExposureMultiplier);

            if (runtimeSkyboxInstance.HasProperty("_Tint"))
                targetTint = runtimeSkyboxInstance.GetColor("_Tint") * targetSkyboxTintMultiplier;
        }

        RenderSettings.fog = startFogEnabled || targetFogEnabled;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float p = Mathf.SmoothStep(0f, 1f, t);

            RenderSettings.fogColor = Color.Lerp(startFogColor, targetFogColor, p);
            RenderSettings.fogDensity = Mathf.Lerp(startFogDensity, targetFogDensity, p);
            RenderSettings.ambientLight = Color.Lerp(startAmbient, targetAmbient, p);
            RenderSettings.reflectionIntensity = Mathf.Lerp(startReflection, targetReflection, p);

            if (sunLight != null)
            {
                sunLight.intensity = Mathf.Lerp(startSunIntensity, targetSunIntensity, p);
                sunLight.color = Color.Lerp(startSunColor, targetSunColor, p);
            }

            if (RenderSettings.skybox != null)
            {
                if (RenderSettings.skybox.HasProperty("_Exposure"))
                    RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(startExposure, targetExposure, p));
                if (RenderSettings.skybox.HasProperty("_Tint"))
                    RenderSettings.skybox.SetColor("_Tint", Color.Lerp(startTint, targetTint, p));
            }

            yield return null;
        }

        RenderSettings.fog = targetFogEnabled;
        RenderSettings.fogColor = targetFogColor;
        RenderSettings.fogDensity = targetFogDensity;
        RenderSettings.ambientLight = targetAmbient;
        RenderSettings.reflectionIntensity = targetReflection;

        if (sunLight != null)
        {
            sunLight.intensity = targetSunIntensity;
            sunLight.color = targetSunColor;
        }

        if (!toDark && initialSkybox != null)
        {
            RenderSettings.skybox = initialSkybox;
            if (RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", initialSkyboxExposure);
        }

        DynamicGI.UpdateEnvironment();

        applied = toDark;
        routine = null;
    }
}

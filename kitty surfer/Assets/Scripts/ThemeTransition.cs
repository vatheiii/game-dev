using UnityEngine;

public class ThemeTransition : MonoBehaviour
{
    [SerializeField] private Light sunlight;
    [SerializeField] private TrackSpawner track;
    [SerializeField] private Material snowfallMaterial;
    private readonly ThemeProgress clock = new ThemeProgress();
    private Color dayLight, dayFog, dayAmbient;
    private float dayIntensity;
    private ParticleSystem snow;
    private Material snowMaterial;
    public float Progress => clock.Progress;

    private void Awake()
    {
        if (sunlight == null)
            foreach (var lightSource in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (lightSource.type == LightType.Directional) { sunlight = lightSource; break; }
        dayLight = sunlight != null ? sunlight.color : Color.white;
        dayIntensity = sunlight != null ? sunlight.intensity : 1f;
        dayFog = RenderSettings.fogColor;
        dayAmbient = RenderSettings.ambientLight;
    }

    // Called only by GameManager during active gameplay. Scaled time freezes on pause.
    public void Advance(float distance, float scaledDeltaTime)
    {
        clock.Advance(distance, scaledDeltaTime);
        float blend = Mathf.SmoothStep(0f, 1f, Progress);
        if (sunlight != null)
        {
            sunlight.color = Color.Lerp(dayLight, new Color(0.78f, 0.87f, 1f), blend);
            sunlight.intensity = Mathf.Lerp(dayIntensity, dayIntensity * 0.9f, blend);
        }
        RenderSettings.fogColor = Color.Lerp(dayFog, new Color(0.72f, 0.82f, 0.91f), blend);
        RenderSettings.ambientLight = Color.Lerp(dayAmbient, new Color(0.56f, 0.64f, 0.74f), blend);
        if (Progress > 0f && snow == null) CreateSnow();
        if (snow != null)
        {
            var emission = snow.emission;
            emission.rateOverTime = 70f * blend;
        }
        if (track != null) track.SetWinter(Progress >= 0.5f);
    }

    private void CreateSnow()
    {
        var root = new GameObject("Snowfall");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 9f, 18f);
        snow = root.AddComponent<ParticleSystem>();
        snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = snow.main;
        main.loop = true;
        main.maxParticles = 650;
        main.startLifetime = 7f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
        main.startColor = new Color(0.95f, 0.98f, 1f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = false;
        var shape = snow.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(26f, 1f, 55f);
        var velocity = snow.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0.2f;
        velocity.y = -1.5f;
        velocity.z = -0.15f;
        var emission = snow.emission;
        emission.rateOverTime = 0f;
        if (snowfallMaterial != null)
            root.GetComponent<ParticleSystemRenderer>().sharedMaterial = snowfallMaterial;
        else
        {
            // Allow isolated test components without scene references to use the same shader.
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                snowMaterial = new Material(shader);
                root.GetComponent<ParticleSystemRenderer>().sharedMaterial = snowMaterial;
            }
        }
        snow.Play();
    }

    public void ResetTheme()
    {
        clock.Reset();
        if (sunlight != null) { sunlight.color = dayLight; sunlight.intensity = dayIntensity; }
        RenderSettings.fogColor = dayFog;
        RenderSettings.ambientLight = dayAmbient;
        if (snow != null) { Destroy(snow.gameObject); snow = null; }
        if (snowMaterial != null) Destroy(snowMaterial);
        if (track != null) track.SetWinter(false);
    }

    private void OnDestroy() => ResetTheme();
}

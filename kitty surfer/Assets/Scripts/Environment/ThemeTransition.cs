using UnityEngine;

// Applies the selected map immediately and controls snowfall during menu previews.
public class ThemeTransition : MonoBehaviour
{
    [SerializeField] private Light sunlight;
    [SerializeField] private TrackSpawner track;
    [SerializeField] private Material snowfallMaterial;
    private Color forestLight, forestFog, forestAmbient;
    private float forestIntensity;
    private ParticleSystem snow;
    private Material snowMaterial;

    private void Awake()
    {
        if (sunlight == null)
        {
            foreach (Light lightSource in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (lightSource.type == LightType.Directional)
                {
                    sunlight = lightSource;
                    break;
                }
            }
        }

        forestLight = sunlight != null ? sunlight.color : Color.white;
        forestIntensity = sunlight != null ? sunlight.intensity : 1f;
        forestFog = RenderSettings.fogColor;
        forestAmbient = RenderSettings.ambientLight;
    }

    public void ApplyMap(MapType map, bool menuPreview)
    {
        bool winter = map == MapType.Christmas;
        if (sunlight != null)
        {
            sunlight.color = winter ? new Color(0.78f, 0.87f, 1f) : forestLight;
            sunlight.intensity = winter ? forestIntensity * 0.9f : forestIntensity;
        }
        RenderSettings.fogColor = winter ? new Color(0.72f, 0.82f, 0.91f) : forestFog;
        RenderSettings.ambientLight = winter ? new Color(0.56f, 0.64f, 0.74f) : forestAmbient;
        if (track != null)
            track.SetWinter(winter);

        UpdateSnowfall(winter, menuPreview);
    }

    private void UpdateSnowfall(bool winter, bool menuPreview)
    {

        if (!winter)
        {
            if (snow != null) snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return;
        }

        if (snow == null) CreateSnow();
        var main = snow.main;
        // Snow moves in the frozen menu but pauses with an active run.
        main.useUnscaledTime = menuPreview;
        if (!snow.isPlaying) snow.Play();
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
        main.prewarm = true;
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
        emission.rateOverTime = 70f;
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
    }

    private void OnDestroy()
    {
        if (snowMaterial != null) Destroy(snowMaterial);
    }
}

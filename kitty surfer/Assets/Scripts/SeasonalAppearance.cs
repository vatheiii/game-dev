using UnityEngine;

// Only renderers change. The original object's tags and colliders still handle gameplay.
public class SeasonalAppearance : MonoBehaviour
{
    private Renderer[] original;
    private GameObject winterVisual;

    public void Configure(GameObject prefab, Material material, bool round = false)
    {
        original = GetComponentsInChildren<Renderer>(true);
        if (prefab == null || original.Length == 0) return;
        var bounds = WinterScenery.WorldBounds(original[0]);
        foreach (var renderer in original) bounds.Encapsulate(WinterScenery.WorldBounds(renderer));
        winterVisual = WinterScenery.CreateDecoration(prefab, transform, bounds.center,
            Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), false, round);
        if (material != null)
            foreach (var renderer in winterVisual.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
        winterVisual.SetActive(false);
    }

    public void SetWinter(bool winter)
    {
        if (winterVisual == null) return;
        foreach (var renderer in original) renderer.enabled = !winter;
        winterVisual.SetActive(winter);
    }
}

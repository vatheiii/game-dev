using UnityEngine;

public static class WinterScenery
{
    public static Bounds WorldBounds(Renderer renderer)
    {
        // Templates are instantiated below an inactive layout. Compute bounds explicitly
        // so fitting does not depend on the renderer having appeared in a frame yet.
        var local = renderer.localBounds;
        var matrix = renderer.transform.localToWorldMatrix;
        Vector3 x = matrix.MultiplyVector(new Vector3(local.extents.x, 0f, 0f));
        Vector3 y = matrix.MultiplyVector(new Vector3(0f, local.extents.y, 0f));
        Vector3 z = matrix.MultiplyVector(new Vector3(0f, 0f, local.extents.z));
        Vector3 extent = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        return new Bounds(matrix.MultiplyPoint3x4(local.center), extent * 2f);
    }

    // Render-only copies prevent scenery prefabs from blocking the running lanes.
    public static GameObject CreateDecoration(GameObject prefab, Transform parent,
        Vector3 worldPosition, float size, bool groundAligned = true)
    {
        var item = Object.Instantiate(prefab, parent);
        foreach (var collider in item.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var script in item.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
        foreach (var body in item.GetComponentsInChildren<Rigidbody>(true))
        { body.isKinematic = true; body.detectCollisions = false; }
        item.transform.localRotation = Quaternion.identity;
        item.transform.localScale = Vector3.one;
        item.transform.position = worldPosition;
        var renderers = item.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return item;
        var bounds = WorldBounds(renderers[0]);
        foreach (var renderer in renderers) bounds.Encapsulate(WorldBounds(renderer));
        float measure = groundAligned ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        item.transform.localScale *= size / Mathf.Max(0.001f, measure);
        bounds = WorldBounds(renderers[0]);
        foreach (var renderer in renderers) bounds.Encapsulate(WorldBounds(renderer));
        var anchor = bounds.center;
        if (groundAligned) anchor.y = bounds.min.y;
        item.transform.position += worldPosition - anchor;
        return item;
    }

    public static GameObject Create(Transform section, float centerX, GameObject pine,
        GameObject cottage, GameObject snowman, GameObject fence, Material snowMaterial)
    {
        var root = new GameObject("Christmas Scenery");
        root.transform.SetParent(section, false);
        // Match the existing forest floor's 100 m footprint. The running surface stays intact.
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Snow-covered Forest Floor";
        floor.transform.SetParent(root.transform, false);
        floor.transform.localPosition = new Vector3(centerX, -0.035f, 8.22915f);
        floor.transform.localScale = new Vector3(8.8f, 1f, 10f);
        Object.Destroy(floor.GetComponent<Collider>());
        if (snowMaterial != null) floor.GetComponent<Renderer>().sharedMaterial = snowMaterial;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 9; i++)
            {
                float z = -36f + i * 11f;
                if (pine != null)
                    CreateDecoration(pine, root.transform, section.TransformPoint(
                        new Vector3(centerX + side * (10f + i % 3 * 3f), 0f, z)), 6f + i % 3);
                if (fence != null && i % 2 == 0)
                    CreateDecoration(fence, root.transform, section.TransformPoint(
                        new Vector3(centerX + side * 7f, 0f, z)), 0.8f);
            }
        }
        if (cottage != null) CreateDecoration(cottage, root.transform,
            section.TransformPoint(new Vector3(centerX - 21f, 0f, 15f)), 6f);
        if (snowman != null) CreateDecoration(snowman, root.transform,
            section.TransformPoint(new Vector3(centerX + 8f, 0f, 31f)), 1.8f);
        root.SetActive(false);
        return root;
    }
}

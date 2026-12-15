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
        Vector3 worldPosition, float size, bool groundAligned = true, bool round = false)
    {
        var item = Object.Instantiate(prefab, parent);
        foreach (var collider in item.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var script in item.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
        foreach (var body in item.GetComponentsInChildren<Rigidbody>(true))
        { body.isKinematic = true; body.detectCollisions = false; }
        item.transform.localRotation = Quaternion.identity;
        if (round) item.transform.rotation = Quaternion.identity;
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
        if (round)
        {
            // The boulder template is stretched vertically. Compensate in the visual
            // child so the snowball remains round without changing its collider.
            item.transform.localScale = Vector3.Scale(item.transform.localScale, new Vector3(
                size / Mathf.Max(0.001f, bounds.size.x), size / Mathf.Max(0.001f, bounds.size.y),
                size / Mathf.Max(0.001f, bounds.size.z)));
            bounds = WorldBounds(renderers[0]);
            foreach (var renderer in renderers) bounds.Encapsulate(WorldBounds(renderer));
        }
        var anchor = bounds.center;
        if (groundAligned) anchor.y = bounds.min.y;
        item.transform.position += worldPosition - anchor;
        return item;
    }

    public static GameObject Create(Transform section, float centerX, GameObject pine,
        GameObject cottage, GameObject snowman, GameObject fence, Material snowMaterial,
        Material lightMaterial = null, Material ornamentMaterial = null)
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
                float z = -36f + i * 11f + (side > 0 ? 5f : 0f);
                bool cottageClearing = side < 0 && cottage != null && (i == 5 || i == 6);
                if (pine != null && !cottageClearing)
                {
                    var tree = CreateDecoration(pine, root.transform, section.TransformPoint(
                        new Vector3(centerX + side * (10f + i % 3 * 3f), 0f, z)), 6f + i % 3);
                    if (i == 7 && lightMaterial != null && ornamentMaterial != null)
                        DecorateTree(tree, root.transform, lightMaterial, ornamentMaterial);
                }
                if (fence != null && i % 2 == 0)
                    CreateDecoration(fence, root.transform, section.TransformPoint(
                        new Vector3(centerX + side * 7f, 0f, z)), 0.8f);
            }
        }
        if (cottage != null) CreateDecoration(cottage, root.transform,
            section.TransformPoint(new Vector3(centerX - 12f, 0f, 32f)), 5.5f);
        if (snowman != null) CreateDecoration(snowman, root.transform,
            section.TransformPoint(new Vector3(centerX + 8f, 0f, 31f)), 1.8f);
        root.SetActive(false);
        return root;
    }

    private static void DecorateTree(GameObject tree, Transform parent,
        Material lightMaterial, Material ornamentMaterial)
    {
        var renderers = tree.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = WorldBounds(renderers[0]);
        foreach (var renderer in renderers) bounds.Encapsulate(WorldBounds(renderer));
        float treeWidth = Mathf.Min(bounds.size.x, bounds.size.z);
        Vector3 parentScale = parent.lossyScale;
        for (int ring = 0; ring < 2; ring++)
        {
            float height = bounds.min.y + bounds.size.y * (ring == 0 ? 0.52f : 0.72f);
            float radius = treeWidth * (ring == 0 ? 0.4f : 0.27f);
            for (int point = 0; point < 8; point++)
            {
                float angle = (point + ring * 0.5f) * Mathf.PI / 4f;
                bool ornament = (point + ring) % 3 == 0;
                // Shared cube meshes keep these small decorations inexpensive.
                var decoration = GameObject.CreatePrimitive(PrimitiveType.Cube);
                decoration.name = ornament ? "Red Ornament" : "Warm Christmas Light";
                var collider = decoration.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
                decoration.transform.SetParent(parent, false);
                decoration.transform.position = new Vector3(bounds.center.x + Mathf.Cos(angle) * radius,
                    height, bounds.center.z + Mathf.Sin(angle) * radius);
                float size = ornament ? 0.18f : 0.1f;
                decoration.transform.localScale = new Vector3(
                    size / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                    size / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
                    size / Mathf.Max(0.001f, Mathf.Abs(parentScale.z)));
                var visual = decoration.GetComponent<Renderer>();
                visual.sharedMaterial = ornament ? ornamentMaterial : lightMaterial;
                visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                visual.receiveShadows = false;
            }
        }
    }
}

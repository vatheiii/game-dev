using System.Collections.Generic;
using UnityEngine;
using static TrackLayouts;

internal static class TreeLineObstacle
{
    private const int RowRepeats = 2;

    internal static bool TrySpawn(GameObject source, Transform content, PlayerController player,
        TreeLinePlacement placement)
    {
        if (source == null)
            return false;

        // The source prefabs are whole track sections. Only clone the tree groups,
        // never the prefab root, its road planes or any of their colliders.
        var rows = new List<Transform>();
        foreach (Transform child in source.transform)
            if (child.name.StartsWith("TreeLines", System.StringComparison.Ordinal))
                rows.Add(child);

        int leftLane = Left;
        while (leftLane < Right && !placement.Blocks(leftLane))
            leftLane++;

        int rightLane = Right;
        while (rightLane > Left && !placement.Blocks(rightLane))
            rightLane--;

        if (rows.Count < rightLane - leftLane + 1)
        {
            Debug.LogError($"Missing tree rows in {source.name} for {placement.Lanes}.", source);
            return false;
        }

        rows.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));
        var obstacle = new GameObject($"Tree Line ({placement.Lanes})");
        obstacle.tag = "Obstacle";
        Transform root = obstacle.transform;
        root.SetParent(content, false);
        root.localPosition = new Vector3(0f, 0f, placement.StartZ);
        Vector3 laneAnchor = root.position;
        laneAnchor.x = player.GetLaneX(leftLane);
        float leftX = root.InverseTransformPoint(laneAnchor).x;
        laneAnchor.x = player.GetLaneX(rightLane);
        float rightX = root.InverseTransformPoint(laneAnchor).x;

        float length = placement.EndZ - placement.StartZ;
        float tileLength = length / RowRepeats;
        Bounds obstruction = default;
        for (int i = 0; i < rows.Count; i++)
        {
            // Put the outer rows on the actual lane centers; pair variants have a
            // third authored row that fills the gap between the blocked lanes.
            float x = rows.Count == 1 ? leftX : Mathf.Lerp(leftX, rightX, (float)i / (rows.Count - 1));
            for (int tile = 0; tile < RowRepeats; tile++)
            {
                Transform visual = Object.Instantiate(rows[i], root, false);
                visual.localPosition = Vector3.zero;
                var renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.LogError($"No tree meshes in {rows[i].name} on {source.name}.", source);
                    Object.Destroy(obstacle);
                    return false;
                }

                foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
                Bounds bounds = GetBounds(renderers, root);
                Vector3 scale = visual.localScale;
                scale.z *= tileLength / bounds.size.z;
                visual.localScale = scale;
                bounds = GetBounds(renderers, root);
                Vector3 offset = new Vector3(x - bounds.center.x, -bounds.min.y, tile * tileLength - bounds.min.z);
                visual.localPosition = offset;
                bounds.center += offset;
                if (i == 0 && tile == 0) obstruction = bounds;
                else obstruction.Encapsulate(bounds);
            }
        }

        // A single ground-to-canopy trigger covers the whole contiguous span.
        // GameManager disables it on first contact, just like struck solid obstacles.
        var hitbox = obstacle.AddComponent<BoxCollider>();
        hitbox.isTrigger = true;
        hitbox.center = new Vector3(obstruction.center.x, obstruction.center.y, length * 0.5f);
        hitbox.size = new Vector3(obstruction.size.x, obstruction.size.y, length);
        return true;
    }

    private static Bounds GetBounds(MeshRenderer[] renderers, Transform root)
    {
        Bounds bounds = default;
        bool first = true;
        Matrix4x4 toRoot = root.worldToLocalMatrix;
        foreach (var renderer in renderers)
        {
            Bounds local = renderer.localBounds;
            Matrix4x4 matrix = toRoot * renderer.localToWorldMatrix;
            // Each bit selects the minimum or maximum on one axis.
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = matrix.MultiplyPoint3x4(new Vector3(
                    (corner & 1) == 0 ? local.min.x : local.max.x,
                    (corner & 2) == 0 ? local.min.y : local.max.y,
                    (corner & 4) == 0 ? local.min.z : local.max.z));
                if (first)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }
        return bounds;
    }
}

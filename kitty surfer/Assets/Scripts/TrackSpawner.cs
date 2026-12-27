using UnityEngine;
using static TrackLayouts;

public class TrackSpawner : MonoBehaviour
{
    private const int SectionLength = 100;
    private const int SectionCount = 3;
    private const int MediumDistance = 250;
    private const int HardDistance = 600;
    private const float PointPieceHalfDepth = 1.6f;

    private const int LaneCount = Right - Left + 1;

    [Header("Track")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform firstSection;

    [Header("Obstacle and Pickup Templates")]
    [SerializeField] private Transform leftLog;
    [SerializeField] private Transform rightLog;
    [SerializeField] private Transform boulder;
    [SerializeField] private Transform movingLog;
    [SerializeField] private Transform fish;
    [SerializeField] private Transform shield;
    [SerializeField] private Transform bomb;
    [Header("Tree Line source prefabs")]
    [SerializeField] private GameObject treeLineLeft;
    [SerializeField] private GameObject treeLineMiddle;
    [SerializeField] private GameObject treeLineRight;
    [SerializeField] private GameObject treeLineMiddleLeft;
    [SerializeField] private GameObject treeLineMiddleRight;
    [Header("Christmas appearance")]
    [SerializeField] private GameObject winterPine;
    [SerializeField] private GameObject winterCottage;
    [SerializeField] private GameObject winterSnowman;
    [SerializeField] private GameObject winterFence;
    [SerializeField] private GameObject winterStar;
    [SerializeField] private GameObject winterSnowball;
    [SerializeField] private Material snowMaterial;
    [SerializeField] private Material christmasLightMaterial;
    [SerializeField] private Material christmasOrnamentMaterial;
    private GameObject[] dayScenery;
    private GameObject[] winterScenery;
    private bool isWinter;

    private static int previousRunEasyLaneOffset = -1;

    private PlayerController playerController;
    private Collider playerCollider;
    private Transform[] sections;
    private Transform[] activeLayouts;
    private float[] recycleAfterZ;
    private float treeLinePadding;
    private bool hasTreeLineSources;
    private int oldestSectionIndex;
    private int nextSectionDistance;
    private int easyLaneOffset;
    private Layout previousLayout;
    private int consecutiveLayoutCount;

    private void Start()
    {
        if (player == null || !player.TryGetComponent(out playerController) || firstSection == null)
        {
            Debug.LogError("Assign a Player with PlayerController and a First Section on TrackSpawner.", this);
            enabled = false;
            return;
        }

        player.TryGetComponent(out playerCollider);
        hasTreeLineSources = treeLineLeft != null && treeLineMiddle != null && treeLineRight != null
            && treeLineMiddleLeft != null && treeLineMiddleRight != null;
        float playerDepth = playerCollider != null ? playerCollider.bounds.size.z : 0f;
        treeLinePadding = playerController.GetTwoLaneChangeDistance() + playerDepth + PointPieceHalfDepth;

        Transform[] templates = { leftLog, rightLog, boulder, movingLog, fish, shield, bomb };
        foreach (Transform template in templates)
        {
            if (template == null || template.parent != firstSection)
            {
                Debug.LogError("Assign all track obstacle templates from the first section.", this);
                enabled = false;
                return;
            }
        }

        GameObject templateRoot = new GameObject("Obstacle Templates");
        templateRoot.SetActive(false);
        templateRoot.transform.SetParent(transform, false);
        foreach (Transform template in templates)
            template.SetParent(templateRoot.transform, false);

        sections = new Transform[SectionCount];
        activeLayouts = new Transform[SectionCount];
        recycleAfterZ = new float[SectionCount];
        sections[0] = firstSection;
        oldestSectionIndex = 0;
        nextSectionDistance = 0;
        consecutiveLayoutCount = 0;
        // Change the starting lane on replay with one random draw per run.
        if (previousRunEasyLaneOffset < 0)
            easyLaneOffset = Random.Range(0, LaneCount);
        else
            easyLaneOffset = (previousRunEasyLaneOffset + Random.Range(1, LaneCount)) % LaneCount;

        previousRunEasyLaneOffset = easyLaneOffset;

        for (int i = 1; i < SectionCount; i++)
        {
            Vector3 position = firstSection.position + Vector3.forward * (i * SectionLength);
            sections[i] = Instantiate(firstSection, position, firstSection.rotation);
        }

        dayScenery = new GameObject[SectionCount];
        winterScenery = new GameObject[SectionCount];
        for (int i = 0; i < SectionCount; i++)
        {
            PrepareScenery(i);
            ApplyNextLayout(i);
        }
        SetWinter(isWinter);
    }

    private void PrepareScenery(int sectionIndex)
    {
        foreach (Transform child in sections[sectionIndex].GetComponentsInChildren<Transform>(true))
        {
            if (child.name.StartsWith("Forest Scenery"))
            {
                dayScenery[sectionIndex] = child.gameObject;
                break;
            }
        }

        Vector3 center = player.position;
        center.x = playerController.GetLaneX(Middle);
        float centerX = sections[sectionIndex].InverseTransformPoint(center).x;
        if (winterPine != null)
            winterScenery[sectionIndex] = WinterScenery.Create(sections[sectionIndex], centerX, winterPine,
                winterCottage, winterSnowman, winterFence, snowMaterial,
                christmasLightMaterial, christmasOrnamentMaterial);
    }

    private void Update()
    {
        if (sections == null || sections.Length == 0 || activeLayouts == null || activeLayouts.Length != sections.Length
            || recycleAfterZ == null || recycleAfterZ.Length != sections.Length)
            return;

        float playerRearZ;
        if (playerCollider != null && playerCollider.enabled)
            playerRearZ = playerCollider.bounds.min.z;
        else
            playerRearZ = player.position.z;
        while (playerRearZ > recycleAfterZ[oldestSectionIndex])
        {
            GameObject oldLayout = activeLayouts[oldestSectionIndex].gameObject;
            oldLayout.SetActive(false);
            Destroy(oldLayout);
            sections[oldestSectionIndex].position += Vector3.forward * (SectionLength * SectionCount);
            ApplyNextLayout(oldestSectionIndex);
            oldestSectionIndex = (oldestSectionIndex + 1) % sections.Length;
        }
    }

    private void ApplyNextLayout(int sectionIndex)
    {
        Layout layout = ChooseNextLayout();
        bool isEasy = layout == Layout.Easy || layout == Layout.MirroredEasy;

        Transform section = sections[sectionIndex];
        GameObject content = new GameObject(layout.ToString());
        content.SetActive(false);
        content.transform.SetParent(section, false);
        float lastContentZ = section.position.z + SectionLength;
        TreeLinePlacement treeLine = default;
        bool spawnedTreeLine = false;
        if (hasTreeLineSources)
        {
            int variantCount = isEasy ? LaneCount : 2;
            int variant = Random.Range(0, variantCount);
            treeLine = GetTreeLine(layout, variant);
            if (treeLine.StartZ >= treeLinePadding && treeLine.EndZ <= SectionLength - treeLinePadding)
            {
                spawnedTreeLine = TreeLineObstacle.TrySpawn(GetTreeLineSource(treeLine.Lanes),
                    content.transform, playerController, treeLine);
                if (spawnedTreeLine)
                    lastContentZ = Mathf.Max(lastContentZ, section.TransformPoint(0f, 0f, treeLine.EndZ).z);
            }
        }

        foreach (var placement in TrackLayouts.GetPlacements(layout))
        {
            int lane = placement.Lane;
            if (layout == Layout.MirroredEasy)
                lane = -lane;
            if (isEasy)
                lane = (lane - Left + easyLaneOffset) % LaneCount + Left;

            if (spawnedTreeLine && placement.Z >= treeLine.StartZ - treeLinePadding
                && placement.Z <= treeLine.EndZ + treeLinePadding)
            {
                // Keep the approach and exit clear. Pickups move to an open lane.
                if (placement.Piece != Piece.Fish && placement.Piece != Piece.Shield)
                    continue;
                if (treeLine.Blocks(lane))
                {
                    lane = Left;
                    while (treeLine.Blocks(lane))
                        lane++;
                }
            }

            lastContentZ = Mathf.Max(lastContentZ, section.TransformPoint(0f, 0f, placement.Z + PointPieceHalfDepth).z);
            SpawnPiece(placement.Piece, lane, placement.Z, section, content.transform);
        }

        activeLayouts[sectionIndex] = content.transform;
        recycleAfterZ[sectionIndex] = lastContentZ;
        content.SetActive(true);
    }

    private void SpawnPiece(Piece piece, int lane, int distance, Transform section, Transform parent)
    {
        Transform template = GetTemplate(piece, lane);
        Vector3 lanePosition = section.position;
        lanePosition.x = playerController.GetLaneX(lane);
        float localLaneX = section.InverseTransformPoint(lanePosition).x;
        Transform obstacle = Instantiate(template, parent, false);
        obstacle.localPosition = new Vector3(localLaneX, template.localPosition.y, distance);
        obstacle.gameObject.SetActive(true);

        GameObject seasonalPrefab;
        bool isBoulder = piece == Piece.Boulder;
        if (isBoulder)
            seasonalPrefab = winterSnowball;
        else if (piece == Piece.Fish)
            seasonalPrefab = winterStar;
        else
            return;

        if (seasonalPrefab == null)
            return;

        SeasonalAppearance appearance = obstacle.gameObject.AddComponent<SeasonalAppearance>();
        appearance.Configure(seasonalPrefab, isBoulder ? snowMaterial : null, round: isBoulder);
        appearance.SetWinter(isWinter);
    }

    private Transform GetTemplate(Piece piece, int lane)
    {
        switch (piece)
        {
            case Piece.Log: return lane == Right ? rightLog : leftLog;
            case Piece.Boulder: return boulder;
            case Piece.MovingLog: return movingLog;
            case Piece.Fish: return fish;
            case Piece.Shield: return shield;
            default: return bomb;
        }
    }

    private GameObject GetTreeLineSource(BlockedLanes lanes)
    {
        switch (lanes)
        {
            case BlockedLanes.Left: return treeLineLeft;
            case BlockedLanes.Middle: return treeLineMiddle;
            case BlockedLanes.Right: return treeLineRight;
            case BlockedLanes.LeftAndMiddle: return treeLineMiddleLeft;
            case BlockedLanes.MiddleAndRight: return treeLineMiddleRight;
            default: return null;
        }
    }

    public void SetWinter(bool winter)
    {
        // GameManager may restore the map before our Start builds the sections.
        isWinter = winter;
        if (sections == null) return;
        for (int i = 0; i < sections.Length; i++)
        {
            if (sections[i] == null) continue;
            if (winterScenery[i] != null)
            {
                if (dayScenery[i] != null) dayScenery[i].SetActive(!winter);
                winterScenery[i].SetActive(winter);
            }
            foreach (var appearance in sections[i].GetComponentsInChildren<SeasonalAppearance>(true))
                appearance.SetWinter(winter);
        }
    }

    private Layout ChooseNextLayout()
    {
        int available = 2;
        if (nextSectionDistance >= HardDistance)
            available = 4;
        else if (nextSectionDistance >= MediumDistance)
            available = 3;

        // Extra rolls favor the hardest unlocked layout.
        int extraHardestRolls = available - 2;
        int choice = Mathf.Min(Random.Range(0, available + extraHardestRolls), available - 1);
        if ((Layout)choice == previousLayout && consecutiveLayoutCount >= 2)
            choice = (choice + Random.Range(1, available)) % available;

        Layout layout = (Layout)choice;
        consecutiveLayoutCount = layout == previousLayout ? consecutiveLayoutCount + 1 : 1;
        previousLayout = layout;
        nextSectionDistance += SectionLength;
        return layout;
    }
}

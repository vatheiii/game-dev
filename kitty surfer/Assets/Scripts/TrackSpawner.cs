using UnityEngine;
using static TrackLayouts;

public class TrackSpawner : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform firstSection;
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

    private const int SectionLength = 100;
    private const int SectionCount = 3;
    private const int MediumDistance = 250;
    private const int HardDistance = 600;
    // Conservative reach from a point placement, including visible meshes and spinning pickups.
    private const float PointPieceHalfDepth = 1.6f;

    private const int LaneCount = Right - Left + 1;

    private static int previousRunEasyLaneOffset = -1;

    // Unity restores these fields when scripts reload during Play Mode.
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

        playerCollider = player.GetComponent<Collider>();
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

        // Move the scene's original obstacles out of the ground before cloning it.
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
        easyLaneOffset = previousRunEasyLaneOffset < 0
            ? Random.Range(0, LaneCount)
            : (previousRunEasyLaneOffset + Random.Range(1, LaneCount)) % LaneCount;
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
            foreach (Transform child in sections[i].GetComponentsInChildren<Transform>(true))
                if (child.name.StartsWith("Forest Scenery")) { dayScenery[i] = child.gameObject; break; }
            Vector3 center = player.position;
            center.x = playerController.GetLaneX(Middle);
            float centerX = sections[i].InverseTransformPoint(center).x;
            if (winterPine != null)
                winterScenery[i] = WinterScenery.Create(sections[i], centerX, winterPine,
                    winterCottage, winterSnowman, winterFence, snowMaterial,
                    christmasLightMaterial, christmasOrnamentMaterial);
            ApplyNextLayout(i);
        }
    }

    private void Update()
    {
        if (sections == null || sections.Length == 0 || activeLayouts == null || activeLayouts.Length != sections.Length
            || recycleAfterZ == null || recycleAfterZ.Length != sections.Length)
            return;

        float playerRearZ = playerCollider != null && playerCollider.enabled
            ? playerCollider.bounds.min.z : player.position.z;
        while (playerRearZ > recycleAfterZ[oldestSectionIndex])
        {
            activeLayouts[oldestSectionIndex].gameObject.SetActive(false);
            Destroy(activeLayouts[oldestSectionIndex].gameObject);
            sections[oldestSectionIndex].position += Vector3.forward * (SectionLength * SectionCount);
            ApplyNextLayout(oldestSectionIndex);
            oldestSectionIndex = (oldestSectionIndex + 1) % sections.Length;
        }
    }

    private void ApplyNextLayout(int sectionIndex)
    {
        Layout layout = ChooseLayout(nextSectionDistance);
        consecutiveLayoutCount = layout == previousLayout ? consecutiveLayoutCount + 1 : 1;
        previousLayout = layout;
        nextSectionDistance += SectionLength;

        bool isEasy = layout == Layout.Easy || layout == Layout.MirroredEasy;

        Transform section = sections[sectionIndex];
        GameObject content = new GameObject(layout.ToString());
        // Keep movers inactive until their starting positions have been assigned.
        content.SetActive(false);
        content.transform.SetParent(section, false);
        float lastContentZ = section.position.z + SectionLength;
        TreeLinePlacement treeLine = default;
        bool spawnedTreeLine = false;
        if (hasTreeLineSources)
        {
            treeLine = GetTreeLine(layout, Random.Range(0, isEasy ? LaneCount : 2));
            // Keep a clear transition band on both ends of the section. Adjacent
            // layouts can be chosen independently and cannot overlap this line.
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
            int lane = layout == Layout.MirroredEasy ? -placement.Lane : placement.Lane;
            if (isEasy)
                lane = (lane - Left + easyLaneOffset) % LaneCount + Left;

            // Reserve every lane in the approach and exit for steering. Safe pickups
            // can remain in this band, but only in a lane that stays open throughout it.
            if (spawnedTreeLine && placement.Z >= treeLine.StartZ - treeLinePadding
                && placement.Z <= treeLine.EndZ + treeLinePadding)
            {
                if (placement.Piece != Piece.Fish && placement.Piece != Piece.Shield)
                    continue;
                if (treeLine.Blocks(lane))
                {
                    for (lane = Left; treeLine.Blocks(lane); lane++) { }
                }
            }

            lastContentZ = Mathf.Max(lastContentZ, section.TransformPoint(0f, 0f, placement.Z + PointPieceHalfDepth).z);
            Transform template = placement.Piece switch
            {
                Piece.Log => lane == Right ? rightLog : leftLog,
                Piece.Boulder => boulder,
                Piece.MovingLog => movingLog,
                Piece.Fish => fish,
                Piece.Shield => shield,
                _ => bomb
            };
            Vector3 lanePosition = section.position;
            lanePosition.x = playerController.GetLaneX(lane);
            float localLaneX = section.InverseTransformPoint(lanePosition).x;
            Transform obstacle = Instantiate(template, content.transform, false);
            obstacle.localPosition = new Vector3(localLaneX, template.localPosition.y, placement.Z);
            obstacle.gameObject.SetActive(true);
            GameObject seasonalPrefab = placement.Piece == Piece.Boulder ? winterSnowball
                : placement.Piece == Piece.Fish ? winterStar : null;
            if (seasonalPrefab != null)
            {
                var appearance = obstacle.gameObject.AddComponent<SeasonalAppearance>();
                appearance.Configure(seasonalPrefab, placement.Piece == Piece.Boulder ? snowMaterial : null,
                    round: placement.Piece == Piece.Boulder);
                appearance.SetWinter(isWinter);
            }
        }

        activeLayouts[sectionIndex] = content.transform;
        recycleAfterZ[sectionIndex] = lastContentZ;
        content.SetActive(true);
    }

    private GameObject GetTreeLineSource(BlockedLanes lanes) => lanes switch
    {
        BlockedLanes.Left => treeLineLeft,
        BlockedLanes.Middle => treeLineMiddle,
        BlockedLanes.Right => treeLineRight,
        BlockedLanes.LeftAndMiddle => treeLineMiddleLeft,
        BlockedLanes.MiddleAndRight => treeLineMiddleRight,
        _ => null
    };

    public void SetWinter(bool winter)
    {
        if (isWinter == winter || sections == null) return;
        isWinter = winter;
        for (int i = 0; i < sections.Length; i++)
        {
            // Scene unloading does not guarantee the theme is destroyed first.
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

    private Layout ChooseLayout(int distance)
    {
        int available = distance >= HardDistance ? 4 : distance >= MediumDistance ? 3 : 2;
        int extraHardestRolls = available - 2;
        int choice = Mathf.Min(Random.Range(0, available + extraHardestRolls), available - 1);
        if ((Layout)choice == previousLayout && consecutiveLayoutCount >= 2)
            choice = (choice + Random.Range(1, available)) % available;

        return (Layout)choice;
    }
}

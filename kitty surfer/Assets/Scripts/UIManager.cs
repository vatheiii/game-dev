using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Gameplay HUD")]
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text powerUpText;
    [SerializeField] private Canvas hudCanvas;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button replayButton;
    [Header("Main Menu")]
    [SerializeField] private GameObject startScreen;
    [SerializeField] private Button playButton;

    [SerializeField] private TMP_InputField nameInput;

    [Header("Pause")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private GameObject pauseMessage;
    [SerializeField] private TMP_Text pauseLabel;

    [Header("Kitty Selection")]
    [SerializeField] private Button chooseKittyButton;
    [SerializeField] private TMP_Text selectedKittyLabel;
    [SerializeField] private RawImage menuKitty;
    [SerializeField] private GameObject kittyScreen;
    [SerializeField] private Button[] kittyCards;
    [SerializeField] private Button kittyBackButton;

    [Header("Map Selection")]
    [SerializeField] private Button chooseMapButton;
    [SerializeField] private TMP_Text selectedMapLabel;
    [SerializeField] private GameObject mapScreen;
    [SerializeField] private Button forestButton;
    [SerializeField] private Button christmasButton;
    [SerializeField] private Button mapBackButton;

    [Header("Results and Leaderboard")]
    [SerializeField] private Button menuLeaderboard;
    [SerializeField] private Button resultsLeaderboard;
    [SerializeField] private TMP_Text resultName;
    [SerializeField] private TMP_Text resultStats;
    [SerializeField] private GameObject newBestMessage;
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private GameObject emptyMessage;
    [SerializeField] private Button backButton;
    [SerializeField] private LeaderboardRow firstRow;

    private readonly LeaderboardRow[] rows = new LeaderboardRow[10];
    private LeaderboardManager leaderboard;
    private GameManager game;
    private Outline[] kittyBorders;
    private RenderTexture[] portraits;
    private Outline forestBorder;
    private Outline christmasBorder;
    private int playerRank;

    private int lastShieldTenths = -1;
    private int lastMultiplierTenths = -1;

    internal bool HasPauseControls => pauseButton && resumeButton && pauseMessage && pauseLabel;

    public void Initialize(GameManager manager, LeaderboardManager scores, string lastName)
    {
        // Register button callbacks only once per scene.
        if (game != null)
            return;

        game = manager;
        leaderboard = scores;
        InitializeKittySelection();
        InitializeMapSelection();

        gameOverPanel.SetActive(false);
        leaderboardPanel.SetActive(false);
        SetStartScreen(true);
        nameInput.text = LeaderboardManager.IsValidName(lastName) ? lastName.Trim() : "";
        RefreshMap();
        nameInput.onValueChanged.AddListener(ValidateStart);
        menuLeaderboard.onClick.AddListener(OpenLeaderboard);
        resultsLeaderboard.onClick.AddListener(OpenLeaderboard);
        backButton.onClick.AddListener(CloseLeaderboard);
    }

    private void InitializeKittySelection()
    {
        kittyScreen.SetActive(false);
        kittyBorders = new Outline[kittyCards.Length];
        portraits = new RenderTexture[kittyCards.Length];
        for (int i = 0; i < kittyCards.Length; i++)
        {
            // Each button captures its own kitty, independent of the loop counter.
            KittyType kitty = (KittyType)i;
            kittyBorders[i] = AddBorder(kittyCards[i]);
            kittyCards[i].onClick.AddListener(() => ChooseKitty(kitty));
        }
        chooseKittyButton.onClick.AddListener(OpenKitties);
        kittyBackButton.onClick.AddListener(CloseKitties);
        RefreshKitty();
    }

    private void InitializeMapSelection()
    {
        mapScreen.SetActive(false);
        forestBorder = AddBorder(forestButton);
        christmasBorder = AddBorder(christmasButton);
        chooseMapButton.onClick.AddListener(OpenMaps);
        forestButton.onClick.AddListener(() => ChooseMap(MapType.Forest));
        christmasButton.onClick.AddListener(() => ChooseMap(MapType.Christmas));
        mapBackButton.onClick.AddListener(CloseMaps);
    }

    private static Outline AddBorder(Button button)
    {
        var border = button.gameObject.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(5f, -5f);
        return border;
    }

    private void OpenKitties()
    {
        startScreen.SetActive(false);
        kittyScreen.SetActive(true);
        kittyCards[(int)game.Kitties.Selected].Select();
    }

    private void ChooseKitty(KittyType kitty)
    {
        game.Kitties.Select(kitty);
        RefreshKitty();
        CloseKitties();
    }

    private void CloseKitties()
    {
        kittyScreen.SetActive(false);
        SetStartScreen(true);
        chooseKittyButton.Select();
    }

    private void RefreshKitty()
    {
        KittyType selected = game.Kitties.Selected;
        selectedKittyLabel.text = selected.ToString();
        menuKitty.texture = portraits[(int)selected];
        menuKitty.enabled = menuKitty.texture != null;
        for (int i = 0; i < kittyBorders.Length; i++)
            kittyBorders[i].enabled = i == (int)selected;
    }

    // Wait for URP to initialize. A direct replay skips the portrait work.
    private IEnumerator Start()
    {
        yield return null;
        if (game == null)
            yield break;

        bool skippedMenu = !startScreen.activeSelf && !kittyScreen.activeSelf && hudCanvas.enabled;
        if (skippedMenu)
            yield break;

        Camera camera = new GameObject("Kitty Portraits").AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.orthographic = true;
        camera.farClipPlane = 6f;
        Vector3 stage = new Vector3(0, 1000, 0);
        for (int i = 0; i < kittyCards.Length; i++)
        {
            Animator model = game.Kitties.CreatePreview((KittyType)i, stage);
            FramePortrait(camera, model);

            portraits[i] = new RenderTexture(256, 256, 24);
            portraits[i].Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest
            {
                destination = portraits[i]
            };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
            kittyCards[i].GetComponentInChildren<RawImage>(true).texture = portraits[i];
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
        }
        Destroy(camera.gameObject);
        RefreshKitty();
    }

    private static void FramePortrait(Camera camera, Animator model)
    {
        // Fit the camera to the posed mesh, including the model's scale.
        var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        renderer.BakeMesh(mesh);
        mesh.RecalculateBounds();
        Vector3 center = renderer.transform.TransformPoint(mesh.bounds.center);
        Vector3 size = Vector3.Scale(mesh.bounds.size, renderer.transform.lossyScale);
        Destroy(mesh);
        camera.transform.position = center + new Vector3(1.25f, 0.75f, 3f);
        camera.transform.LookAt(center);
        camera.orthographicSize = Mathf.Max(size.y, size.x + 0.36f * size.z) * 0.65f;
    }

    private void OpenMaps()
    {
        startScreen.SetActive(false);
        mapScreen.SetActive(true);
        if (game.SelectedMap == MapType.Christmas)
            christmasButton.Select();
        else
            forestButton.Select();
    }

    private void ChooseMap(MapType map)
    {
        game.SelectMap(map);
        RefreshMap();
        CloseMaps();
    }

    private void CloseMaps()
    {
        mapScreen.SetActive(false);
        SetStartScreen(true);
        chooseMapButton.Select();
    }

    private void RefreshMap()
    {
        selectedMapLabel.text = game.HasMap ? game.SelectedMap.ToString() : "Select a map";
        forestBorder.enabled = game.SelectedMap == MapType.Forest;
        christmasBorder.enabled = game.SelectedMap == MapType.Christmas;
        ValidateStart(nameInput.text);
    }

    private void ValidateStart(string value)
    {
        playButton.interactable = game.HasMap && LeaderboardManager.IsValidName(value);
    }

    public bool TryGetPlayerName(out string name)
    {
        name = nameInput.text.Trim();
        return startScreen.activeSelf && LeaderboardManager.IsValidName(name);
    }

    public void SetStartScreen(bool visible)
    {
        startScreen.SetActive(visible);
        hudCanvas.enabled = !visible;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void SetLives(int lives)
    {
        livesText.text = $"Lives: {lives}";
    }
    public void SetScore(int score)
    {
        scoreText.text = $"Score: {score}";
    }
    public void SetBestScore(int bestScore)
    {
        bestScoreText.text = $"Best: {bestScore}";
    }
    public void SetPauseControls(bool canPause, bool showResume = false, int countdown = 0)
    {
        if (!HasPauseControls)
            return;

        pauseButton.gameObject.SetActive(canPause);
        resumeButton.gameObject.SetActive(showResume);
        pauseMessage.SetActive(showResume || countdown > 0);

        if (showResume)
        {
            pauseLabel.text = "Paused";
            resumeButton.Select();
        }
        else
        {
            if (countdown > 0)
                pauseLabel.SetText("{0}", countdown);

            EventSystem events = EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == resumeButton.gameObject ||
                                   events.currentSelectedGameObject == pauseButton.gameObject))
                events.SetSelectedGameObject(null);
        }
    }

    public void SetPowerUps(float shieldSeconds, float multiplierSeconds, int multiplier)
    {
        int shieldTenths = Mathf.CeilToInt(shieldSeconds * 10f);
        int multiplierTenths = Mathf.CeilToInt(multiplierSeconds * 10f);
        if (shieldTenths == lastShieldTenths && multiplierTenths == lastMultiplierTenths)
            return;

        lastShieldTenths = shieldTenths;
        lastMultiplierTenths = multiplierTenths;

        string message = "";
        if (shieldTenths > 0)
            message = $"Shield {shieldTenths / 10f:0.0}s";

        if (multiplierTenths > 0)
        {
            if (shieldTenths > 0)
                message += "  |  ";

            message += $"Score x{multiplier} {multiplierTenths / 10f:0.0}s";
        }

        powerUpText.text = message;
    }

    public void ShowResults(string name, int score, bool newBest)
    {
        hudCanvas.enabled = false;
        playerRank = leaderboard.GetRank(name);
        resultName.text = name;
        resultStats.text = $"Score: {score}    Personal Best: {leaderboard.GetPersonalBest(name)}    Rank: #{playerRank}";
        newBestMessage.SetActive(newBest);
        gameOverPanel.SetActive(true);
        replayButton.Select();
    }

    private void OpenLeaderboard()
    {
        startScreen.SetActive(false);
        gameOverPanel.SetActive(false);
        leaderboardPanel.SetActive(true);
        var entries = leaderboard.GetTopTen();
        emptyMessage.SetActive(entries.Count == 0);

        rows[0] = firstRow;
        for (int i = 0; i < rows.Length; i++)
        {
            if (i >= entries.Count)
            {
                if (rows[i] != null)
                    rows[i].gameObject.SetActive(false);
                continue;
            }

            if (rows[i] == null)
            {
                rows[i] = Instantiate(firstRow, firstRow.transform.parent);
                rows[i].transform.localPosition += Vector3.down * (42 * i);
            }
            rows[i].gameObject.SetActive(true);
            rows[i].Show(i + 1, entries[i], playerRank == i + 1);
        }
        backButton.Select();
    }

    private void CloseLeaderboard()
    {
        leaderboardPanel.SetActive(false);
        if (playerRank > 0)
        {
            gameOverPanel.SetActive(true);
            resultsLeaderboard.Select();
        }
        else
        {
            SetStartScreen(true);
        }
    }

    private void OnDestroy()
    {
        if (portraits == null) return;
        foreach (var portrait in portraits)
            if (portrait != null) Destroy(portrait);
    }
}

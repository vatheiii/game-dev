using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text powerUpText;
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button replayButton;
    [SerializeField] private GameObject startScreen;
    [SerializeField] private Button playButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private GameObject pauseMessage;
    [SerializeField] private TMP_Text pauseLabel;

    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private Button chooseMapButton;
    [SerializeField] private TMP_Text selectedMapLabel;
    [SerializeField] private GameObject mapScreen;
    [SerializeField] private Button forestButton;
    [SerializeField] private Button christmasButton;
    [SerializeField] private Button mapBackButton;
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
    private Outline forestBorder;
    private Outline christmasBorder;
    private int playerRank;

    private int lastShieldTenths = -1;
    private int lastMultiplierTenths = -1;

    internal bool HasPauseControls => pauseButton && resumeButton && pauseMessage && pauseLabel;

    public void SetLives(int lives) => livesText.text = $"Lives: {lives}";
    public void SetScore(int score) => scoreText.text = $"Score: {score}";
    public void SetBestScore(int bestScore) => bestScoreText.text = $"Best: {bestScore}";
    public void Initialize(GameManager manager, LeaderboardManager scores, string lastName)
    {
        game = manager;
        leaderboard = scores;
        mapScreen.SetActive(false);
        forestBorder = AddBorder(forestButton);
        christmasBorder = AddBorder(christmasButton);
        chooseMapButton.onClick.AddListener(OpenMaps);
        forestButton.onClick.AddListener(() => ChooseMap(MapType.Forest));
        christmasButton.onClick.AddListener(() => ChooseMap(MapType.Christmas));
        mapBackButton.onClick.AddListener(CloseMaps);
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

    private static Outline AddBorder(Button button)
    {
        var border = button.gameObject.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(5f, -5f);
        return border;
    }

    private void OpenMaps()
    {
        startScreen.SetActive(false);
        mapScreen.SetActive(true);
        (game.SelectedMap == MapType.Christmas ? christmasButton : forestButton).Select();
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

        string shield = shieldTenths > 0 ? $"Shield {shieldTenths / 10f:0.0}s" : "";
        string scoreBoost = multiplierTenths > 0 ? $"Score x{multiplier} {multiplierTenths / 10f:0.0}s" : "";
        string separator = shieldTenths > 0 && multiplierTenths > 0 ? "  |  " : "";
        powerUpText.text = shield + separator + scoreBoost;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardRow : MonoBehaviour
{
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Image highlight;

    public void Show(int rank, PlayerScore entry, bool currentPlayer)
    {
        rankText.text = rank.ToString();
        nameText.text = entry.playerName;
        scoreText.text = entry.highScore.ToString();
        highlight.enabled = currentPlayer;

        switch (rank)
        {
            case 1: rankText.color = new Color32(255, 215, 60, 255); break;
            case 2: rankText.color = new Color32(202, 213, 228, 255); break;
            case 3: rankText.color = new Color32(235, 152, 85, 255); break;
            default: rankText.color = Color.white; break;
        }
    }
}

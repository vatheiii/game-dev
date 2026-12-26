using System;
using System.Collections.Generic;
using UnityEngine;

public class LeaderboardManager
{
    private const string ScoresKey = "KittySurfer.Leaderboard";
    private static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

    [Serializable]
    private class ScoreList
    {
        public List<PlayerScore> players = new List<PlayerScore>();
    }

    private readonly ScoreList records = new ScoreList();

    public static bool IsValidName(string name)
    {
        return !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 12;
    }

    public LeaderboardManager()
    {
        string json = PlayerPrefs.GetString(ScoresKey, "");
        if (string.IsNullOrWhiteSpace(json))
            return;

        try
        {
            ScoreList saved = JsonUtility.FromJson<ScoreList>(json);
            if (saved?.players == null)
                return;

            foreach (PlayerScore entry in saved.players)
            {
                if (entry != null && IsValidName(entry.playerName) && entry.highScore >= 0)
                    UpdateRecord(entry.playerName.Trim(), entry.highScore);
            }
            SortScores();
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Could not read the saved leaderboard.");
        }
    }

    public bool RegisterScore(string name, int score)
    {
        if (!UpdateRecord(name, score))
            return false;

        SortScores();
        PlayerPrefs.SetString(ScoresKey, JsonUtility.ToJson(records));
        PlayerPrefs.Save();
        return true;
    }

    private bool UpdateRecord(string name, int score)
    {
        PlayerScore entry = FindPlayer(name);
        if (entry == null)
        {
            entry = new PlayerScore { playerName = name };
            records.players.Add(entry);
        }
        else if (score <= entry.highScore)
        {
            return false;
        }

        entry.highScore = score;
        return true;
    }

    private void SortScores()
    {
        records.players.Sort((a, b) =>
        {
            int order = b.highScore.CompareTo(a.highScore);
            return order != 0 ? order : Names.Compare(a.playerName, b.playerName);
        });
    }

    private PlayerScore FindPlayer(string name) =>
        records.players.Find(entry => Names.Equals(entry.playerName, name));

    public int GetPersonalBest(string name) => FindPlayer(name)?.highScore ?? 0;

    public int GetRank(string name) =>
        records.players.FindIndex(entry => Names.Equals(entry.playerName, name)) + 1;

    public List<PlayerScore> GetTopTen() =>
        records.players.GetRange(0, Math.Min(10, records.players.Count));
}

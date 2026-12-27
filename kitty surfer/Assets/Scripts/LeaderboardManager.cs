using System;
using System.Collections.Generic;
using UnityEngine;

public class LeaderboardManager
{
    private const int MaxNameLength = 12;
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
        return !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= MaxNameLength;
    }

    public LeaderboardManager()
    {
        LoadScores();
    }

    private void LoadScores()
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
        SaveScores();
        return true;
    }

    private void SaveScores()
    {
        PlayerPrefs.SetString(ScoresKey, JsonUtility.ToJson(records));
        PlayerPrefs.Save();
    }

    private bool UpdateRecord(string name, int score)
    {
        int index = FindPlayerIndex(name);
        if (index < 0)
        {
            records.players.Add(new PlayerScore { playerName = name, highScore = score });
            return true;
        }

        PlayerScore entry = records.players[index];
        if (score <= entry.highScore)
            return false;

        entry.highScore = score;
        return true;
    }

    private void SortScores()
    {
        records.players.Sort(CompareScores);
    }

    private static int CompareScores(PlayerScore first, PlayerScore second)
    {
        int scoreOrder = second.highScore.CompareTo(first.highScore);
        if (scoreOrder != 0)
            return scoreOrder;

        // Ties are listed alphabetically, with a separate rank for each player.
        return Names.Compare(first.playerName, second.playerName);
    }

    private int FindPlayerIndex(string name)
    {
        for (int i = 0; i < records.players.Count; i++)
        {
            if (Names.Equals(records.players[i].playerName, name))
                return i;
        }

        return -1;
    }

    public int GetPersonalBest(string name)
    {
        int index = FindPlayerIndex(name);
        if (index < 0)
            return 0;

        return records.players[index].highScore;
    }

    public int GetRank(string name)
    {
        // Ranks start at one, so a missing player has rank zero.
        return FindPlayerIndex(name) + 1;
    }

    public List<PlayerScore> GetTopTen()
    {
        int count = Math.Min(10, records.players.Count);
        return records.players.GetRange(0, count);
    }
}

using UnityEngine;
using TMPro;

// Used on the GameOver and Victory scenes.
// Shows the results that GameManager saved with PlayerPrefs.
public class ResultScreen : MonoBehaviour
{
    public bool isVictory = false;
    public TMP_Text reasonText;        // Game Over: "You were caught!" / Victory: rank
    public TMP_Text resultText;        // the main numbers
    public TMP_Text levelTableText;    // Victory only: one line per level
    public GameObject newHighScore;    // Victory only: shown when the score is a new record

    void Start()
    {
        if (isVictory)
            ShowVictory();
        else
            ShowGameOver();
    }

    void ShowGameOver()
    {
        int level = PlayerPrefs.GetInt("LevelReached", 1);
        int totalLevels = PlayerPrefs.GetInt("TotalLevels", 4);
        int crystals = PlayerPrefs.GetInt("LastCrystals", 0);
        int total = PlayerPrefs.GetInt("TotalCrystals", 3);
        int score = PlayerPrefs.GetInt("LostScore", 0);

        reasonText.text = PlayerPrefs.GetString("LoseReason", "You were caught!");
        // "\n" means "new line"
        resultText.text = "Level reached:  " + level + " / " + totalLevels
                        + "\nCrystals:  " + crystals + " / " + total
                        + "\nScore:  " + score.ToString("N0")
                        + "\nHigh Score:  " + PlayerPrefs.GetInt("HighScore", 0).ToString("N0");
    }

    void ShowVictory()
    {
        int score = PlayerPrefs.GetInt("RunScore", 0);
        float time = PlayerPrefs.GetFloat("TotalTime", 0f);
        float best = PlayerPrefs.GetFloat("BestTime", 0f);
        int damage = PlayerPrefs.GetInt("RunDamage", 0);

        // Add up the stars of every level played in this run.
        int stars = 0;
        int maxStars = 0;
        string table = "";
        for (int i = 1; i <= 4; i++)
        {
            if (!PlayerPrefs.HasKey("L" + i + "_Score")) continue;
            int s = PlayerPrefs.GetInt("L" + i + "_Stars", 0);
            stars += s;
            maxStars += 3;
            // <pos=..> lines the numbers up in columns
            table += "Level " + i
                   + "<pos=28%>" + PlayerPrefs.GetInt("L" + i + "_Score", 0).ToString("N0")
                   + "<pos=55%>" + FormatTime(PlayerPrefs.GetFloat("L" + i + "_Time", 0f))
                   + "<pos=78%>" + s + " / 3 stars\n";
        }

        // Rank from the share of stars earned
        float share = maxStars > 0 ? (float)stars / maxStars : 0f;
        string rank = share >= 1f ? "S" : share >= 0.75f ? "A" : share >= 0.5f ? "B" : "C";
        reasonText.text = "RANK  " + rank;

        resultText.text = "Final Score:  " + score.ToString("N0")
                        + "\nTotal Time:  " + FormatTime(time)
                        + "\nCrystals:  " + PlayerPrefs.GetInt("RunCrystals", 0)
                        + "      Robots destroyed:  " + PlayerPrefs.GetInt("RunRobots", 0)
                        + "\nHearts lost:  " + damage
                        + "      Warden:  " + (PlayerPrefs.GetInt("RunWarden", 0) == 1 ? "DESTROYED" : "escaped")
                        + "\nStars:  " + stars + " / " + maxStars
                        + "      Best Time:  " + (best > 0f ? FormatTime(best) : "--");
        levelTableText.text = table;
        newHighScore.SetActive(PlayerPrefs.GetInt("NewHighScore", 0) == 1);
    }

    string FormatTime(float t)
    {
        int minutes = (int)(t / 60);
        int seconds = (int)(t % 60);
        return minutes + ":" + seconds.ToString("00");
    }
}

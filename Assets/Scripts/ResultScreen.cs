using UnityEngine;
using TMPro;

// Used on the GameOver and Victory scenes.
// Shows the results that GameManager saved with PlayerPrefs.
public class ResultScreen : MonoBehaviour
{
    public TMP_Text resultText;

    void Start()
    {
        int level = PlayerPrefs.GetInt("LevelReached", 1);
        int totalLevels = PlayerPrefs.GetInt("TotalLevels", 3);
        int crystals = PlayerPrefs.GetInt("LastCrystals", 0);
        int total = PlayerPrefs.GetInt("TotalCrystals", 3);
        float time = PlayerPrefs.GetFloat("TotalTime", 0f);
        float best = PlayerPrefs.GetFloat("BestTime", 0f);

        string bestText = best > 0f ? FormatTime(best) : "--";

        // "\n" means "new line"
        resultText.text = "Level: " + level + " / " + totalLevels
                        + "\nCrystals: " + crystals + " / " + total
                        + "\nTotal Time: " + FormatTime(time)
                        + "\nBest Escape Time: " + bestText;
    }

    string FormatTime(float t)
    {
        int minutes = (int)(t / 60);
        int seconds = (int)(t % 60);
        return minutes + ":" + seconds.ToString("00");
    }
}

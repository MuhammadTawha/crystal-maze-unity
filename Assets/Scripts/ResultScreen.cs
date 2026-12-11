using UnityEngine;
using TMPro;

// Used on the GameOver and Victory scenes.
// Shows the results that GameManager saved with PlayerPrefs.
public class ResultScreen : MonoBehaviour
{
    public TMP_Text resultText;

    void Start()
    {
        int crystals = PlayerPrefs.GetInt("LastCrystals", 0);
        int total = PlayerPrefs.GetInt("TotalCrystals", 3);
        float time = PlayerPrefs.GetFloat("LastTime", 0f);
        float best = PlayerPrefs.GetFloat("BestTime", 0f);

        string bestText = best > 0f ? FormatTime(best) : "--";

        // "\n" means "new line"
        resultText.text = "Crystals: " + crystals + " / " + total
                        + "\nTime: " + FormatTime(time)
                        + "\nBest Escape Time: " + bestText;
    }

    string FormatTime(float t)
    {
        int minutes = (int)(t / 60);
        int seconds = (int)(t % 60);
        return minutes + ":" + seconds.ToString("00");
    }
}
